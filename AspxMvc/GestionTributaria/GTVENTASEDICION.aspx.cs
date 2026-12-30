using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;


namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION : System.Web.UI.Page
    {
        private const string EstadoPendienteAprobacion = "PENDIENTE";
        private const string EstadoPendienteCotizacion = "REGISTRADA";
        private const string EstadoBorradorCotizacion = "BORRADOR";
        private const string CondicionContado = "1";
        private const string CondicionCredito = "2";
        private const string CondicionSinAnticipo = "3";
        private const decimal PorcentajeMinimoAnticipoCredito = 0.50m;
        private const bool OmitirValidacionesFormularioTemporalmente = true;
        private static readonly HashSet<string> ServiciosConInstitucion = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DEVOLUCION IVA DISCAPACITADOS",
            "DEVOLUCION IVA TERCERA EDAD",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES",
            "RECLAMO DE IVA EMPRESAS",
            "RECLAMO DE IVA NATURALES",
            "RECLAMO DE RENTA EMPRESAS",
            "RECLAMO DE RENTA NATURALES"
        };
        static readonly string[] ServiciosContabilidad = new[]
        {
            "IGUALACION CONTABLE",
            "CONTABILIDAD",
            "CIERRE DE AÑO",
            "CONTABILIDAD EXTERNA",
            "CONTABILIDAD INTERNA",
            "SERVICIOS RELACIONADOS CON LA CONTABILIDAD",
            "REALIZACION DE MAYORES CONTABLES",
            "REVISION CONTABLE"
        };
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        int contProceso = 0;

        private bool UsaInstitucionSri()
        {
            return !EsOperacionActualCotizacion() && (Convert.ToBoolean(ViewState["VentaDevolucionesEdicion"] ?? false)
                || OrdenesDevolucionesService.EsServicioDevolucionId(v.validaNumInt(ddlServicios.SelectedValue)));
        }

        private bool RequiereSeleccionInstitucion()
        {
            return !UsaInstitucionSri() && ddlServicios.SelectedItem != null &&
                ServiciosConInstitucion.Contains((ddlServicios.SelectedItem.Text ?? string.Empty).Trim());
        }

        private void AplicarVisibilidadDatosPagoEdicion()
        {
            bool requiereComprobante = !EsContadoAlFinalizarEdicion() &&
                (ddlCondiciones.SelectedValue == CondicionContado || ddlCondiciones.SelectedValue == CondicionCredito);
            bool requiereInstitucion = RequiereSeleccionInstitucion();
            pnlDatosPagoEdicion.Visible = requiereComprobante || requiereInstitucion;
            pnlBancoPagoEdicion.Visible = pnlNumeroComprobanteEdicion.Visible = requiereComprobante;
            pnlInstitucionTramiteEdicion.Visible = requiereInstitucion;
            ddlInstitucionTramiteEdicion.Enabled = requiereInstitucion;
        }

        private void CargarDatosPagoEdicion(Datos.GTCLIENTESSERVICIOS venta)
        {
            txtBancoPagoEdicion.Text = string.Empty;
            txtNumeroComprobanteEdicion.Text = string.Empty;
            string acuerdo = venta.acuerdoPago ?? string.Empty;
            foreach (string parte in acuerdo.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (parte.StartsWith("Banco: ", StringComparison.OrdinalIgnoreCase))
                    txtBancoPagoEdicion.Text = parte.Substring(7).Trim();
                else if (parte.StartsWith("No. de Comprobante: ", StringComparison.OrdinalIgnoreCase))
                    txtNumeroComprobanteEdicion.Text = parte.Substring(20).Trim();
            }

            ddlInstitucionTramiteEdicion.SelectedIndex = 0;
            if (!string.IsNullOrWhiteSpace(venta.institucion) &&
                ddlInstitucionTramiteEdicion.Items.FindByValue(venta.institucion) != null)
                ddlInstitucionTramiteEdicion.SelectedValue = venta.institucion;
            AplicarVisibilidadDatosPagoEdicion();
        }

        private void GuardarDatosPagoEdicion(Datos.GTCLIENTESSERVICIOS venta)
        {
            venta.condicionesPago = ddlCondiciones.SelectedValue;
            if (EsContadoAlFinalizarEdicion())
            {
                if (venta.sec <= 0 || EsCotizacion(venta))
                {
                    venta.anticipo = 0m;
                    venta.acuerdoPago = null;
                }
            }
            else
            {
                venta.anticipo = v.validaNum(txtAnticipo.Text);
                venta.acuerdoPago = venta.condicionesPago == CondicionContado || venta.condicionesPago == CondicionCredito
                    ? "Banco: " + (txtBancoPagoEdicion.Text ?? string.Empty).Trim() +
                      " | No. de Comprobante: " + (txtNumeroComprobanteEdicion.Text ?? string.Empty).Trim()
                    : null;
            }
            venta.institucion = UsaInstitucionSri() ? OrdenesDevolucionesService.InstitucionSri
                : (RequiereSeleccionInstitucion() ? ddlInstitucionTramiteEdicion.SelectedValue : null);
        }

        private static bool EsCotizacion(Datos.GTCLIENTESSERVICIOS registro)
        {
            return registro != null && string.Equals(
                (registro.estado ?? string.Empty).Trim(),
                "COTIZACION",
                StringComparison.OrdinalIgnoreCase);
        }

        private static bool EsCotizacionConvertida(Datos.GTCLIENTESSERVICIOS registro)
        {
            return EsCotizacion(registro) && string.Equals(
                (registro.estadoAprobado ?? string.Empty).Trim(),
                "CONVERTIDA",
                StringComparison.OrdinalIgnoreCase);
        }

        bool EsLineaContabilidad()
        {
            return string.Equals(ddlServicioLinea.SelectedValue, "CONTABILIDAD", StringComparison.OrdinalIgnoreCase);
        }

        DataTable AplicarServiciosContabilidad(IEnumerable<Datos.GTSERVICIOS> servicios)
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("idServicio", typeof(int));
            tabla.Columns.Add("descripcion", typeof(string));

            List<Datos.GTSERVICIOS> lista = servicios.Take(ServiciosContabilidad.Length).ToList();
            for (int i = 0; i < lista.Count; i++)
                tabla.Rows.Add(lista[i].idServicio, ServiciosContabilidad[i]);

            return tabla;
        }
        protected bool PuedeEditarFechaEntrega
        {
            get
            {
                int tipoUsuario = 0;
                if (!int.TryParse(Convert.ToString(Session["tipouser"]), out tipoUsuario) || tipoUsuario <= 0)
                {
                    int userId = 0;
                    if (int.TryParse(Convert.ToString(Session["userId"]), out userId) && userId > 0)
                        tipoUsuario = OrdenesDevolucionesGestionService.Perfil(userId);
                }
                return tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13;
            }
        }

        private void AplicarPermisoFechaEntrega()
        {
            bool puedeEditar = PuedeEditarFechaEntrega;
            txtFechaEntrega.Enabled = puedeEditar;
            txtFechaEntrega.DateInput.Enabled = puedeEditar;
            txtFechaEntrega.DateInput.ReadOnly = !puedeEditar;
            txtFechaEntrega.DatePopupButton.Enabled = puedeEditar;
            txtFechaEntrega.DatePopupButton.Visible = puedeEditar;
            if (puedeEditar)
                txtFechaEntrega.DateInput.Attributes.Remove("readonly");
            else
                txtFechaEntrega.DateInput.Attributes["readonly"] = "readonly";
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            AplicarPermisoFechaEntrega();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            Page.Form.Enctype = "multipart/form-data";
            if (Page.IsPostBack != true)
            {

                cargaPeriodicidad();
                cargaVendedor();
                cargaIva();
                cargaCondiciones();
                cargaTipoServicio();
                cargaTipoPeriodo();
                txtFechaVenta.SelectedDate = null;
                txtAnioInicio.Text = "";
                ddlMesInicio.SelectedIndex = 0;
                cargaEjecutivo();
                AplicarPermisoFechaEntrega();

                int idVentaParam = v.validaNumInt(Request.QueryString["idVenta"]);
                if (idVentaParam > 0 && permiteEditarVenta(idVentaParam))
                {
                    lblIdVenta.Text = idVentaParam.ToString();
                    cargaServicio(idVentaParam);
                    calculoTotal();
                }
            }
            else
            {
                CargarExpedienteDevolucionSiAplica();
            }
        }

        void cargarPeriodicidadServ()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                string query = "select sec, (SELECT descripcion FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio, (SELECT linea FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as LineaServicio, idServicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'";
                DataTable dt = sql.EjecutarConsulta(query, null).Tables[0];
                
                ddlServiciosPeriodicos.Items.Clear();
                ddlServiciosPeriodicos.Items.Add(new ListItem("Seleccione servicio periódico", ""));
                
                foreach (DataRow row in dt.Rows)
                {
                    string texto = row["Servicio"].ToString() + " - " + row["Periodicidad"].ToString();
                    string valor = row["LineaServicio"].ToString() + "|" + row["idServicio"].ToString();
                    ddlServiciosPeriodicos.Items.Add(new ListItem(texto, valor));
                }
            }
            catch
            {
            }
            ddlPeriodicidad.SelectedIndex = 0;
        }

        protected void ddlServiciosPeriodicos_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!ddlServicioLinea.Enabled) return;
            if (!string.IsNullOrEmpty(ddlServiciosPeriodicos.SelectedValue))
            {
                string[] partes = ddlServiciosPeriodicos.SelectedValue.Split('|');
                if (partes.Length == 2)
                {
                    string idServicioTipo = partes[0];
                    string idServicio = partes[1];

                    if (ddlServicioLinea.Items.FindByValue(idServicioTipo) != null)
                    {
                        ddlServicioLinea.SelectedValue = idServicioTipo;
                        ddlServicio_SelectedIndexChanged(null, null);
                        
                        if (ddlServicios.Items.FindByValue(idServicio) != null)
                        {
                            ddlServicios.SelectedValue = idServicio;
                            cbxServicios_SelectedIndexChanged(null, null);
                        }
                    }
                }
            }
        }

        private bool ValidarVentaAntesDeGuardar()
        {
            if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
            {
                int idServDesg = v.validaNumInt(ddlServicios.SelectedValue);
                var desgloseVal = ucServicioDesglose.ObtenerDesgloseValidado(idServDesg);
                string errAsoc = ServicioDesgloseService.ValidarServiciosAsociados(desgloseVal);
                if (!string.IsNullOrEmpty(errAsoc))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgboxAsoc", "Swal.fire('Precio requerido', " + new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(errAsoc) + ", 'warning');", true);
                    return false;
                }
                if (desgloseVal != null)
                {
                    txtValorSolicitar.Text = desgloseVal.TotalServicio.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
                    calculaTarifa();
                }
            }
            if (!ValidarPeriodicidadComercial()) return false;
            try { LeerFacturasRevision(); LeerVencimientoRevision(); }
            catch (InvalidOperationException ex) { mostrarMensaje(ex.Message); return false; }
            if (EsServicioFacturacionSeleccionadoEdicion() && !ProveedorFacturacionElectronicaValido())
            {
                mostrarMensaje("SELECCIONE EL PROVEEDOR DE FACTURACIÓN ELECTRÓNICA");
                return false;
            }
            string errorSaldoEfact;
            if (!ValidarSaldoDocumentosEfactVentaEdicion(out errorSaldoEfact))
            {
                mostrarMensaje(errorSaldoEfact);
                return false;
            }
            if (RequiereSeleccionInstitucion() &&
                string.IsNullOrWhiteSpace(ddlInstitucionTramiteEdicion.SelectedValue))
            {
                mostrarMensaje("SELECCIONE LA INSTITUCIÓN DEL TRÁMITE");
                return false;
            }
            if (OmitirValidacionesFormularioTemporalmente)
            {
                if (v.validaNumInt(lblIdVenta.Text) == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('SELECCIONE UNA VENTA PARA EDITARLA');", true);
                    return false;
                }
                if (txtNombreC.Entries.Count == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                    return false;
                }
                if (txtFechaVenta.SelectedDate == null)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('INGRESE FECHA DE LA VENTA');", true);
                    return false;
                }
                if (!ValidarNumerosObligatorios())
                    return false;
                return true;
            }

            if (v.validaNumInt(lblIdVenta.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('SELECCIONE UNA VENTA PARA EDITARLA');", true);
                return false;
            }
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                return false;
            }
            if (txtFechaVenta.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('INGRESE FECHA DE LA VENTA');", true);
                return false;
            }
            if (!ValidarNumerosObligatorios())
                return false;
            if (pnlRequisitos.Visible == true && rdgRequisitos.Items.Count > 0)
            {
                for (int i = 0; i < rdgRequisitos.Items.Count; i++)
                {
                    RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                    RadioButton rdgNA = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgNA");
                    if (rdgSI.Checked == false && rdgNA.Checked == false)
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, DEBE SELECCIONAR LOS REQUISITOS');", true);
                        return false;
                    }
                }
            }

            return true;
        }

        private bool ValidarNumerosObligatorios()
        {
            txtCotizacion.Text = (txtCotizacion.Text ?? string.Empty).Trim();
            if (EsOperacionActualCotizacion())
            {
                if (txtCotizacion.Text.Length == 0 || txtCotizacion.Text.Length > txtCotizacion.MaxLength)
                {
                    string mensaje = txtCotizacion.Text.Length == 0
                        ? "INGRESE EL NÚMERO DE COTIZACIÓN"
                        : "EL NÚMERO DE COTIZACIÓN DEBE TENER HASTA 50 CARACTERES";
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox",
                        "Swal.fire({text:" + HttpUtility.JavaScriptStringEncode(mensaje, true) + "});", true);
                    return false;
                }
                return true;
            }

            lblNumProceso.Text = (lblNumProceso.Text ?? string.Empty).Trim();
            if (lblNumProceso.Text == string.Empty)
            {
                mostrarMensaje("INGRESE EL NÚMERO DEL PROCESO");
                return false;
            }

            return true;
        }

        void cargaEjecutivo()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(5, 8);
            ddlEjecutivoCuenta.DataTextField = "usu_nombre";
            ddlEjecutivoCuenta.DataValueField = "usu_secuencial";
            ddlEjecutivoCuenta.DataSource = dt;
            ddlEjecutivoCuenta.DataBind();
            ddlEjecutivoCuenta.Items.Insert(0, "Seleccione Ejecutivo");
        }
        void cargaFechaDeclaracionSRI()
        {
            try
            {
                int idCli = v.validaNumInt(lblIdCliente.Text);
                if (idCli <= 0)
                {
                    if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = "";
                    if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = "";
                    return;
                }
                var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCli);
                if (cli == null)
                    return;

                string txtNIdentNat = (cli.numeroIdentificacion ?? "").Trim();
                string num = "";

                if (!string.IsNullOrWhiteSpace(cli.fechaDeclaracionSRI))
                {
                    num = cli.fechaDeclaracionSRI.Trim();
                }
                else if (txtNIdentNat.Length >= 9)
                {
                    string f = txtNIdentNat.Substring(8, 1);
                    var gt = db.GTFECHADECLARACIONSRI.FirstOrDefault(a => a.digitoVerificador == f);
                    if (gt != null) num = gt.resultado;
                }

                if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = num;

                string numMun = "";
                if (!string.IsNullOrWhiteSpace(cli.fechaDeclaracionMun))
                {
                    numMun = cli.fechaDeclaracionMun.Trim();
                }
                else if (txtNIdentNat.Length >= 10)
                {
                    string fMun = txtNIdentNat.Substring(9, 1);
                    var gtMun = db.GTFECHADECLARACIONSRI.FirstOrDefault(a => a.digitoVerificador == fMun);
                    if (gtMun != null) numMun = gtMun.resultado;
                }

                if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = numMun;

                if (txtFechaVenta.SelectedDate == null || string.IsNullOrEmpty(num))
                    return;
                DateTime fechaBase = txtFechaVenta.SelectedDate.Value;
                int diaDec = v.validaNumInt(num);
                if (diaDec > 0)
                {
                    int diasEnMes = DateTime.DaysInMonth(fechaBase.Year, fechaBase.Month);
                    int diaFinal = Math.Min(diaDec, diasEnMes);
                    DateTime fecha = new DateTime(fechaBase.Year, fechaBase.Month, diaFinal);
                    if (txtFechaEntrega.SelectedDate == null)
                    {
                        txtFechaEntrega.SelectedDate = fecha;
                    }
                }
                AplicarPermisoFechaEntrega();
            }
            catch
            {

            }

        }
        void cargaTipoPeriodo()
        {
            ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesInicio.DataTextField = "descripcion";
            ddlMesInicio.DataValueField = "idPeriodoTipo";
            ddlMesInicio.DataBind();
            ddlMesInicio.Items.Insert(0, "Seleccione mes");

            ddlMesFinal.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesFinal.DataTextField = "descripcion";
            ddlMesFinal.DataValueField = "idPeriodoTipo";
            ddlMesFinal.DataBind();
            ddlMesFinal.Items.Insert(0, "Seleccione mes");
        }
        void cargaRequisitos()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idServ = ddlServicios.SelectedValue;
                    chkRequisitos.DataSource = db.GTDEVOLUCIONREQPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion); //&& a.idDevReq.Contains(idServ)
                    chkRequisitos.DataTextField = "descripcion";
                    chkRequisitos.DataValueField = "idDevolucionRequisitos";
                    chkRequisitos.DataBind();
                    foreach (ListItem requisito in chkRequisitos.Items)
                        requisito.Text = requisitoLista.ConInicialMayuscula(requisito.Text);
                }
                catch (Exception ex)
                {
                    string error = ex.Message;
                }

            }
        }

        void cargaPeriodicidad()
        {
            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();

                ddlPeriodicidad.DataSource = sql.EjecutarConsulta("select * from GTIVAPERIODICIDAD", null).Tables[0];// db.GTIVAPERIODICIDAD.Where(a => a.tipo.Contains("ivaPer")).ToList();
                ddlPeriodicidad.DataTextField = "descripcion";
                ddlPeriodicidad.DataValueField = "idPeriodicidad";
                ddlPeriodicidad.DataBind();
            }
            catch
            {

            }
        }

        void cargaCondiciones()
        {
            ddlCondiciones.DataTextField = "descripcion";
            ddlCondiciones.DataValueField = "idCondicion";
            ddlCondiciones.DataSource = db.GTCONDICIONES.Where(a => a.estado == true && (a.IdCondicion == 1 || a.IdCondicion == 2 || a.IdCondicion == 3)).OrderBy(a => a.IdCondicion).ToList();
            ddlCondiciones.DataBind();
            ddlCondiciones.Items.Insert(0, "Seleccione Condiciones");
        }
        void cargaIva()
        {

            ddlIva.DataTextField = "descripcion";
            ddlIva.DataValueField = "valor";
            ddlIva.DataSource = db.PORCENTAJEIVA.Where(a => a.estadoTributario == "A").ToList();
            ddlIva.DataBind();
            if (ddlIva.Items.FindByValue("15") != null)
                ddlIva.SelectedValue = "15";
        }
        void numProceso(int? anio = null, int? mes = null)
        {
            lblNumProceso.Text = obtenerProceso(anio, mes);
        }

        void asegurarProceso()
        {
            if (EsOperacionActualCotizacion())
                return;
            lblNumProceso.Text = (lblNumProceso.Text ?? "").Trim();
            if (lblNumProceso.Text == "")
                numProceso();
        }

        string obtenerProceso(int? anio = null, int? mes = null)
        {
            int anioProceso = anio ?? v.validaNumInt(txtAnioInicio.Text);
            if (anioProceso <= 0 && txtFechaVenta.SelectedDate != null)
                anioProceso = txtFechaVenta.SelectedDate.Value.Year;
            if (anioProceso <= 0)
                return "";

            string numProc;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                numProc = sql.EjecutarConsulta("select max(numproceso) from gtnumproceso where anio = " + anioProceso, null).Tables[0].Rows[0][0].ToString();
                if (v.validaNumInt(numProc) == 0)
                    numProc = "1";
                else
                    numProc = (v.validaNumInt(numProc) + 1).ToString();
            }
            catch
            {
                numProc = "1";
            }

            int resultado = sql.EjecutarComando("insert into gtnumproceso (numproceso, anio) values (" + numProc + "," + anioProceso + ")", null);
            if (resultado == -1)
            {
                if (contProceso < 2)
                {
                    contProceso += 1;
                    return obtenerProceso(anioProceso, mes);
                }
            }
            else
            {
                contProceso = 0;
            }

            return anioProceso + "-" + numProc;
        }
        void cargaVendedor()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(2, 3, 6, 13);
            cbxVendedor2.DataTextField = "usu_nombre";
            cbxVendedor2.DataValueField = "usu_secuencial";
            cbxVendedor2.DataSource = dt;
            cbxVendedor2.DataBind();
            cbxVendedor2.Items.Insert(0, "Seleccione Vendedor");
        }
        public void cagarParametrosCliente(int idCli)
        {
            try
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                try
                {
                    ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                }
                catch
                {

                }
                Datos.Usuario ve;
                ve = db.Usuario.Single(a => a.usu_secuencial == c.idVendedor);
                lblVendedor.Text = ve.usu_nombre;
                lblIdVendedor.Text = c.idVendedor.ToString();
                ve = db.Usuario.Single(a => a.usu_secuencial == c.idEjecutivoCuenta);
                lblEjecutivoCuenta.Text = ve.usu_nombre;
                lblIdEjecutivoCuenta.Text = c.idEjecutivoCuenta.ToString();
            }
            catch
            {

            }
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicioLinea.DataSource = db.GTSERVICIOSLINEA.ToList();
                ddlServicioLinea.DataTextField = "descripcion";
                ddlServicioLinea.DataValueField = "idLinea";
                ddlServicioLinea.DataBind();
                ddlServicioLinea.Items.Insert(0, "Seleccione un tipo");
            }
        }
        protected void Button1_Click(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblIdVenta.Text) != 0)
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                limpiar();
                txtNombreC.Entries.Clear();
                lblIdCliente.Text = "";
            }
        }
        bool ServicioActualRequiereContrato()
        {
            return !EsOperacionActualCotizacion()
                && ddlServicios.SelectedItem != null
                && AspxMvc.ContratoServicios.RequiereContrato(ddlServicios.SelectedItem.Text);
        }

        protected bool EsOperacionActualCotizacion()
        {
            return Convert.ToBoolean(ViewState["EsOperacionCotizacion"] ?? false);
        }

        bool ContratoFirmadoSeleccionado()
        {
            return rblContratoFirmado.SelectedValue == "SI" || fuContratoFirmado.HasFile;
        }

        void ConfigurarContratoServicio(bool permitirEdicion, int idVenta)
        {
            bool requiereContrato = ServicioActualRequiereContrato();
            pnlContratoRequerido.Visible = requiereContrato && !AspxMvc.ContratoServicios.OcultarInterfazContrato(ddlServicios.SelectedItem.Text);
            if (!requiereContrato)
                return;

            if (AspxMvc.ContratoServicios.OcultarInterfazContrato(ddlServicios.SelectedItem.Text) && rdgRequisitos.Items.Count == 0)
                pnlRequisitos.Visible = false;
            else
                pnlRequisitos.Visible = true;

            EstadoContratoServicio estado = AspxMvc.ContratoServicioStore.Obtener(idVenta);
            rblContratoFirmado.SelectedValue = estado.Firmado ? "SI" : "NO";
            rblContratoFirmado.Enabled = permitirEdicion;
            lnkDescargarFormatoContrato.NavigateUrl = ResolveUrl("~/GestionTributaria/ContratoFormato.ashx?venta=" + idVenta);
            bool hasFile = !string.IsNullOrWhiteSpace(estado.RutaArchivo);
            hlContratoFirmado.Visible = hasFile;
            hlContratoFirmado.NavigateUrl = hasFile ? ResolveUrl(estado.RutaArchivo) : string.Empty;
            lblEstadoContrato.Text = estado.Firmado
                ? "Contrato firmado y cargado. El servicio está habilitado para Análisis."
                : "Falta el contrato firmado. Cargue el PDF y marque Sí para enviarlo a Análisis.";
        }

        bool ValidarContratoAntesDeGuardar(int idVenta)
        {
            if (!ServicioActualRequiereContrato() || !ContratoFirmadoSeleccionado())
                return true;

            if (fuContratoFirmado.HasFile)
            {
                string extension = Path.GetExtension(fuContratoFirmado.FileName).ToLowerInvariant();
                if (extension != ".pdf" || fuContratoFirmado.PostedFile.ContentLength <= 0 || fuContratoFirmado.PostedFile.ContentLength > VentaDevolucionArchivoValidator.MaxTamanoArchivoBytes)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "contrato", "alert('EL CONTRATO DEBE SER UN PDF VALIDO DE HASTA 10 MB');", true);
                    return false;
                }
                return true;
            }

            EstadoContratoServicio estado = AspxMvc.ContratoServicioStore.Obtener(idVenta);
            if (!string.IsNullOrWhiteSpace(estado.RutaArchivo))
                return true;

            ScriptManager.RegisterClientScriptBlock(this, GetType(), "contrato", "alert('CARGUE EL CONTRATO FIRMADO EN PDF ANTES DE MARCARLO COMO FIRMADO');", true);
            return false;
        }

        void GuardarEstadoContrato(int idVenta)
        {
            if (!ServicioActualRequiereContrato())
                return;

            bool firmado = ContratoFirmadoSeleccionado();
            EstadoContratoServicio actual = AspxMvc.ContratoServicioStore.Obtener(idVenta);
            string ruta = actual.RutaArchivo;
            string nombre = actual.NombreArchivo;
            if (fuContratoFirmado.HasFile)
            {
                string extension = Path.GetExtension(fuContratoFirmado.FileName).ToLowerInvariant();
                if (extension != ".pdf" || fuContratoFirmado.PostedFile.ContentLength <= 0 || fuContratoFirmado.PostedFile.ContentLength > VentaDevolucionArchivoValidator.MaxTamanoArchivoBytes)
                    throw new InvalidOperationException("EL CONTRATO DEBE SER UN PDF VÁLIDO DE HASTA 10 MB.");

                nombre = "contrato_" + idVenta + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".pdf";
                int clienteIdContrato = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorVenta(idVenta);
                ruta = clienteIdContrato > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirStreamCliente(clienteIdContrato, "CONTRATOS", nombre, fuContratoFirmado.PostedFile.InputStream, fuContratoFirmado.PostedFile.ContentLength)
                    : AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("VENTAS", "CONTRATOS", nombre, fuContratoFirmado.PostedFile.InputStream, fuContratoFirmado.PostedFile.ContentLength);
            }

            AspxMvc.ContratoServicioStore.Guardar(idVenta, firmado, ruta, nombre, v.validaNumInt(Convert.ToString(Session["userId"])));
            if (firmado && !actual.Firmado)
                AspxMvc.NotificacionesAutomaticasService.NotificarContratoAceptado(
                    idVenta, v.validaNumInt(Convert.ToString(Session["userId"])));
            try
            {
                new Clases.CobranzaDataAccess().SincronizarDocumentos(true);
            }
            catch { }
        }

        void grabaRequisitos(int ventaId)
        {
            using (var contexto = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = contexto.Database.BeginTransaction())
            {
                if (ddlTipoRequisitosFirma.Visible)
                    VentaRevisionService.GuardarTipoFirma(contexto, ventaId, ddlTipoRequisitosFirma.SelectedValue);
                if (rdgRequisitos.Visible && rdgRequisitos.Items.Count > 0)
                    VentaRevisionService.GuardarRequisitos(contexto, ventaId, FormularioVentaCampos.CapturarRequisitos(rdgRequisitos), true);
                contexto.SaveChanges();
                transaccion.Commit();
            }
            GuardarEstadoContrato(ventaId);
        }

        void cargaRequisitos(int ventaId)
        {
            if (!rdgRequisitos.Visible) return;
            FormularioVentaCampos.RestaurarRequisitos(rdgRequisitos, VentaRevisionService.RequisitosGuardados(db, ventaId), false);
        }

        private Dictionary<string, string> configuracionVentaPorRestaurar;

        private Control[] PanelesConfiguracionServicio()
        {
            return new Control[] { pnlAnexoGastos, pnlDeclaracionRenta, pnlDeclaracionIva,
                pnlRelacionDependencia };
        }

        private void GuardarConfiguracionServicio(Datos.DB_9AE444_facturacionAvEntities contexto, int ventaId)
        {
            string servicioOriginal = Convert.ToString(ViewState["ServicioConfiguracionOriginal"]);
            bool servicioCambiado = servicioOriginal.Length > 0 && servicioOriginal != ddlServicios.SelectedValue;
            var campos = servicioCambiado ? new Dictionary<string, string>() : VentaRevisionService.LeerConfiguracion(contexto, ventaId);
            FormularioVentaCampos.CapturarConfiguracion(campos, PanelesConfiguracionServicio());
            string plan;
            if (pnlAnexoGastos.Visible && campos.TryGetValue("ddlAnexoGastosPlan", out plan))
            {
                campos["ddlCotParam1"] = plan;
                campos.Remove("ddlAnexoGastosPlan");
            }
            if (campos.Count > 0 || servicioCambiado) VentaRevisionService.GuardarConfiguracion(contexto, ventaId, campos);
        }

        void cargaServicio(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                ViewState["ServicioConfiguracionOriginal"] = c.idServicio.ToString();
                ViewState["EsOperacionCotizacion"] = EsCotizacion(c);
                txtCotizacion.Attributes["aria-required"] = EsOperacionActualCotizacion() ? "true" : "false";
                ViewState["AnticipoRegistrado"] = EsCotizacion(c) ? 0m : c.anticipo.GetValueOrDefault();
                txtFechaVenta.SelectedDate = c.FechaVenta;
                txtCotizacion.Text = c.NumCotizacion;
                lblNumProceso.Text = c.proceso;
                lblTotal.Text = c.total.ToString();
                txtValorSolicitar.Text = c.valor.ToString();
                txtDescuento.Text = string.IsNullOrWhiteSpace(c.rebaja) ? "0" : c.rebaja;
                lblValorIva.Text = c.iva.ToString();
                txtAnticipo.Text = c.anticipo.ToString();
                try
                {
                    ddlCondiciones.SelectedValue = c.condicionesPago;
                }
                catch
                {

                }
                txtAnioInicio.Text = c.anio;
                txtAnioFinal.Text = c.anioHasta;
                ConfigurarPeriodosRentaEdicion(c.sec, c.idServicio.GetValueOrDefault(), c.anio);
                try
                {
                    ddlMesInicio.SelectedValue = c.mes;
                    //ddlMesInicio.Visible = true;
                    //lblMesInicio.Visible = true;
                }
                catch
                {

                }
                try
                {
                    ddlMesFinal.SelectedValue = c.mesHasta;
                    //ddlMesFinal.Visible = true;
                    //lblMesHasta.Visible = true;
                }
                catch
                {

                }
                //if (ddlCondiciones.SelectedValue != "1")
                //{
                //    if (c.estadoAprobado == "APROBADO")
                //        lblEstado.Text = "Aprobado";
                //    else
                //        lblEstado.Text = "Requiere aprobación";
                //}
                //else
                //{
                //    lblEstado.Text = "";
                //}
                lblEstadoApro.Text = c.estadoAprobado;
                txtEspecificaciones.Text = c.Especificaciones;
                try
                {
                    ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                }
                catch
                {

                }

                try
                {
                    RecordarPeriodicidadComercial(c);
                    if (c.periodicidad != null && ddlPeriodicidad.Items.FindByValue(c.periodicidad.ToString()) != null)
                    {
                        ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                    }
                    else
                    {
                        ddlPeriodicidad.SelectedIndex = -1;
                    }
                }
                catch
                {
                }
                txtFechaEntrega.SelectedDate = c.FechaEntrega;
                AplicarPermisoFechaEntrega();
                int idClienteServicio = v.validaNumInt(c.idCliente.ToString());
                lblIdCliente.Text = idClienteServicio.ToString();
                cargaFechaDeclaracionSRI();
                if (c.FechaEntrega != null)
                {
                    txtFechaEntrega.SelectedDate = c.FechaEntrega;
                }
                if (txtNombreC.Entries.Count == 0)
                {
                    string nombreCliente = db.CLIENTES.Single(a => a.codCliente == idClienteServicio).nombreRazonSocial;
                    txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(nombreCliente, idClienteServicio.ToString()));
                }
                else
                {
                    txtNombreC.Entries[0].Value = idClienteServicio.ToString();
                }
                txtDetalle.Text = c.Detalle;
                bool esDevolucion = CargarDatosRevisionVenta(c.sec)
                    || OrdenesDevolucionesService.EsServicioDevolucionId(c.idServicio.GetValueOrDefault());
                ViewState["VentaDevolucionesEdicion"] = esDevolucion;
                ddlServicioLinea.Enabled = !esDevolucion;
                ddlServiciosPeriodicos.Enabled = !esDevolucion;
                try
                {
                    ddlIva.SelectedValue = ((int)(c.porcentajeIva)).ToString();
                    lblValorIva.Text = c.iva.ToString();
                }
                catch
                {

                }
                try
                {
                    lblIdServicio.Text = c.idServicio.ToString();
                }
                catch
                {

                }

                txtExtra.Text = c.cargoExtra.ToString();
                try
                {
                    cbxVendedor2.SelectedValue = c.idVendedor2.ToString();
                }
                catch
                {

                }
                try
                {
                if (ddlCondiciones.SelectedValue == "2")
                    {
                        lblAprobado.Text = c.aprobacion;
                    }
                }
                catch
                {

                }
                lblIdPeriodo.Text = c.periodicidad != null ? c.periodicidad.ToString() : "";
                string lineaServicio = esDevolucion ? "TRIBUTARIA" : c.lineaServicio;
                if (string.IsNullOrWhiteSpace(lineaServicio) && c.idServicio.HasValue)
                {
                    Datos.GTSERVICIOS servicioVenta = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == c.idServicio.Value);
                    lineaServicio = servicioVenta != null ? servicioVenta.linea : null;
                }
                if (lineaServicio == "LEGAL" && ddlServicioLinea.Items.FindByValue(lineaServicio) == null)
                    lineaServicio = "LEGALES";
                if (!string.IsNullOrWhiteSpace(lineaServicio) && ddlServicioLinea.Items.FindByValue(lineaServicio) != null)
                    ddlServicioLinea.SelectedValue = lineaServicio;
                cargaServicios();
                try
                {
                    if (c.idServicio != null && ddlServicios.Items.FindByValue(c.idServicio.ToString()) != null)
                    {
                        ddlServicios.SelectedValue = c.idServicio.ToString();
                    }
                }
                catch
                {
                }
                CargarDatosPagoEdicion(c);
                AplicarRestriccionesPagoServicio();
                if (EsFacturacionElectronicaSeleccionadaEdicion())
                    calculoTotal();
                cargaCamposRequisitos();
                txtDetalle.Text = c.Detalle ?? string.Empty;
                cargaRequisitos(idVenta);
                ConfigurarContratoServicio(true, idVenta);
                configuracionVentaPorRestaurar = VentaRevisionService.LeerConfiguracion(db, idVenta);
                string plan;
                if (configuracionVentaPorRestaurar.TryGetValue("ddlCotParam1", out plan))
                    configuracionVentaPorRestaurar["ddlAnexoGastosPlan"] = plan;
                lblPago.Text = c.sec.ToString();

                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                Datos.GTSERVICIOS servicioSeleccionado = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == idServicio);
                if (servicioSeleccionado != null)
                {
                    Boolean? tipo = servicioSeleccionado.devolucion;
                    bool permiteEditarTasa = GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicioSeleccionado.descripcion);
                    if ((tipo == true || permiteEditarTasa) && !ServicioDesgloseService.EsServicioConServiciosAsociados(idServicio))
                    {
                        txtTasa.Text = c.TasaDevolucion != null ? c.TasaDevolucion.ToString() : "";
                        bool esRenta = EsServicioRentaSeleccionadoEdicion();
                        if (pnlDocumentosDevolucion != null)
                        {
                            pnlDocumentosDevolucion.Visible = esRenta;
                            if (esRenta)
                                CargarExpedienteDevolucionEdicion(idVenta);
                        }
                        txtValorReclamo.Text = c.valorReclamo != null ? c.valorReclamo.ToString() : "";
                        lblTasa.Visible = true;
                        txtTasa.Visible = true;
                        lblValorReclamo.Visible = true;
                        txtValorReclamo.Visible = true;
                        txtTasa.ReadOnly = false;
                        lblValorReclamo.Text = "Valor a solicitar:";
                        lblMensaje.Text = "Este tipo de servicio toma en cuenta una fecha de venta futura.";
                    }
                    else
                    {
                        lblTasa.Visible = false;
                        txtTasa.Visible = false;
                        lblValorReclamo.Visible = false;
                        txtValorReclamo.Visible = false;
                        lblMensaje.Text = "";
                        txtFechaVenta.Enabled = true;
                    }
                }

                ConfigurarDesgloseServicioEdicion(idVenta);
            }
        }
        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where numeroIdentificacion like '%" + e.FilterString + "%' and estado = 'A'";
            }
        }

        protected void txtNombreC_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {
            limpiar();
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            lblIdCliente.Text = idCli.ToString();
            CargaGrid();
            cagarParametrosCliente(idCli);
            cargaFechaDeclaracionSRI();
            cargarPeriodicidadServ();
            if (EsFacturacionElectronicaSeleccionadaEdicion() && EsProveedorEfactSeleccionado())
                CargarIdUsuarioEfactClienteEdicion(idCli);
        }
        void CargaGrid()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT proceso as PROCESO, GTCLIENTESSERVICIOS.NumCotizacion AS NUMCOTIZACION, CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) = 'COTIZACION' THEN 'COTIZACIÓN' ELSE 'VENTA' END AS TIPOREGISTRO, COALESCE(NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.DETALLE)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.ESPECIFICACIONES)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.OBSERVACION)),''), 'Sin detalle') AS DETALLEREGISTRO, VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo  FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI' AND NOT (UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) = 'COTIZACION' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estadoAprobado,'')))) = 'CONVERTIDA') order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();


            dt = sql.EjecutarConsulta("SELECT proceso as PROCESO, GTCLIENTESSERVICIOS.NumCotizacion AS NUMCOTIZACION, CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) = 'COTIZACION' THEN 'COTIZACIÓN' ELSE 'VENTA' END AS TIPOREGISTRO, COALESCE(NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.DETALLE)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.ESPECIFICACIONES)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.OBSERVACION)),''), 'Sin detalle') AS DETALLEREGISTRO, VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) <> 'COTIZACION' AND ESTADOAPROBADO = 'APROBADO' order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid2.DataSource = dt;
            RadGrid2.DataBind();
        }
        protected void txtTarifa_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculaTarifa();
        }
        void calculaTarifa()
        {

            decimal baseImponible = ObtenerBaseImponibleConDescuentoEdicion();
            decimal valorIva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(valorIva / 100m * baseImponible, 2).ToString();
            lblTotal.Text = decimal.Round(baseImponible + v.validaNum(lblValorIva.Text), 2).ToString();
            decimal total = v.validaNum(lblTotal.Text);
            decimal anticipo = AplicarCondicionPagoEdicion(total);
            lblSaldo.Text = decimal.Round(total - anticipo, 2).ToString();
        }

        protected void ddlIva_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculoTotal();
        }

        protected void txtValorSolicitar_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calcularValorTarifa();
            calcula50Porc();
            if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
                ConfigurarDesgloseServicioEdicion();
        }
        void calcularValorTarifa()
        {
            //string tipoCliente;
            //int idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
            //int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            //if (idServicio == 0)
            //    return;
            //Datos.GTSERVICIOS s = new Datos.GTSERVICIOS();
            //s = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);
            //using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            //{
            //    tipoCliente = db.CLIENTES.Single(a => a.codCliente == idCliente).tipo_cliente;
            //}
            calculoTotal();
        }
        void calculoTotal()
        {
            ActualizarPrecioFacturasElectronicas();
            decimal precio = ObtenerBaseImponibleConDescuentoEdicion();
            decimal iva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(precio * iva / 100m, 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(lblValorIva.Text) + precio, 2).ToString();
            decimal total = v.validaNum(lblTotal.Text);
            decimal anticipo = AplicarCondicionPagoEdicion(total);
            lblSaldo.Text = decimal.Round(total - anticipo, 2).ToString();
            CargarExpedienteDevolucionSiAplica();

        }

        decimal AplicarCondicionPagoEdicion(decimal total)
        {
            AplicarVisibilidadDatosPagoEdicion();
            decimal anticipo = v.validaNum(txtAnticipo.Text);
            txtAnticipo.Enabled = true;
            if (EsServicioRentaSeleccionadoEdicion())
            {
                anticipo = 0m;
                txtAnticipo.Text = "0";
                txtAnticipo.Enabled = false;
                pnlAnticipo.Visible = false;
                lblPagoCoord.Text = "N";
                lblEstado.Text = "Cobro al finalizar el trámite: se liquida con la resolución del SRI / nota de crédito.";
            }
            else if (ddlCondiciones.SelectedValue == CondicionContado)
            {
                bool contadoAlFinalizar = EsContadoAlFinalizarEdicion();
                anticipo = contadoAlFinalizar ? (decimal?)ViewState["AnticipoRegistrado"] ?? 0m : total;
                txtAnticipo.Text = decimal.Round(anticipo, 2).ToString();
                pnlAnticipo.Visible = false;
                lblPagoCoord.Text = "N";
                lblEstado.Text = contadoAlFinalizar
                    ? (EsFacturacionElectronicaSeleccionadaEdicion()
                        ? GTVENTAS.MensajeCobroFacturacionElectronica
                        : "Pago de contado al finalizar en Análisis. Comercial gestiona el saldo desde Cliente 360.")
                    : total > 0m ? "Pago de contado: se registra el valor total y el saldo queda en cero." : "";
            }
            else if (ddlCondiciones.SelectedValue == CondicionSinAnticipo)
            {
                anticipo = 0m;
                txtAnticipo.Text = "0";
                pnlAnticipo.Visible = false;
                lblPagoCoord.Text = "S";
                lblEstado.Text = "Venta sin anticipo. Requiere aprobación del coordinador comercial antes de entrar al flujo.";
            }
            else
            {
                pnlAnticipo.Visible = true;
                lblPagoCoord.Text = "N";
                decimal minimo = decimal.Round(total * PorcentajeMinimoAnticipoCredito, 2);
                lblEstado.Text = total > 0m
                    ? "Crédito 50/50: anticipo mínimo requerido $" + minimo.ToString("N2") + "."
                    : "Crédito 50/50: el anticipo no puede ser menor al 50% del total.";
            }
            return anticipo;
        }

        protected System.Web.UI.WebControls.Literal litHistorialVenta;

        private bool EsContadoAlFinalizarEdicion()
        {
            return GTVENTAS.EsContadoAlFinalizar(ddlCondiciones.SelectedValue,
                GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(v.validaNumInt(ddlServicios.SelectedValue)),
                ddlServicios.SelectedItem == null ? string.Empty : ddlServicios.SelectedItem.Text);
        }
        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Editar")
            {
                if (!permiteEditarVenta(cod))
                    return;

                cargaServicio(v.validaNumInt(lblIdVenta.Text));
                calculoTotal();
                var litHist = litHistorialVenta ?? FindControl("litHistorialVenta") as System.Web.UI.WebControls.Literal;
                if (litHist != null)
                {
                    int idV = v.validaNumInt(lblIdVenta.Text);
                    var tabla = GestionTributaria.VentaHistorialService.Consultar(idV);
                    var sb = new System.Text.StringBuilder();
                    foreach (System.Data.DataRow r in tabla.Rows)
                        sb.Append(System.Web.HttpUtility.HtmlEncode(Convert.ToString(r["Fecha"]) + " - " + Convert.ToString(r["Usuario"]) + ": " + Convert.ToString(r["EstadoAnterior"]) + " -> " + Convert.ToString(r["EstadoNuevo"]) + " (" + Convert.ToString(r["Detalle"]) + ")") + "<br/>");
                    litHist.Text = sb.Length == 0 ? "Sin historial." : sb.ToString();
                }
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "scrollToTopEdicion", "window.scrollTo({top: 0, behavior: 'smooth'});", true);
            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTVENTASEDICION", out mensajeBloqueo))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgBajaBloqueada",
                        "alert('" + HttpUtility.JavaScriptStringEncode(mensajeBloqueo) + "');", true);
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
            if (e.CommandName == "Aprobar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            if (!ValidarVentaAntesDeGuardar())
                return;

            grabaVenta(AspxMvc.VentasFlujoService.EstadoIncompleta);

            // grabaPago();
        }
        void grabaVenta(string estado)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);

            if (!permiteEditarVenta(idVenta, guardarVenta: true))
                return;
            if (!ValidarContratoAntesDeGuardar(idVenta))
                return;

            AplicarRestriccionesPagoServicio();
            calculoTotal();
            if (ddlCondiciones.SelectedValue == CondicionCredito)
            {
                decimal anticipoMinimo = decimal.Round(v.validaNum(lblTotal.Text) * PorcentajeMinimoAnticipoCredito, 2);
                if (v.validaNum(txtAnticipo.Text) < anticipoMinimo)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "anticipoCredito", "alert('Para una venta a crédito el anticipo mínimo es el 50% del total: $" + anticipoMinimo.ToString("N2") + "');", true);
                    return;
                }
            }
            asegurarProceso();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                bool esCotizacion = EsCotizacion(c);
                bool confirmarIncompleta = !esCotizacion && c.estado == VentasFlujoService.EstadoIncompleta
                    && estado != VentasFlujoService.EstadoIncompleta;
                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                GuardarDatosPagoEdicion(c);

                c.Especificaciones = txtEspecificaciones.Text;

                if (PuedeEditarFechaEntrega)
                    c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                c.aprobacion = esCotizacion ? "NO REQUIERE APROBACION" :
                    (c.condicionesPago == CondicionSinAnticipo ? "PENDIENTE COORDINADOR COMERCIAL" : "NO REQUIERE APROBACION");
                lblAprobado.Text = c.aprobacion;
                c.estadoAprobado = esCotizacion
                    ? EstadoPendienteCotizacion
                    : estado;
                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentajeEdicion().ToString(System.Globalization.CultureInfo.InvariantCulture);

                if (pnlRentaMultiPeriodosEdicion != null && pnlRentaMultiPeriodosEdicion.Visible && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(c.idServicio.GetValueOrDefault()))
                {
                    var periodosRenta = LeerPeriodosRentaEdicion();
                    c.anio = periodosRenta.First().ToString(System.Globalization.CultureInfo.InvariantCulture);
                    c.anioHasta = periodosRenta.Count > 1 ? periodosRenta.Last().ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
                    c.mes = null;
                    c.mesHasta = null;
                }
                else
                {
                    c.anio = txtAnioInicio.Text;
                    if (ddlMesInicio.SelectedIndex > 0)
                        c.mes = ddlMesInicio.SelectedValue;
                    c.anioHasta = txtAnioFinal.Text;
                    if (ddlMesFinal.SelectedIndex > 0)
                        c.mesHasta = ddlMesFinal.SelectedValue;
                }
                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                if (esCotizacion)
                {
                    c.estado = "COTIZACION";
                    c.estadoProceso = 2;
                    c.vendido = false;
                }
                else if (string.Equals(estado, AspxMvc.VentasFlujoService.EstadoIncompleta, StringComparison.OrdinalIgnoreCase))
                    c.estado = "INCOMPLETA";
                else
                    c.estado = c.condicionesPago == CondicionSinAnticipo ? "COORDINADORC" : "PROCESADO";
                c.idUser = idUser;
                c.periodicidad = PeriodicidadComercialParaGuardar();
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                using (var transaccion = db.Database.BeginTransaction())
                {
                    db.SaveChanges();
                    if (confirmarIncompleta)
                    {
                        string servicio = db.GTSERVICIOS.Where(s => s.idServicio == c.idServicio)
                            .Select(s => s.descripcion).SingleOrDefault();
                        VentasFlujoService.IniciarBorradorDeclaracion(db, c.sec, servicio);
                    }
                    transaccion.Commit();
                }
                GuardarConfiguracionServicio(db, c.sec);
                GuardarDesgloseServicioEdicion(c.sec, c.idServicio.GetValueOrDefault(), esCotizacion);
                if (pnlRentaMultiPeriodosEdicion != null && pnlRentaMultiPeriodosEdicion.Visible && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(c.idServicio.GetValueOrDefault()))
                    GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(c.sec, LeerPeriodosRentaEdicion(), v.validaNumInt(Convert.ToString(Session["userId"])));
                GuardarDatosRevisionVenta(c.sec);
                grabaRequisitos(c.sec);

                if (esCotizacion)
                {
                    CargaGrid();
                    limpiar();
                    txtNombreC.Entries.Clear();
                    return;
                }

                if (!string.Equals(estado, AspxMvc.VentasFlujoService.EstadoIncompleta, StringComparison.OrdinalIgnoreCase))
                    AspxMvc.VentasFlujoService.PrepararVentaNueva(c.sec, idUser, null,
                        EsServicioRentaSeleccionadoEdicion() ? c.valorReclamo : null);
                AspxMvc.NotificacionesAutomaticasService.NotificarRegistroEditado(c.sec, idUser);
                CargaGrid();
                limpiar();
                txtNombreC.Entries.Clear();
            }
        }
        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {
            LimpiarPeriodicidadComercialTemporal();
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                ddlServicios.SelectedIndex = 0;
                return;
            }
            //cargaRequisitos();
            cargaCamposRequisitos();
            ConfigurarContratoServicio(true, 0);
            cargaFechaEntrega();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                Datos.GTSERVICIOS servicioSeleccionado = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);
                Boolean? tipo = servicioSeleccionado.devolucion;
                bool permiteEditarTasa = GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicioSeleccionado.descripcion);
                if ((tipo == true || permiteEditarTasa) && !ServicioDesgloseService.EsServicioConServiciosAsociados(idServicio))
                {
                    lblTasa.Visible = true;
                    txtTasa.Visible = true;
                    lblValorReclamo.Visible = true;
                    txtValorReclamo.Visible = true;
                    txtTasa.ReadOnly = false;
                    lblValorReclamo.Text = "Valor a solicitar:";
                    lblMensaje.Text = "Este tipo de servicio toma en cuenta una fecha de venta futura.";
                    //txtFechaVenta.SelectedDate = null;
                    //txtFechaVenta.Enabled = false;
                }
                else
                {
                    lblTasa.Visible = false;
                    txtTasa.Visible = false;
                    lblValorReclamo.Visible = false;
                    txtValorReclamo.Visible = false;
                    lblMensaje.Text = "";
                    txtFechaVenta.Enabled = true;
                }
            }
            AplicarRestriccionesPagoServicio();
            AplicarVisibilidadDatosPagoEdicion();
            txtDetalle.Text = string.Empty;
            txtDetalle.ReadOnly = false;
            ConfigurarDesgloseServicioEdicion();
        }
        protected void txtTasa_TextChanged(object sender, EventArgs e)
        {
            calculaTasa();
        }
        void calculaTasa()
        {
            txtValorSolicitar.Text = decimal.Round(v.validaNum(txtValorReclamo.Text) * v.validaNum(txtTasa.Text) / 100, 2).ToString();
            calcularValorTarifa();
            calcula50Porc();
            if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
                ConfigurarDesgloseServicioEdicion();
        }
        void MarcarRequisitosSiPorDefecto()
        {
            for (int i = 0; i < rdgRequisitos.Items.Count; i++)
            {
                RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                RadioButton rdgNA = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgNA");
                if (rdgSI != null) rdgSI.Checked = true;
                if (rdgNA != null) rdgNA.Checked = false;
            }
        }
        protected DropDownList ddlTipoRequisitosFirma;
        protected Button btnCambiarTipoRequisitosFirma;

        private bool ConfigurarGrupoRequisitosFirma(string tipoCliente)
        {
            bool firma = ddlServicios.SelectedItem != null && ddlServicios.SelectedItem.Text.IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0;
            ddlTipoRequisitosFirma.Visible = btnCambiarTipoRequisitosFirma.Visible = firma;
            if (!firma) return false;
            string contexto = lblIdCliente.Text + ":" + ddlServicios.SelectedValue + ":" + lblIdVenta.Text;
            if (!string.Equals(Convert.ToString(ViewState["FirmaRequisitosContexto"]), contexto, StringComparison.Ordinal))
            {
                ddlTipoRequisitosFirma.SelectedValue = tipoCliente == "2" ? "EMPRESA" : "NATURAL";
                if (v.validaNumInt(lblIdVenta.Text) > 0) ddlTipoRequisitosFirma.SelectedValue = AspxMvc.GestionTributaria.VentaRevisionService.TipoRequisitosFirma(v.validaNumInt(lblIdVenta.Text));
                ViewState["FirmaRequisitosContexto"] = contexto;
            }
            btnCambiarTipoRequisitosFirma.Text = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "Cambiar a sociedad" : "Cambiar a persona natural";
            pnlRequisitos.Visible = true;
            return true;
        }

        protected void TipoRequisitosFirma_Changed(object sender, EventArgs e)
        {
            if (sender == btnCambiarTipoRequisitosFirma)
                ddlTipoRequisitosFirma.SelectedValue = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "EMPRESA" : "NATURAL";
            rdgRequisitos.DataSource = AspxMvc.GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db,
                v.validaNumInt(ddlServicios.SelectedValue), ddlTipoRequisitosFirma.SelectedValue);
            rdgRequisitos.DataBind();
            if (v.validaNumInt(lblIdVenta.Text) > 0) cargaRequisitos(v.validaNumInt(lblIdVenta.Text));
            btnCambiarTipoRequisitosFirma.Text = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "Cambiar a sociedad" : "Cambiar a persona natural";
        }
        void cargaCamposRequisitos()
        {

            lblAnioHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioInicio.Visible = false;
            pnlRequisitos.Visible = false;
            rdgRequisitos.DataSource = new requisitoLista[0];
            rdgRequisitos.DataBind();
            pnlContratoRequerido.Visible = false;
            lblPeriodo.Visible = false;
            ddlMesInicio.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            ddlMesFinal.Visible = false;
            lblAnioHasta.Visible = false;
            txtAnioFinal.Visible = false;
            if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                //var p = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "campo");
                //foreach (var a in p)
                //{
                //    lblPeriodo.Visible = true;
                //    if (a.area == "año")
                //    {
                //        lblAnioInicio.Visible = true;
                //        txtAnioInicio.Visible = true;
                //    }
                //    if (a.area == "mes")
                //    {
                //        lblMesInicio.Visible = true;
                //        ddlMesInicio.Visible = true;
                //    }
                //}
                var p = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);

                if (p.anioDesde == true)
                {
                    lblAnioInicio.Visible = true;
                    txtAnioInicio.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.anioHasta == true)
                {
                    lblAnioHasta.Visible = true;
                    txtAnioFinal.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.mesDesde == true)
                {
                    lblMesInicio.Visible = true;
                    ddlMesInicio.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.mesHasta == true)
                {
                    lblMesHasta.Visible = true;
                    ddlMesFinal.Visible = true;
                    lblPeriodo.Visible = true;
                }
                asegurarProceso();
                var r = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "requisito");
                int tamaño = r.Count();
                List<requisitoLista> lr = new List<requisitoLista>();
                int idCli = v.validaNumInt(lblIdCliente.Text);
                string tipoCliente = db.CLIENTES.Single(a => a.codCliente == idCli).tipo_cliente;
                bool firma = ConfigurarGrupoRequisitosFirma(tipoCliente);
                if (firma) { lr = AspxMvc.GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db, idServicio, ddlTipoRequisitosFirma.SelectedValue); }
                foreach (var a in r.Where(item => !firma))
                {
                    requisitoLista l = new requisitoLista();

                    l.Id = v.validaNumInt(a.area);
                    try
                    {
                        if (idServicio == 55)
                        {
                            if (tipoCliente == "1")
                                l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "NATURAL").requisito;
                            else
                                l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "EMPRESA").requisito;
                        }
                        else
                        {
                            l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "NATURAL").requisito;
                        }
                        lr.Add(l);
                    }
                    catch
                    {

                    }


                }
                try
                {
                    string srvNombre = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
                    if (srvNombre.Contains("ANEXO") && srvNombre.Contains("PATRIMONIAL"))
                    {
                        lr.Clear();
                        lr.Add(new requisitoLista() { Id = 1, Descripcion = "Información de los activos" });
                        lr.Add(new requisitoLista() { Id = 2, Descripcion = "Información de pasivos" });
                        lr.Add(new requisitoLista() { Id = 3, Descripcion = "Información patrimonial anterior" });
                        lr.Add(new requisitoLista() { Id = 4, Descripcion = "Información de cónyuge" });
                    }

                    if (lr.Count > 0)
                    {
                        pnlRequisitos.Visible = true;
                        if (GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(idServicio))
                            foreach (var requisito in lr) requisito.Descripcion = GestionTributaria.VentaRevisionService.RequisitoDevolucion(requisito.Descripcion);
                        rdgRequisitos.DataSource = lr;
                        rdgRequisitos.DataBind();
                        if (srvNombre.Contains("ANEXO") && srvNombre.Contains("PATRIMONIAL"))
                            MarcarRequisitosSiPorDefecto();
                    }

                    if (EsServicioDevolucionSeleccionadoEdicion())
                    {
                        if (pnlRequisitos != null) pnlRequisitos.Visible = true;
                        if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = EsServicioRentaSeleccionadoEdicion();
                    }
                }
                catch
                {

                }

            }
        }
        void cargaFechaEntrega()
        {
            if (!PuedeEditarFechaEntrega)
            {
                AplicarPermisoFechaEntrega();
                return;
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    int idCLi = v.validaNumInt(lblIdCliente.Text);
                    int idServ = v.validaNumInt(ddlServicios.SelectedValue);
                    int dias = 0;
                    int mes = 0;
                    var cli = db.CLIENTES.Single(a => a.codCliente == idCLi);
                    var serv = db.GTSERVICIOS.Single(a => a.idServicio == idServ);


                    var clienteExiste = db.GTCLIENTESSERVICIOS.Where(a => a.idCliente == idCLi);
                    if (clienteExiste.Count() == 0)
                    {
                        try
                        {
                            int diaDec = v.validaNumInt(cli.fechaDeclaracionSRI);
                            mes = (int)serv.mesEntrega;
                            int año = Convert.ToDateTime(txtFechaVenta.SelectedDate).Year + 1;
                            txtFechaEntrega.SelectedDate = Convert.ToDateTime(año + "/" + mes + "/" + diaDec);

                        }
                        catch
                        {

                        }
                    }
                    else
                    {
                        int sucursal = (int)cli.origen;
                        if (sucursal == 1)
                            dias = (int)serv.diasMatriz;
                        else
                            dias = (int)serv.diasSucursal;
                        txtFechaEntrega.SelectedDate = Convert.ToDateTime(txtFechaVenta.SelectedDate).AddDays(dias);
                    }
                    txtFechaEntrega.Enabled = true;
                    txtFechaEntrega.DateInput.ReadOnly = false;
                    txtFechaEntrega.DateInput.Attributes.Remove("readonly");
                }
                catch
                {
                }

            }
        }
        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!ddlServicioLinea.Enabled) return;
            try
            {

                lblIdServicio.Text = "0";
                OcultarDesgloseServicioEdicion();
                cargaServicios();
                cargaCamposRequisitos();

            }
            catch (Exception ex)
            {
                string err = ex.Message;
            }

        }
        void cargaServicios()
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idServicioLinea = ddlServicioLinea.SelectedValue;
                bool soloDevoluciones = !ddlServicioLinea.Enabled;
                int[] ids = OrdenesDevolucionesService.ServiciosDevolucionIds;
                var servicios = (soloDevoluciones
                    ? db.GTSERVICIOS.Where(a => ids.Contains(a.idServicio))
                    : db.GTSERVICIOS.Where(a => a.linea == idServicioLinea || (idServicioLinea == "LEGALES" && a.linea == "LEGAL")))
                    .OrderBy(a => a.descripcion).ToList();
                if (!soloDevoluciones && EsLineaContabilidad())
                    ddlServicios.DataSource = AplicarServiciosContabilidad(servicios);
                else
                    ddlServicios.DataSource = servicios;
                ddlServicios.DataTextField = "descripcion";
                ddlServicios.DataValueField = "idServicio";
                ddlServicios.DataBind();
                ddlServicios.Items.Insert(0, "Selecciones un servicio");
            }
        }
        protected void txtExtra_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculaTarifa();
        }

        protected void txtDetalle_TextChanged(object sender, EventArgs e)
        {

        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            try { LeerFacturasRevision(); LeerVencimientoRevision(); }
            catch (InvalidOperationException ex) { mostrarMensaje(ex.Message); return; }
            if (EsServicioFacturacionSeleccionadoEdicion() && !ProveedorFacturacionElectronicaValido())
            {
                mostrarMensaje("SELECCIONE EL PROVEEDOR DE FACTURACIÓN ELECTRÓNICA");
                return;
            }
            string errorSaldoEfact;
            if (!ValidarSaldoDocumentosEfactVentaEdicion(out errorSaldoEfact))
            {
                mostrarMensaje(errorSaldoEfact);
                return;
            }
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                return;
            }
            if (txtFechaVenta.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE FECHA DE VENTA');", true);
                return;
            }
            if (txtAnioInicio.Visible == true)
            {
                if (txtAnioInicio.Text == "")
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE AÑO');", true);
                    return;
                }
            }
            if (ddlMesInicio.Visible == true)
            {
                if (ddlMesInicio.SelectedIndex == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE MES');", true);
                    return;
                }
            }
            AplicarRestriccionesPagoServicio();
            calculoTotal();
            asegurarProceso();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Boolean grabar = false;
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                }
                catch
                {
                    grabar = true;
                }
                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                GuardarDatosPagoEdicion(c);

                c.Especificaciones = txtEspecificaciones.Text;

                if (PuedeEditarFechaEntrega)
                    c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);

                c.estadoAprobado = "APROBADO";
                c.aprobacion = "AUTORIZADO";
                lblAprobado.Text = "AUTORIZADO";

                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentajeEdicion().ToString(System.Globalization.CultureInfo.InvariantCulture);

                if (txtAnioInicio.Visible == true)
                    c.anio = txtAnioInicio.Text;
                if (ddlMesInicio.Visible == true)
                    c.mes = ddlMesInicio.SelectedValue;
                if (txtAnioFinal.Visible == true)
                    c.anioHasta = txtAnioFinal.Text;
                if (ddlMesFinal.Visible == true)
                    c.mesHasta = ddlMesFinal.SelectedValue;

                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = PeriodicidadComercialParaGuardar();
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                if (grabar == true)
                    db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                GuardarConfiguracionServicio(db, c.sec);
                GuardarDesgloseServicioEdicion(c.sec, c.idServicio.GetValueOrDefault(), false);
                if (pnlRentaMultiPeriodosEdicion != null && pnlRentaMultiPeriodosEdicion.Visible && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(c.idServicio.GetValueOrDefault()))
                    GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(c.sec, LeerPeriodosRentaEdicion(), v.validaNumInt(Convert.ToString(Session["userId"])));
                GuardarDatosRevisionVenta(c.sec);
                grabaRequisitos(c.sec);
                limpiar();
                //CargaGrid();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('TRANSACCIÓN REGISTRADA');", true);
                return;
            }
        }
        void limpiar()
        {
            lblVendedor.Text = "";
            lblEstado.Text = "";
            lblEstadoApro.Text = "";
            lblIdPeriodo.Text = "0";
            txtFechaVenta.SelectedDate = null;
            txtCotizacion.Text = "";
            lblNumProceso.Text = "";

            lblTotal.Text = "";
            txtValorSolicitar.Text = "";
            txtDescuento.Text = "0";
            lblValorIva.Text = "";
            txtAnticipo.Text = "";
            ddlCondiciones.SelectedIndex = 0;

            txtEspecificaciones.Text = "";

            txtFechaEntrega.SelectedDate = null;
            if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = "";
            if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = "";

            txtDetalle.Text = "";
            txtExtra.Text = "";
            txtAnioInicio.Text = "";
            txtAnioFinal.Text = "";
            ddlMesInicio.SelectedIndex = 0;
            ddlMesFinal.SelectedIndex = 0;

            try
            {
                ddlServicios.SelectedIndex = 0;

            }
            catch
            {

            }

            try
            {
                cbxVendedor.SelectedIndex = 0;
            }
            catch (Exception)
            {
            }
            try
            {
                cbxVendedor2.SelectedIndex = 0;
            }
            catch
            {

            }

            lblAprobado.Text = "";
            lblIdVenta.Text = "";
            ViewState["ServicioConfiguracionOriginal"] = null;
            ViewState["VentaDevolucionesEdicion"] = null;
            if (!ddlServicioLinea.Enabled)
            {
                ddlServicioLinea.Enabled = ddlServiciosPeriodicos.Enabled = true;
                cargaServicios();
            }
            chkRequisitos.Items.Clear();
            rdgRequisitos.DataSource = new string[] { };
            rdgRequisitos.DataBind();
            RadGrid1.DataSource = new string[] { };
            RadGrid1.DataBind();
            RadGrid2.DataSource = new string[] { };
            RadGrid2.DataBind();
            RadGrid3.DataSource = new string[] { };
            RadGrid3.DataBind();
            pnlRequisitos.Visible = false;
            lblPeriodo.Visible = false;
            lblAnioHasta.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioFinal.Visible = false;
            txtAnioInicio.Visible = false;
            ddlMesFinal.Visible = false;
            ddlMesInicio.Visible = false;
            lblSaldo.Text = "";
            txtTasa.Text = "";
            txtValorReclamo.Text = "";
            txtBancoPagoEdicion.Text = txtNumeroComprobanteEdicion.Text = "";
            ddlInstitucionTramiteEdicion.SelectedIndex = 0;
            pnlDatosPagoEdicion.Visible = false;
            if (pnlConsultaSaldoEfact != null) pnlConsultaSaldoEfact.Visible = false;
            if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
            if (txtIdUsuarioEfact != null) txtIdUsuarioEfact.Text = string.Empty;
            if (lblSaldoDocumentosEfact != null) lblSaldoDocumentosEfact.Text = string.Empty;
            if (lblAlertaSaldoEfact != null) lblAlertaSaldoEfact.Text = string.Empty;
            if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
            ViewState["EfactSaldoConsultado"] = null;
        }

        protected void ddlCondiciones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (RequierePagoDeContadoSeleccionado())
            {
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                return;
            }
            decimal total = v.validaNum(lblTotal.Text);
            if (ddlCondiciones.SelectedValue == CondicionCredito)
                txtAnticipo.Text = decimal.Round(total * PorcentajeMinimoAnticipoCredito, 2).ToString();
            else if (ddlCondiciones.SelectedValue == CondicionSinAnticipo)
                txtAnticipo.Text = "0";
            calculoTotal();
        }

        void calcula50Porc()
        {
            calculoTotal();
        }


        void cargaClientes()
        {

        }

        protected void RadGrid3_ItemCommand(object sender, GridCommandEventArgs e)
        {

        }

        protected void LinkButton1_Click(object sender, EventArgs e)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DateTime fecha = DateTime.Today.AddMonths(-1);
            int mes = fecha.Month;
            int anio = fecha.Year;
            DataTable dt;

            List<Clases.SeviciosObj> ls = new List<Clases.SeviciosObj>();
            string cond = "";
            if (txtNombreC.Entries.Count > 0)
                cond = "where codCliente = " + lblIdCliente.Text;
            dt = sql.EjecutarConsulta("SELECT     GTCLIENTEPERIODSERV.sec,   CLIENTES.codCliente, CLIENTES.nombreRazonSocial as nombre, GTIVAPERIODICIDAD.descripcion as periodicidad, GTSERVICIOTIPO.descripcion AS tipo, GTSERVICIOS.descripcion AS servicio,GTCLIENTEPERIODSERV.observacion" +
                        " FROM            GTIVAPERIODICIDAD INNER JOIN" +
                        " GTCLIENTEPERIODSERV ON GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad INNER JOIN" +
                        " GTSERVICIOS ON GTCLIENTEPERIODSERV.idServicio = GTSERVICIOS.idServicio INNER JOIN" +
                        " GTSERVICIOTIPO ON GTCLIENTEPERIODSERV.idServicioTipo = GTSERVICIOTIPO.idTipoServicio INNER JOIN" +
                        " CLIENTES ON GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente " + cond, null).Tables[0]; // where codCliente = " + lblIdCliente.Text + " and anio + mes <> " + anio + mes

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Clases.SeviciosObj s = new Clases.SeviciosObj();
                s.IdCli = v.validaNumInt(dt.Rows[i]["codCliente"].ToString());
                s.IdServCli = v.validaNumInt(dt.Rows[i]["sec"].ToString());
                s.Nombre = dt.Rows[i]["nombre"].ToString();
                s.Observacion = dt.Rows[i]["observacion"].ToString();
                s.Periodicidad = dt.Rows[i]["periodicidad"].ToString();
                s.TipoServ = dt.Rows[i]["tipo"].ToString();
                s.Servicio = dt.Rows[i]["servicio"].ToString();

                try
                {
                    Datos.GTCLIENTEPERIODSERV servCli = new Datos.GTCLIENTEPERIODSERV();
                    servCli = db.GTCLIENTEPERIODSERV.Single(a => a.sec == s.IdServCli);
                    var serv = db.GTCLIENTESSERVICIOS.Where(a => a.idServicio == servCli.idServicio && a.idServicioTipo == servCli.idServicioTipo && a.periodicidad == servCli.idPeriodicidad && a.idCliente == servCli.idCliente).OrderByDescending(b => b.sec);
                    foreach (var a in serv)
                    {
                        s.PreServicio = a.anio;
                        if (v.validaNumInt(a.mes) != 0)
                        {
                            s.PreServicio += " - " + a.mes;
                        }
                        break;
                    }

                }
                catch
                {
                    s.PreServicio = "NO";
                }
                ls.Add(s);
            }
            RadGrid3.DataSource = ls;
            RadGrid3.DataBind();
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void btnGenerar_Click(object sender, EventArgs e)
        {
            DateTime fecha = DateTime.Today.AddMonths(-1);
            int mes = fecha.Month;
            int anio = fecha.Year;
            for (int j = 0; j < RadGrid3.Items.Count; j++)
            {
                CheckBox chk = (CheckBox)RadGrid3.Items[j].FindControl("chkGenerar");
                if (chk.Checked == true)
                {
                    int idVenta = 0;
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    int idCli = v.validaNumInt(RadGrid3.Items[j].Cells[2].Text);
                    if (ddlPeriodicidad.SelectedValue == "1")
                        idVenta = v.validaNumInt(sql.EjecutarConsulta("select sec from GTCLIENTESSERVICIOS where idCliente = " + idCli + " order by anio desc, mes desc", null).Tables[0].Rows[0][0].ToString());

                    numProceso(fecha.Year, fecha.Month);
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {

                        Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                        c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);

                        c.fechaRegistro = fecha;
                        c.FechaVenta = fecha;
                        c.NumCotizacion = c.NumCotizacion;
                        c.proceso = lblNumProceso.Text;
                        c.Tarifa = c.Tarifa;
                        c.total = c.total;
                        c.iva = c.iva;
                        c.anticipo = c.anticipo;
                        c.condicionesPago = c.condicionesPago;
                        c.acuerdoPago = c.acuerdoPago;
                        c.Especificaciones = c.Especificaciones;
                        c.observacion = c.observacion;
                        c.FechaEntrega = c.FechaEntrega;
                        c.observacion = c.observacion;
                        c.idCliente = c.idCliente;
                        c.idServicio = c.idServicio;
                        c.idVendedor1 = c.idVendedor1;
                        c.idVendedor2 = c.idVendedor2;
                        c.porcentajeIva = c.porcentajeIva;
                        c.aprobacion = "NO AUTORIZADO";
                        lblAprobado.Text = "NO AUTORIZADO";
                        c.estadoAprobado = EstadoPendienteAprobacion;
                        c.estadoEliminado = "NO";
                        c.rebaja = c.rebaja;
                        c.Detalle = c.Detalle;
                        if (ddlPeriodicidad.SelectedValue == "1")
                        {
                            c.anio = anio.ToString();
                            c.mes = mes.ToString();
                        }
                        c.cargoExtra = c.cargoExtra;
                        c.idServicioTipo = c.idServicioTipo;
                        int idUser = (int)Session["userId"];
                        c.idUser = idUser;
                        c.estado = "PROCESADO";
                        c.periodicidad = c.periodicidad;
                        c.idEjecutivoCuenta = c.idEjecutivoCuenta;
                        c.valorReclamo = c.valorReclamo;
                        c.TasaDevolucion = c.TasaDevolucion;
                        db.GTCLIENTESSERVICIOS.Add(c);
                        db.SaveChanges();
                        grabaRequisitos(c.sec);
                    }
                }
            }

        }

        protected void RadGrid2_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Editar")
            {
                if (!permiteEditarVenta(cod))
                    return;

                cargaServicio(v.validaNumInt(lblIdVenta.Text));
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "scrollToTopEdicion2", "window.scrollTo({top: 0, behavior: 'smooth'});", true);
            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTVENTASEDICION", out mensajeBloqueo))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgBajaBloqueada",
                        "alert('" + HttpUtility.JavaScriptStringEncode(mensajeBloqueo) + "');", true);
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
            if (e.CommandName == "Desaprobar")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "sinAprobacion",
                    "alert('Las ventas con anticipo no requieren aprobación. Las ventas sin anticipo se gestionan exclusivamente con el coordinador comercial.');", true);
            }
        }



        protected void Button3_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (!permiteEditarVenta(idVenta, guardarVenta: true))
                return;

            if (!ValidarContratoAntesDeGuardar(idVenta))
                return;

            if (!ValidarVentaAntesDeGuardar())
                return;
            AplicarRestriccionesPagoServicio();
            calculoTotal();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                }
                catch
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione la venta que desea actualizar');", true);
                    return;
                }
                bool esCotizacion = EsCotizacion(c);
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);
                c.iva = v.validaNum(lblValorIva.Text);
                GuardarDatosPagoEdicion(c);

                c.Especificaciones = txtEspecificaciones.Text;

                if (PuedeEditarFechaEntrega)
                    c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentajeEdicion().ToString(System.Globalization.CultureInfo.InvariantCulture);

                if (pnlRentaMultiPeriodosEdicion != null && pnlRentaMultiPeriodosEdicion.Visible && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(c.idServicio.GetValueOrDefault()))
                {
                    var periodosRenta = LeerPeriodosRentaEdicion();
                    c.anio = periodosRenta.First().ToString(System.Globalization.CultureInfo.InvariantCulture);
                    c.anioHasta = periodosRenta.Count > 1 ? periodosRenta.Last().ToString(System.Globalization.CultureInfo.InvariantCulture) : null;
                    c.mes = null;
                    c.mesHasta = null;
                }
                else
                {
                    c.anio = txtAnioInicio.Text;
                    if (ddlMesInicio.SelectedIndex > 0)
                        c.mes = ddlMesInicio.SelectedValue;
                    c.anioHasta = txtAnioFinal.Text;
                    if (ddlMesFinal.SelectedIndex > 0)
                        c.mesHasta = ddlMesFinal.SelectedValue;
                }
                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicioLinea.SelectedValue);
                c.periodicidad = PeriodicidadComercialParaGuardar();
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                if (esCotizacion)
                {
                    c.estado = "COTIZACION";
                    c.estadoAprobado = EstadoPendienteCotizacion;
                    c.aprobacion = "NO REQUIERE APROBACION";
                    c.estadoProceso = 2;
                    c.vendido = false;
                }
                db.SaveChanges();
                GuardarConfiguracionServicio(db, c.sec);
                GuardarDesgloseServicioEdicion(c.sec, c.idServicio.GetValueOrDefault(), esCotizacion);
                if (pnlRentaMultiPeriodosEdicion != null && pnlRentaMultiPeriodosEdicion.Visible && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(c.idServicio.GetValueOrDefault()))
                    GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(c.sec, LeerPeriodosRentaEdicion(), v.validaNumInt(Convert.ToString(Session["userId"])));
                GuardarDatosRevisionVenta(c.sec);
                grabaRequisitos(c.sec);
                if (!esCotizacion)
                    AspxMvc.VentasFlujoService.EnrutarVentaSiLista(c.sec, v.validaNumInt(Convert.ToString(Session["userId"])));
                AspxMvc.NotificacionesAutomaticasService.NotificarRegistroEditado(
                    c.sec, v.validaNumInt(Convert.ToString(Session["userId"])));
                CargaGrid();
            }
        }

        protected void nuevo_Click1(object sender, EventArgs e)
        {
            limpiar();
            txtNombreC.Entries.Clear();
        }

        protected void Button4_Click(object sender, EventArgs e)
        {
            if (!ValidarVentaAntesDeGuardar())
                return;
            grabaVenta(EstadoPendienteAprobacion);
        }

        protected void txtAnticipo_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calcularValorTarifa();
        }

        protected void Button5_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                    bool esCotizacion = EsCotizacion(c);
                    c.estadoAprobado = esCotizacion ? EstadoPendienteCotizacion : EstadoPendienteAprobacion;
                    if (esCotizacion)
                    {
                        c.estado = "COTIZACION";
                        c.aprobacion = "NO AUTORIZADO";
                        c.estadoProceso = 2;
                        c.vendido = false;
                    }
                    db.SaveChanges();
                    lblEstadoApro.Text = c.estadoAprobado;
                    CargaGrid();
                }
                catch
                {

                }



            }
        }

        protected void Button6_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                    c.estadoAprobado = "Espera";
                    db.SaveChanges();
                    lblEstadoApro.Text = "Espera";
                    CargaGrid();
                }
                catch
                {

                }



            }
        }
        void grabaPago()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUSer = v.validaNumInt(Session["userId"].ToString());
                int id = v.validaNumInt(lblPago.Text);
                Datos.GTPAGOS p = new Datos.GTPAGOS();
                try
                {
                    p = db.GTPAGOS.Single(a => a.sec == id);
                    p.codigo = txtNombreC.Entries[0].Value;
                    p.fecha = txtFechaVenta.SelectedDate.Value;

                    p.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                    p.nombre = txtNombreC.Entries[0].Text;
                    p.origen = "ANTICIPO";
                    p.numComprobante = "";
                    p.idUser = idUSer;
                    p.estado = "CREADO";
                    p.tipo = "";
                    p.valor = v.validaNum(txtAnticipo.Text);
                    db.SaveChanges();

                }
                catch
                {

                }



            }
        }
        void mostrarMensaje(string mensaje)
        {
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + mensaje.Replace("'", "\\'") + "');", true);
        }
        bool permiteEditarVenta(int idVenta, bool guardarVenta = false)
        {
            if (idVenta <= 0)
            {
                mostrarMensaje("SELECCIONE UN REGISTRO PARA EDITARLO");
                return false;
            }

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS registro = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (registro == null)
                {
                    mostrarMensaje("EL REGISTRO SELECCIONADO YA NO EXISTE");
                    return false;
                }
                if (EsCotizacionConvertida(registro))
                {
                    mostrarMensaje("LA COTIZACIÓN YA FUE CONVERTIDA. EDITE LA VENTA RESULTANTE");
                    return false;
                }
                int servicioId = registro.idServicio.GetValueOrDefault();
                if (guardarVenta && registro.vendido != true
                    && OrdenesDevolucionesService.EsServicioRentaId(servicioId)
                    && OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                    && db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES
                        WHERE VentaId=@venta AND Estado='PREANALISIS';",
                        new System.Data.SqlClient.SqlParameter("@venta", idVenta)).Single() > 0)
                {
                    mostrarMensaje("REGISTRE LA VENTA DEFINITIVA DESDE LA PROPUESTA ACEPTADA EN ÓRDENES DEVUELTAS.");
                    return false;
                }
            }

            return true;
        }
        //void grabaFlujoEstado(int cod)
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {

        //        var receptores = db.Usuario.Where(a => a.tipoUsuario == 14);
        //        int[] idReceptores = new int[receptores.Count()];
        //        int cont = 0;

        //        foreach (var a in receptores)
        //        {
        //            idReceptores[cont] = a.usu_secuencial;
        //            cont++;
        //        }
        //        DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //        Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //        Boolean graba = false;
        //        int idUser = (int)Session["userId"];
        //        try
        //        {
        //            p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod);

        //        }
        //        catch
        //        {
        //            graba = true;
        //        }
        //        p.mensajeEmisor = "Ingreso de venta actualizado pago efectivo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //        p.fechaEmisor = fecha;
        //        p.idEstadoProceso = 0;
        //        p.idEmisor = idUser;
        //        try
        //        {
        //            p.idReceptor = idReceptores[0];
        //        }
        //        catch
        //        {

        //        }

        //        p.estado = "PENDIENTE";
        //        p.idServicioFlujo = cod;
        //        p.origen = "VENTAS";
        //        p.respuestaLeido = false;
        //        p.EmisorLeido = false;
        //        p.atendido = false;
        //        if (graba == true)
        //            db.GTFLUJOESTADO.Add(p);
        //        db.SaveChanges();
        //    }
        //}
        //void grabaFlujoEstadoCredito(int cod)
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {

        //        if ((v.validaNum(lblValorIva.Text) + v.validaNum(txtValorSolicitar.Text)) * 0.7m < v.validaNum(txtAnticipo.Text))
        //        {
        //            var receptores = db.Usuario.Where(a => a.tipoUsuario == 14);

        //            int[] idReceptores = new int[receptores.Count()];
        //            int cont = 0;

        //            foreach (var a in receptores)
        //            {
        //                idReceptores[cont] = a.usu_secuencial;
        //                cont++;
        //            }
        //            DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //            Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //            Boolean graba = false;
        //            int idUser = (int)Session["userId"];
        //            try
        //            {
        //                p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod);
        //            }
        //            catch
        //            {
        //                graba = true;
        //            }
        //            p.mensajeEmisor = "Ingreso de venta actualizado pago crédito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //            p.fechaEmisor = fecha;
        //            p.idEstadoProceso = 0;
        //            p.idEmisor = idUser;
        //            p.idReceptor = idReceptores[0];
        //            p.estado = "PENDIENTE";
        //            p.idServicioFlujo = cod;
        //            p.origen = "VENTAS";
        //            p.respuestaLeido = false;
        //            p.EmisorLeido = false;
        //            p.atendido = false;
        //            if (graba == true)
        //                db.GTFLUJOESTADO.Add(p);
        //            db.SaveChanges();
        //        }
        //        else
        //        {
        //            if (v.validaNum(txtAnticipo.Text) == 0)
        //            {
        //                var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);

        //                int[] idReceptores = new int[receptores.Count()];
        //                int cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }
        //            }
        //            else
        //            {
        //                var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);

        //                int[] idReceptores = new int[receptores.Count()];
        //                int cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }

        //                receptores = db.Usuario.Where(a => a.tipoUsuario == 14);

        //                idReceptores = new int[receptores.Count()];
        //                cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }
        //            }
        //        }
        //    }
        //}
        //void grabaFlujoEstado(int cod, int idReceptor)
        //{
        //    var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);


        //    DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //    Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //    Boolean graba = false;
        //    int idUser = (int)Session["userId"];
        //    try
        //    {
        //        p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idReceptor == idReceptor);
        //    }
        //    catch
        //    {
        //        graba = true;
        //    }
        //    p.mensajeEmisor = "Ingreso de venta actualizado pago crédito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //    p.fechaEmisor = fecha;
        //    p.idEstadoProceso = 0;
        //    p.idEmisor = idUser;
        //    p.idReceptor = idReceptor;
        //    p.estado = "PENDIENTE";
        //    p.idServicioFlujo = cod;
        //    p.origen = "VENTAS";
        //    p.respuestaLeido = false;
        //    p.EmisorLeido = false;
        //    p.atendido = false;
        //    if (graba == true)
        //        db.GTFLUJOESTADO.Add(p);
        //    db.SaveChanges();
        //}
        protected void LinkButton2_Click(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            cargaOrdenes();
        }
        void cargaOrdenes()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT GTORDENES.sec,VENDEDOR.nombre AS ASESOR, GTPUNTOVENTAPARAM.descripcion AS AGENCIA, GTORDENES.apellidoPaterno, GTORDENES.apellidoMaterno,  GTORDENES.Nombre1, GTORDENES.Nombre2, GTORDENES.fecha,"
                         + " GTSERVICIOS.descripcion AS Servicio, GTORDENES.periodos, GTORDENES.valor, GTORDENES.estado, GTORDENES.obs, GTORDENES.fechaObs, GTORDENES.horaObs, GTORDENES.Obs2, GTORDENES.cargadoSRI,"
                         + " GTORDENES.fechaCarga, GTORDENES.pagoRealizado, Usuario.usu_nombre,GTORDENES.idCliente as idCliente"
                         + " FROM GTORDENES INNER JOIN"
                         + " GTPUNTOVENTAPARAM ON GTORDENES.idAgencia = GTPUNTOVENTAPARAM.idPuntoVenta  LEFT OUTER JOIN"
                         + " VENDEDOR ON GTORDENES.idAsesor = VENDEDOR.sec INNER JOIN"
                         + " GTSERVICIOS ON GTORDENES.idServicio = GTSERVICIOS.idServicio LEFT OUTER JOIN"
                         + " Usuario ON GTORDENES.idAsignado = Usuario.usu_secuencial where GTORDENES.idVenta IS NULL and GTORDENES.idCliente is not NULL";
            rdgOrdenes.DataSource = sql.EjecutarConsulta(consulta, null);
            rdgOrdenes.DataBind();

        }
        protected void rdgOrdenes_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = (GridDataItem)e.Item;
            int id = v.validaNumInt(item["sec"].Text);
            lblIdOrden.Text = item["sec"].Text;
            int idCliente = v.validaNumInt(item["idCliente"].Text);
            txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(db.CLIENTES.Single(a => a.codCliente == idCliente).nombreRazonSocial, idCliente.ToString()));
            txtNombreC_EntryAdded1(null, null);
            txtValorReclamo.Text = item["valor"].Text;
        }

        private void ConfigurarPeriodosRentaEdicion(int ventaId, int servicioId, string anioFallback)
        {
            if (pnlRentaMultiPeriodosEdicion == null || cblRentaPeriodosEdicion == null) return;
            bool esRenta = GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(servicioId);
            pnlRentaMultiPeriodosEdicion.Visible = esRenta;
            if (!esRenta) return;

            cblRentaPeriodosEdicion.Items.Clear();
            var disponibles = GestionTributaria.ReclamoRentaPeriodosService.ObtenerAniosDisponibles();
            var seleccionados = ventaId > 0
                ? GestionTributaria.ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId)
                : new System.Collections.Generic.List<int>();
            if (seleccionados.Count == 0 && int.TryParse((anioFallback ?? "").Trim(), out int a) && a >= 2000)
                seleccionados.Add(a);

            foreach (int anio in disponibles)
            {
                string s = anio.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var item = new ListItem(s, s) { Selected = seleccionados.Contains(anio) };
                cblRentaPeriodosEdicion.Items.Add(item);
            }
            if (txtAnioInicio != null) txtAnioInicio.Visible = false;
            if (txtAnioFinal != null) txtAnioFinal.Visible = false;
            if (lblAnioInicio != null) lblAnioInicio.Visible = false;
            if (lblAnioHasta != null) lblAnioHasta.Visible = false;
        }

        private System.Collections.Generic.List<int> LeerPeriodosRentaEdicion()
        {
            var raw = new System.Collections.Generic.List<int>();
            if (cblRentaPeriodosEdicion != null)
            {
                foreach (ListItem item in cblRentaPeriodosEdicion.Items)
                {
                    if (item.Selected && int.TryParse(item.Value, out int anio))
                        raw.Add(anio);
                }
            }
            return GestionTributaria.ReclamoRentaPeriodosService.ValidarYNormalizarPeriodos(raw);
        }

        private bool EsServicioRentaSeleccionadoEdicion()
        {
            if (ddlServicios == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(idServicio)) return true;
            if (ddlServicios.SelectedItem == null) return false;
            return GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(ddlServicios.SelectedItem.Text);
        }

        private bool EsServicioDevolucionSeleccionadoEdicion()
        {
            if (ddlServicios == null || ddlServicios.SelectedItem == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            return GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(idServicio)
                || GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(ddlServicios.SelectedItem.Text);
        }

        private void CargarExpedienteDevolucionSiAplica()
        {
            try
            {
                bool esRenta = EsServicioRentaSeleccionadoEdicion();
                if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = esRenta;
                if (!esRenta) return;

                if (pnlRequisitos != null) pnlRequisitos.Visible = true;
                int idVenta = v.validaNumInt(lblIdVenta.Text);
                if (idVenta > 0)
                {
                    CargarExpedienteDevolucionEdicion(idVenta);
                }
            }
            catch
            {
            }
        }

        private void CargarExpedienteDevolucionEdicion(int ventaId)
        {
            try
            {
                if (gvDocumentosDevolucion != null && ventaId > 0)
                {
                    gvDocumentosDevolucion.DataSource = DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                    gvDocumentosDevolucion.DataBind();
                }
            }
            catch (Exception ex)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = ex.Message;
            }
        }

        protected string FormatearTipoDocumentoDevolucion(object tipo)
        {
            switch (Convert.ToString(tipo))
            {
                case "F701": return "Formulario 701";
                case "CARTA_AUTORIZACION": return "Carta de Autorización";
                case "CEDULA_PAPELETA": return "Cédula / Papeleta";
                case "CERT_BANCARIA": return "Certificación Bancaria";
                case "ANEXO_SUSTENTO": return "Anexo de Sustento";
                case "COMPROBANTE_SRI": return "Comprobante SRI";
                default: return Convert.ToString(tipo);
            }
        }

        protected void gvDocumentosDevolucion_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "QuitarDocumento", StringComparison.OrdinalIgnoreCase))
                return;

            int idVenta = v.validaNumInt(lblIdVenta.Text);
            int documentoId;
            if (idVenta <= 0 || !int.TryParse(Convert.ToString(e.CommandArgument), out documentoId) || documentoId <= 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "No se pudo identificar el documento a quitar.";
                return;
            }

            try
            {
                int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(idVenta);
                if (ordenId <= 0)
                    throw new InvalidOperationException("No se encontró una orden de devolución asociada a esta venta.");
                int idUser = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
                DevolucionDocumentalService.EliminarDocumento(documentoId, ordenId, idUser);
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Documento quitado correctamente.";
            }
            catch (Exception ex)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(ex.Message);
            }
            CargarExpedienteDevolucionEdicion(idVenta);
        }

        private const string PrefijoArchivoDocumentoDevolucion = "docDevArchivo_";
        private const string PrefijoTipoDocumentoDevolucion = "docDevTipo_";

        private List<KeyValuePair<string, HttpPostedFile>> ObtenerArchivosDevolucionPendientes()
        {
            var lista = new List<KeyValuePair<string, HttpPostedFile>>();
            if (Request == null || Request.Files == null)
                return lista;

            foreach (string key in Request.Files.AllKeys)
            {
                if (string.IsNullOrEmpty(key) || !key.StartsWith(PrefijoArchivoDocumentoDevolucion, StringComparison.OrdinalIgnoreCase))
                    continue;

                HttpPostedFile archivo = Request.Files[key];
                if (archivo == null || archivo.ContentLength <= 0 || string.IsNullOrWhiteSpace(archivo.FileName))
                    continue;

                string sufijo = key.Substring(PrefijoArchivoDocumentoDevolucion.Length);
                string tipo = Request.Form[PrefijoTipoDocumentoDevolucion + sufijo];
                if (string.IsNullOrWhiteSpace(tipo))
                    tipo = ddlTipoDocumentoDevolucion.SelectedValue;

                lista.Add(new KeyValuePair<string, HttpPostedFile>(tipo, archivo));
            }
            return lista;
        }

        protected void btnSubirDocumentoDevolucion_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (idVenta <= 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Primero seleccione o guarde la venta para asociar el documento.";
                return;
            }

            var archivos = ObtenerArchivosDevolucionPendientes();
            if (archivos.Count == 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Agregue al menos un documento PDF antes de guardar.";
                return;
            }

            try
            {
                int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(idVenta);
                if (ordenId <= 0)
                {
                    if (lblMensajeDocDevolucion != null)
                        lblMensajeDocDevolucion.Text = "No se encontró una orden de devolución asociada a esta venta.";
                    return;
                }

                int idUser = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
                var tiposUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var mensajes = new List<string>();

                foreach (var item in archivos)
                {
                    string tipo = item.Key;
                    HttpPostedFile archivo = item.Value;
                    if (VentaDevolucionArchivoValidator.SuperaLimite(archivo))
                    {
                        mensajes.Add("No se cargó " + archivo.FileName + ": " + VentaDevolucionArchivoValidator.MensajeArchivoDemasiadoGrande);
                        continue;
                    }
                    tipo = (tipo ?? string.Empty).Trim().ToUpperInvariant();
                    if (tipo.Length == 0)
                        tipo = ddlTipoDocumentoDevolucion.SelectedValue;

                    if (!tiposUsados.Add(tipo))
                    {
                        mensajes.Add("No se cargó " + archivo.FileName + ": ya hay otro archivo con el mismo tipo en esta selección.");
                        continue;
                    }

                    try
                    {
                        DevolucionDocumentalService.SubirDocumento(ordenId, tipo, archivo.FileName,
                            LeerContenidoArchivoDocumento(archivo), idUser);
                        mensajes.Add("Documento cargado: " + archivo.FileName);
                    }
                    catch (Exception exDoc)
                    {
                        mensajes.Add(archivo.FileName + ": " + exDoc.Message);
                    }
                }

                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = string.Join("<br/>", mensajes.Select(HttpUtility.HtmlEncode));
                CargarExpedienteDevolucionEdicion(idVenta);
            }
            catch (Exception ex)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(ex.Message);
            }
        }
        private static byte[] LeerContenidoArchivoDocumento(HttpPostedFile archivo)
        {
            if (archivo == null)
                return new byte[0];
            if (archivo.InputStream.CanSeek)
                archivo.InputStream.Position = 0;
            using (var memoria = new MemoryStream())
            {
                archivo.InputStream.CopyTo(memoria);
                return memoria.ToArray();
            }
        }

    }
}
