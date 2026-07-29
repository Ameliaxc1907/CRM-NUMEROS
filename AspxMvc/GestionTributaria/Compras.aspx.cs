using System;
using System.IO;
using System.Web;
using System.Collections.Generic;
using Telerik.Web.UI.Widgets;
using Telerik.Web.UI;
using AspxMvc.Clases;
using System.Xml;
using System.Xml.Linq;
using System.Web.UI.WebControls;
using System.Linq;
using System.Web.UI;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    public partial class Compras : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        string numIdent;
        void AgregarItemNumericoSiNoExiste(DropDownList combo, string valor, string texto)
        {
            if (combo.Items.FindByValue(valor) != null)
                return;

            combo.Items.Add(new ListItem(texto, valor));
            List<ListItem> items = combo.Items.Cast<ListItem>().ToList();
            combo.Items.Clear();

            foreach (ListItem item in items
                .Where(a => a.Value != "")
                .OrderBy(a => v.validaNum(a.Value)))
            {
                combo.Items.Add(item);
            }
        }
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (!IsPostBack)
            {
                if (Session["idMovimiento"] is null || Session["idMovimiento"].ToString() == "")
                {
                    Session["sinId"] = "";
                    Response.Redirect("Inicio.aspx");
                    return;
                }
                lblIdCli.Text = Session["idCliente"].ToString();
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                lblIdServicio.Text = Session["idServicio"].ToString();
                lblIdMovimiento.Text = Session["idMovimiento"].ToString();

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMovi = v.validaNumInt(lblIdMovimiento.Text);
                    Datos.GTINICIAL ini = new Datos.GTINICIAL();
                    ini = db.GTINICIAL.Single(a => a.sec == idMovi);

                }
                focos();
                focoNC();
                cargaTarifa();
                cargaCasillas();
                cargaTipoFac();
                cargaCliente(idCli);
                ConfigArchivos();
                cargaInformacion();
                cargaTarifaNC();
                cargaCasillasNC();
                cargaInformacionNC();
            }
        }
        void focos()
        {
            ddlTipoFac.Attributes.Add("onkeydown",
        "if(event.which || event.keyCode)" +
        "{if ((event.which == 13) || (event.keyCode == 13)) " +
        "{document.getElementById('" + txtSerie.ClientID +
        "').focus();return false;}} else {return true}; ");
            txtSerie.Attributes.Add("onkeydown",
       "if(event.which || event.keyCode)" +
       "{if ((event.which == 13) || (event.keyCode == 13)) " +
       "{document.getElementById('" + txtNumFac.ClientID +
       "').focus();return false;}} else {return true}; ");
            txtNumFac.Attributes.Add("onkeydown",
     "if(event.which || event.keyCode)" +
     "{if ((event.which == 13) || (event.keyCode == 13)) " +
     "{document.getElementById('" + txtFechaEmi0.ClientID +
     "').focus();return false;}} else {return true}; ");
            txtFechaEmi0.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRuc.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRuc.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRazonSocial.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRazonSocial.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtConcepto.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtConcepto.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlCasilla.ClientID +
"').focus();return false;}} else {return true}; ");
            lstConcepto.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlCasilla.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlCasilla.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlTarifa.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlTarifa.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtBase.ClientID +
"').focus();return false;}} else {return true}; ");
            txtBase.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtIva.ClientID +
"').focus();return false;}} else {return true}; ");
            txtIva.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + btnGrabarFac.ClientID +
"').focus();return false;}} else {return true}; ");
          
        }
        void focoNC()
        {
            txtSerieNC.Attributes.Add("onkeydown",
       "if(event.which || event.keyCode)" +
       "{if ((event.which == 13) || (event.keyCode == 13)) " +
       "{document.getElementById('" + txtNumFacNC.ClientID +
       "').focus();return false;}} else {return true}; ");
            txtNumFacNC.Attributes.Add("onkeydown",
     "if(event.which || event.keyCode)" +
     "{if ((event.which == 13) || (event.keyCode == 13)) " +
     "{document.getElementById('" + txtFechaNC.ClientID +
     "').focus();return false;}} else {return true}; ");
            txtFechaNC.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtNumIdenNC.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtNumIdenNC.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRazonNC.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRazonNC.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtConceptoNC.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtConceptoNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSerieFacNC.ClientID +
"').focus();return false;}} else {return true}; ");
            lstConcepto.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSerieFacNC.ClientID +
"').focus();return false;}} else {return true}; ");
            txtSerieFacNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtNumFacNC.ClientID +
"').focus();return false;}} else {return true}; ");
            txtNumFacNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlCasillaNC.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlCasillaNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlTarifaNC.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlTarifaNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtBaseNC.ClientID +
"').focus();return false;}} else {return true}; ");
            txtBaseNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtIvaNC.ClientID +
"').focus();return false;}} else {return true}; ");
            txtIvaNC.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + btnGranaNC.ClientID +
