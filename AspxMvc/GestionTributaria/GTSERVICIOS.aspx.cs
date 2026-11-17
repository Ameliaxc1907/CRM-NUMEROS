using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class GTSERVICIOS : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack != true)
            {
                cargaPeriodicidad();
                //cargaServicios();
                cagarVendedor();
                cargaIva();
                cargaCondiciones();
                cargaTipoServicio();
                CamposVisibles();
                tarifaVisible();
                cargaTipoPeriodo();
                cargaServicios();
                txtFechaVenta.SelectedDate = null;
                txtAnioInicio.Text = "";
                ddlMesInicio.SelectedIndex = 0;
                cargaEjecutivo();
            }
        }
        void cargaEjecutivo()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select usu_nombre, idEjecutivoCuenta from usuario,gtEjecutivoCuenta where idUsuario = usu_secuencial", null).Tables[0];
            ddlEjecutivoCuenta.DataTextField = "usu_nombre";
            ddlEjecutivoCuenta.DataValueField = "idEjecutivoCuenta";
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
                    string idServ = cbxServicios.SelectedValue;
                    chkRequisitos.DataSource = db.GTDEVOLUCIONREQPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion); //&& a.idDevReq.Contains(idServ)
                    chkRequisitos.DataTextField = "descripcion";
                    chkRequisitos.DataValueField = "idDevolucionRequisitos";
                    chkRequisitos.DataBind();
                    foreach (System.Web.UI.WebControls.ListItem requisito in chkRequisitos.Items)
                        requisito.Text = requisitoLista.ConInicialMayuscula(requisito.Text);
                }
                catch (Exception ex)
                {
                    string error = ex.Message;
                }

            }
        }
        void CamposVisibles()
        {
            if (ddlServicio.SelectedValue == "1")
            {
                Label1.Text = "Periodo";
                txtDetalle.Visible = true;
                lblDetalle.Visible = true;
                lblInstitucion.Visible = false;
                ddlInstitucion.Visible = false;
                pnlRequisitos.Visible = false;
                lblTasa.Visible = false;
                txtTasa.Visible = false;
                txtValorSolicitar.Visible = false;
            }
            if (ddlServicio.SelectedValue == "2")
            {
                Label1.Text = "Inicio del servicio";
                txtDetalle.Visible = false;
                lblDetalle.Visible = false;
                lblInstitucion.Visible = false;
                ddlInstitucion.Visible = false;
                pnlRequisitos.Visible = false;
                lblTasa.Visible = false;
                txtTasa.Visible = false;
                txtValorSolicitar.Visible = false;
            }
            if (ddlServicio.SelectedValue == "3")
            {
                lblDetalle.Visible = false;
                txtDetalle.Visible = false;
                Label1.Text = "Periodo de Análisis";
                lblInstitucion.Visible = true;
                ddlInstitucion.Visible = true;
                pnlRequisitos.Visible = true;
                lblTasa.Visible = true;
                txtTasa.Visible = true;
                txtValorSolicitar.Visible = true;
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
        void cargaServicios()//int idPeriodo
        {
            string cond = "";
            //if (cbxServicios.SelectedIndex == 0)
            //    return;
            //int idSer = v.validaNumInt(cbxServicios.SelectedValue);
            //string ivaPer = "";
            //string[] ivaP;
            if (ddlServicio.SelectedValue == "1")
                cond = " where ivaPeriodicidadG like '%" + ddlPeriodicidad.SelectedValue + "%' and general = 'true'";
            //ivaPer = db.GTSERVICIOS.Single(a => a.idServicio == idSer).ivaPeriodicidadG;
            if (ddlServicio.SelectedValue == "2")
                cond = " where ivaPeriodicidadP like '%" + ddlPeriodicidad.SelectedValue + "%' and periodico = 'true'";
            //ivaPer = db.GTSERVICIOS.Single(a => a.idServicio == idSer).ivaPeriodicidadP;
            if (ddlServicio.SelectedValue == "3")
                cond = " where ivaPeriodicidadD like '%" + ddlPeriodicidad.SelectedValue + "%' and devolucion = 'true'";
            //ivaPer = db.GTSERVICIOS.Single(a => a.idServicio == idSer).ivaPeriodicidadD;
            //try
            //{
            //    ivaP = ivaPer.Split(',');
            //}
            //catch
            //{
            //    ddlPeriodicidad.Items.Clear();
            //    return;
            //}

            //
            //for (int i = 0; i < ivaP.Count(); i++)
            //{

            //    if (i == 0)
            //    {
            //        cond = "'" + ivaP[i] + "'";
            //    }
            //    else
            //    {
            //        cond += ",'" + ivaP[i] + "'";
            //    }

            //}
            //cond = " where tipo in(" + cond + ")";

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();

                    cbxServicios.DataSource = sql.EjecutarConsulta("select * from gtServicios " + cond + "", null).Tables[0];// db.GTIVAPERIODICIDAD.Where(a => a.tipo.Contains("ivaPer")).ToList();
                    cbxServicios.DataTextField = "descripcion";
                    cbxServicios.DataValueField = "idServicio";
                    cbxServicios.DataBind();
                    //if (idPeriodo != 0)
                    //    ddlPeriodicidad.SelectedValue = idPeriodo.ToString();
                }
                catch
                {

                }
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
        }
        int cont = 0;
        void numProceso()
        {

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                lblNumProceso.Text = sql.EjecutarConsulta("select max(numproceso) from gtnumproceso where anio = " + txtAnioInicio.Text + "", null).Tables[0].Rows[0][0].ToString();
                if (v.validaNumInt(lblNumProceso.Text) == 0)
                {
                    lblNumProceso.Text = "1";
                }
                else
                {
                    lblNumProceso.Text = (v.validaNumInt(lblNumProceso.Text) + 1).ToString();
                }
            }
            catch
            {
                lblNumProceso.Text = "1";
            }
            int resultado;
            resultado = sql.EjecutarComando("insert into gtnumproceso (numproceso, anio) values (" + txtAnioInicio.Text + lblNumProceso.Text + ","+ txtAnioInicio.Text + ")", null);
            if (resultado == -1)
            {
                if (cont < 2)
                {
                    cont += 1;
                    numProceso();
                }
            }
            else
            {
                cont = 0;
            }
        }
        public void cagarVendedor()
        {

            cbxVendedor2.DataTextField = "nombre";
            cbxVendedor2.DataValueField = "sec";
            cbxVendedor2.DataSource = db.VENDEDOR.Where(a => a.estado == "S").ToList();
            cbxVendedor2.DataBind();
            cbxVendedor2.Items.Insert(0, "Ninguno");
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
                Datos.VENDEDOR ve;
                ve = db.VENDEDOR.Single(a => a.sec == c.idVendedor);
                lblVendedor.Text = ve.nombre;
                lblIdVendedor.Text = ve.sec.ToString();
            }
            catch
            {

            }
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicio.DataSource = db.GTSERVICIOTIPO.ToList();
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idTipoServicio";
                ddlServicio.DataBind();
            }
        }
        //void cargaServicios()
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {
        //        if (ddlServicio.SelectedValue == "1")
        //        {
        //            cbxServicios.DataSource = db.GTSERVICIOS.Where(a => a.general == true).ToList();
        //        }
        //        if (ddlServicio.SelectedValue == "2")
        //        {
        //            cbxServicios.DataSource = db.GTSERVICIOS.Where(a => a.periodico == true).ToList();
        //        }
        //        if (ddlServicio.SelectedValue == "3")
        //        {
        //            cbxServicios.DataSource = db.GTSERVICIOS.Where(a => a.devolucion == true).ToList();
        //        }
        //        cbxServicios.DataTextField = "descripcion";
        //        cbxServicios.DataValueField = "idServicio";
        //        cbxServicios.DataBind();
        //        cbxServicios.Items.Insert(0, "SELECCIONE SERVICIO");
        //        cbxServicios.SelectedIndex = 0;
        //        if (v.validaNumInt(lblIdServicio.Text) != 0)
        //        {
        //            try
        //            {
        //                cbxServicios.SelectedValue = lblIdServicio.Text;
        //                cargaPeriodicidad(v.validaNumInt(lblIdPeriodo.Text));
        //            }
        //            catch
        //            {
        //                ddlPeriodicidad.Items.Clear();
        //            }

        //        }
        //        else
        //        {
        //            ddlPeriodicidad.Items.Clear();
        //        }
        //    }
        //}

        protected void Button1_Click(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblIdVenta.Text) != 0)
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                // CargaGrid();
                limpiar();
                txtNombreC.Entries.Clear();
                lblIdCliente.Text = "";
            }
        }
        void grabaRequisitos(int idServicio)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("delete from GTSERVICIODEVREQ where idClientesServicios = " + idServicio + "", null);
            for (int i = 0; i < chkRequisitos.Items.Count; i++)
            {
                if (chkRequisitos.Items[i].Selected == true)
                {
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        Datos.GTSERVICIODEVREQ p = new Datos.GTSERVICIODEVREQ();
                        p.estado = true;
                        p.idClientesServicios = idServicio;
                        p.idDevolucionRequisitos = v.validaNumInt(chkRequisitos.Items[i].Value);
                        db.GTSERVICIODEVREQ.Add(p);
                        db.SaveChanges();
                    }
                }
            }
        }
        void cargaRequisitos(int idServicio)
        {
            for (int i = 0; i < chkRequisitos.Items.Count; i++)
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idRequisito = v.validaNumInt(chkRequisitos.Items[i].Value);
                    try
                    {
                        var p = db.GTSERVICIODEVREQ.Single(a => a.idClientesServicios == idServicio && a.idDevolucionRequisitos == idRequisito);
                        chkRequisitos.Items[i].Selected = true;
                    }
                    catch
                    {
                        chkRequisitos.Items[i].Selected = false;
                    }


                }
            }
        }
        void cargaServicio(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                txtFechaVenta.SelectedDate = c.FechaVenta;
                txtCotizacion.Text = c.NumCotizacion;
                lblNumProceso.Text = c.proceso;
                txtTarifa.Text = c.Tarifa.ToString();
                txtTasa.Text = c.TasaDevolucion.ToString();
                lblTotal.Text = c.total.ToString();
                txtValorSolicitar.Text = c.valor.ToString();
                lblValorIva.Text = c.iva.ToString();
                txtAnticipo.Text = c.anticipo.ToString();
                try
                {
                    ddlCondiciones.SelectedValue = c.condicionesPago;
                }
                catch
                {

                }

                txtAcuerdoPago.Text = c.acuerdoPago;

                txtAnioInicio.Text = c.anio;
                txtAnioFinal.Text = c.anioHasta;
                try
                {
                    ddlMesInicio.SelectedValue = c.mes;
                }
                catch
                {

                }
                try
                {
                    ddlMesFinal.SelectedValue = c.mesHasta;
                }
                catch
                {

                }
                try
                {
                    ddlInstitucion.SelectedValue = c.institucion;
                }
                catch
                {

                }
                if (ddlCondiciones.SelectedValue != "1")
                {
                    if (c.estadoAprobado == "APROBADO")
                        lblEstado.Text = "Aprobado";
                    else
                        lblEstado.Text = "Requiere aprobación";
                }
                else
                {
                    lblEstado.Text = "";
                }
                txtEspecificaciones.Text = c.Especificaciones;
                ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                txtObs.Text = c.observacion;
                txtFechaEntrega.SelectedDate = c.FechaEntrega;
                txtObs.Text = c.observacion;
                txtNombreC.Entries[0].Value = c.idCliente.ToString();
                txtDetalle.Text = c.Detalle;
                try
                {
                    ddlIva.SelectedValue = c.porcentajeIva.ToString();
                }
                catch
                {

                }
                try
                {
                    lblIdServicio.Text = c.idServicio.ToString();
                    tarifaVisible();
                }
                catch
                {

                }

                try
                {
                    ddlServicio.SelectedValue = c.idServicioTipo.ToString();
                    CamposVisibles();
                }
                catch
                {

                }
                try
                {
                    ddlRebaja.SelectedValue = c.rebaja;
                }
                catch
                {
                }



                txtExtra.Text = c.cargoExtra.ToString();
                try
                {
                    //cbxVendedor.SelectedValue = c.idVendedor1.ToString();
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
            cargaServicios();
            cagarParametrosCliente(idCli);
            CamposVisibles();
            tarifaVisible();
            cargaFechaDeclaracionSRI();

        }
        void CargaGrid()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo  FROM     GTCLIENTESSERVICIOS INNER JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad INNER JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio INNER JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ESTADOAPROBADO IN ('PENDIENTE','Pendiente Aprobación') order by GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();


            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo FROM     GTCLIENTESSERVICIOS INNER JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad INNER JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio INNER JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ESTADOAPROBADO = 'APROBADO' order by GTCLIENTESSERVICIOS.anio,GTCLIENTESSERVICIOS.mes", null).Tables[0];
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
            txtTarifa.Text = (v.validaNum(txtExtra.Text) + v.validaNum(txtTarifa.Text)).ToString();
            decimal valorIva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(valorIva / 100 * v.validaNum(txtTarifa.Text), 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(txtTarifa.Text) + v.validaNum(lblValorIva.Text), 2).ToString();
        }
        void calculaTasa()
        {
            decimal valorIva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(valorIva / 100 * v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100, 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100 + v.validaNum(lblValorIva.Text), 2).ToString();
            txtTarifa.Text = decimal.Round(v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100, 2).ToString();

        }
        protected void ddlIva_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            if (v.validaNum(txtTarifa.Text) > 0)
            {
                decimal valorIva = v.validaNum(ddlIva.SelectedValue);
                lblValorIva.Text = decimal.Round(valorIva / 100 * v.validaNum(txtTarifa.Text), 2).ToString();
                lblTotal.Text = decimal.Round(v.validaNum(txtTarifa.Text) + v.validaNum(lblValorIva.Text), 2).ToString();

            }
            else
            {
                calculaTasa();
            }
        }

        protected void txtValorSolicitar_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calcularValorTarifa();
            calculaTasa();
        }
        void calcularValorTarifa()
        {
            string tipoCliente;
            int idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
            int idServicio = v.validaNumInt(cbxServicios.SelectedValue);
            if (idServicio == 0)
                return;
            Datos.GTSERVICIOS s = new Datos.GTSERVICIOS();
            s = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                tipoCliente = db.CLIENTES.Single(a => a.codCliente == idCliente).tipo_cliente;
            }
            txtTasa.Text = "";
            if (v.validaNum(s.Tasa.ToString()) > 0)
            {
                txtTasa.Text = s.Tasa.ToString();
                return;
            }
            if (tipoCliente == "1")
                txtTasa.Text = "10";
            if (tipoCliente == "2")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    decimal valor = v.validaNum(txtValorSolicitar.Text);
                    var t = db.GTTARIFAS.ToList();

                    foreach (var a in t)
                    {
                        if (s.tipoIvaRenta == "IVA")
                        {
                            if (a.desde <= valor && valor <= a.hasta)
                            {
                                txtTasa.Text = a.ivaTarifa.ToString();
                                break;
                            }
                        }
                        if (s.tipoIvaRenta == "RENTA")
                        {
                            if (a.desde <= valor && valor <= a.hasta)
                            {
                                txtTasa.Text = a.rentaTarifa.ToString();
                                break;
                            }
                        }
                    }

                }
            }
        }
        protected void txtTasa_TextChanged(object sender, EventArgs e)
        {
            calculaTasa();
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Editar")
            {
                cargaServicio(v.validaNumInt(lblIdVenta.Text));
                cargaServicios();
                CamposVisibles();
                tarifaVisible();
                visiblePeriodicidad();
                if (ddlServicio.SelectedValue == "3")
                {
                    cargaRequisitos();
                    cargaRequisitos(v.validaNumInt(lblIdVenta.Text));
                }
                //string obs = (item.FindControl("txtObsAnalisis") as TextBox).Text;
                //DateTime fecha = Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
                //int idEstadoProc = v.validaNumInt((item.FindControl("ddlEstadoProc") as DropDownList).SelectedValue);
                //Datos.GTCLIENTESSERVICIOS p = new Datos.GTCLIENTESSERVICIOS();
                //p = db.GTCLIENTESSERVICIOS.Single(a => a.sec  == cod);
                //p.observacionAnalisis = obs;
                //p.fechaObsAnalisis = fecha;
                //p.estadoProceso = idEstadoProc;
            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTSERVICIOS", out mensajeBloqueo))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgBajaBloqueada", "alert('" + System.Web.HttpUtility.JavaScriptStringEncode(mensajeBloqueo) + "');", true);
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
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                return;
            }

            numProceso();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();

                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;
                c.Tarifa = v.validaNum(txtTarifa.Text);


                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();
                c.acuerdoPago = txtAcuerdoPago.Text;
                c.Especificaciones = txtEspecificaciones.Text;
                c.observacion = txtObs.Text;
                c.FechaEntrega = txtFechaEntrega.SelectedDate;
                c.observacion = txtObs.Text;
                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(cbxServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                //if (ddlRebaja.Visible == true)
                //{
                //    Boolean autorizado = true;
                //    if (ddlRebaja.SelectedValue == "SI")
                //    {
                //        c.aprobacion = "NO AUTORIZADO";
                //        lblAprobado.Text = "NO AUTORIZADO";
                //        c.estadoAprobado = "PENDIENTE";
                //    }
                //    else
                //    {
                //        for (int i = 0; i < chkRequisitos.Items.Count; i++)
                //        {
                //            if (chkRequisitos.Items[i].Selected == false)
                //            {
                //                c.aprobacion = "NO AUTORIZADO";
                //                lblAprobado.Text = "NO AUTORIZADO";
                //                c.estadoAprobado = "PENDIENTE";
                //                autorizado = false;
                //                break;
                //            }

                //        }
                //        if (autorizado == true)
                //        {
                //            if (ddlCondiciones.SelectedValue == "2" || ddlCondiciones.SelectedValue == "3")
                //            {
                //                c.aprobacion = "NO AUTORIZADO";
                //                lblAprobado.Text = "NO AUTORIZADO";
                //                c.estadoAprobado = "PENDIENTE";
                //            }
                //            else
                //            {
                //                c.estadoAprobado = "APROBADO";
                //                c.aprobacion = "AUTORIZADO";
                //                lblAprobado.Text = "AUTORIZADO";
                //            }
                //        }

                //    }

                //}
                //else
                //{
                //    if (ddlCondiciones.SelectedValue == "2" || ddlCondiciones.SelectedValue == "3")
                //    {
                //        c.aprobacion = "NO AUTORIZADO";
                //        lblAprobado.Text = "NO AUTORIZADO";
                //        c.estadoAprobado = "PENDIENTE";
                //    }
                //    else
                //    {
                //        c.estadoAprobado = "APROBADO";
                //        c.aprobacion = "AUTORIZADO";
                //        lblAprobado.Text = "AUTORIZADO";
                //    }
                //}
                c.aprobacion = "NO AUTORIZADO";
                lblAprobado.Text = "NO AUTORIZADO";
                c.estadoAprobado = "Pendiente Aprobación";
                c.estadoEliminado = "NO";
                c.rebaja = ddlRebaja.SelectedValue;
                //if (ddlServicio.SelectedValue == "1")
                //{
                //    c.Detalle = txtDetalle.Text;
                //    if (txtAnioInicio.Visible == true)
                //        c.anio = txtAnioInicio.Text;
                //    if (ddlMesInicio.Visible == true)
                //        c.mes = ddlMesInicio.SelectedValue;
                //}
                //if (ddlServicio.SelectedValue == "2")
                //{
                //    if (txtAnioInicio.Visible == true)
                //        c.anio = txtAnioInicio.Text;
                //    if (ddlMesInicio.Visible == true)
                //        c.mes = ddlMesInicio.SelectedValue;
                //    if (txtAnioFinal.Visible == true)
                //        c.anioHasta = txtAnioFinal.Text;
                //    if (ddlMesFinal.Visible == true)
                //        c.mesHasta = ddlMesFinal.SelectedValue;
                //}
                //if (ddlServicio.SelectedValue == "3")
                //{
                c.TasaDevolucion = v.validaNumInt(txtTasa.Text);
                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.institucion = ddlInstitucion.SelectedValue;
                //if (txtAnioInicio.Visible == true)
                c.anio = txtAnioInicio.Text;
                // if (ddlMesInicio.Visible == true)
                if (ddlMesInicio.SelectedIndex > 0)
                    c.mes = ddlMesInicio.SelectedValue;
                //  if (txtAnioFinal.Visible == true)
                c.anioHasta = txtAnioFinal.Text;
                //   if (ddlMesFinal.Visible == true)
                if (ddlMesFinal.SelectedIndex > 0)
                    c.mesHasta = ddlMesFinal.SelectedValue;
                //}
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicio.SelectedValue);
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                grabaRequisitos(c.sec);
                //limpiar();
                CargaGrid();
                //txtNombreC.Entries.Clear();
                //lblIdCliente.Text = "";
            }
        }

        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {
            //if (cbxServicios.SelectedIndex == 0)
            //    return;
            //if (txtNombreC.Entries.Count == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
            //    return;
            //}
            //limpiarValore();
            //tarifaVisible();
            cargaRequisitos();
            //cargaPeriodicidad(0);
        }
        void limpiarValore()
        {
            txtTasa.Text = "";
            txtValorSolicitar.Text = "";
            txtExtra.Text = "";
            txtTarifa.Text = "";
            lblValorIva.Text = "";
            lblTotal.Text = "";
        }
        void tarifaVisible()
        {
            int idServicio = v.validaNumInt(cbxServicios.SelectedValue);
            if (idServicio == 0)
            {
                //lblAnioInicio.Visible = false;
                //txtAnioInicio.Visible = false;
                //lblMesInicio.Visible = false;
                //ddlMesInicio.Visible = false;
                return;
            }

            Datos.GTSERVICIOS s = new Datos.GTSERVICIOS();
            s = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);

            //if (s.anioDesde == true)
            //{
            //    lblAnioInicio.Visible = true;
            //    txtAnioInicio.Visible = true;
            //}
            //else
            //{
            //    lblAnioInicio.Visible = false;
            //    txtAnioInicio.Visible = false;
            //}
            //if (s.mesDesde == true)
            //{
            //    lblMesInicio.Visible = true;
            //    ddlMesInicio.Visible = true;
            //}
            //else
            //{
            //    lblMesInicio.Visible = false;
            //    ddlMesInicio.Visible = false;
            //}
            //if (s.anioHasta == true)
            //{
            //    lblDesde.Visible = true;
            //    lblHasta.Visible = true;
            //    lblAnioHasta.Visible = true;
            //    txtAnioFinal.Visible = true;
            //}
            //else
            //{
            //    lblDesde.Visible = false;
            //    lblHasta.Visible = false;
            //    lblAnioHasta.Visible = false;
            //    txtAnioFinal.Visible = false;
            //}
            //if (s.mesHasta == true)
            //{

            //    lblMesHasta.Visible = true;
            //    ddlMesFinal.Visible = true;
            //}
            //else
            //{
            //    lblMesHasta.Visible = false;
            //    ddlMesFinal.Visible = false;
            //}
            calcularValorTarifa();
            if (s.tipoPago == "tasa")
            {
                //ddlPeriodicidad.Visible = true;
                //lblPeriodicidad.Visible = true;
                lblRebaja.Visible = true;
                ddlRebaja.Visible = true;
                lblPorc.Visible = true;
                lblValor.Visible = true;
                pnlRequisitos.Visible = true;
            }
            if (s.tipoPago == "tarifa")
            {
                //ddlPeriodicidad.Visible = false;
                //lblPeriodicidad.Visible = false;
                lblRebaja.Visible = false;
                ddlRebaja.Visible = false;
                lblPorc.Visible = false;
                lblValor.Visible = false;
                pnlRequisitos.Visible = false;
            }
        }

        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                //if (txtNombreC.Entries.Count == 0)
                //{
                //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                //    ddlServicio.SelectedIndex = 0;
                //    return;
                //}
                lblIdServicio.Text = "0";
                cargaServicios();
                //limpiarValore();
                CamposVisibles();
                tarifaVisible();
                cargaRequisitos();
            }
            catch
            {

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
            //if (cbxServicios.SelectedIndex == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN SERVICIO');", true);
            //    return;
            //}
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
            numProceso();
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
                c.Tarifa = v.validaNum(txtTarifa.Text);


                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();
                c.acuerdoPago = txtAcuerdoPago.Text;
                c.Especificaciones = txtEspecificaciones.Text;
                c.observacion = txtObs.Text;
                c.FechaEntrega = txtFechaEntrega.SelectedDate;
                c.observacion = txtObs.Text;
                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(cbxServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                if (ddlRebaja.Visible == true)
                {
                    Boolean autorizado = true;
                    if (ddlRebaja.SelectedValue == "SI")
                    {
                        c.aprobacion = "NO AUTORIZADO";
                        lblAprobado.Text = "NO AUTORIZADO";
                        c.estadoAprobado = "Pendiente Aprobación";
                    }
                    else
                    {
                        for (int i = 0; i < chkRequisitos.Items.Count; i++)
                        {
                            if (chkRequisitos.Items[i].Selected == false)
                            {
                                c.aprobacion = "NO AUTORIZADO";
                                lblAprobado.Text = "NO AUTORIZADO";
                                c.estadoAprobado = "Pendiente Aprobación";
                                autorizado = false;
                                break;
                            }

                        }
                        if (autorizado == true)
                        {
            if (ddlCondiciones.SelectedValue == "2")
                            {
                                c.aprobacion = "NO AUTORIZADO";
                                lblAprobado.Text = "NO AUTORIZADO";
                                c.estadoAprobado = "Pendiente Aprobación";
                            }
                            else
                            {
                                c.estadoAprobado = "APROBADO";
                                c.aprobacion = "AUTORIZADO";
                                lblAprobado.Text = "AUTORIZADO";
                            }
                        }

                    }

                }
                else
                {
            if (ddlCondiciones.SelectedValue == "2")
                    {
                        c.aprobacion = "NO AUTORIZADO";
                        lblAprobado.Text = "NO AUTORIZADO";
                        c.estadoAprobado = "Pendiente Aprobación";
                    }
                    else
                    {
                        c.estadoAprobado = "APROBADO";
                        c.aprobacion = "AUTORIZADO";
                        lblAprobado.Text = "AUTORIZADO";
                    }
                }
                c.estadoEliminado = "NO";
                c.rebaja = ddlRebaja.SelectedValue;
                if (ddlServicio.SelectedValue == "1")
                {
                    c.Detalle = txtDetalle.Text;
                    if (txtAnioInicio.Visible == true)
                        c.anio = txtAnioInicio.Text;
                    if (ddlMesInicio.Visible == true)
                        c.mes = ddlMesInicio.SelectedValue;
                }
                if (ddlServicio.SelectedValue == "2")
                {
                    if (txtAnioInicio.Visible == true)
                        c.anio = txtAnioInicio.Text;
                    if (ddlMesInicio.Visible == true)
                        c.mes = ddlMesInicio.SelectedValue;
                    if (txtAnioFinal.Visible == true)
                        c.anioHasta = txtAnioFinal.Text;
                    if (ddlMesFinal.Visible == true)
                        c.mesHasta = ddlMesFinal.SelectedValue;
                }
                if (ddlServicio.SelectedValue == "3")
                {
                    c.TasaDevolucion = v.validaNumInt(txtTasa.Text);
                    c.valor = v.validaNum(txtValorSolicitar.Text);
                    c.institucion = ddlInstitucion.SelectedValue;
                    if (txtAnioInicio.Visible == true)
                        c.anio = txtAnioInicio.Text;
                    if (ddlMesInicio.Visible == true)
                        c.mes = ddlMesInicio.SelectedValue;
                    if (txtAnioFinal.Visible == true)
                        c.anioHasta = txtAnioFinal.Text;
                    if (ddlMesFinal.Visible == true)
                        c.mesHasta = ddlMesFinal.SelectedValue;
                }
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicio.SelectedValue);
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
            lblIdPeriodo.Text = "0";
            txtFechaVenta.SelectedDate = null;
            txtCotizacion.Text = "";
            lblNumProceso.Text = "";
            txtTarifa.Text = "";
            txtTasa.Text = "";
            lblTotal.Text = "";
            txtValorSolicitar.Text = "";
            lblValorIva.Text = "";
            txtAnticipo.Text = "";
            ddlCondiciones.SelectedIndex = 0;
            txtAcuerdoPago.Text = "";
            txtEspecificaciones.Text = "";
            txtObs.Text = "";
            txtFechaEntrega.SelectedDate = null;
            txtObs.Text = "";
            txtDetalle.Text = "";
            txtExtra.Text = "";
            txtAnioInicio.Text = "";
            txtAnioFinal.Text = "";
            ddlMesInicio.SelectedIndex = 0;
            ddlMesFinal.SelectedIndex = 0;

            try
            {
                cbxServicios.SelectedIndex = 0;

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
            RadGrid1.DataSource = new string[] { };
            RadGrid1.DataBind();
            RadGrid2.DataSource = new string[] { };
            RadGrid2.DataBind();
            RadGrid3.DataSource = new string[] { };
            RadGrid3.DataBind();

        }

        protected void ddlCondiciones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblIdServicio.Text) == 0)
            {
            if (ddlCondiciones.SelectedValue == "2")
                    lblEstado.Text = "Requiere aprobación";
                else
                    lblEstado.Text = "";
            }
        }

        protected void ddlPeriodicidad_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaServicios();
            visiblePeriodicidad();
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

                    numProceso();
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
                        c.estadoAprobado = "Pendiente Aprobación";
                        c.estadoEliminado = "NO";
                        c.rebaja = c.rebaja;
                        c.Detalle = c.Detalle;
                        if (ddlPeriodicidad.SelectedValue == "1")
                        {
                            c.anio = anio.ToString();
                            c.mes = mes.ToString();
                        }
                        //if (ddlServicio.SelectedValue == "2")
                        //{
                        //    if (txtAnioInicio.Visible == true)
                        //        c.anio = txtAnioInicio.Text;
                        //    if (ddlMesInicio.Visible == true)
                        //        c.mes = ddlMesInicio.SelectedValue;
                        //    if (txtAnioFinal.Visible == true)
                        //        c.anioHasta = txtAnioFinal.Text;
                        //    if (ddlMesFinal.Visible == true)
                        //        c.mesHasta = ddlMesFinal.SelectedValue;
                        //}
                        //if (ddlServicio.SelectedValue == "3")
                        //{
                        //    c.TasaDevolucion = v.validaNumInt(txtTasa.Text);
                        //    c.valor = v.validaNum(txtValorSolicitar.Text);
                        //    c.institucion = ddlInstitucion.SelectedValue;
                        //    if (txtAnioInicio.Visible == true)
                        //        c.anio = txtAnioInicio.Text;
                        //    if (ddlMesInicio.Visible == true)
                        //        c.mes = ddlMesInicio.SelectedValue;
                        //    if (txtAnioFinal.Visible == true)
                        //        c.anioHasta = txtAnioFinal.Text;
                        //    if (ddlMesFinal.Visible == true)
                        //        c.mesHasta = ddlMesFinal.SelectedValue;
                        //}
                        c.cargoExtra = c.cargoExtra;
                        c.idServicioTipo = c.idServicioTipo;
                        int idUser = (int)Session["userId"];
                        c.idUser = idUser;
                        c.estado = "PROCESADO";
                        c.periodicidad = c.periodicidad;
                        c.idEjecutivoCuenta = c.idEjecutivoCuenta;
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
                cargaServicio(v.validaNumInt(lblIdVenta.Text));
                cargaServicios();
                CamposVisibles();
                tarifaVisible();
                visiblePeriodicidad();
                if (ddlServicio.SelectedValue == "3")
                {
                    cargaRequisitos();
                    cargaRequisitos(v.validaNumInt(lblIdVenta.Text));
                }

            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTSERVICIOS", out mensajeBloqueo))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgBajaBloqueada", "alert('" + System.Web.HttpUtility.JavaScriptStringEncode(mensajeBloqueo) + "');", true);
                    return;
                }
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


        void visiblePeriodicidad()
        {
            lblDesde.Visible = false;
            lblAnioInicio.Visible = false;
            txtAnioInicio.Visible = false;
            ddlMesInicio.Visible = false;
            lblMesInicio.Visible = false;
            lblHasta.Visible = false;
            lblAnioHasta.Visible = false;
            txtAnioFinal.Visible = false;
            lblMesHasta.Visible = false;
            ddlMesFinal.Visible = false;
            if (ddlPeriodicidad.SelectedValue == "1")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                ddlMesInicio.Visible = true;
                lblMesInicio.Visible = true;
            }
            if (ddlPeriodicidad.SelectedValue == "2")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                ddlMesInicio.Visible = true;
                lblMesInicio.Visible = true;
                lblHasta.Visible = true;
                lblAnioHasta.Visible = true;
                txtAnioFinal.Visible = true;
                lblMesHasta.Visible = true;
                ddlMesFinal.Visible = true;
            }
            if (ddlPeriodicidad.SelectedValue == "4")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                ddlMesInicio.Visible = true;
                lblMesInicio.Visible = true;
                lblHasta.Visible = true;
                lblAnioHasta.Visible = true;
                txtAnioFinal.Visible = true;
                lblMesHasta.Visible = true;
                ddlMesFinal.Visible = true;
            }
            if (ddlPeriodicidad.SelectedValue == "5")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                ddlMesInicio.Visible = true;
                lblMesInicio.Visible = true;
                lblHasta.Visible = true;
                lblAnioHasta.Visible = true;
                txtAnioFinal.Visible = true;
                lblMesHasta.Visible = true;
                ddlMesFinal.Visible = true;
            }
            if (ddlPeriodicidad.SelectedValue == "6")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                ddlMesInicio.Visible = true;
                lblMesInicio.Visible = true;
            }
            if (ddlPeriodicidad.SelectedValue == "7")
            {
                lblDesde.Visible = true;
                lblAnioInicio.Visible = true;
                txtAnioInicio.Visible = true;
                //ddlMesInicio.Visible = true;
                //lblMesInicio.Visible = true;
                //lblHasta.Visible = true;
                //lblAnioHasta.Visible = true;
                //txtAnioFinal.Visible = true;
                //lblMesHasta.Visible = true;
                //ddlMesFinal.Visible = true;
            }
        }

        protected void Button3_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                return;
            }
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
                //c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                //c.proceso = lblNumProceso.Text;
                c.Tarifa = v.validaNum(txtTarifa.Text);


                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();
                c.acuerdoPago = txtAcuerdoPago.Text;
                c.Especificaciones = txtEspecificaciones.Text;
                c.observacion = txtObs.Text;
                c.FechaEntrega = txtFechaEntrega.SelectedDate;
                c.observacion = txtObs.Text;
                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(cbxServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                //if (ddlRebaja.Visible == true)
                //{
                //    Boolean autorizado = true;
                //    if (ddlRebaja.SelectedValue == "SI")
                //    {
                //        c.aprobacion = "NO AUTORIZADO";
                //        lblAprobado.Text = "NO AUTORIZADO";
                //        c.estadoAprobado = "PENDIENTE";
                //    }
                //    else
                //    {
                //        for (int i = 0; i < chkRequisitos.Items.Count; i++)
                //        {
                //            if (chkRequisitos.Items[i].Selected == false)
                //            {
                //                c.aprobacion = "NO AUTORIZADO";
                //                lblAprobado.Text = "NO AUTORIZADO";
                //                c.estadoAprobado = "PENDIENTE";
                //                autorizado = false;
                //                break;
                //            }

                //        }
                //        if (autorizado == true)
                //        {
                //            if (ddlCondiciones.SelectedValue == "2" || ddlCondiciones.SelectedValue == "3")
                //            {
                //                c.aprobacion = "NO AUTORIZADO";
                //                lblAprobado.Text = "NO AUTORIZADO";
                //                c.estadoAprobado = "PENDIENTE";
                //            }
                //            else
                //            {
                //                c.estadoAprobado = "APROBADO";
                //                c.aprobacion = "AUTORIZADO";
                //                lblAprobado.Text = "AUTORIZADO";
                //            }
                //        }

                //    }

                //}
                //else
                //{
                //    if (ddlCondiciones.SelectedValue == "2" || ddlCondiciones.SelectedValue == "3")
                //    {
                //        c.aprobacion = "NO AUTORIZADO";
                //        lblAprobado.Text = "NO AUTORIZADO";
                //        c.estadoAprobado = "PENDIENTE";
                //    }
                //    else
                //    {
                //        c.estadoAprobado = "APROBADO";
                //        c.aprobacion = "AUTORIZADO";
                //        lblAprobado.Text = "AUTORIZADO";
                //    }
                //}
                //c.aprobacion = "NO AUTORIZADO";
                //lblAprobado.Text = "NO AUTORIZADO";
                //c.estadoAprobado = "PENDIENTE";
                //c.estadoEliminado = "NO";
                c.rebaja = ddlRebaja.SelectedValue;
                //if (ddlPeriodicidad.SelectedValue == "1")
                //{
                //    c.Detalle = txtDetalle.Text;
                //    if (txtAnioInicio.Visible == true)
                //        c.anio = txtAnioInicio.Text;
                //    if (ddlMesInicio.Visible == true)
                //        c.mes = ddlMesInicio.SelectedValue;
                //}
                //if (ddlServicio.SelectedValue == "2")
                //{
                //    if (txtAnioInicio.Visible == true)
                //        c.anio = txtAnioInicio.Text;
                //    if (ddlMesInicio.Visible == true)
                //        c.mes = ddlMesInicio.SelectedValue;
                //    if (txtAnioFinal.Visible == true)
                //        c.anioHasta = txtAnioFinal.Text;
                //    if (ddlMesFinal.Visible == true)
                //        c.mesHasta = ddlMesFinal.SelectedValue;
                //}
                //if (ddlServicio.SelectedValue == "3")
                //{
              
                c.TasaDevolucion = v.validaNumInt (Math.Truncate(v.validaNum (txtTasa.Text)).ToString());
                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.institucion = ddlInstitucion.SelectedValue;
                //  if (txtAnioInicio.Visible == true)
                c.anio = txtAnioInicio.Text;
                //  if (ddlMesInicio.Visible == true)
                if (ddlMesInicio.SelectedIndex > 0)
                    c.mes = ddlMesInicio.SelectedValue;
                //  if (txtAnioFinal.Visible == true)
                c.anioHasta = txtAnioFinal.Text;
                //   if (ddlMesFinal.Visible == true)
                if (ddlMesFinal.SelectedIndex > 0)
                    c.mesHasta = ddlMesFinal.SelectedValue;                //}
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicio.SelectedValue);
                //int idUser = (int)Session["userId"];
                //c.idUser = idUser;
                //c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                db.SaveChanges();
                grabaRequisitos(c.sec);
                //limpiar();
                CargaGrid();
                //txtNombreC.Entries.Clear();
                //lblIdCliente.Text = "";
            }
        }

        protected void nuevo_Click1(object sender, EventArgs e)
        {
            limpiar();
            txtNombreC.Entries.Clear();
        }
    }
}
