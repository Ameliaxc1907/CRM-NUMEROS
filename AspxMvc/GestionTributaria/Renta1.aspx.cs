using AspxMvc.Clases;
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
    public partial class Renta1 : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        protected AspxMvc.Controls.BorradoresDeclaracionPanel panelBorradoresDeclaracion;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                if (Session["sinId"] != null)
                {
                    if (Session["sinId"].ToString() == "")
                    {
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registre primero la información inicial del servicio solicitado');", true);
                    }
                }
                lblIdCli.Text = Session["idCliente"].ToString();
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                lblIdServicio.Text = Session["idServicio"].ToString();

                cargaActividades();
                cargaCliente(idCli);
                cargaServicio(idServicio);
                cargaDecIva();
                CalculaEdad();
                cargaInicio(idServicio);
                cargarActividadLista();
                cargaRegimen();
                if (lblAnio.Text != "")
                    validaRegimen();
                verificaActividadRenta();
            }
            panelBorradoresDeclaracion.VentaId = v.validaNumInt(lblIdServicio.Text);

            //ScriptManager.RegisterStartupScript(Page, GetType(), "mostrar", "mostrarOcultarDiv();", true);
        }
        void verificaSiEsBananero()
        {
            Label3.Visible = false;
            ddlBMP.Visible = false;
            Label4.Visible = false;
            txtCajas.Visible = false;
            for (int i = 0; i < rdgActividad.Items.Count; i++)
            {
                string id = "";
                id = rdgActividad.Items[i].Cells[3].Text;
                if (id == "Actividad Bananera")
                {
                    Label3.Visible = true;
                    ddlBMP.Visible = true;
                    Label4.Visible = true;
                    txtCajas.Visible = true;
                }
            }
        }
        void cargaRegimen()
        {
            try
            {
                ddlRegimen.DataTextField = "descripcion";
                ddlRegimen.DataValueField = "sec";
                ddlRegimen.DataSource = db.GTREGIMENPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlRegimen.DataBind();
                ddlRegimen.Items.Insert(0, "Seleccione regimen");
            }
            catch
            {

            }

        }
        void cargaActividades()
        {
            ddlActividad1.DataTextField = "descripcion";
            ddlActividad1.DataValueField = "sec";
            ddlActividad1.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.estado == true && a.tipo != "G").ToList().OrderBy(b => b.descripcion);
            ddlActividad1.DataBind();
            ddlActividad1.Items.Insert(0, "Seleccione actividad 1");
        }
        void cargaServicio(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS s = new Datos.GTCLIENTESSERVICIOS();
                s = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServicio);
                Datos.GTSERVICIOS se = new Datos.GTSERVICIOS();
                se = db.GTSERVICIOS.Single(a => a.idServicio == s.idServicio);
                lblServicio.Text = se.descripcion;
                txtAnioInicio.Text = s.anio.ToString();
            }
        }
        void cargaDecIva()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(txtAnioInicio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                bool tieneDatosIva = false;

                for (int i = 0; i < chkListaDecIva.Items.Count; i++)
                {
                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtingresos where MONTH(fechaEmision) = " + chkListaDecIva.Items[i].Value + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + anio + "", null).Tables[0];

                    if (v.validaNum(dt.Rows[0][0].ToString()) > 0)
                    {
                        chkListaDecIva.Items[i].Selected = true;
                        tieneDatosIva = true;
                    }
                    else
                    {
                        chkListaDecIva.Items[i].Selected = false;
                    }
                }

                // Si no hubo meses con ingresos en gtingresos, verificar en la fuente GTDECLARACIONIVA existente
                if (!tieneDatosIva && anio > 0 && idCli > 0)
                {
                    tieneDatosIva = db.GTDECLARACIONIVA.Any(a => a.idCliente == idCli && a.anio == anio);
                }

                if (tieneDatosIva)
                {
                    chkListaDecIva.Visible = true;
                    if (pnlIvaMensaje != null) pnlIvaMensaje.Visible = false;
                }
                else
                {
                    chkListaDecIva.Visible = false;
                    if (pnlIvaMensaje != null) pnlIvaMensaje.Visible = true;
                }
            }
        }


        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {
            if (ddlRegimen.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Seleccione Regimen');", true);
                return;
            }
            grabaRenta();
            //ddlRegimen.SelectedIndex = 0;
        }
        protected void txtNombreC_DataSourceSelect1(object sender, Telerik.Web.UI.AutoCompleteBoxDataSourceSelectEventArgs e)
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

        protected void txtNombreC_EntryAdded1(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            cargaCliente(idCli);
        }
        void cargaCliente(int idCli)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                lblNombre.Text = c.nombreRazonSocial;
                lblNombreHeader.Text = c.nombreRazonSocial;
                txt790.Text = c.prDiscapacidad.ToString();
                if (lblActividadEconomica != null)
                {
                    if (!string.IsNullOrWhiteSpace(c.actividadContribuyente))
                    {
                        lblActividadEconomica.Text = Server.HtmlEncode(c.actividadContribuyente.Trim()).Replace("\r\n", "<br/>").Replace("\n", "<br/>");
                        lblActividadEconomica.CssClass = "actividad-economica-texto";
                    }
                    else
                    {
                        lblActividadEconomica.Text = "El cliente no tiene actividad econ\u00f3mica registrada.";
                        lblActividadEconomica.CssClass = "actividad-economica-vacia";
                    }
                }
                //try
                //{
                //    ddlDiscapacidad.SelectedValue = c.discapacidad;
                //    if (ddlDiscapacidad.SelectedValue == "SI")
                //    {
                //        lblPorcDis.Visible = true;
                //        ddlRebajaDis.Visible = true;
                //        txt790.Visible = true;
                //        pnlBene.Visible = true;

                //    }
                //    else
                //    {
                //        lblPorcDis.Visible = false;
                //        ddlRebajaDis.Visible = false;
                //        txt790.Visible = false;
                //        pnlBene.Visible = false;
                //    }
                //}
                //catch
                //{

                //}

            }
        }
        protected void ddlDiscapacidad_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlDiscapacidad.SelectedValue == "SI")
            {
                lblPorcDis.Visible = true;
                ddlRebajaDis.Visible = true;
                txt790.Visible = true;
                pnlBene.Visible = true;
                ddlTerceraEdad.SelectedValue = "NO";
                ddlTerceraEdad_SelectedIndexChanged(null, null);
            }
            else
            {
                ddlRebajaDis.Visible = false;
                lblPorcDis.Visible = false;
                txt790.Visible = false;
                pnlBene.Visible = false;
            }
        }

        protected void ImageButton2_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdMovimiento.Text) == 0)
            {
                if (grabaRenta() == false)
                    return;
            }
            Datos.GTACTIVIDADRELACION c = new Datos.GTACTIVIDADRELACION();

            c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
            c.origen = "Renta";
            c.idCliente = v.validaNumInt(lblIdCli.Text);
            c.idActividad = v.validaNumInt(ddlActividad1.SelectedValue);
            db.GTACTIVIDADRELACION.Add(c);
            db.SaveChanges();
            cargarActividadLista();
            ddlActividad1.SelectedIndex = 0;
            verificaActividadRenta();
        }
        Boolean grabaRenta()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(lblIdServicio.Text);

                int anio = v.validaNumInt(txtAnioInicio.Text);
                Datos.GTINICIAL c = new Datos.GTINICIAL();
                Boolean graba = false;
                try
                {
                    c = db.GTINICIAL.Single(a => a.idServicio == idServicio && a.anio == anio);
                }
                catch
                {
                    graba = true;
                }
                c.anio = v.validaNumInt(txtAnioInicio.Text);
                c.aplicaDiscapacidad = ddlDiscapacidad.SelectedValue;
                c.aplicaTerceraEdad = ddlTerceraEdad.SelectedValue;
                c.idCli = v.validaNumInt(lblIdCli.Text);
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.porcentaje = v.validaNumInt(txt790.Text);
                //c.actividad = ddlActividad1.SelectedValue;
                //c.desdeMes = ddlMesInicio.SelectedItem.Text;
                //c.hastaMes = ddlMesFinal.SelectedItem.Text;
                c.factor = v.validaNum(txtFactor.Text);
                c.impuesto = v.validaNum(txtImpuesto.Text);
                c.interes = v.validaNum(txtInteres.Text);
                c.multa = v.validaNum(txtMulta.Text);
                c.tipo = ddlTipo.SelectedValue;
                c.desdeMesNum = v.validaNumInt(ddlMesInicio.SelectedValue);
                c.hastaMesNum = v.validaNumInt(ddlMesFinal.SelectedValue);
                c.anioAnterior = v.validaNumInt(txtAnioAnteriores.Text);
                c.aniosAnteriores = v.validaNum(txtValorAnteriores.Text);
                c.isdAnterior = v.validaNum(txtIsdAnterior.Text);
                c.anticipoPagado = v.validaNum(txtAnticipoPagado.Text);
                if (opciones.SelectedValue == "NO")
                    c.numEmp = 0;
                else
                    c.numEmp = v.validaNumInt(txtNumEmp.Text);
                c.creditoTributarioAporteP = v.validaNum(txtCreditoTributario.Text);
                c.enagenación = v.validaNum(txtEnagenación.Text);
                if (ddlBMP.Visible == true)
                    c.CertificadoBMP = ddlBMP.SelectedValue;
                if (txtCajas.Visible == true)
                    c.numCajas = v.validaNumInt(txtCajas.Text);
                if (ddlTerceraEdad.SelectedValue == "SI")
                {
                    c.actividadRebaja = v.validaNumInt(ddlRebaja.SelectedValue);

                }
                else
                {
                    c.actividadRebaja = 0;

                }
                if (ddlDiscapacidad.SelectedValue == "SI")
                {
                    c.actividadRebajaDis = v.validaNumInt(ddlRebajaDis.SelectedValue);
                    c.c784 = ddl784.SelectedItem.Text;
                    if (ddl784.SelectedValue == "Persona con discapacidad")
                    {
                        c.c785 = "";
                        c.c786 = "";
                        c.c787 = "";
                    }
                    else
                    {
                        c.c785 = txt785.Text;
                        c.c786 = ddl786.SelectedItem.Text;
                        try
                        {
                            c.c787 = txt787.SelectedDate.ToString();
                        }
                        catch
                        {

                        }
                    }




                    c.c788 = txt788.Text;
                    try
                    {
                        c.c789 = txt789.SelectedDate.ToString();
                    }
                    catch
                    {

                    }

                    c.c790 = v.validaNumInt(txt790.Text);
                }
                else
                {
                    c.c784 = "";
                    c.c785 = "";
                    c.c786 = "";
                    try
                    {
                        c.c787 = "";
                    }
                    catch
                    {

                    }

                    c.c788 = "";
                    try
                    {
                        c.c789 = "";
                    }
                    catch
                    {

                    }

                    c.c790 = 0;
                }
                if (ddlAplicaDed.SelectedValue == "SI")
                {
                    c.idenConyuge = txtNumIde.Text;
                    c.nombreConyuge = txtApel.Text;
                }
                else
                {
                    c.idenConyuge = "";
                    c.nombreConyuge = "";
                }
                try
                {
                    c.regimen = v.validaNumInt(ddlRegimen.SelectedValue);
                }
                catch
                {

                }
                if (graba == true)
                    db.GTINICIAL.Add(c);
                db.SaveChanges();
                lblIdMovimiento.Text = c.sec.ToString();
                Session["idMovimiento"] = lblIdMovimiento.Text;
                //Response.Redirect("Renta2.aspx");
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro Exitoso');", true);
            }
            return true;
        }
        void cargarActividadLista()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                if (ddlTipo.SelectedValue == "MANEJO MENSUAL")
                {
                    rdgActividad.DataSource = sql.EjecutarConsulta("select sec, (SELECT descripcion FROM GTACTIVIDADESPARAM WHERE GTACTIVIDADESPARAM.IDACTIVIDAD = GTACTIVIDADRELACION.IDACTIVIDAD) as descripcion, 'lista' as tipo from GTACTIVIDADRELACION where idMOVIMIENTO = " + v.validaNumInt(lblIdMovimiento.Text) + "" +
                        " union select top(1) GTINICIAL.sec,descripcion, 'mov' as tipo from GTINICIAL inner join GTACTIVIDADESPARAM on idActividad = actividad where idCli = " + lblIdCli.Text + "" +
                        " union select top(1) GTINICIAL.sec,descripcion, 'mov' as tipo from GTINICIAL inner join GTACTIVIDADESPARAM on idActividad = actividad2 where idCli = " + lblIdCli.Text + " order by sec desc", null).Tables[0];
                }
                else
                {
                    rdgActividad.DataSource = sql.EjecutarConsulta("select sec, (SELECT descripcion FROM GTACTIVIDADESPARAM WHERE GTACTIVIDADESPARAM.IDACTIVIDAD = GTACTIVIDADRELACION.IDACTIVIDAD) as descripcion, 'lista' as tipo from GTACTIVIDADRELACION where idMOVIMIENTO = " + v.validaNumInt(lblIdMovimiento.Text) + "" +
             " order by sec desc", null).Tables[0];

                }
                rdgActividad.DataBind();
                rdgActividad.Visible = (rdgActividad.Items.Count > 0);
                verificaSiEsBananero();

            }
            catch
            {

            }
        }
        void CalculaEdad()
        {
            int idCli = v.validaNumInt(lblIdCli.Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.CLIENTES c = db.CLIENTES.Single(a => a.codCliente == idCli);
                    Clases.sqlMetodos edad = new Clases.sqlMetodos();
                    lblEdad.Text = edad.CalcularEdad(Convert.ToDateTime(c.fechaNacimiento), DateTime.Now).ToString();
                }
                catch (Exception)
                {

                    throw;
                }
            }
            if (v.validaNumInt(lblEdad.Text) >= 65)
            {

                ddlTerceraEdad.SelectedValue = "SI";
                lblRebaja.Visible = true;
                ddlRebaja.Visible = true;
            }
            else
            {
                ddlTerceraEdad.SelectedValue = "NO";
                lblRebaja.Visible = false;
                ddlRebaja.Visible = false;

            }

        }
        void cargaInicio(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINICIAL c = new Datos.GTINICIAL();
                try
                {
                    int anio = v.validaNumInt(txtAnioInicio.Text);
                    c = db.GTINICIAL.Single(a => a.idServicio == idServicio && a.anio == anio);
                    try
                    {
                        ddlDiscapacidad.SelectedValue = c.aplicaDiscapacidad;
                        if (ddlDiscapacidad.SelectedValue == "SI")
                        {
                            lblPorcDis.Visible = true;
                            ddlRebajaDis.Visible = true;
                            txt790.Visible = true;
                            pnlBene.Visible = true;
                            ScriptManager.RegisterStartupScript(Page, GetType(), "msgbox", "mostrarOcultarDiv1();", true);
                        }
                        else
                        {
                            ddlRebajaDis.Visible = false;
                            lblPorcDis.Visible = false;
                            txt790.Visible = false;
                            pnlBene.Visible = false;
                        }
                    }
                    catch
                    {

                    }
                    ddlTerceraEdad.SelectedValue = c.aplicaTerceraEdad;
                    if (ddlTerceraEdad.SelectedValue == "SI")
                    {
                        lblRebaja.Visible = true;
                        ddlRebaja.Visible = true;

                    }
                    else
                    {
                        lblRebaja.Visible = false;
                        ddlRebaja.Visible = false;

                    }
                    //txt790.Text = c.porcentaje.ToString();
                    lblIdMovimiento.Text = c.sec.ToString();
                    //try
                    //{
                    //    ddlActividad1.SelectedValue = c.actividad;
                    //}
                    //catch
                    //{

                    //}
                    txtFactor.Text = c.factor.ToString();
                    txtImpuesto.Text = c.impuesto.ToString();
                    txtInteres.Text = c.interes.ToString();
                    txtMulta.Text = c.multa.ToString();
                    try
                    {
                        ddlTipo.SelectedValue = c.tipo;
                    }
                    catch
                    {

                    }
                    txtAnioAnteriores.Text = c.anioAnterior.ToString();
                    txtValorAnteriores.Text = c.aniosAnteriores.ToString();
                    txtIsdAnterior.Text = c.isdAnterior.ToString();
                    txtAnticipoPagado.Text = c.anticipoPagado.ToString();
                    txtNumEmp.Text = c.numEmp.ToString();
                    if (v.validaNumInt(txtNumEmp.Text) > 0)
                        opciones.SelectedValue = "SI";
                    else
                        opciones.SelectedValue = "NO";
                    txtCreditoTributario.Text = c.creditoTributarioAporteP.ToString();
                    txtEnagenación.Text = c.enagenación.ToString();
                    if (ddlBMP.Visible == true)
                        ddlBMP.SelectedValue = c.CertificadoBMP;
                    if (txtCajas.Visible == true)
                        txtCajas.Text = c.numCajas.ToString();
                    try
                    {
                        ddlRebaja.SelectedValue = c.actividadRebaja.ToString();
                    }
                    catch
                    {

                    }
                    try
                    {
                        ddlRebajaDis.SelectedValue = c.actividadRebajaDis.ToString();
                    }
                    catch
                    {
                    }
                    try
                    {
                        ddlRegimen.SelectedValue = c.regimen.ToString();
                    }
                    catch
                    {

                    }
                    try
                    {
                        if (c.c784.ToString() != "")
                            ddl784.SelectedValue = c.c784.ToString();
                    }
                    catch (Exception)
                    {

                        throw;
                    }

                    txt785.Text = c.c785;
                    ddl786.SelectedValue = c.c786;
                    try
                    {
                        txt787.SelectedDate = Convert.ToDateTime(c.c787);
                    }
                    catch
                    {

                    }

                    txt788.Text = c.c788;
                    try
                    {
                        txt789.SelectedDate = Convert.ToDateTime(c.c789);
                    }
                    catch
                    {

                    }

                    txt790.Text = c.c790.ToString();

                    cargarActividadLista();
                    txtApel.Text = c.nombreConyuge;
                    txtNumIde.Text = c.idenConyuge;
                    if (txtApel.Text.Trim() != "")
                    {
                        ddlAplicaDed.SelectedValue = "SI";
                        lblNumIden.Visible = true;
                        txtNumIde.Visible = true;
                        lblApel.Visible = true;
                        txtApel.Visible = true;
                    }
                    else
                    {
                        ddlAplicaDed.SelectedValue = "NO";
                        lblNumIden.Visible = false;
                        txtNumIde.Visible = false;
                        lblApel.Visible = false;
                        txtApel.Visible = false;
                    }
                    lblAnio.Text = c.anio.ToString();
                }
                catch
                {
                    CalculaEdad();
                }
            }
        }

        protected void rdgActividad_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int idSec = v.validaNumInt(item["sec"].Text);
            string tipo = item["tipo"].Text;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            if (tipo == "lista")
                sql.EjecutarComando("delete from GTACTIVIDADRELACION where sec = " + idSec + "", null);
            else
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Actividad pertenece a la declaración anterior, no se puede eliminar');", true);
            cargarActividadLista();
        }

        protected void ddlTerceraEdad_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTerceraEdad.SelectedValue == "SI")
            {
                lblRebaja.Visible = true;
                ddlRebaja.Visible = true;
                ddlDiscapacidad.SelectedValue = "NO";
                ddlDiscapacidad_SelectedIndexChanged(null, null);
            }
            else
            {
                lblRebaja.Visible = false;
                ddlRebaja.Visible = false;

            }
        }

        protected void DropDownList1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlAplicaDed.SelectedValue == "SI")
            {
                lblNumIden.Visible = true;
                txtNumIde.Visible = true;
                lblApel.Visible = true;
                txtApel.Visible = true;
            }
            else
            {
                lblNumIden.Visible = false;
                txtNumIde.Visible = false;
                lblApel.Visible = false;
                txtApel.Visible = false;
            }
        }

        protected void ddlTipo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTipo.SelectedValue == "MANEJO MENSUAL")
            {
                cargaDecIva();
            }
            else
            {
                chkListaDecIva.Visible = false;
                if (pnlIvaMensaje != null) pnlIvaMensaje.Visible = false;
            }
        }

        protected void ImageButton3_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdMovimiento.Text) == 0)
            {
                if (grabaRenta() == false)
                    return;
            }
            if (v.validaNumInt(txtAnioAnteriores.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Año');", true);
                return;
            }
            if (v.validaNum(txtValorAnteriores.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Valor');", true);
                return;
            }
            Datos.GTINICIALANIOSANTERIORES c = new Datos.GTINICIALANIOSANTERIORES();

            c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
            c.valor = v.validaNum(txtValorAnteriores.Text);
            c.idCli = v.validaNumInt(lblIdCli.Text);
            c.idServicio = v.validaNumInt(Session["idServicio"].ToString());
            c.anio = v.validaNumInt(txtAnioAnteriores.Text);
            db.GTINICIALANIOSANTERIORES.Add(c);
            db.SaveChanges();
            cargaAnteriores();
        }
        void cargaAnteriores()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                rdgAniosAnteriores.DataSource = sql.EjecutarConsulta("select sec,valor,anio from GTINICIALANIOSANTERIORES where idMovimiento = " + lblIdMovimiento.Text + " order by sec desc", null).Tables[0];
                rdgAniosAnteriores.DataBind();
            }
            catch
            {

            }
        }

        protected void rdgAniosAnteriores_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int idSec = v.validaNumInt(item["sec"].Text);
            string tipo = item["tipo"].Text;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("delete from GTINICIALANIOSANTERIORES where sec = " + idSec + "", null);
            cargaAnteriores();
        }

        protected void RadTabStrip1_TabClick1(object sender, RadTabStripEventArgs e)
        {
            ltrDeclaracion.Text = "";
            ltrVentas.Text = "";
            Session["idMovimiento"] = lblIdMovimiento.Text;
            if (RadTabStrip1.SelectedIndex == 0)
            {
                if (lblAnio.Text != "")
                    validaRegimen();
            }
            if (RadTabStrip1.SelectedIndex == 1)
            {
                //Session["pestaña"] = 1;
                if (lblIdMovimiento.Text == "")
                    ImageButton1_Click(null, null);
                ltrVentas.Text = @"<iframe width =""100%"" src=Renta2SinMaster.aspx?tipo=" + ddlTipo.SelectedValue + "></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 2)
            {
                //Session["pestaña"] = 2;
                if (lblIdMovimiento.Text == "")
                    ImageButton1_Click(null, null);
                ltrDeclaracion.Text = @"<iframe width =""100%"" src=DeclaracionRentaSinMaster.aspx></iframe>";

            }
            //if (RadTabStrip1.SelectedIndex == 3)
            //{
            //    if (lblIdMovimiento.Text == "")
            //        ImageButton1_Click(null, null);
            //    ltrReportes.Text = @"<iframe width =""100%"" src=ReporteIva1.aspx></iframe>";

            //}
        }

        protected void ddlRegimen_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lblAnio.Text != "")
                validaRegimen();
        }
        void validaRegimen()
        {
            lblValidaRegimenValor.Text = "";
            lblValidaRegimen.Text = "";
            sqlMetodos sql = new sqlMetodos();


            string tipoValor = sql.validaValorRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text));

            if (ddlRegimen.SelectedValue == "1")
            {
                if (sql.validaTipoRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text)) == false)
                {
                    lblValidaRegimen.Text = "Existen facturas asignadas a un régimen diferente";
                }
                if (tipoValor != "general" && tipoValor != "")
                {
                    lblValidaRegimenValor.Text = "Valor de ingresos se encuentra en el rango del regimen " + tipoValor;
                }
            }
            if (ddlRegimen.SelectedValue == "2")
            {
                if (sql.validaTipoRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text)) == false)
                {
                    lblValidaRegimen.Text = "Existen facturas asignadas a un régimen diferente";
                }
                if (tipoValor != "popular" && tipoValor != "")
                {
                    lblValidaRegimenValor.Text = "Valor de ingresos se encuentra en el rango del regimen " + tipoValor;
                }
            }
            if (ddlRegimen.SelectedValue == "3")
            {
                if (sql.validaTipoRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text)) == false)
                {
                    lblValidaRegimen.Text = "Existen facturas asignadas a un régimen diferente";
                }
                if (tipoValor != "emprendedor" && tipoValor != "")
                {
                    lblValidaRegimenValor.Text = "Valor de ingresos se encuentra en el rango del regimen " + tipoValor;
                }
            }
            if (ddlRegimen.SelectedValue == "4")
            {
                if (sql.validaTipoRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text)) == false)
                {
                    lblValidaRegimen.Text = "Existen facturas asignadas a un régimen diferente";
                }
                if (sql.validaTipoRegimen(v.validaNumInt(ddlRegimen.SelectedValue), v.validaNumInt(lblIdMovimiento.Text), lblAnio.Text, v.validaNumInt(lblIdCli.Text)) == false)
                {
                    lblValidaRegimen.Text = "Existen facturas asignadas a un régimen diferente";
                }
            }
        }
        void verificaActividadRenta()
        {
            lblMensajeTipoAct.Text = "";
            if (rdgActividad.Items.Count > 0)
            {
                try
                {
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        int idMov = v.validaNumInt(lblIdMovimiento.Text);
                        var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                        Clases.sqlMetodos sql = new Clases.sqlMetodos();
                        DataTable dt;
                        string cond = "";
                        for (int i = 0; i < rdgActividad.Items.Count; i++)
                        {
                            int idGrid = v.validaNumInt(rdgActividad.Items[i].Cells[2].Text);
                            int idActividad = v.validaNumInt(db.GTACTIVIDADRELACION.Single(a => a.sec == idGrid).idActividad.ToString());
                            cond += " and tipoFacturacion <> " + idActividad ;
                        }

                        dt = sql.EjecutarConsulta("select  * from gtingresos where year(fechaEmision) = " + Ini.anio + " and idCliente = " + lblIdCli.Text + " " + cond + "", null).Tables[0];
                        if (dt.Rows.Count > 0)
                        {
                            lblMensajeTipoAct.Text += "Existen tipos de actividades registradas en Ventas diferentes a las descritas";
                        }
                       

                        dt = sql.EjecutarConsulta("select  * from gtcompras where year(fechaEmision) = " + Ini.anio + " and idCliente = " + lblIdCli.Text + " " + cond + "", null).Tables[0];
                        if (dt.Rows.Count > 0)
                        {
                            lblMensajeTipoAct.Text += "<br>Existen tipos de actividades registradas en Compras diferentes a las descritas";
                        }
                      
                    }

                }
                catch
                {

                }
            }

        }
    }
}
