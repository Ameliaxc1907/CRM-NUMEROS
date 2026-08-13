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
        private const string EstadoPendienteAprobacion = "Pendiente Aprobación";
        private const string EstadoPendienteCotizacion = "PENDIENTE";
        private const string EstadoBorradorCotizacion = "BORRADOR";
        private const bool OmitirValidacionesFormularioTemporalmente = true;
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

            }
        }

        void cargarPeriodicidadServ()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                rdgServiciosPeriodicos.DataSource = sql.EjecutarConsulta("select sec, (SELECT descripcion tipo FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'", null).Tables[0];
                rdgServiciosPeriodicos.DataBind();
            }
            catch
            {

            }
            ddlPeriodicidad.SelectedIndex = 0;
        }

        private bool ValidarVentaAntesDeGuardar()
        {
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
            if (txtCotizacion.Text == string.Empty)
            {
                mostrarMensaje("INGRESE EL NÚMERO DE COTIZACIÓN");
                return false;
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
            dt = sql.EjecutarConsulta("select usu_nombre, usu_secuencial from usuario where tipoUsuario in(5,8)", null).Tables[0];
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
                string txtNIdentNat = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                string f = txtNIdentNat.Substring(8, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                string num = gt.resultado;
                if (txtFechaVenta.SelectedDate == null)
                    return;
                DateTime fechaBase = txtFechaVenta.SelectedDate.Value;
                DateTime fecha = Convert.ToDateTime(fechaBase.Year + "/" + fechaBase.Month + "/" + num);
                txtFechaEntrega.SelectedDate = fecha;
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
            ddlCondiciones.DataSource = db.GTCONDICIONES.Where(a => a.estado == true && (a.IdCondicion == 1 || a.IdCondicion == 2)).OrderBy(a => a.IdCondicion).ToList();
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
            dt = sql.EjecutarConsulta("select usu_nombre, usu_secuencial from usuario where tipoUsuario in(2,3)", null).Tables[0];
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

        bool EsOperacionActualCotizacion()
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
            hlContratoFirmado.Visible = !string.IsNullOrWhiteSpace(estado.RutaArchivo);
            hlContratoFirmado.NavigateUrl = ResolveUrl(estado.RutaArchivo);
            lblEstadoContrato.Text = estado.Firmado
                ? "Contrato firmado y cargado. El servicio está habilitado para Cobranza."
                : "Falta el contrato firmado. Cargue el PDF y marque Sí para habilitar Cobranza.";
        }

        bool ValidarContratoAntesDeGuardar(int idVenta)
        {
            if (!ServicioActualRequiereContrato() || !ContratoFirmadoSeleccionado())
                return true;

            if (fuContratoFirmado.HasFile)
            {
                string extension = Path.GetExtension(fuContratoFirmado.FileName).ToLowerInvariant();
                if (extension != ".pdf" || fuContratoFirmado.PostedFile.ContentLength <= 0 || fuContratoFirmado.PostedFile.ContentLength > 10485760)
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
                if (extension != ".pdf" || fuContratoFirmado.PostedFile.ContentLength <= 0 || fuContratoFirmado.PostedFile.ContentLength > 10485760)
                    throw new InvalidOperationException("EL CONTRATO DEBE SER UN PDF VÁLIDO DE HASTA 10 MB.");

                string carpetaRelativa = "~/archivosContratos/firmados/" + DateTime.Today.ToString("yyyyMM") + "/";
                string carpetaFisica = Server.MapPath(carpetaRelativa);
                if (!Directory.Exists(carpetaFisica))
                    Directory.CreateDirectory(carpetaFisica);

                nombre = "contrato_" + idVenta + "_" + DateTime.Now.ToString("yyyyMMddHHmmssfff") + ".pdf";
                ruta = carpetaRelativa + nombre;
                fuContratoFirmado.SaveAs(Path.Combine(carpetaFisica, nombre));
            }

            AspxMvc.ContratoServicioStore.Guardar(idVenta, firmado, ruta, nombre, v.validaNumInt(Convert.ToString(Session["userId"])));
            try
            {
                new Clases.CobranzaDataAccess().SincronizarDocumentos(true);
            }
            catch { }
        }

        void grabaRequisitos(int idServicio)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("delete from GTSERVICIODEVREQ where idClientesServicios = " + idServicio + "", null);
            for (int i = 0; i < rdgRequisitos.Items.Count; i++)
            {
                GridDataItem item = rdgRequisitos.Items[i];
                RadioButton rdgSI = (RadioButton)item.FindControl("rdgSI");
                int idRequisito = obtenerIdRequisito(item);
                if (idRequisito == 0)
                    continue;

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTSERVICIODEVREQ p = new Datos.GTSERVICIODEVREQ();
                    p.estado = rdgSI.Checked;
                    p.idClientesServicios = idServicio;
                    p.idDevolucionRequisitos = idRequisito;
                    db.GTSERVICIODEVREQ.Add(p);
                    db.SaveChanges();
                }
            }
            GuardarEstadoContrato(idServicio);
        }

        int obtenerIdRequisito(GridDataItem item)
        {
            object id = item.GetDataKeyValue("Id");
            if (id != null)
                return v.validaNumInt(id.ToString());

            return v.validaNumInt(item["Id"].Text);
        }

        void cargaRequisitos(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                for (int i = 0; i < rdgRequisitos.Items.Count; i++)
                {
                    GridDataItem item = rdgRequisitos.Items[i];
                    RadioButton rdgSI = (RadioButton)item.FindControl("rdgSI");
                    RadioButton rdgNA = (RadioButton)item.FindControl("rdgNA");
                    int idRequisito = obtenerIdRequisito(item);

                    if (idRequisito == 0)
                    {
                        rdgSI.Checked = false;
                        rdgNA.Checked = false;
                        continue;
                    }

                    var p = db.GTSERVICIODEVREQ.FirstOrDefault(a => a.idClientesServicios == idServicio && a.idDevolucionRequisitos == idRequisito);
                    if (p == null)
                    {
                        rdgSI.Checked = false;
                        rdgNA.Checked = false;
                        continue;
                    }

                    rdgSI.Checked = p.estado == true;
                    rdgNA.Checked = p.estado != true;
                }
            }
        }
        void cargaServicio(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                ViewState["EsOperacionCotizacion"] = EsCotizacion(c);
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
                //if(txtAnioInicio.Text.Trim() != "")
                //{
                //    lblPeriodo.Visible = true;
                //    txtAnioInicio.Visible = true;
                //}
                txtAnioFinal.Text = c.anioHasta;
                //if (txtAnioFinal.Text.Trim() != "")
                //{
                //    txtAnioFinal.Visible = true;
                //}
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

                ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                txtFechaEntrega.SelectedDate = c.FechaEntrega;
                int idClienteServicio = v.validaNumInt(c.idCliente.ToString());
                lblIdCliente.Text = idClienteServicio.ToString();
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

                try
                {
                    ddlServicioLinea.SelectedValue = c.lineaServicio.ToString();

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
                lblIdPeriodo.Text = c.periodicidad.ToString();
                ddlServicioLinea.SelectedValue = c.lineaServicio;
                cargaServicios();
                ddlServicios.SelectedValue = c.idServicio.ToString();
                AplicarRestriccionesPagoServicio();
                cargaCamposRequisitos();
                cargaRequisitos(idVenta);
                ConfigurarContratoServicio(true, idVenta);
                lblPago.Text = c.sec.ToString();


                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                Boolean? tipo = db.GTSERVICIOS.Single(a => a.idServicio == idServicio).devolucion;
                if (tipo == true)
                {
                    txtTasa.Text = c.TasaDevolucion.ToString();
                    txtValorReclamo.Text = c.valorReclamo.ToString();
                    lblTasa.Visible = true;
                    txtTasa.Visible = true;
                    lblValorReclamo.Visible = true;
                    txtValorReclamo.Visible = true;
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
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI' AND NOT (UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) = 'COTIZACION' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estadoAprobado,'')))) = 'CONVERTIDA') order by GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();


            dt = sql.EjecutarConsulta("SELECT proceso as PROCESO, GTCLIENTESSERVICIOS.NumCotizacion AS NUMCOTIZACION, CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) = 'COTIZACION' THEN 'COTIZACIÓN' ELSE 'VENTA' END AS TIPOREGISTRO, COALESCE(NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.DETALLE)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.ESPECIFICACIONES)),''), NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.OBSERVACION)),''), 'Sin detalle') AS DETALLEREGISTRO, VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) <> 'COTIZACION' AND ESTADOAPROBADO = 'APROBADO' order by GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes", null).Tables[0];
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
            lblSaldo.Text = decimal.Round(v.validaNum(lblTotal.Text) - v.validaNum(txtAnticipo.Text), 2).ToString();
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
            decimal precio = ObtenerBaseImponibleConDescuentoEdicion();
            decimal iva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(precio * iva / 100m, 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(lblValorIva.Text) + precio, 2).ToString();
            lblSaldo.Text = (decimal.Round(v.validaNum(lblTotal.Text) - v.validaNum(txtAnticipo.Text), 2)).ToString();
            if (ddlCondiciones.SelectedValue == "2")
            {
                lblPagoCoord.Text = "N";
            }
            if (ddlCondiciones.SelectedValue == "2")
            {
                if (v.validaNum(txtAnticipo.Text) < v.validaNum(lblTotal.Text) * 0.50m)
                {
                    lblPagoCoord.Text = "S";
                    lblEstado.Text = "Requiere aprobación, valor mínimo a pagar: " + v.validaNum(lblTotal.Text) * 0.50m;
                }
                else
                {
                    lblEstado.Text = "";
                    lblPagoCoord.Text = "N";
                }
            }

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
            }
            if (e.CommandName == "Eliminar")
            {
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

            grabaVenta("Espera");

            // grabaPago();
        }
        void grabaVenta(string estado)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);

            if (!permiteEditarVenta(idVenta))
                return;
            if (!ValidarContratoAntesDeGuardar(idVenta))
                return;

            AplicarRestriccionesPagoServicio();
            calculoTotal();
            asegurarProceso();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                bool esCotizacion = EsCotizacion(c);
                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                c.aprobacion = "NO AUTORIZADO";
                lblAprobado.Text = "NO AUTORIZADO";
                c.estadoAprobado = esCotizacion
                    ? (estado == "Espera" ? EstadoBorradorCotizacion : EstadoPendienteCotizacion)
                    : estado;
                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentajeEdicion().ToString(System.Globalization.CultureInfo.InvariantCulture);

                c.anio = txtAnioInicio.Text;
                if (ddlMesInicio.SelectedIndex > 0)
                    c.mes = ddlMesInicio.SelectedValue;
                c.anioHasta = txtAnioFinal.Text;
                if (ddlMesFinal.SelectedIndex > 0)
                    c.mesHasta = ddlMesFinal.SelectedValue;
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
                else if (lblPagoCoord.Text == "N")
                    c.estado = "PROCESADO";
                else
                    c.estado = "COORDINADORC";
                c.idUser = idUser;
                if (!esCotizacion)
                    c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                //db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                grabaRequisitos(c.sec);

                if (esCotizacion)
                {
                    if (c.estadoAprobado == EstadoPendienteCotizacion)
                    {
                        string mensajeCotizacion = "Cotización pendiente de aprobación, Cliente: " +
                            txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text;
                        notificarAnalisisFlujoVenta(c.sec, mensajeCotizacion);
                    }
                    CargaGrid();
                    limpiar();
                    txtNombreC.Entries.Clear();
                    return;
                }

                string mensajeFlujoAnalisis = "Venta en flujo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
                if (estado == "Espera")
                {
                    mensajeFlujoAnalisis = "Venta en espera, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
                    notificarAnalisisFlujoVenta(c.sec, mensajeFlujoAnalisis);
                }
                if (estado != "Espera")
                {
                    notificarAnalisisFlujoVenta(c.sec, mensajeFlujoAnalisis);
                    if (ddlCondiciones.SelectedValue == "1" && (!ServicioActualRequiereContrato() || ContratoFirmadoSeleccionado()))
                    {
                        //grabaFlujoEstado(c.sec);
                        int idCobranza = db.Usuario.First(a => a.cobranza == true).usu_secuencial;
                        mensajeCobranza(idCobranza, "Ingreso de venta pago efectivo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "");
                    }
                    if (ddlCondiciones.SelectedValue == "2")
                    {
                        //grabaFlujoEstadoCredito(c.sec);
                        mensajeCoordinador(c.sec, "Ingreso de venta pago crédito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "");
                    }
                }
                CargaGrid();
                limpiar();
                txtNombreC.Entries.Clear();
            }
        }
        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {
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
                Boolean? tipo = db.GTSERVICIOS.Single(a => a.idServicio == idServicio).devolucion;
                if (tipo == true)
                {
                    lblTasa.Visible = true;
                    txtTasa.Visible = true;
                    lblValorReclamo.Visible = true;
                    txtValorReclamo.Visible = true;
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
        }
        void cargaCamposRequisitos()
        {

            lblAnioHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioInicio.Visible = false;
            pnlRequisitos.Visible = false;
            pnlContratoRequerido.Visible = false;
            lblPeriodo.Visible = false;
            ddlMesInicio.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            ddlMesFinal.Visible = false;
            lblAnioHasta.Visible = false;
            txtAnioFinal.Visible = false;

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
                foreach (var a in r)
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
                    if (lr.Count > 0)
                    {
                        pnlRequisitos.Visible = true;
                        //chkRequisitos.DataSource = lr;
                        //chkRequisitos.DataTextField = "Descripcion";
                        //chkRequisitos.DataValueField = "Id";                       
                        //chkRequisitos.DataBind();

                        rdgRequisitos.DataSource = lr;
                        rdgRequisitos.DataBind();
                    }
                }
                catch
                {

                }

            }
        }
        void cargaFechaEntrega()
        {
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
                }
                catch
                {
                }

            }
        }
        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {

                lblIdServicio.Text = "0";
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
                var servicios = db.GTSERVICIOS
                    .Where(a => a.linea == idServicioLinea || (idServicioLinea == "LEGALES" && a.linea == "LEGAL"))
                    .OrderBy(a => a.descripcion)
                    .ToList();
                if (EsLineaContabilidad())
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
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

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

                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                if (grabar == true)
                    db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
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
        }

        protected void ddlCondiciones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (EsServicioPagoInmediatoSeleccionado())
            {
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                return;
            }
            //if (v.validaNumInt(lblIdServicio.Text) == 0)
            //{
            //    if (ddlCondiciones.SelectedValue == "2" || ddlCondiciones.SelectedValue == "3")
            //        lblEstado.Text = "Requiere aprobación";
            //    else
            //        lblEstado.Text = "";
            //}
            calcula50Porc();
        }

        void calcula50Porc()
        {
            if (ddlCondiciones.SelectedValue == "2")
                lblEstado.Text = "Requiere aprobación, valor mínimo a pagar: " + v.validaNum(lblTotal.Text) * 0.50m;
            else
                lblEstado.Text = "";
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
                if (ddlServicioLinea.SelectedValue == "3")
                {
                    cargaRequisitos();
                    cargaRequisitos(v.validaNumInt(lblIdVenta.Text));
                }

            }
            if (e.CommandName == "Eliminar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
            if (e.CommandName == "Desaprobar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'Pendiente Aprobación' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
        }



        protected void Button3_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (!permiteEditarVenta(idVenta))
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
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentajeEdicion().ToString(System.Globalization.CultureInfo.InvariantCulture);

                c.anio = txtAnioInicio.Text;
                if (ddlMesInicio.SelectedIndex > 0)
                    c.mes = ddlMesInicio.SelectedValue;
                c.anioHasta = txtAnioFinal.Text;
                if (ddlMesFinal.SelectedIndex > 0)
                    c.mesHasta = ddlMesFinal.SelectedValue;
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicioLinea.SelectedValue);
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                if (esCotizacion)
                {
                    c.estado = "COTIZACION";
                    c.estadoAprobado = EstadoPendienteCotizacion;
                    c.aprobacion = "NO AUTORIZADO";
                    c.estadoProceso = 2;
                    c.vendido = false;
                }
                db.SaveChanges();
                grabaRequisitos(c.sec);
                if (esCotizacion)
                {
                    string mensajeCotizacion = "Cotización pendiente de aprobación, Cliente: " +
                        txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text;
                    notificarAnalisisFlujoVenta(c.sec, mensajeCotizacion);
                }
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
                    if (esCotizacion)
                    {
                        string mensajeCotizacion = "Cotización pendiente de aprobación, Cliente: " +
                            txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text;
                        notificarAnalisisFlujoVenta(c.sec, mensajeCotizacion);
                    }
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
        void mensajeCobranza(int idServicio, string mensaje)
        {
            sqlMetodos sql = new sqlMetodos();
            int idReceptor = db.Usuario.Where(a => a.tipoUsuario == 14).Select(a => a.usu_secuencial).FirstOrDefault();
            if (idReceptor == 0)
                return;
            int idUser = (int)Session["userId"];
            sql.mensaje(idServicio, mensaje, idUser, idReceptor, "PENDIENTE", "VENTAS");

        }
        void mensajeCoordinador(int idServicio, string mensaje)
        {
            sqlMetodos sql = new sqlMetodos();
            int idReceptor = db.Usuario.Where(a => a.tipoUsuario == 14).Select(a => a.usu_secuencial).FirstOrDefault();
            if (idReceptor == 0)
                return;
            int idUser = (int)Session["userId"];
            sql.mensaje(idServicio, mensaje, idUser, idReceptor, "PENDIENTE", "VENTAS");
            grabaFlujoVentaCredito(idServicio, mensaje, idReceptor);

        }
        void notificarAnalisisFlujoVenta(int idServicio, string mensaje)
        {
            grabaFlujoVentaAnalisis(idServicio, mensaje, 10);
            grabaFlujoVentaAnalisis(idServicio, mensaje, 4);
        }
        void grabaFlujoVentaAnalisis(int idServicio, string mensaje, int tipoUsuario)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                List<int> receptores = db.Usuario
                    .Where(a => a.tipoUsuario == tipoUsuario && a.usu_estado == "A")
                    .Select(a => a.usu_secuencial)
                    .ToList();

                foreach (int idReceptor in receptores)
                {
                    Datos.GTFLUJOESTADO p = db.GTFLUJOESTADO.FirstOrDefault(a => a.idServicioFlujo == idServicio && a.idReceptor == idReceptor && a.origen == "VENTAS");
                    bool graba = false;
                    if (p == null)
                    {
                        p = new Datos.GTFLUJOESTADO();
                        graba = true;
                    }
                    p.mensajeEmisor = mensaje;
                    p.fechaEmisor = DateTime.Today;
                    p.idEstadoProceso = 0;
                    p.idEmisor = (int)Session["userId"];
                    p.idReceptor = idReceptor;
                    p.estado = "PENDIENTE";
                    p.idServicioFlujo = idServicio;
                    p.origen = "VENTAS";
                    p.respuestaLeido = false;
                    p.EmisorLeido = false;
                    p.atendido = false;
                    if (graba)
                        db.GTFLUJOESTADO.Add(p);
                }
                db.SaveChanges();
            }
        }
        void mostrarMensaje(string mensaje)
        {
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + mensaje.Replace("'", "\\'") + "');", true);
        }
        bool permiteEditarVenta(int idVenta)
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
            }

            return true;
        }
        bool ventaConstaEnFlujo(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.GTFLUJOESTADO.Any(a => a.idServicioFlujo == idVenta);
            }
        }
        void solicitarAutorizacionEdicionVenta(int idVenta)
        {
            string mensaje = "Solicitud de autorización para editar venta en flujo. Venta: " + idVenta;
            grabaSolicitudEdicionVenta(idVenta, mensaje, 14);
            grabaSolicitudEdicionVenta(idVenta, mensaje, 10);
            grabaSolicitudEdicionVenta(idVenta, mensaje, 4);
        }
        void grabaSolicitudEdicionVenta(int idVenta, string mensaje, int tipoUsuario)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var receptores = db.Usuario.Where(a => a.tipoUsuario == tipoUsuario && a.usu_estado == "A").Select(a => a.usu_secuencial).ToList();
                foreach (int idReceptor in receptores)
                {
                    Datos.GTFLUJOESTADO p = db.GTFLUJOESTADO.FirstOrDefault(a =>
                        a.idServicioFlujo == idVenta &&
                        a.idReceptor == idReceptor &&
                        a.origen == "VENTAS" &&
                        a.mensajeEmisor.StartsWith("Solicitud de autorización para editar venta en flujo"));
                    Boolean graba = false;
                    if (p == null)
                    {
                        p = new Datos.GTFLUJOESTADO();
                        graba = true;
                    }
                    p.mensajeEmisor = mensaje;
                    p.fechaEmisor = DateTime.Today;
                    p.idEstadoProceso = 0;
                    p.idEmisor = (int)Session["userId"];
                    p.idReceptor = idReceptor;
                    p.estado = "PENDIENTE";
                    p.idServicioFlujo = idVenta;
                    p.origen = "VENTAS";
                    p.respuestaLeido = false;
                    p.EmisorLeido = false;
                    p.atendido = false;
                    if (graba)
                        db.GTFLUJOESTADO.Add(p);
                }
                db.SaveChanges();
            }
        }
        void grabaFlujoVentaCredito(int idServicio, string mensaje, int idReceptor)
        {
            Datos.GTFLUJOESTADO p = db.GTFLUJOESTADO.FirstOrDefault(a => a.idServicioFlujo == idServicio && a.idReceptor == idReceptor && a.origen == "VENTAS");
            Boolean graba = false;
            if (p == null)
            {
                p = new Datos.GTFLUJOESTADO();
                graba = true;
            }
            p.mensajeEmisor = mensaje;
            p.fechaEmisor = DateTime.Today;
            p.idEstadoProceso = 0;
            p.idEmisor = (int)Session["userId"];
            p.idReceptor = idReceptor;
            p.estado = "PENDIENTE";
            p.idServicioFlujo = idServicio;
            p.origen = "VENTAS";
            p.respuestaLeido = false;
            p.EmisorLeido = false;
            p.atendido = false;
            if (graba)
                db.GTFLUJOESTADO.Add(p);
            db.SaveChanges();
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

    }
}
