using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
namespace AspxMvc.GestionTributaria
{
    public partial class PrincipalFlujoDev : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                CargarResponsablesObservacion();
                CargaGrid(ObtenerClienteSeleccionado());
            }
        }
        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {


            string filtro = "%" + e.FilterString.Trim().Replace("'", "''");
            filtro = filtro.Replace(" ", "%");
            filtro = filtro + "%";
            SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";

        }

        protected void txtNombreC_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            CargaGrid(idCli);
        }
        DataTable CargaGrid(int idCli)
        {
            string cond = "";
            if (idCli > 0)
            {
                cond = " and idCliente = " + idCli + "";
            }
            if (ddlFiltroEstado.SelectedValue == "ACTIVO")
                cond += " and ISNULL(GTCLIENTESSERVICIOS.estadoProceso,0) <> 1";
            if (ddlFiltroEstado.SelectedValue == "FINALIZADO")
                cond += " and ISNULL(GTCLIENTESSERVICIOS.estadoProceso,0) = 1";
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.codCliente as IDCLIENTE, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,GTCLIENTESSERVICIOS.IdCliente as Id,estadoProceso,observacionAnalisis,fechaObsAnalisis,asignacionUsuario,asignacionNovedades,GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes,GTCLIENTESSERVICIOS.anioHasta,GTCLIENTESSERVICIOS.mesHasta, isnull((select descripcion from gtpuntoventaparam where idPuntoVenta = origen), 'NINGUNO') AS ORIGEN,"
                 + " ISNULL((SELECT TOP(1) MENSAJEEMISOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJE,ISNULL((SELECT TOP(1) MENSAJERECEPTOR FROM GTFLUJOESTADO WHERE IDSERVICIOFLUJO = GTCLIENTESSERVICIOS.SEC ORDER BY GTFLUJOESTADO.SEC DESC),'') AS MENSAJERECEPTOR,ISNULL((SELECT Usuario.usu_nombre FROM GTEJECUTIVOCUENTA INNER JOIN Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial where GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta),'') AS ejecutivoCuenta, CASE WHEN ISNULL(GTCLIENTESSERVICIOS.estadoProceso,0) = 1 THEN 'FINALIZADO' ELSE 'ACTIVO' END AS ESTADOFLUJO,total, GTSERVICIOS.idServicio, tramite.tasaExito, tramite.valorSolicitado, tramite.Institucion, CONVERT(varchar(10),tramite.fechaIngreso,103) AS fechaIngreso, tramite.tramiteNum, tramite.Providencia, tramite.fechaLimite, tramite.fechaIngresoPruebaSri, tramite.contestacionNum, tramite.fechaContestacion, tramite.valorAprobaado, tramite.valorAprobadoInt, tramite.idFormaPago, tramite.fechaAcreditacion, tramite.ventaRegistrada, tramite.ejecutivoCuenta AS tramiteEjecutivoCuenta, tramite.fechaRespuesta, tramite.fechaIngresoTramite, tramite.observaciones AS tramiteObservaciones, tramite.checkTramite, tramite.checkProvidencia, tramite.checkContestacion, tramite.checkAcreditacion, GTSERVICIOS.tipoIvaRenta FROM GTCLIENTESSERVICIOS INNER JOIN"
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OUTER APPLY (SELECT TOP(1) * FROM GTANALISISTRAMITES WHERE GTANALISISTRAMITES.idVenta = GTCLIENTESSERVICIOS.SEC ORDER BY GTANALISISTRAMITES.sec DESC) tramite where estadoAprobado = 'APROBADO' " + cond + " order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
                RadGrid1.DataSource = dt;
                RadGrid1.DataBind();
            }
            catch
            {

            }

            return dt;

            //for (int i = 0; i < RadGrid1.Items.Count; i++)
            //{
            //    string COD = RadGrid1.Items[i]["COD"].Text;
            //    string idAsignacion = RadGrid1.Items[i]["asignacionUsuario"].Text;
            //    string idNovedades = RadGrid1.Items[i]["asignacionNovedades"].Text;
            //    string estadoProceso = RadGrid1.Items[i]["estadoProceso"].Text;
            //    string fechaObsAnalisisTexto = RadGrid1.Items[i]["fechaObsAnalisis"].Text;
            //    DropDownList ddlAsignacion = (DropDownList)RadGrid1.Items[i].FindControl("ddlAsignacion");
            //    DropDownList ddlNovedades = (DropDownList)RadGrid1.Items[i].FindControl("ddlNovedades");
            //    DropDownList ddlEstadoProc = (DropDownList)RadGrid1.Items[i].FindControl("ddlEstadoProc");
            //    RadDatePicker txtFechaObs = (RadDatePicker)RadGrid1.Items[i].FindControl("txtFechaObs");
            //    Label lblAnioDesde = (Label)RadGrid1.Items[i].FindControl("lblAnioDesde");
            //    Label lblAnio = (Label)RadGrid1.Items[i].FindControl("lblAnio");
            //    Label lblMes = (Label)RadGrid1.Items[i].FindControl("lblMes");
            //    Label lblAnioHasta = (Label)RadGrid1.Items[i].FindControl("lblAnioHasta");
            //    Label lblAnio2 = (Label)RadGrid1.Items[i].FindControl("lblAnio2");
            //    Label lblMes2 = (Label)RadGrid1.Items[i].FindControl("lblMes2");
            //    Label lblDocumentos = (Label)RadGrid1.Items[i].FindControl("lblDocumentos");
            //    if (lblAnio.Text != "" && lblAnio.Text != "0")
            //    {
            //        lblAnio.Visible = true;
            //        if (lblMes.Text != "" && lblMes.Text != "0")
            //        {
            //            lblMes.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes.Text));
            //            lblMes.Visible = true;
            //        }
            //    }
            //    if (lblAnio2.Text != "" && lblAnio2.Text != "0")
            //    {
            //        lblAnioDesde.Visible = true;
            //        lblAnioHasta.Visible = true;
            //        lblAnio2.Visible = true;
            //        if (lblMes2.Text != "" && lblMes2.Text != "0")
            //        {
            //            lblMes2.Text = "/" + sql.DevuelveMes(v.validaNumInt(lblMes2.Text));
            //            lblMes2.Visible = true;
            //        }
            //    }

            //    ddlAsignacion.Items.Insert(0, "Seleccione");
            //    try
            //    {
            //        ddlAsignacion.SelectedValue = idAsignacion;
            //    }
            //    catch
            //    {

            //    }
            //    ddlNovedades.Items.Insert(0, "Seleccione");
            //    try
            //    {
            //        ddlNovedades.SelectedValue = idNovedades;
            //    }
            //    catch
            //    {

            //    }
            //    try
            //    {
            //        ddlEstadoProc.SelectedValue = estadoProceso;
            //    }
            //    catch
            //    {

            //    }

            //    try
            //    {
            //        txtFechaObs.SelectedDate = Convert.ToDateTime(fechaObsAnalisisTexto);
            //    }
            //    catch
            //    {

            //    }
            //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            //    {

            //        try
            //        {
            //            int idServicio = v.validaNumInt(COD);
            //            var p = db.GTSERVICIODEVREQ.Where(a => a.idClientesServicios == idServicio);
            //            foreach (var a in p)
            //            {
            //                lblDocumentos.Text += db.GTDEVOLUCIONREQPARAM.Single(b => b.idDevolucionRequisitos == a.idDevolucionRequisitos).descripcion + "<br>";
            //            }
            //        }
            //        catch
            //        {

            //        }
            //    }
            // }
        }
        protected void RadGrid1_ItemDataBound(object sender, GridItemEventArgs e)
        {
            // Verificamos que sea un NestedView (la parte que se expande)
            if (e.Item is GridNestedViewItem)
            {
                GridNestedViewItem nestedItem = (GridNestedViewItem)e.Item;
                // Obtenemos el DataRowView actual
                DataRowView row = (DataRowView)nestedItem.DataItem;

                // 1. Buscar controles dentro del NestedView
                DropDownList ddlAsignacion = (DropDownList)nestedItem.FindControl("ddlAsignacion");
                // ... (buscar el resto de labels de años/meses)

                // 2. Poblar los controles con la data del 'row'
                string COD = row["COD"].ToString();
                //lblAnio.Text = row["anio"].ToString();
                // Aquí aplicas tu lógica de sql.DevuelveMes que ya tienes...

                // 3. Selección de Dropdowns
                CargarDropdowns(ddlAsignacion); // Función para llenar los items
                CargarFormasPago((DropDownList)nestedItem.FindControl("DropDownList1"));
                cargarDatosTramite(nestedItem, row);

                // 4. Lógica de Entity Framework para Documentos

            }
        }
        void cargarDatosTramite(GridNestedViewItem nestedItem, DataRowView row)
        {
            asignarTexto(nestedItem, "txtTasaExito", row["tasaExito"]);
            asignarTexto(nestedItem, "txtValorSolicitado", row["valorSolicitado"]);
            asignarTexto(nestedItem, "txtInstitucion", row["Institucion"]);
            asignarFecha(nestedItem, "txtFecIngreso", row["fechaIngreso"]);
            asignarTexto(nestedItem, "txtTramite", row["tramiteNum"]);
            asignarTexto(nestedItem, "txtProvidencia", row["Providencia"]);
            asignarFecha(nestedItem, "RadDatePicker1", row["fechaLimite"]);
            asignarFecha(nestedItem, "RadDatePicker2", row["fechaIngresoPruebaSri"]);
            asignarTexto(nestedItem, "TextBox1", row["contestacionNum"]);
            asignarFecha(nestedItem, "RadDatePicker3", row["fechaContestacion"]);
            asignarTexto(nestedItem, "txtValorAprobado", row["valorAprobaado"]);
            asignarTexto(nestedItem, "txtValorAprobadoInt", row["valorAprobadoInt"]);
            asignarFecha(nestedItem, "txtFecAcreditacion", row["fechaAcreditacion"]);
            asignarTexto(nestedItem, "TextBox3", row["ventaRegistrada"]);
            asignarFecha(nestedItem, "RadDatePicker4", row["fechaRespuesta"]);
            asignarFecha(nestedItem, "RadDatePicker5", row["fechaIngresoTramite"]);
            asignarTexto(nestedItem, "TextBox4", row["tramiteObservaciones"]);
            asignarCheck(nestedItem, "CheckBox1", row["checkTramite"]);
            asignarCheck(nestedItem, "CheckBox2", row["checkProvidencia"]);
            asignarCheck(nestedItem, "CheckBox3", row["checkContestacion"]);
            asignarCheck(nestedItem, "CheckBox4", row["checkAcreditacion"]);

            DropDownList ddlAsignacion = (DropDownList)nestedItem.FindControl("ddlAsignacion");
            seleccionarDropDown(ddlAsignacion, row["tramiteEjecutivoCuenta"]);
            seleccionarDropDown((DropDownList)nestedItem.FindControl("DropDownList1"), row["idFormaPago"]);
        }
        void asignarTexto(GridNestedViewItem nestedItem, string controlId, object valor)
        {
            TextBox txt = (TextBox)nestedItem.FindControl(controlId);
            if (txt != null && valor != DBNull.Value)
                txt.Text = valor.ToString();
        }
        void asignarFecha(GridNestedViewItem nestedItem, string controlId, object valor)
        {
            RadDatePicker fecha = (RadDatePicker)nestedItem.FindControl(controlId);
            if (fecha != null && valor != DBNull.Value)
                fecha.SelectedDate = Convert.ToDateTime(valor);
        }
        void asignarCheck(GridNestedViewItem nestedItem, string controlId, object valor)
        {
            CheckBox check = (CheckBox)nestedItem.FindControl(controlId);
            if (check != null && valor != DBNull.Value)
                check.Checked = Convert.ToBoolean(valor);
        }
        void seleccionarDropDown(DropDownList ddl, object valor)
        {
            if (ddl == null || valor == DBNull.Value)
                return;
            try
            {
                ddl.SelectedValue = valor.ToString();
            }
            catch
            {
            }
        }
        void CargarDropdowns(DropDownList ddlAsignacion)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlAsignacion.DataTextField = "usu_nombre";
            ddlAsignacion.DataValueField = "usu_secuencial";
            ddlAsignacion.DataSource = sql.EjecutarConsulta("SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'", null);
            ddlAsignacion.DataBind();
        }
        void CargarFormasPago(DropDownList ddlFormaPago)
        {
            if (ddlFormaPago == null)
                return;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlFormaPago.DataTextField = "descripcion";
            ddlFormaPago.DataValueField = "idTipoPago";
            ddlFormaPago.DataSource = sql.EjecutarConsulta("SELECT idTipoPago, descripcion FROM TIPOPAGO ORDER BY descripcion", null);
            ddlFormaPago.DataBind();
            ddlFormaPago.Items.Insert(0, new ListItem("Seleccione forma de pago", ""));
        }

        protected void RadGrid1_ItemCommand(object source, GridCommandEventArgs e)
        {
            if (e.CommandName == "SeleccionarTramite")
            {
                SeleccionarTramite(v.validaNumInt(Convert.ToString(e.CommandArgument)));
                return;
            }

            // Verificamos que el comando sea el que definimos en el botón
            if (e.CommandName == "UpdateRow")
            {
                // 1. Obtener el ID único de la fila (COD)
                string codId = e.CommandArgument.ToString();
                // 2. Acceder al contenedor expandido (NestedView)
                GridNestedViewItem nestedItem = (GridNestedViewItem)e.Item;
                // 3. Extraer los nuevos valores de los controles
                DropDownList ddlAsignacion = (DropDownList)nestedItem.FindControl("ddlAsignacion");
                // 4. Preparar los datos para el Update
                string idAsignacion = ddlAsignacion.SelectedValue;
                string txtValorAprobado = ((TextBox)nestedItem.FindControl("txtValorAprobado")).Text;
                string txtValorAprobadoInt = ((TextBox)nestedItem.FindControl("txtValorAprobadoInt")).Text;

                DateTime? emision;
                try
                {
                    emision = ComunicacionResolucionSriService.LeerFechaEmision(texto(nestedItem, "txtResolucionEmision"));
                    if (check(nestedItem, "CheckBox3") || valorTexto(nestedItem, "txtValorAprobado") > 0)
                        ComunicacionResolucionSriService.ExigirFechaEmision(v.validaNumInt(codId), true, texto(nestedItem, "TextBox1"), emision);
                }
                catch (InvalidOperationException ex)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "fechaEmision",
                        "alert(" + HttpUtility.JavaScriptStringEncode(ex.Message, true) + ");", true);
                    return;
                }

                int tramiteId;
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities ())
                {
                    int cod = v.validaNumInt(codId);
                    Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                    Datos.GTSERVICIOS servicio = db.GTSERVICIOS.Single(a => a.idServicio == venta.idServicio);
                    Datos.GTANALISISTRAMITES tramite = db.GTANALISISTRAMITES.Where(a => a.idVenta == cod).OrderByDescending(a => a.sec).FirstOrDefault();
                    Boolean graba = false;
                    

                    if (tramite == null)
                    {
                        tramite = new Datos.GTANALISISTRAMITES();
                        graba = true;
                    }

                    guardarTramite(tramite, venta, nestedItem, ddlAsignacion);
                    decimal valorFinal = valorFinalVenta(servicio.tipoIvaRenta, tramite.valorAprobaado, tramite.valorAprobadoInt);
                    DateTime? fechaResolucion = fechaResolucionTramite(tramite);
                    if (debeActualizarVenta(servicio.tipoIvaRenta, valorFinal, fechaResolucion))
                    {
                        venta.vendido = true;
                        venta.valor = valorFinal;
                        venta.total = valorFinal;
                        venta.valorReclamo = valorFinal;
                        venta.fechaAnalisis = fechaResolucion;
                        venta.fechaObsAnalisis = fechaResolucion;
                        venta.observacionAnalisis = tramite.observaciones;
                        if (tramite.ventaRegistrada.GetValueOrDefault() == 0)
                            tramite.ventaRegistrada = valorFinal;
                    }
                    if (graba)
                        db.GTANALISISTRAMITES.Add(tramite);
                    db.SaveChanges();
                    tramiteId = tramite.sec;
                }
                int usuario;
                int.TryParse(Convert.ToString(Session["userId"]), out usuario);
                ComunicacionResolucionSriService.NotificarRegistro(tramiteId, true, usuario, emision);
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('TRÁMITE Y VENTA ACTUALIZADOS');", true);
                CargaGrid(ObtenerClienteSeleccionado());

            }
            if (e.CommandName == "Claves")
            {
                GridDataItem item = (GridDataItem)e.Item;
                int cod= v.validaNumInt(item.GetDataKeyValue("COD").ToString());
                int? idcliente = 0;
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    
                {
                    idcliente = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod).idCliente;
                }
                    
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                string consulta = "select sec, Institucion, NombreUsuario,Password from clientePassword where idCliente = " + idcliente + "";
                try
                {
                    rdgClaves.DataSource = sql.EjecutarConsulta(consulta, null).Tables[0];
                    rdgClaves.DataBind();
                }
                catch
                {

                }

                string script = "function f(){$find(\"" + RadWindow3.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
        }
        void guardarTramite(Datos.GTANALISISTRAMITES tramite, Datos.GTCLIENTESSERVICIOS venta, GridNestedViewItem nestedItem, DropDownList ddlAsignacion)
        {
            tramite.idVenta = venta.sec;
            tramite.tasaExito = valorTexto(nestedItem, "txtTasaExito");
            tramite.valorSolicitado = valorTexto(nestedItem, "txtValorSolicitado");
            tramite.Institucion = texto(nestedItem, "txtInstitucion");
            tramite.fechaIngreso = fecha(nestedItem, "txtFecIngreso");
            tramite.tramiteNum = texto(nestedItem, "txtTramite");
            tramite.Providencia = texto(nestedItem, "txtProvidencia");
            tramite.fechaLimite = fecha(nestedItem, "RadDatePicker1");
            tramite.fechaIngresoPruebaSri = fecha(nestedItem, "RadDatePicker2");
            tramite.contestacionNum = texto(nestedItem, "TextBox1");
            tramite.fechaContestacion = fecha(nestedItem, "RadDatePicker3");
            tramite.valorAprobaado = valorTexto(nestedItem, "txtValorAprobado");
            tramite.valorAprobadoInt = valorTexto(nestedItem, "txtValorAprobadoInt");
            DropDownList ddlFormaPago = (DropDownList)nestedItem.FindControl("DropDownList1");
            int idFormaPago = ddlFormaPago == null ? 0 : v.validaNumInt(ddlFormaPago.SelectedValue);
            tramite.idFormaPago = idFormaPago > 0 ? (int?)idFormaPago : null;
            tramite.fechaAcreditacion = fecha(nestedItem, "txtFecAcreditacion");
            tramite.ventaRegistrada = valorTexto(nestedItem, "TextBox3");
            tramite.ejecutivoCuenta = v.validaNumInt(ddlAsignacion.SelectedValue);
            tramite.fechaRespuesta = fecha(nestedItem, "RadDatePicker4");
            tramite.fechaIngresoTramite = fecha(nestedItem, "RadDatePicker5");
            tramite.observaciones = texto(nestedItem, "TextBox4");
            tramite.checkTramite = check(nestedItem, "CheckBox1");
            tramite.checkProvidencia = check(nestedItem, "CheckBox2");
            tramite.checkContestacion = check(nestedItem, "CheckBox3");
            tramite.checkAcreditacion = check(nestedItem, "CheckBox4");
        }
        string texto(GridNestedViewItem nestedItem, string controlId)
        {
            TextBox txt = (TextBox)nestedItem.FindControl(controlId);
            return txt == null ? "" : txt.Text.Trim();
        }
        decimal valorTexto(GridNestedViewItem nestedItem, string controlId)
        {
            return v.validaNum(texto(nestedItem, controlId));
        }
        DateTime? fecha(GridNestedViewItem nestedItem, string controlId)
        {
            RadDatePicker fecha = (RadDatePicker)nestedItem.FindControl(controlId);
            return fecha == null ? null : fecha.SelectedDate;
        }
        bool check(GridNestedViewItem nestedItem, string controlId)
        {
            CheckBox chk = (CheckBox)nestedItem.FindControl(controlId);
            return chk != null && chk.Checked;
        }
        decimal valorFinalVenta(string tipoIvaRenta, decimal? valorAprobado, decimal? valorAprobadoInt)
        {
            string tipo = (tipoIvaRenta ?? "").Trim().ToUpper();
            if (tipo == "RENTA" && valorAprobadoInt.GetValueOrDefault() > 0)
                return valorAprobadoInt.GetValueOrDefault();
            return valorAprobado.GetValueOrDefault();
        }
        DateTime? fechaResolucionTramite(Datos.GTANALISISTRAMITES tramite)
        {
            if (tramite.fechaRespuesta != null)
                return tramite.fechaRespuesta;
            if (tramite.fechaContestacion != null)
                return tramite.fechaContestacion;
            return tramite.fechaAcreditacion;
        }
        bool debeActualizarVenta(string tipoIvaRenta, decimal valorFinal, DateTime? fechaResolucion)
        {
            if (valorFinal <= 0)
                return false;
            string tipo = (tipoIvaRenta ?? "").Trim().ToUpper();
            if (tipo == "IVA")
                return fechaResolucion != null;
            if (tipo == "RENTA")
                return fechaResolucion != null;
            return fechaResolucion != null;
        }


        private int ObtenerClienteSeleccionado()
        {
            if (txtNombreC.Entries.Count == 0)
                return 0;
            return v.validaNumInt(txtNombreC.Entries[0].Value);
        }

        private void CargarResponsablesObservacion()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable usuarios = sql.EjecutarConsulta("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre", null).Tables[0];
            ddlVendedorObservacion.DataSource = usuarios;
            ddlVendedorObservacion.DataTextField = "usu_nombre";
            ddlVendedorObservacion.DataValueField = "usu_secuencial";
            ddlVendedorObservacion.DataBind();
            ddlVendedorObservacion.Items.Insert(0, new ListItem("Sin responsable", ""));
            string usuarioActual = Convert.ToString(Session["userId"]);
            if (ddlVendedorObservacion.Items.FindByValue(usuarioActual) != null)
                ddlVendedorObservacion.SelectedValue = usuarioActual;

            ScriptManager manager = ScriptManager.GetCurrent(Page);
            if (manager != null)
                manager.RegisterPostBackControl(btnExportar);
        }

        protected void ddlFiltroEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            RadGrid1.CurrentPageIndex = 0;
            CargaGrid(ObtenerClienteSeleccionado());
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            txtNombreC.Entries.Clear();
            ddlFiltroEstado.SelectedIndex = 0;
            RadGrid1.CurrentPageIndex = 0;
            CargaGrid(0);
            LimpiarGestionSeleccionada();
        }

        protected void RadGrid1_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            RadGrid1.CurrentPageIndex = e.NewPageIndex;
            CargaGrid(ObtenerClienteSeleccionado());
        }

        protected void btnExportar_Click(object sender, EventArgs e)
        {
            DataTable datos = CargaGrid(ObtenerClienteSeleccionado());
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("Proceso;Cliente;Servicio;Estado;Numero tramite;Institucion;Valor solicitado;Fecha ingreso");
            foreach (DataRow fila in datos.Rows)
            {
                csv.AppendLine(string.Join(";", new[]
                {
                    Csv(fila["PROCESO"]), Csv(fila["CLIENTE"]), Csv(fila["SERVICIO"]), Csv(fila["ESTADOFLUJO"]),
                    Csv(fila["tramiteNum"]), Csv(fila["Institucion"]), Csv(fila["valorSolicitado"]), Csv(fila["fechaIngreso"])
                }));
            }
            Response.Clear();
            Response.Buffer = true;
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.Charset = "utf-8";
            Response.AddHeader("Content-Disposition", "attachment;filename=control-tramites.csv");
            Response.Write(csv.ToString());
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private string Csv(object valor)
        {
            string texto = Convert.ToString(valor ?? string.Empty).Replace("\"", "\"\"");
            return "\"" + texto + "\"";
        }

        private void SeleccionarTramite(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.SingleOrDefault(a => a.sec == idServicio);
                if (venta == null)
                    return;
                hfServicioSeleccionado.Value = idServicio.ToString();
                lblProcesoSeleccionado.Text = "- Proceso " + Convert.ToString(venta.proceso);
                pnlGestionTramite.Visible = true;
                LimpiarObservacion();
                CargarObservaciones(idServicio);
            }
        }

        private void CargarObservaciones(int idServicio)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            SqlParameter[] parametros = { new SqlParameter("@idServicio", idServicio) };
            DataTable datos = sql.EjecutarConsulta(@"SELECT flujo.sec AS Id, ISNULL(venta.proceso,'') AS Proceso,
                ISNULL(flujo.mensajeEmisor,'') AS Observacion, ISNULL(usuario.usu_nombre,'Sin asignar') AS Vendedor,
                CONVERT(varchar(16), flujo.fechaEmisor, 103) + ' ' + CONVERT(varchar(5), flujo.fechaEmisor, 108) AS Fecha
                FROM GTFLUJOESTADO flujo
                INNER JOIN GTCLIENTESSERVICIOS venta ON venta.sec = flujo.idServicioFlujo
                LEFT JOIN Usuario usuario ON usuario.usu_secuencial = flujo.idEmisor
                WHERE flujo.idServicioFlujo = @idServicio AND ISNULL(flujo.origen,'') = 'TRAMITE' AND ISNULL(flujo.estado,'') <> 'ELIMINADO'
                ORDER BY flujo.fechaEmisor DESC, flujo.sec DESC", parametros).Tables[0];
            grdObservaciones.DataSource = datos;
            grdObservaciones.DataBind();
        }

        private void LimpiarGestionSeleccionada()
        {
            hfServicioSeleccionado.Value = string.Empty;
            pnlGestionTramite.Visible = false;
            LimpiarObservacion();
        }

        private void LimpiarObservacion()
        {
            hfObservacionSeleccionada.Value = string.Empty;
            txtObservacion.Text = string.Empty;
            string usuarioActual = Convert.ToString(Session["userId"]);
            if (ddlVendedorObservacion.Items.FindByValue(usuarioActual) != null)
                ddlVendedorObservacion.SelectedValue = usuarioActual;
        }

        protected void grdObservaciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditarObservacion")
                return;
            int idObservacion = v.validaNumInt(Convert.ToString(e.CommandArgument));
            int idServicio = v.validaNumInt(hfServicioSeleccionado.Value);
            if (idObservacion <= 0 || idServicio <= 0)
                return;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTFLUJOESTADO observacion = db.GTFLUJOESTADO.SingleOrDefault(a => a.sec == idObservacion && a.idServicioFlujo == idServicio && a.origen == "TRAMITE" && a.estado != "ELIMINADO");
                if (observacion == null)
                    return;
                hfObservacionSeleccionada.Value = observacion.sec.ToString();
                txtObservacion.Text = observacion.mensajeEmisor;
                int responsable = observacion.idReceptor.GetValueOrDefault(observacion.idEmisor.GetValueOrDefault());
                if (ddlVendedorObservacion.Items.FindByValue(responsable.ToString()) != null)
                    ddlVendedorObservacion.SelectedValue = responsable.ToString();
            }
        }

        protected void btnGuardarObservacion_Click(object sender, EventArgs e)
        {
            int idServicio = v.validaNumInt(hfServicioSeleccionado.Value);
            if (idServicio <= 0 || string.IsNullOrWhiteSpace(txtObservacion.Text))
                return;
            int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
            int responsable = v.validaNumInt(ddlVendedorObservacion.SelectedValue);
            int idObservacion = v.validaNumInt(hfObservacionSeleccionada.Value);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.SingleOrDefault(a => a.sec == idServicio);
                if (venta == null)
                    return;
                Datos.GTFLUJOESTADO observacion = idObservacion > 0 ? db.GTFLUJOESTADO.SingleOrDefault(a => a.sec == idObservacion && a.idServicioFlujo == idServicio && a.origen == "TRAMITE") : null;
                if (observacion == null)
                {
                    observacion = new Datos.GTFLUJOESTADO();
                    observacion.idServicioFlujo = idServicio;
                    observacion.idEmisor = idUsuario;
                    observacion.fechaEmisor = DateTime.Now;
                    observacion.origen = "TRAMITE";
                    observacion.estado = "ACTIVO";
                    observacion.atendido = false;
                    db.GTFLUJOESTADO.Add(observacion);
                }
                observacion.mensajeEmisor = txtObservacion.Text.Trim();
                observacion.idReceptor = responsable > 0 ? (int?)responsable : null;
                observacion.idEstadoProceso = venta.estadoProceso;
                db.SaveChanges();
            }
            LimpiarObservacion();
            CargarObservaciones(idServicio);
        }

        protected void btnEliminarObservacion_Click(object sender, EventArgs e)
        {
            int idServicio = v.validaNumInt(hfServicioSeleccionado.Value);
            int idObservacion = v.validaNumInt(hfObservacionSeleccionada.Value);
            if (idServicio <= 0 || idObservacion <= 0)
                return;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTFLUJOESTADO observacion = db.GTFLUJOESTADO.SingleOrDefault(a => a.sec == idObservacion && a.idServicioFlujo == idServicio && a.origen == "TRAMITE");
                if (observacion != null)
                {
                    observacion.estado = "ELIMINADO";
                    db.SaveChanges();
                }
            }
            LimpiarObservacion();
            CargarObservaciones(idServicio);
        }

        protected void btnLimpiarObservacion_Click(object sender, EventArgs e)
        {
            LimpiarObservacion();
        }

        void grabaFlujoEstado(int cod, int idEstadoProc, string obs, DropDownList ddlAsignacion, string idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
                Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
                Boolean graba = false;
                int idUser = (int)Session["userId"];
                int idReceptor = v.validaNumInt(ddlAsignacion.SelectedValue);
                try
                {
                    p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idEstadoProceso == idEstadoProc && a.idReceptor == idReceptor);

                }
                catch
                {
                    graba = true;
                }
                p.mensajeEmisor = obs.Trim();
                p.fechaEmisor = fecha;
                p.idEstadoProceso = idEstadoProc;
                p.idEmisor = idUser;
                p.idReceptor = v.validaNumInt(ddlAsignacion.SelectedValue);
                p.estado = "PENDIENTE";
                p.idServicioFlujo = v.validaNumInt(idServicio);
                p.atendido = false;
                if (graba == true)
                    db.GTFLUJOESTADO.Add(p);
                db.SaveChanges();
            }
        }
        protected void imgInicio_Click(object sender, ImageClickEventArgs e)
        {
            cargaTipoUsuario();
        }

        protected void lnkInicio_Click(object sender, EventArgs e)
        {
            cargaTipoUsuario();
        }
        void cargaTipoUsuario()
        {
            int idUser = (int)Session["userId"];
            int idTipoUsuario = 0;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    idTipoUsuario = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).tipoUsuario.ToString());
                }
                catch
                {

                }

            }
            //if (idTipoUsuario == 3)
            //    Response.Redirect("../Principal.aspx");
            //if (idTipoUsuario == 2)
            Response.Redirect("../Principal.aspx");
        }

        protected void txtNombreC_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            CargaGrid(0);
        }

        protected void RadTabStrip1_TabClick(object sender, RadTabStripEventArgs e)
        {

        }

        protected void ddlEstadoProc_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            int idEstadoProc = v.validaNumInt((RadGrid1.Items[idIndex].FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.estadoProceso = idEstadoProc;
                db.SaveChanges();
            }
        }

        protected void ddlAsignacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            DropDownList ddlAsignacion = (DropDownList)RadGrid1.Items[idIndex].FindControl("ddlAsignacion");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionUsuario = v.validaNumInt(ddlAsignacion.SelectedValue);
                db.SaveChanges();
            }
        }
        protected void ddlNovedades_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int cod = v.validaNumInt(RadGrid1.Items[idIndex]["COD"].Text);
            DropDownList ddlNovedades = (DropDownList)RadGrid1.Items[idIndex].FindControl("ddlNovedades");
            Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                p = db.GTCLIENTESSERVICIOS.Single(a => a.sec == cod);
                p.asignacionNovedades = v.validaNumInt(ddlNovedades.SelectedValue);
                db.SaveChanges();
            }
        }
    }
}