"').focus();return false;}} else {return true}; ");
        }
        void ConfigArchivos()
        {
            string[] url = new string[] { "/GestionTributaria/archivosXml/" + Session["userName"].ToString() };
            string path = Server.MapPath("archivosXml/" + Session["userName"].ToString());
            if (Directory.Exists(path) == false)
            {
                Directory.CreateDirectory(path);
            }


            RadFileExplorer1.InitialPath = Page.ResolveUrl("/GestionTributaria/archivosXml/" + Session["userName"].ToString());
            RadFileExplorer1.Configuration.ViewPaths = url;
            RadFileExplorer1.Configuration.UploadPaths = url;
            RadFileExplorer1.Configuration.DeletePaths = url;
            RadFileExplorer1.AllowPaging = true;

            RadFileExplorer2.InitialPath = Page.ResolveUrl("/GestionTributaria/archivosXml/" + Session["userName"].ToString());
            RadFileExplorer2.Configuration.ViewPaths = url;
            RadFileExplorer2.Configuration.UploadPaths = url;
            RadFileExplorer2.Configuration.DeletePaths = url;
            RadFileExplorer2.AllowPaging = true;
        }
        void cargaCliente(int idCli)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                lblNombre.Text = c.nombreRazonSocial;
            }

        }
        void cargaTipoFac()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTipoFac.DataTextField = "descripcion";
                ddlTipoFac.DataValueField = "idActividad";
                ddlTipoFac.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "C" || a.tipo == "T" || a.tipo == "I").ToList().OrderBy(a => a.descripcion);
                ddlTipoFac.DataBind();
                ddlTipoFac.Items.Insert(0, "Seleccione tipo");

                ddlTipoFac0.DataTextField = "descripcion";
                ddlTipoFac0.DataValueField = "idActividad";
                ddlTipoFac0.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "C" || a.tipo == "T" || a.tipo == "I").ToList().OrderBy(a => a.descripcion);
                ddlTipoFac0.DataBind();
                ddlTipoFac0.Items.Insert(0, "Seleccione tipo");
            }
        }
        void cargaTarifa()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTarifa.DataTextField = "descripcion";
                ddlTarifa.DataValueField = "valor";
                ddlTarifa.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                ddlTarifa.DataBind();
                AgregarItemNumericoSiNoExiste(ddlTarifa, "5", "5%");
                AgregarItemNumericoSiNoExiste(ddlTarifa, "8", "8%");
            }
        }
        void cargaCasillas()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlCasilla.DataTextField = "idCasilla";
                ddlCasilla.DataValueField = "idCasilla";
                ddlCasilla.DataSource = db.GTCASILLAS.Where(b => b.compras == true).ToList().OrderBy(a => a.idCasilla);
                ddlCasilla.DataBind();
                AgregarItemNumericoSiNoExiste(ddlCasilla, "530", "530");
                ddlCasilla.Items.Insert(0, "Seleccione casilla");
                if (ddlCasilla.SelectedIndex != 0)
                {
                    string idCasilla = ddlCasilla.SelectedValue;
                    lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                }
                else
                    lblCasilla.Text = "";
            }
        }
        protected void btnGrabarFac_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdIngreso.Text) == 0)
            {
                if (validaSerieFactura() == 1)
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Factura ya fue registrada');", true);
                    return;
                }
            }
            if (txtSerie.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie');", true);
                return;
            }
            if (txtNumFac.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº factura');", true);
                return;
            }
            if (txtFechaEmi0.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisión');", true);
                return;
            }
            if (txtRuc.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº de identificación');", true);
                return;
            }
            grabarRegistro("registro");
            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", true);
            cargaInformacion();
            limpiar();
            lblErrores.Text = "";
            lblErroresNC.Text = "";
        }
        void cargaInformacion()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            string orderBy = "order by numDocumento";
            if (chkOrdenarRuc.Checked && chkOrdenarFecha.Checked)
            {
                orderBy = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue + ", fechaEmision " + ddlDirFecha.SelectedValue;
            }
            else if (chkOrdenarRuc.Checked)
            {
                orderBy = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue;
            }
            else if (chkOrdenarFecha.Checked)
            {
                orderBy = "order by fechaEmision " + ddlDirFecha.SelectedValue;
            }

            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
                "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento,identificacionComprador from GTCOMPRAS where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' " + orderBy, null).Tables[0];
            rdgFactura.DataSource = dt;
            rdgFactura.DataBind();
            for (int i = 0; i < rdgFactura.Items.Count; i++)
            {
                string lblIdTipoFactura = rdgFactura.Items[i]["tipoFacturacion"].Text;
                string lblIdCasilla = rdgFactura.Items[i]["casilla"].Text;
                string lblIdTarifa = rdgFactura.Items[i]["tarifa"].Text;

                Label lblCasillaGrid = (Label)rdgFactura.Items[i].FindControl("lblCasillaGrid");
                LinkButton txtconceptoGrid = (LinkButton)rdgFactura.Items[i].FindControl("txtconceptoGrid");
                DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgFactura.Items[i].FindControl("ddlTipoFacturacionGrid");

                ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");
                try
                {
                    ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura;
                }
                catch
                {

                }
                DropDownList ddlcasillaGrid = (DropDownList)rdgFactura.Items[i].FindControl("ddlcasillaGrid");
                ddlcasillaGrid.Items.Insert(0, "Seleccione casilla");
                try
                {
                    ddlcasillaGrid.SelectedValue = lblIdCasilla;
                    if (ddlcasillaGrid.SelectedIndex != 0)
                    {
                        string idCasilla = ddlcasillaGrid.SelectedValue;
                        using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            lblCasillaGrid.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                        }
                    }
                    else
                        lblCasillaGrid.Text = "";
                }
                catch
                {

                }
                if (txtconceptoGrid.Text == "Sin registros")
                {
                    rdgFactura.Items[i].BackColor = System.Drawing.Color.LightPink;
                }
                else
                {
                    if (ddlTipoFacturacionGrid.SelectedIndex == 0)
                    {
                        rdgFactura.Items[i].BackColor = System.Drawing.Color.LightBlue;
                    }
                    else
                    {
                        if (ddlcasillaGrid.SelectedIndex == 0)
                        {
                            rdgFactura.Items[i].BackColor = System.Drawing.Color.LightBlue;
                        }
                        else
                        {
                            rdgFactura.Items[i].BackColor = System.Drawing.Color.White;
                        }
                    }
                }
            }
        }
        void revisaFaltantes()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
                "serie, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from GTCOMPRAS where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
            rdgFactura.DataSource = dt;
            rdgFactura.DataBind();
            for (int i = 0; i < rdgFactura.Items.Count; i++)
            {
                int numDoc = v.validaNumInt(rdgFactura.Items[i]["numDocumento"].Text);
                Label txtSerieGrid = (Label)rdgFactura.Items[i].FindControl("txtSerieGrid");
                if (i < rdgFactura.Items.Count - 1)
                {
                    int diferencia = v.validaNumInt(rdgFactura.Items[i + 1]["numDocumento"].Text) - numDoc;
                    if (diferencia > 1)
                    {
                        for (int j = numDoc + 1; j <= numDoc + diferencia - 1; j++)
                        {
                            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                            {
                                Datos.GTCOMPRAS ing = new Datos.GTCOMPRAS();
                                ing.numDocumento = j;
                                ing.numFactura = numFac(j.ToString());
                                ing.serie = txtSerieGrid.Text;
                                ing.concepto = "Sin registros";
                                ing.estado = true;
                                ing.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                                ing.idCliente = v.validaNumInt(lblIdCli.Text);
                                ing.idServicio = v.validaNumInt(lblIdServicio.Text);
                                ing.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                                ing.anulados = false;
                                ing.tipo = "IVA";
                                db.GTCOMPRAS.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }
        public string numFac(string numFac)
        {
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            return numFac;
        }
        public int validaSerieFactura()
        {
            Datos.GTCOMPRAS f = new Datos.GTCOMPRAS();
            string numFac = txtNumFac.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string ruc = txtRuc.Text;
                    string serie = txtSerie.Text;
                    int tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                    f = db.GTCOMPRAS.Single(a => a.numFactura == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == tarifa && a.estado == true);
                    return 1;
                }
            }
            catch (Exception)
            {
                return 0;
                throw;
            }

        }
        void grabarRegistro(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTCOMPRAS c = new Datos.GTCOMPRAS();
                Boolean graba = false;
                string serie = txtSerie.Text;
                string nFac = numFac(txtNumFac.Text);
                string numId = txtRuc.Text;
                int tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTCOMPRAS.Single(a => a.serie == serie && a.numFactura == nFac && a.ruc == numId && a.tarifa == tarifa && a.estado == true);
                    c = db.GTCOMPRAS.Single(a => a.sec == idIngreso);
                    if (tipo == "xml")
                    {
                        graba = true;
                        //return;
                    }
                }
                catch
                {
                    graba = true;
                }
                if (tipo != "xml")
                {
                    if (ddlCasilla.SelectedIndex != 0)
                        c.casilla = ddlCasilla.SelectedValue;
                    else
                        c.casilla = "";
                    if (ddlTipoFac.SelectedIndex != 0)
                        c.tipoFacturacion = v.validaNumInt(ddlTipoFac.SelectedValue);

                }
                c.concepto = txtConcepto.Text;
                c.@base = v.validaNum(txtBase.Text);
                c.fechaEmision = txtFechaEmi0.SelectedDate;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.numFactura = nFac;
                c.ruc = txtRuc.Text;
                c.tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                c.valorAlIva = v.validaNum(txtIva.Text);
                c.idMovimiento = idMovimiento;
                c.razonSocial = txtRazonSocial.Text;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.serie = txtSerie.Text;
                c.numDocumento = v.validaNumInt(txtNumFac.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                c.identificacionComprador = numIdent;
                if (graba == true)
                {
                    c.tipo = "IVA";
                    c.estado = true;
                    db.GTCOMPRAS.Add(c);
                }
                db.SaveChanges();
                lblIdIngreso.Text = c.sec.ToString();
                for (int i = 0; i < lstConcepto.Items.Count; i++)
                {
                    Datos.GTCOMPRASDETALLE det = new Datos.GTCOMPRASDETALLE();
                    det.detalle = lstConcepto.Items[i].Value;
                    det.idFactura = c.sec;
                    db.GTCOMPRASDETALLE.Add(det);
                }
                db.SaveChanges();
            }
        }

        protected void ImageButton5_Click(object sender, ImageClickEventArgs e)
        {
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            sqlMetodos sql = new sqlMetodos();
            sql.eliminarArchivos(Server.MapPath("archivosXml/" + Session["userName"].ToString()));
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

        }

        protected void btnEjecutar_Click(object sender, EventArgs e)
        {
            DirectoryInfo di = new DirectoryInfo(Server.MapPath(@"archivosXml\" + Session["userName"].ToString()));

            foreach (var fi in di.GetFiles())
            {

                //leer archivo y hacerlo datatab
                cargaArchivos(fi.FullName);

            }
            string path = Server.MapPath("archivosXml/" + Session["userName"].ToString());
            DirectoryInfo directory = new DirectoryInfo(path);
            foreach (FileInfo file in directory.EnumerateFiles())
            {
                file.Delete();
            }
            cargaInformacion();
            limpiar();
        }
        public void cargaArchivos(string path)
        {
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            var listaProd = new List<DetalleFacturaCompraObj>();
            var doc = new XmlDocument();
            string fullName = path;
            try
            {
                doc.Load(fullName);
            }
            catch
            {

            }

            try
            {
                listaDetalle = cargarObjeto(doc, fullName);
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        
        public List<DetalleFacturaCompraObj> cargarObjeto(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            //DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            //string consulta = "";
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            try
            {
                var xdoc = new XmlDocument();
              
                try
                {
                    XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                    string Sxml = xmlRootNode.Item(0).InnerText;
                    if (Sxml.Contains("factura") == false)
                    {
                        lblErrores.Text += "Xml no corresponde a una factura.<br>";
                        return null;

                    }
                    xdoc.LoadXml(Sxml);
                }
                catch
                {
                    cargarObjetoFormato2(d, nombreArchivo);
                    return null;
                }
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                //txtAutorizacion.Text = NodeAut[0].InnerXml;
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtRuc.Text = rucNode.InnerText;
                //string txtRuc = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocial");
                txtRazonSocial.Text = Server.HtmlDecode(razonSocial.InnerXml);
                //string txtRazon = razonSocial.InnerXml;
                string txtNomComercial;
                try
                {
                    XmlNode nombreComercial = xdoc.SelectSingleNode("//nombreComercial");
                    txtNomComercial = nombreComercial.InnerText;
                }
                catch
                {
                    txtNomComercial = "-";
                }

                XmlNode fechaEmision = xdoc.SelectSingleNode("//fechaEmision");
                string codDocumento = "";
                try
                {
                    XmlNode codDoc = xdoc.SelectSingleNode("//codDoc");
                    codDocumento = codDoc.InnerXml;
                }
                catch
                {

                }
                try
                {
                    //txtFechaFactura.SelectedDate = Convert.ToDateTime(Convert.ToDateTime(fechaEmision.InnerXml).ToString("dd/MM/yyyy"));
                    var fechaArr = fechaEmision.InnerText.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaEmi0.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerie.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                //txtDireccion.Text = dirMatriz.InnerXml;
                string txtDir = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumFac.Text = nodeSec.InnerText;
                XmlNode numIden = xdoc.SelectSingleNode("//identificacionComprador");
                numIdent = numIden.InnerText;
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                       
                        string ruc = txtRuc.Text;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErrores.Text += "Factura Nº " + txtSerie.Text + txtNumFac.Text + " emitida por " + txtRazonSocial.Text + "  no pertenece al ruc del cliente asignado en el sistema, por lo tanto no se registró.<br>";
                            return null;
                        }
                        string serie = txtSerie.Text;
                        string numFac = txtNumFac.Text;
                        var ing = db.GTCOMPRAS.Where(a => a.serie == serie && a.numFactura == numFac && a.ruc == ruc && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErrores.Text += "Factura Nº " + txtSerie.Text + txtNumFac.Text + " emitida por " + txtRazonSocial.Text + " ya se encuantra registrada.<br>";
                            return null;
                        }
                    }
                    catch
                    {

                    }


                }


                XmlNode totalSinImpuestos = xdoc.SelectSingleNode("//totalSinImpuestos");
                //txtBase.Text = totalSinImpuestos.InnerText;
                XmlNode totalDescuento = xdoc.SelectSingleNode("//totalDescuento");
                //txtTDescuento.Text = totalDescuento.InnerText;
                XmlNode iva = xdoc.SelectSingleNode("//valor");
                //txtIva.Text = iva.InnerText;
                XmlNode importeTotal = xdoc.SelectSingleNode("//importeTotal");
                //txtVTotal.Text = importeTotal.InnerText;
                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//detalles");
                decimal sumaIVA = 0m;

                XmlNode nodeImpuestos = xdoc.SelectSingleNode("//totalConImpuestos");
                decimal baseIVA = 0m;
                int cont = 0;
                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new DetalleFacturaCompraObj();
                    det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                    det.Descripcion = Server.HtmlDecode(n["descripcion"].InnerText);
                    det.Cantidad = n["cantidad"].InnerText;
                    det.PrecioUnitario = n["precioUnitario"].InnerText;
                    det.Descuento = n["descuento"].InnerText;
                    det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                    det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                    det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                    det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                    listaDetalle.Add(det);

                    if (cont == 0)
                        txtConcepto.Text = det.Descripcion;
                    cont += 1;
                }
                lstConcepto.DataTextField = "Descripcion";
                lstConcepto.DataValueField = "Descripcion";
                lstConcepto.DataSource = listaDetalle;
                lstConcepto.DataBind();
                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8" || n["codigoPorcentaje"].InnerText.ToString() == "3610" || n["codigoPorcentaje"].InnerText.ToString() == "10")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        baseIVA = v.validaNum(n["baseImponible"].InnerText.ToString());
                        txtBase.Text = baseIVA.ToString();
                        txtIva.Text = sumaIVA.ToString();
                        if (n["codigoPorcentaje"].InnerText.ToString() == "2")
                        {
                            ddlTarifa.SelectedValue = "12";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "4")
                        {
                            ddlTarifa.SelectedValue = "15";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "5")
                        {
                            ddlTarifa.SelectedValue = "5";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "8")
                        {
                            ddlTarifa.SelectedValue = "8";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "3610")
                        {
                            ddlTarifa.SelectedValue = "20";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "10")
                        {
                            ddlTarifa.SelectedValue = "13";
                        }
                        grabarRegistro("xml");

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {
                        txtIva.Text = "0";
                        ddlTarifa.SelectedValue = "0";
                        txtBase.Text = n["baseImponible"].InnerText.ToString();
                        grabarRegistro("xml");

                    }

                }
                limpiar();

            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        public List<DetalleFacturaCompraObj> cargarObjetoFormato2(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            //DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            //string consulta = "";
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            XDocument FacturaXML = ConvertXmlDocXdoc.ToXDocument(d);
            try
            {
                var xdoc = new XmlDocument();
                try
                {

                    if (FacturaXML.ToString().Contains("factura") == false)
                    {
                        lblErrores.Text += "Xml no corresponde a una factura.<br>";
                        return null;

                    }

                }
                catch
                {
                    lblErrores.Text += "Formato Incorrecto.<br>";
                    return null;
                }
                string numeroAutorizacion = (from item in FacturaXML.Descendants("numeroAutorizacion")
                                             select item.Value).FirstOrDefault();


                txtRuc.Text = (from item in FacturaXML.Descendants("ruc")
                               select item.Value).FirstOrDefault();
                txtRazonSocial.Text = (from item in FacturaXML.Descendants("razonSocial")
                                       select item.Value).FirstOrDefault();
                string fechaEmision = (from item in FacturaXML.Descendants("fechaEmision")
                                       select item.Value).FirstOrDefault();
                string codDocumento = "";
                try
                {
                    XmlNode codDoc = xdoc.SelectSingleNode("//codDoc");
                    codDocumento = codDoc.InnerXml;
                }
                catch
                {

                }
                try
                {
                    var fechaArr = fechaEmision.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaEmi0.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                string establecimiento = (from item in FacturaXML.Descendants("estab")
                                          select item.Value).FirstOrDefault();
                string puntoEmision = (from item in FacturaXML.Descendants("ptoEmi")
                                       select item.Value).FirstOrDefault();
                txtSerie.Text = establecimiento + puntoEmision;
                string dirMatriz = (from item in FacturaXML.Descendants("dirMatriz")
                                    select item.Value).FirstOrDefault();
                string txtDir = dirMatriz;
                string nodeSec = (from item in FacturaXML.Descendants("secuencial")
                                  select item.Value).FirstOrDefault();
                txtNumFac.Text = nodeSec;
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                         numIdent = (from item in FacturaXML.Descendants("identificacionComprador")
                                           select item.Value).FirstOrDefault();
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {

                            lblErrores.Text += "Factura Nº " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
                            return null;
                        }
                        string serie = txtSerie.Text;
                        string numFac = txtNumFac.Text;
                        var ing = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFac && a.idCliente == idCli && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErrores.Text += "Factura Nº " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " ya se encuantra registrada.<br>";
                            return null;
                        }
                    }
                    catch
                    {

                    }


                }
                string identificacionComprador = (from item in FacturaXML.Descendants("identificacionComprador")
                                                  select item.Value).FirstOrDefault();
                string totalSinImpuestos = (from item in FacturaXML.Descendants("totalSinImpuestos")
                                            select item.Value).FirstOrDefault();
                string totalDescuento = (from item in FacturaXML.Descendants("totalDescuento")
                                         select item.Value).FirstOrDefault();
                string iva = (from item in FacturaXML.Descendants("valor")
                              select item.Value).FirstOrDefault();
                string importeTotal = (from item in FacturaXML.Descendants("importeTotal")
                                       select item.Value).FirstOrDefault();
                //string nodeInfoDetalles = (from item in FacturaXML.Descendants("detalles")
                //                                  select item.Value).FirstOrDefault();
                decimal sumaIVA = 0m;
                //string nodeImpuestos = (from item in FacturaXML.Descendants("totalConImpuestos")
                //                           select item.Value).FirstOrDefault();
                decimal baseIVA = 0m;
                int cont = 0;

                XmlNode nodeInfoDetalles = d.SelectSingleNode("//detalles");
                string consulta = "";
                DataTable dt;
                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new DetalleFacturaCompraObj();
                    det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                    det.Descripcion = Server.HtmlDecode(n["descripcion"].InnerText);
                    det.Cantidad = n["cantidad"].InnerText;
                    det.PrecioUnitario = n["precioUnitario"].InnerText;
                    det.Descuento = n["descuento"].InnerText;
                    det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                    det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                    det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                    det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                    listaDetalle.Add(det);

                    if (cont == 0)
                        txtConcepto.Text = det.Descripcion;
                    cont += 1;
                }
                lstConcepto.DataTextField = "Descripcion";
                lstConcepto.DataValueField = "Descripcion";
                lstConcepto.DataSource = listaDetalle;
                lstConcepto.DataBind();
                XmlNode nodeImpuestos = d.SelectSingleNode("//totalConImpuestos");
                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        baseIVA = v.validaNum(n["baseImponible"].InnerText.ToString());
                        txtBase.Text = baseIVA.ToString();
                        txtIva.Text = sumaIVA.ToString();
                        if (n["codigoPorcentaje"].InnerText.ToString() == "2")
                        {
                            ddlTarifa.SelectedValue = "12";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "4")
                        {
                            ddlTarifa.SelectedValue = "15";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "5")
                        {
                            ddlTarifa.SelectedValue = "5";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "8")
                        {
                            ddlTarifa.SelectedValue = "8";
                        }
                        grabarRegistro("xml");

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {
                        txtIva.Text = "0";
                        ddlTarifa.SelectedValue = "0";
                        txtBase.Text = n["baseImponible"].InnerText.ToString();
                        grabarRegistro("xml");

                    }

                }
                limpiar();
            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        void limpiar()
        {
           
            txtBase.Text = "";
            txtBaseNC.Text = "";         
            txtConcepto.Text = "";
            txtConceptoAct.Text = "";
            txtConceptoNC.Text = "";           
            txtNumFac.Text = "";
            txtNumFacNC.Text = "";
            txtNumIdenNC.Text = "";         
            txtIva.Text = "";          
            lblIdIngreso.Text = "";
            txtRazonSocial.Text = "";
            txtRazonNC.Text = "";          
            txtSerie.Text = "";
            txtSerieFacNC.Text = "";        
           txtFechaEmi0.SelectedDate = null;
            txtFechaNC.SelectedDate = null;
            txtRuc.Text = "";
            txtNumIdenNC.Text = "";
           txtNumNC.Text = "";
            txtIvaNC.Text = "";           
            lstConcepto.Items.Clear();
            lstConceptoAct.Items.Clear();
            lstConceptoNC.Items.Clear();
            ddlCasilla.SelectedIndex = 0;
            txtSerieNC.Text = "";
            lblVerificaFac.Text = "";
            lblMensajeTipoAct.Text = "";
            lblValidaFecha .Text ="";
            lblCasilla.Text = "";
            lblCasillaNC.Text = "";
        
        }
        protected void ddlTipoFacturacionGrid_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlTipoFacturacionGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgFactura.Items[idIndex]["sec"].Text);
            DropDownList ddlcasillaGrid = (DropDownList)rdgFactura.Items[idIndex].FindControl("ddlcasillaGrid");

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idActividad = v.validaNumInt(ddlTipoFacturacionGrid.SelectedValue);
                Datos.GTCOMPRAS ing = new Datos.GTCOMPRAS();
                ing = db.GTCOMPRAS.Single(a => a.sec == id);
                ing.tipoFacturacion = idActividad;
                db.SaveChanges();
            }
            if (ddlcasillaGrid.SelectedIndex != 0 && ddlTipoFacturacionGrid.SelectedIndex != 0)
            {
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
        }
        protected void ddlcasillaGrid_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgFactura.Items[idIndex]["sec"].Text);
            DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgFactura.Items[idIndex].FindControl("ddlTipoFacturacionGrid");
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Label lblCasillaGrid = (Label)rdgFactura.Items[idIndex].FindControl("lblCasillaGrid");
                string idCasilla = ddlcasillaGrid.SelectedValue;
                try
                {
                    lblCasillaGrid.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                }
                catch
                {
                    lblCasillaGrid.Text = "";
                }
                Datos.GTCOMPRAS ing = new Datos.GTCOMPRAS();
                ing = db.GTCOMPRAS.Single(a => a.sec == id);
                if (ddlcasillaGrid.SelectedIndex != 0)
                {
                    ing.casilla = idCasilla;
                }
                else
                    ing.casilla = "";
                db.SaveChanges();
            }
            if (ddlcasillaGrid.SelectedIndex != 0 && ddlTipoFacturacionGrid.SelectedIndex != 0)
            {
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
        }
        protected void rdgFactura_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if(e.CommandName == "Sort")
            {
                return;
            }
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            lblIdIngreso.Text = item["sec"].Text;
            int idSec = v.validaNumInt(lblIdIngreso.Text);
            if (e.CommandName == "concepto")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    lstConceptoAct.DataValueField = "detalle";
                    lstConceptoAct.DataTextField = "detalle";
                    lstConceptoAct.DataSource = db.GTCOMPRASDETALLE.Where(a => a.idFactura == idSec).ToList().OrderBy(b => b.detalle);
                    lstConceptoAct.DataBind();
                }
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update GTCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                cargaInformacion();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoFac.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGrid")).SelectedValue;
                try
                {
                    ddlCasilla.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlcasillaGrid")).SelectedValue;
                    lblCasilla.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("lblCasillaGrid")).Text);
                }
                catch
                {


                }

                ddlTarifa.SelectedValue = item["tarifa"].Text;
                txtSerie.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtSerieGrid")).Text);
                txtNumFac.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtnumFacturaGrid")).Text);
                try
                {
                    txtFechaEmi0.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
                }
                catch
                {


                }

                txtRuc.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtRucGrid")).Text);
                txtRazonSocial.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtRazonSocialGrid")).Text);
                txtConcepto.Text = Server.HtmlDecode(((LinkButton)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtconceptoGrid")).Text);
                txtBase.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtBaseGrid")).Text);
                txtIva.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGrid")).Text);
                rdgFactura.Items[e.Item.ItemIndex].BackColor = System.Drawing.Color.White;
            }
        }
        protected void lstConceptoAct_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtConceptoAct.Text = lstConceptoAct.SelectedValue;
            string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void btnActualizar_Click2(object sender, EventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            int idFac = v.validaNumInt(lblIdIngreso.Text);
            sql.EjecutarConsulta("update GTCOMPRAS set concepto = '" + txtConceptoAct.Text + "' where sec = " + idFac + "", null);
            cargaInformacion();
        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("DeclaracionIva.aspx");
        }

        protected void RadButton1_Click(object sender, EventArgs e)
        {
            revisaFaltantes();
        }
        void cargaTarifaNC()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTarifaNC.DataTextField = "descripcion";
                ddlTarifaNC.DataValueField = "valor";
                ddlTarifaNC.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                ddlTarifaNC.DataBind();
                AgregarItemNumericoSiNoExiste(ddlTarifaNC, "5", "5%");
                AgregarItemNumericoSiNoExiste(ddlTarifaNC, "8", "8%");
            }
        }
        void cargaCasillasNC()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlCasillaNC.DataTextField = "idCasilla";
                ddlCasillaNC.DataValueField = "idCasilla";
                ddlCasillaNC.DataSource = db.GTCASILLAS.Where(b => b.notasCredCompras == true).ToList().OrderBy(a => a.idCasilla);
                ddlCasillaNC.DataBind();
                ddlCasillaNC.Items.Insert(0, "Seleccione casilla");
                if (ddlCasillaNC.SelectedIndex != 0)
                {
                    string idCasilla = ddlCasillaNC.SelectedValue;
                    lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                }
                else
                    lblCasilla.Text = "";
            }
        }
        protected void ddlCasillaNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idCasilla = ddlCasillaNC.SelectedValue;
                lblCasillaNC.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
            }
        }
        protected void btnGranaNC_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdIngreso.Text) == 0)
            {
                if (validaSerieNC() == 1)
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Nota de Crédito ya fue registrada');", true);
                    return;
                }
            }
            if (txtSerieNC.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie NC');", true);
                return;
            }
            if (txtNumFacNC.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº NC');", true);
                return;
            }
            if (txtFechaNC.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisión NC');", true);
                return;
            }
            if (txtNumIdenNC.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº de identificación NC');", true);
                return;
            }
            grabarRegistroNC("registro");
            ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", true);
            cargaInformacionNC();
            limpiar();
            lblErrores.Text = "";
            lblErroresNC.Text = "";
        }
        void validaExisteFac()
        {
            if (txtSerieFacNC.Text.Trim() != "" && txtNumFacNC.Text.Trim() != "" && txtNumIdenNC.Text != "")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string serie = txtSerieFacNC.Text;
                    string numFactura = numFac(txtNumFacNC.Text);
                    string numIden = txtNumIdenNC.Text;
                    var facExiste = db.GTCOMPRAS.Where(a => a.serie == serie && a.numFactura == numFactura && a.ruc == numIden);
                    if (facExiste.Count() > 0)
                    {
                        foreach (var a in facExiste)
                        {
                            try
                            {
                                string casilla = db.GTCASILLAS.Single(b => b.idCasilla == a.casilla).casillaAsociada;
                                ddlCasillaNC.SelectedValue = casilla;
                                txtRazonNC.Text = a.razonSocial;
                                lblVerificaFac.Text = "";
                                break;
                            }
                            catch
                            {

                                break;
                            }

                        }
                    }
                    else
                    {
                        lblVerificaFac.Text = "<br>Factura no está registrada";
                        ddlCasillaNC.SelectedIndex = 0;
                    }

                }
            }
        }
        void cargaInformacionNC()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente,tipoFacturacion," +
                "serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                " valorIva, numDocumento,numfactura,serieFac from GTNOTASCREDITOCOMPRAS where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
            rdgNC.DataSource = dt;
            rdgNC.DataBind();
            for (int i = 0; i < rdgNC.Items.Count; i++)
            {

                string lblIdCasilla = rdgNC.Items[i]["casilla"].Text;
                string lblIdTarifa = rdgNC.Items[i]["tarifa"].Text;
                Label lblCasillaGrid = (Label)rdgNC.Items[i].FindControl("lblCasillaGridNC");
                LinkButton txtconceptoGrid = (LinkButton)rdgNC.Items[i].FindControl("txtconceptoGridNC");

                DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgNC.Items[i].FindControl("ddlTipoFacturacionGrid");
                string lblIdTipoFactura = rdgNC.Items[i]["tipoFacturacion"].Text;
                ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");
                try
                {
                    ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura;
                }
                catch
                {

                }

                DropDownList ddlcasillaGrid = (DropDownList)rdgNC.Items[i].FindControl("ddlcasillaGridNC");
                ddlcasillaGrid.Items.Insert(0, "Seleccione casilla");
                try
                {
                    ddlcasillaGrid.SelectedValue = lblIdCasilla;
                    if (ddlcasillaGrid.SelectedIndex != 0)
                    {
                        string idCasilla = ddlcasillaGrid.SelectedValue;
                        using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            lblCasillaGrid.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                        }
                    }
                    else
                        lblCasillaGrid.Text = "";
                }
                catch
                {

                }
                if (txtconceptoGrid.Text == "Sin registros")
                {
                    rdgNC.Items[i].BackColor = System.Drawing.Color.LightPink;
                }


                if (ddlcasillaGrid.SelectedIndex == 0)
                {
                    rdgNC.Items[i].BackColor = System.Drawing.Color.LightBlue;
                }
                else
                {
                    rdgNC.Items[i].BackColor = System.Drawing.Color.White;
                }


            }
        }
        void grabarRegistroNC(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTNOTASCREDITOCOMPRAS c = new Datos.GTNOTASCREDITOCOMPRAS();
                Boolean graba = false;
                string serie = txtSerieNC.Text;
                string nNC = numFac(txtNumNC.Text);
                string numId = txtNumIdenNC.Text;
                int tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTNOTASCREDITOCOMPRAS.Single(a => a.serie == serie && a.numNotaCred == nNC && a.ruc == numId && a.tarifa == tarifa && a.estado == true);
                    c = db.GTNOTASCREDITOCOMPRAS.Single(a => a.sec == idIngreso);
                    if (tipo == "xml")
                    {
                        graba = true;
                    }
                }
                catch
                {
                    graba = true;
                }
                if (tipo != "xml")
                {
                    if (ddlCasillaNC.SelectedIndex != 0)
                        c.casilla = ddlCasillaNC.SelectedValue;
                    else
                        c.casilla = "";
                }
                if (ddlTipoFac0.SelectedIndex != 0)
                    c.tipoFacturacion = v.validaNumInt(ddlTipoFac0.SelectedValue);
                c.concepto = txtConceptoNC.Text;
                c.@base = v.validaNum(txtBaseNC.Text);
                c.fechaEmision = txtFechaNC.SelectedDate;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.numNotaCred = nNC;
                c.ruc = txtNumIdenNC.Text;
                c.tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
                c.valorIva = v.validaNum(txtIvaNC.Text);
                c.idMovimiento = idMovimiento;
                c.razonSocial = txtRazonNC.Text;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.serie = txtSerieNC.Text;
                c.numFactura = numFac(txtNumFacNC.Text);
                c.serieFac = txtSerieFacNC.Text;
                c.numDocumento = v.validaNumInt(txtNumNC.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                if (graba == true)
                {
                    c.estado = true;
                    db.GTNOTASCREDITOCOMPRAS.Add(c);
                }
                db.SaveChanges();
                for (int i = 0; i < lstConceptoNC.Items.Count; i++)
                {
                    Datos.GTNOTASCREDITOCOMPRASDETALLES det = new Datos.GTNOTASCREDITOCOMPRASDETALLES();
                    det.detalle = lstConceptoNC.Items[i].Value;
                    det.idNC = c.sec;
                    db.GTNOTASCREDITOCOMPRASDETALLES.Add(det);
                }
                db.SaveChanges();
            }
        }
        public int validaSerieNC()
        {
            Datos.GTNOTASCREDITOCOMPRAS f = new Datos.GTNOTASCREDITOCOMPRAS();
            string numFac = txtNumNC.Text;
            int cont = numFac.Length;
            if (numFac.Length < 9)
            {
                for (int i = 0; i < 9 - cont; i++)
                {
                    numFac = "0" + numFac;
                }
            }
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string ruc = txtNumIdenNC.Text;
                    string serie = txtSerieNC.Text;
                    int tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
                    f = db.GTNOTASCREDITOCOMPRAS.Single(a => a.numNotaCred == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == tarifa && a.estado == true);
                    return 1;
                }
            }
            catch (Exception)
            {
                return 0;
                throw;
            }

        }
        protected void rdgNC_ItemCommand(object sender, GridCommandEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            lblIdIngreso.Text = item["sec"].Text;
            int idSec = v.validaNumInt(lblIdIngreso.Text);
            if (e.CommandName == "concepto")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    lstConceptoAct.DataValueField = "detalle";
                    lstConceptoAct.DataTextField = "detalle";
                    lstConceptoAct.DataSource = db.GTNOTASCREDITOCOMPRASDETALLES.Where(a => a.idNC == idSec).ToList().OrderBy(b => b.detalle);
                    lstConceptoAct.DataBind();
                }
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update GTNOTASCREDITOCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                cargaInformacionNC();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoFac0.SelectedValue = ((DropDownList)rdgNC.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGrid")).SelectedValue;
                try
                {
                    ddlCasillaNC.SelectedValue = ((DropDownList)rdgNC.Items[e.Item.ItemIndex].FindControl("ddlcasillaGridNC")).SelectedValue;
                    lblCasillaNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("lblCasillaGridNC")).Text);
                }
                catch
                {


                }
                try
                {
                    ddlTarifaNC.SelectedValue = item["tarifa"].Text;
                }
                catch 
                {

                }
                
                txtSerieNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtSerieGridNC")).Text);
                txtNumNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtnumCredGridNC")).Text);

                txtSerieFacNC.Text = Server.HtmlDecode(item["serieFac"].Text);
                txtNumFacNC.Text = Server.HtmlDecode(item["numFactura"].Text);
                try
                {
                    txtFechaNC.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
                }
                catch
                {


                }

                txtNumIdenNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtRucGridNC")).Text);
                txtRazonNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtRazonSocialGridNC")).Text);
                txtConceptoNC.Text = Server.HtmlDecode(((LinkButton)rdgNC.Items[e.Item.ItemIndex].FindControl("txtconceptoGridNC")).Text);
                txtBaseNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtBaseGridNC")).Text);
                txtIvaNC.Text = Server.HtmlDecode(((Label)rdgNC.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGridNC")).Text);
                rdgNC.Items[e.Item.ItemIndex].BackColor = System.Drawing.Color.White;
            }
        }
        protected void ddlTarifaNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIvaNC();
        }
        void calculoIvaNC()
        {
            txtIvaNC.Text = decimal.Round((v.validaNum(txtBaseNC.Text) * v.validaNum(ddlTarifaNC.SelectedValue) / 100), 2).ToString();
        }
        protected void txtBaseNC_TextChanged(object sender, EventArgs e)
        {
            calculoIvaNC();
        }
        protected void ddlcasillaGridNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;

            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgNC.Items[idIndex]["sec"].Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Label lblCasillaGrid = (Label)rdgNC.Items[idIndex].FindControl("lblCasillaGridNC");
                string idCasilla = ddlcasillaGrid.SelectedValue;
                try
                {
                    lblCasillaGrid.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                }
                catch
                {
                    lblCasillaGrid.Text = "";
                }

                Datos.GTNOTASCREDITOCOMPRAS ing = new Datos.GTNOTASCREDITOCOMPRAS();
                ing = db.GTNOTASCREDITOCOMPRAS.Single(a => a.sec == id);
                if (ddlcasillaGrid.SelectedIndex != 0)
                {
                    ing.casilla = idCasilla;
                }
                else
                    ing.casilla = "";
                db.SaveChanges();
            }
            if (ddlcasillaGrid.SelectedIndex != 0)
            {
                rdgNC.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
            else
                rdgNC.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }
        protected void txtNumFacNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
        }

        protected void txtSerieFacNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
        }
        protected void RadButton2_Click(object sender, EventArgs e)
        {
            revisaFaltantesNC();
        }
        void revisaFaltantesNC()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
                "serie,numNotaCred, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                "valorIva,numDocumento from gtNotasCreditoCompras where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
            rdgNC.DataSource = dt;
            rdgNC.DataBind();
            for (int i = 0; i < rdgNC.Items.Count; i++)
            {
                int numDoc = v.validaNumInt(rdgNC.Items[i]["numDocumento"].Text);
                Label txtSerieGrid = (Label)rdgNC.Items[i].FindControl("txtSerieGrid");
                if (i < rdgNC.Items.Count - 1)
                {
                    int diferencia = v.validaNumInt(rdgNC.Items[i + 1]["numDocumento"].Text) - numDoc;
                    if (diferencia > 1)
                    {
                        for (int j = numDoc + 1; j <= numDoc + diferencia - 1; j++)
                        {
                            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                            {
                                Datos.GTNOTASCREDITOCOMPRAS ing = new Datos.GTNOTASCREDITOCOMPRAS();
                                ing.numDocumento = j;
                                ing.numFactura = numFac(j.ToString());
                                ing.serie = txtSerieGrid.Text;
                                ing.concepto = "Sin registros";
                                ing.estado = true;
                                ing.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                                ing.idCliente = v.validaNumInt(lblIdCli.Text);
                                ing.idServicio = v.validaNumInt(lblIdServicio.Text);
                                ing.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                                db.GTNOTASCREDITOCOMPRAS.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }

        protected void txtNumIdenNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();

            if (txtRazonNC.Text.Trim() != "")
            {
                string numIden = txtNumIdenNC.Text;
                try
                {
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        txtRazonNC.Text = db.GTNOTASCREDITO.Where(a => a.ruc == numIden).Last().razonSocial;
                    }
                }
                catch (Exception ex)
                {
                    string error = ex.Message;
                }
                if (txtRazonNC.Text == "" && txtNumIdenNC.Text.Length == 13)
                {
                    Clases.DatosPersonaSri d = new DatosPersonaSri();
                    Clases.CConsultaSri r = new Clases.CConsultaSri();
                    d = r.GetRucSri(txtNumIdenNC.Text);
                    txtRazonNC.Text = d.razonSocial;
                }
            }
        }

        protected void ImageButton8_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("Ingresos.aspx");
        }

        protected void ddlTarifa_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIva();
        }
        void calculoIva()
        {
            txtIva.Text = decimal.Round((v.validaNum(txtBase.Text) * v.validaNum(ddlTarifa.SelectedValue) / 100), 2).ToString();
        }

        protected void txtBase_TextChanged(object sender, EventArgs e)
        {
            calculoIva();
        }

        protected void ddlCasilla_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idCasilla = ddlCasilla.SelectedValue;
                lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                ddlTarifa.Focus();
            }
        }

        protected void txtRuc_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
            string numIden = txtRuc.Text;
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    txtRazonSocial.Text = db.GTINGRESOS.Where(a => a.ruc == numIden).Last().razonSocial;
                }
            }
            catch
            {

            }
            if (txtRazonSocial.Text == "" && txtRuc.Text.Length == 13)
            {
                Clases.DatosPersonaSri d = new DatosPersonaSri();
                Clases.CConsultaSri r = new Clases.CConsultaSri();
                d = r.GetRucSri(txtRuc.Text);
                txtRazonSocial.Text = d.razonSocial;
            }
        }

        protected void btnEjecutarNC_Click(object sender, EventArgs e)
        {
            DirectoryInfo di = new DirectoryInfo(Server.MapPath(@"archivosXml\" + Session["userName"].ToString()));

            foreach (var fi in di.GetFiles())
            {

                //leer archivo y hacerlo datatab
                cargaArchivosNC(fi.FullName);

            }
            string path = Server.MapPath("archivosXml/" + Session["userName"].ToString());
            DirectoryInfo directory = new DirectoryInfo(path);
            foreach (FileInfo file in directory.EnumerateFiles())
            {
                file.Delete();
            }
            cargaInformacionNC();
            limpiar();
        }
        public void cargaArchivosNC(string path)
        {
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            var listaProd = new List<DetalleFacturaCompraObj>();
            var doc = new XmlDocument();
            string fullName = path;
            try
            {
                doc.Load(fullName);
            }
            catch
            {

            }

            try
            {
                listaDetalle = cargarObjetoNC(doc, fullName);
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public List<DetalleFacturaCompraObj> cargarObjetoNC(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            //DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            //string consulta = "";
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            try
            {
                var xdoc = new XmlDocument();

               
                try
                {
                    XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                    string Sxml = xmlRootNode.Item(0).InnerText;
                    if (Sxml.Contains("notaCredito") == false)
                    {
                        lblErroresNC.Text += "Xml no corresponde a una Nota de Crédito.<br>";
                        return null;

                    }
                    xdoc.LoadXml(Sxml);
                }
                catch
                {
                    lblErrores.Text += "Formato Incorrecto.<br>";
                    return null;
                }
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtNumIdenNC.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocial");
                txtRazonNC.Text = Server.HtmlDecode(razonSocial.InnerXml);
                XmlNode fechaEmision = xdoc.SelectSingleNode("//fechaEmision");
                string codDocumento = "";
                try
                {
                    XmlNode codDoc = xdoc.SelectSingleNode("//codDoc");
                    codDocumento = codDoc.InnerXml;
                }
                catch
                {

                }
                try
                {
                    var fechaArr = fechaEmision.InnerText.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaNC.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerieNC.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                string txtDirNC = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumNC.Text = nodeSec.InnerText;
                XmlNode txtSFNC = xdoc.SelectSingleNode("//numDocModificado");
                txtSerieFacNC.Text = txtSFNC.InnerText.Substring(0, 3) + txtSFNC.InnerText.Substring(4, 3);
                txtNumFacNC.Text = txtSFNC.InnerText.Substring(8, 9);
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                        XmlNode numIden = xdoc.SelectSingleNode("//identificacionComprador");
                         numIdent = numIden.InnerText;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErroresNC.Text += "Nota Crédito Nº " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
                            return null;
                        }
                        string serie = txtSerieNC.Text;
                        string numFac = txtNumNC.Text;
                        var ing = db.GTNOTASCREDITOCOMPRAS.Where(a => a.serie == serie && a.numFactura == numFac && a.idCliente == idCli && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErroresNC.Text += "Nota Crédito Nº " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + " ya se encuantra registrada.<br>";
                            return null;
                        }
                    }
                    catch
                    {

                    }


                }

                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//detalles");
                decimal sumaIVA = 0m;

                XmlNode nodeImpuestos = xdoc.SelectSingleNode("//totalConImpuestos");
                decimal baseIVA = 0m;
                int cont = 0;
                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new DetalleFacturaCompraObj();
                    det.Codigoprincipal = n["codigoInterno"].InnerText;
                    det.Descripcion = Server.HtmlDecode(n["descripcion"].InnerText);
                    det.Cantidad = n["cantidad"].InnerText;
                    det.PrecioUnitario = n["precioUnitario"].InnerText;
                    det.Descuento = n["descuento"].InnerText;
                    det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                    det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                    det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                    det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                    listaDetalle.Add(det);

                    if (cont == 0)
                        txtConceptoNC.Text = det.Descripcion;
                    cont += 1;
                }
                lstConceptoNC.DataTextField = "Descripcion";
                lstConceptoNC.DataValueField = "Descripcion";
                lstConceptoNC.DataSource = listaDetalle;
                lstConceptoNC.DataBind();
                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        baseIVA = v.validaNum(n["baseImponible"].InnerText.ToString());
                        txtBaseNC.Text = baseIVA.ToString();
                        txtIvaNC.Text = sumaIVA.ToString();
                        if (n["codigoPorcentaje"].InnerText.ToString() == "2")
                        {
                            ddlTarifaNC.SelectedValue = "12";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "4")
                        {
                            ddlTarifaNC.SelectedValue = "15";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "5")
                        {
                            ddlTarifaNC.SelectedValue = "5";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "8")
                        {
                            ddlTarifaNC.SelectedValue = "8";
                        }
                        grabarRegistroNC("xml");

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {
                        txtIvaNC.Text = "0";
                        ddlTarifaNC.SelectedValue = "0";
                        txtBaseNC.Text = n["baseImponible"].InnerText.ToString();
                        grabarRegistroNC("xml");

                    }

                }
                limpiar();

            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }

        protected void ImageButton2_Click(object sender, ImageClickEventArgs e)
        {
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            sqlMetodos sql = new sqlMetodos();
            sql.eliminarArchivos(Server.MapPath("archivosXml/" + Session["userName"].ToString()));
            string script = "function f(){$find(\"" + RadWindow3.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void ddlTipoFacturacionGrid0_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlTipoFacturacionGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgNC.Items[idIndex]["sec"].Text);
            DropDownList ddlcasillaGrid = (DropDownList)rdgNC.Items[idIndex].FindControl("ddlcasillaGridNC");

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idActividad = v.validaNumInt(ddlTipoFacturacionGrid.SelectedValue);
                Datos.GTNOTASCREDITOCOMPRAS ing = new Datos.GTNOTASCREDITOCOMPRAS();
                ing = db.GTNOTASCREDITOCOMPRAS.Single(a => a.sec == id);
                ing.tipoFacturacion = idActividad;
                db.SaveChanges();
            }
            try
            {
                if (ddlcasillaGrid.SelectedIndex != 0 && ddlTipoFacturacionGrid.SelectedIndex != 0)
                {
                    rdgNC.Items[idIndex].BackColor = System.Drawing.Color.White;
                }
                else
                    rdgNC.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
            }
            catch
            {

            }

        }

        protected void ddlTipoFac_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTipoFac.SelectedIndex != 0)
                verificaActividadEgresos();
            else
            {
                lblMensajeTipoAct.Text = "";
            }
        }
        void verificaActividadEgresos()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                
                    if (ddlTipoFac.SelectedValue != Ini.actividad && ddlTipoFac.SelectedValue != Ini.actividad2)
                    {
                        lblMensajeTipoAct.Text = "Tipo de actividad seleccionada es diferente a las registradas";
                      
                    }
                    else
                    {
                        lblMensajeTipoAct.Text = "";
                    }
                  
                }

            }
            catch
            {

            }


        }

        protected void txtFechaEmi0_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e)
        {
            try
            {
                lblValidaFecha.Text = "";
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();

                    if (Ini.desdeMesNum > 0 && Ini.desdeMesNum < 13)
                    {
                        if (Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month != Ini.desdeMesNum)
                            lblValidaFecha.Text = "Error, mes debe ser " + sql.DevuelveMes(v.validaNumInt(Ini.desdeMesNum.ToString())) + "";

                    }
                    else
                    {
                        if (Ini.desdeMesNum == 13)
                        {
                            if (Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month > 6)
                                lblValidaFecha.Text = "Semestre equivocado, fecha debe pertenecer al primer semestre";
                        }
                        if (Ini.desdeMesNum == 14)
                        {
                            if (Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month < 7)
                                lblValidaFecha.Text = "Semestre equivocado, fecha debe pertenecer al segundo semestre";
                        }
                    }




                }
            }
            catch
            {

            }
        }

        protected void rdgFactura_SortCommand(object sender, GridSortCommandEventArgs e)
        {
            cargaInformacion();
        }

        protected void chkOrdenar_CheckedChanged(object sender, EventArgs e)
        {
            cargaInformacion();
        }

        protected void btnEliminarCompras_Click(object sender, EventArgs e)
        {

            for (int i = 0;i<rdgFactura.Items.Count; i++)
            {
                sqlMetodos sql = new sqlMetodos();
                CheckBox chkEliminar = (CheckBox)rdgFactura.Items[i].FindControl("chkEliminar");
                int idSec = v.validaNumInt(rdgFactura.Items[i]["sec"].Text);
                if (chkEliminar.Checked== true)
                {
                    sql.EjecutarConsulta("update GTCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);                  
                }
            }
            cargaInformacion();
        }

        protected void chkSeleccionar_CheckedChanged(object sender, EventArgs e)
        {
            for (int i = 0; i < rdgFactura.Items.Count; i++)
            {
                sqlMetodos sql = new sqlMetodos();
                CheckBox chkEliminar = (CheckBox)rdgFactura.Items[i].FindControl("chkEliminar");
                if (chkSeleccionar .Checked == true)
                    chkEliminar.Checked = true;
                else
                    chkEliminar.Checked = false;
            }
        }

        protected void btnConsultarSRI_Click(object sender, EventArgs e)
        {
            lblErrores.Text = "";
            lblErroresNC.Text = "";

            try
            {
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);

                if (idCli <= 0 || idMovimiento <= 0)
                {
                    lblErrores.Text = "Error: ID de cliente o movimiento no válido.";
                    return;
                }

                string usuario = "";
                string password = "";
                int anio = 0;
                int mes = 0;

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    // Buscar credenciales SRI
                    var cp = db.CLIENTEPASSWORD.FirstOrDefault(a => a.idCliente == idCli && a.Institucion.Contains("SRI"));
                    if (cp == null)
                    {
                        lblErrores.Text = "No se encontraron credenciales SRI para el cliente.";
                        return;
                    }
                    usuario = cp.NombreUsuario;
                    password = cp.Password;

                    // Buscar año y mes
                    var ini = db.GTINICIAL.FirstOrDefault(a => a.sec == idMovimiento);
                    if (ini == null)
                    {
                        lblErrores.Text = "No se encontró el registro inicial de movimiento.";
                        return;
                    }
                    anio = ini.anio ?? 0;
                    mes = ini.desdeMesNum ?? 0;
                }

                if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
                {
                    lblErrores.Text = "Error: El usuario o clave de SRI están vacíos.";
                    return;
                }

                if (anio <= 0 || mes <= 0 || mes > 12)
                {
                    lblErrores.Text = "Error: Mes o Año del movimiento no válidos.";
                    return;
                }

                // Invocamos la API de Compras y de Notas de Crédito con dia = 0 (para todo el mes) y sin campo adicional
                ProcesarComprobantesDesdeApi(usuario, password, anio, mes, 1); // 1 = Factura
                //ProcesarComprobantesDesdeApi(usuario, password, anio, mes, 3); // 3 = Nota de Crédito

                cargaInformacion();
                //cargaInformacionNC();
                limpiar();
            }
            catch (Exception ex)
            {
                lblErrores.Text = "Error al consultar SRI: " + ex.Message;
            }
        }

        private void ProcesarComprobantesDesdeApi(string usuario, string password, int anio, int mes, int comprobante)
        {
            try
            {
                Server.ScriptTimeout = 3600; // 1 hora
                // dia = 0 para obtener todos los comprobantes del mes en una sola petición
                string url = string.Format("http://68.178.204.190:8081/api/consultacomprobantes2/consultar?usuario={0}&password={1}&dia=0&anio={2}&mes={3}&comprobante={4}&xmlpdf=true",
                    Uri.EscapeDataString(usuario),
                    Uri.EscapeDataString(password),
                    anio, mes, comprobante);

                var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                request.Timeout = 3600000; // 1 hora
                request.ReadWriteTimeout = 3600000; // 1 hora
                request.Method = "GET";

                using (var response = (System.Net.HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                using (var reader = new System.IO.StreamReader(stream))
                {
                    string body = reader.ReadToEnd();
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        var dto = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(body);
                        var lista = dto.listaComprobantes ?? dto.ListaComprobantes;
                        if (lista != null)
                        {
                            foreach (var item in lista)
                            {
                                string xmlLink = (string)(item.xmlLink ?? item.XmlLink);
                                if (!string.IsNullOrWhiteSpace(xmlLink) && File.Exists(xmlLink))
                                {
                                    if (comprobante == 1)
                                    {
                                        cargaArchivos(xmlLink);
                                    }
                                    else if (comprobante == 3)
                                    {
                                        cargaArchivosNC(xmlLink);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                lblErrores.Text += "Error consultando tipo " + comprobante + ": " + ex.Message + "<br>";
            }
        }
    }
}




