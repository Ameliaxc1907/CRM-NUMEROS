using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Renta2SinMaster : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                if (Session["idMovimiento"] is null || Session["idMovimiento"].ToString() == "")
                {
                    Session["sinId"] = "";
                    Response.Redirect("Inicio.aspx");
                    return;
                }
                if (Request.QueryString["tipo"] == "MANEJO MENSUAL")
                {
                    chkListaDecIva.Visible = true;
                }
                if (Request.QueryString["tipo"] == "DECLARACIONES")
                {
                    rdbDetalladaCompra.Visible = false;
                    rdbDetalladaIng.Visible = false;
                    rdbDetalladaRet.Visible = false;
                    pnlValoresCompra.Visible = true;
                    pnlSoloValores.Visible = true;

                }
                if (Request.QueryString["tipo"] == "DETALLADO")
                {
                    rdbSoloValoresCompra.Visible = false;
                    rdbSoloValoresIng.Visible = false;
                    rdbSoloValoresRet.Visible = false;
                }
                if (Request.QueryString["tipo"] == "SOLO VALORES")
                {
                    rdbDetalladaCompra.Visible = false;
                    rdbDetalladaIng.Visible = false;
                    rdbDetalladaRet.Visible = false;
                    pnlValoresCompra.Visible = true;
                    pnlSoloValores.Visible = true;
                }
                lblIdCli.Text = Session["idCliente"].ToString();
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                lblIdServicio.Text = Session["idServicio"].ToString();
                lblIdMovimiento.Text = Session["idMovimiento"].ToString();
                cargaTipoPeriodo();
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMovi = v.validaNumInt(lblIdMovimiento.Text);
                    Datos.GTINICIAL ini = new Datos.GTINICIAL();
                    ini = db.GTINICIAL.Single(a => a.sec == idMovi);
                    ddlMesInicio.SelectedValue = ini.desdeMesNum.ToString();
                    ddlMesCompra.SelectedValue = ini.desdeMesNum.ToString();
                    lblAnio.Text = ini.anio.ToString();

                    lblTipo.Text = ini.tipo;
                    //lblAnio.Text = ini.anio.ToString();
                    //lblMes.Text = ini.mes;
                }
                extraeInfoPersonal();
                focos();
                focoNC();
                focosRete();
                cargaTarifa();
                cargaCasillas();
                cargaCasillasNC();
                cargaTipoFac();
                cargaCliente(idCli);
                cargaTipoAsociado();
                ConfigArchivos();
                //cargaInformacion();
                //cargaInformacionCompra();
                //cargaInformacionRet();
                //if (lblTipo.Text == "MANEJO MENSUAL")
                //{
                cargaDecIva();
                cargaMeses();
                chkListaDecIva.Visible = true;
                //cargaSoloValores();
                cargaMesesC();
                cargaMesesRet();
                cargarIngRelDep();
                cargarGasBienInm();
                cargaOtroTipoIng();
                cargaInformativo();
                cargaRentExcenta();
                cargaGastosEmp();
                cargarGasTipoActivo();
                cargaGastosPer();
                cargaRebajas();
                //txtFechaCompraDep.SelectedDate = DateTime.Today;
                txtFecActDep.SelectedDate = Convert.ToDateTime(lblAnio.Text + "/12" + "/31");
                cargaAf();
                cargaInfoDep();
                verificarIngresosCliente();
                
            }
        }

                void verificarIngresosCliente()
        {
            try
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                sqlMetodos sql = new sqlMetodos();
                string q = "select count(*) from gtingresos where idCliente = " + idCli + " and estado = 'true'";
                if (anio > 0)
                {
                    q += " and year(fechaEmision) = " + anio;
                }
                DataTable dt = sql.EjecutarConsulta(q, null).Tables[0];
                int count = 0;
                if (dt.Rows.Count > 0)
                {
                    count = v.validaNumInt(dt.Rows[0][0].ToString());
                }

                if (pnlSinIngresos != null)
                {
                    pnlSinIngresos.Visible = (count == 0);
                }
                if (pnlConIngresos != null)
                {
                    pnlConIngresos.Visible = true;
                }
            }
            catch
            {
            }
        }

        void cargaDecIva()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);

                for (int i = 0; i < chkListaDecIva.Items.Count; i++)
                {
                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtingresos where MONTH(fechaEmision) = " + chkListaDecIva.Items[i].Value + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];

                    if (v.validaNum(dt.Rows[0][0].ToString()) > 0)
                    {
                        chkListaDecIva.Items[i].Selected = true;
                    }
                }

            }
        }
        void cargaMeses()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<meses> l = new List<meses>();
                var ini = db.GTPERIODICIDADTIPO.Where(a => a.idPeriodoTipo <= 12).OrderBy(a => a.idPeriodoTipo);
                meses m = new meses();

                foreach (var a in ini)
                {

                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtingresos where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                    m.NumMes = a.idPeriodoTipo;
                    m.Mes = a.descripcion;
                    try
                    {
                        m.Valor = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.Valor = 0;

                    }

                    l.Add(m);
                    m = new meses();
                }
                rdgMeses.DataSource = l;
                rdgMeses.DataBind();
                for (int i = 0; i < rdgMeses.Items.Count; i++)
                {
                    Label txtTotalGrd = (Label)rdgMeses.Items[i].FindControl("txtTotalGrd");
                    string NumMes = rdgMeses.Items[i]["NumMes"].Text;
                    if (v.validaNum(txtTotalGrd.Text) > 0)
                    {
                        txtTotalGrd.Enabled = false;
                        sqlMetodos sql = new sqlMetodos();
                        DataTable dt = sql.EjecutarConsulta("select tipo from gtingresos where MONTH(fechaEmision) = " + NumMes + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and tipo = 'RENTA' and estado = 'true'", null).Tables[0];

                        if (dt.Rows.Count > 0)
                        {
                            rdgMeses.Items[i].BackColor = System.Drawing.Color.Yellow;
                        }
                    }
                }
            }
        }
        void cargaSoloValores()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<meses> l = new List<meses>();
                var ini = db.GTPERIODICIDADTIPO.Where(a => a.idPeriodoTipo <= 12).OrderBy(a => a.idPeriodoTipo);
                meses m = new meses();
                foreach (var a in ini)
                {
                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtingresos where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                    m.NumMes = a.idPeriodoTipo;
                    m.Mes = a.descripcion;
                    try
                    {
                        m.Valor = v.validaNum(dt.Rows[0][0].ToString());
                    }
                    catch
                    {
                        m.Valor = 0;
                    }

                    l.Add(m);
                    m = new meses();
                }
                rdgValores.DataSource = l;
                rdgValores.DataBind();
            }
        }
        void cargaMesesRet()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<meses> l = new List<meses>();
                var ini = db.GTPERIODICIDADTIPO.Where(a => a.idPeriodoTipo <= 12).OrderBy(a => a.idPeriodoTipo);
                meses m = new meses();

                foreach (var a in ini)
                {

                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(baseRet) from gtingresoRete where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                    m.NumMes = a.idPeriodoTipo;
                    m.Mes = a.descripcion;
                    try
                    {
                        m.Valor = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.Valor = 0;

                    }

                    l.Add(m);
                    m = new meses();
                }
                rdgMenRet.DataSource = l;
                rdgMenRet.DataBind();
                for (int i = 0; i < rdgMenRet.Items.Count; i++)
                {
                    string NumMes = rdgMenRet.Items[i]["NumMes"].Text;
                    Label txtTotalGrd = (Label)rdgMenRet.Items[i].FindControl("txtTotalGrd");
                    if (v.validaNum(txtTotalGrd.Text) > 0)
                    {
                        txtTotalGrd.Enabled = false;
                        sqlMetodos sql = new sqlMetodos();
                        DataTable dt = sql.EjecutarConsulta("select tipo from gtingresoRete where MONTH(fechaEmision) = " + NumMes + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and tipo = 'RENTA' and estado = 'true'", null).Tables[0];

                        if (dt.Rows.Count > 0)
                        {
                            rdgMenRet.Items[i].BackColor = System.Drawing.Color.Yellow;
                        }
                    }
                }
            }
        }

        void cargaMesesC()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int anio = v.validaNumInt(lblAnio.Text);
                int idCli = v.validaNumInt(lblIdCli.Text);
                List<meses> l = new List<meses>();
                var ini = db.GTPERIODICIDADTIPO.Where(a => a.idPeriodoTipo <= 12).OrderBy(a => a.idPeriodoTipo);
                meses m = new meses();

                foreach (var a in ini)
                {

                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select sum(base) from gtCompras where MONTH(fechaEmision) = " + a.idPeriodoTipo + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and estado = 'true'", null).Tables[0];
                    m.NumMes = a.idPeriodoTipo;
                    m.Mes = a.descripcion;
                    try
                    {
                        m.Valor = v.validaNum(dt.Rows[0][0].ToString());

                    }
                    catch
                    {
                        m.Valor = 0;

                    }

                    l.Add(m);
                    m = new meses();
                }
                rdgMesCom.DataSource = l;
                rdgMesCom.DataBind();
                for (int i = 0; i < rdgMesCom.Items.Count; i++)
                {
                    string NumMes = rdgMesCom.Items[i]["NumMes"].Text;
                    Label txtTotalGrd = (Label)rdgMesCom.Items[i].FindControl("txtTotalGrd");
                    if (v.validaNum(txtTotalGrd.Text) > 0)
                    {
                        txtTotalGrd.Enabled = false;
                    }
                    sqlMetodos sql = new sqlMetodos();
                    DataTable dt = sql.EjecutarConsulta("select tipo from gtCompras where MONTH(fechaEmision) = " + NumMes + " and idCliente = " + lblIdCli.Text + " and year(fechaEmision) = " + lblAnio.Text + " and tipo = 'RENTA' and estado = 'true'", null).Tables[0];

                    if (dt.Rows.Count > 0)
                    {
                        rdgMesCom.Items[i].BackColor = System.Drawing.Color.Yellow;
                    }
                }
            }
        }

        class meses
        {
            int numMes;
            string mes;
            decimal valor;

            public int NumMes { get => numMes; set => numMes = value; }
            public string Mes { get => mes; set => mes = value; }
            public decimal Valor { get => valor; set => valor = value; }
        }
        void cargaTipoPeriodo()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
                ddlMesInicio.DataTextField = "descripcion";
                ddlMesInicio.DataValueField = "idPeriodoTipo";
                ddlMesInicio.DataBind();

                ddlMesCompra.DataSource = db.GTPERIODICIDADTIPO.ToList();
                ddlMesCompra.DataTextField = "descripcion";
                ddlMesCompra.DataValueField = "idPeriodoTipo";
                ddlMesCompra.DataBind();

                ddlMesRet.DataSource = db.GTPERIODICIDADTIPO.ToList();
                ddlMesRet.DataTextField = "descripcion";
                ddlMesRet.DataValueField = "idPeriodoTipo";
                ddlMesRet.DataBind();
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
"{document.getElementById('" + txtVentasCredito.ClientID +
"').focus();return false;}} else {return true}; ");
            txtVentasCredito.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtValorIva.ClientID +
"').focus();return false;}} else {return true}; ");
            txtValorIva.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ImageButton1.ClientID +
"').focus();return false;}} else {return true}; ");
            chkAnulado.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ImageButton1.ClientID +
"').focus();return false;}} else {return true}; ");
            txtValorDepAnual.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtFechaCompraDep.ClientID +
"').focus();return false;}} else {return true}; ");
            txtFechaCompraDep.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtValorCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            txtValorCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtFecFinDepT.ClientID +
"').focus();return false;}} else {return true}; ");

            txtFecFinDepT.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtFecActDep.ClientID +
"').focus();return false;}} else {return true}; ");

            txtFecActDep.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtDiasDep.ClientID +
"').focus();return false;}} else {return true}; ");
            txtDiasDep.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtDiasRestDep.ClientID +
"').focus();return false;}} else {return true}; ");
            txtDiasRestDep.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtDepAcum.ClientID +
"').focus();return false;}} else {return true}; ");

            txtDepAcum.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSaldoDep.ClientID +
"').focus();return false;}} else {return true}; ");

            txtSaldoDep.Attributes.Add("onkeydown",
         "if(event.which || event.keyCode)" +
         "{if ((event.which == 13) || (event.keyCode == 13)) " +
         "{document.getElementById('" + ddlDepAun.ClientID +
         "').focus();return false;}} else {return true}; ");

            ddlDepAun.Attributes.Add("onkeydown",
       "if(event.which || event.keyCode)" +
       "{if ((event.which == 13) || (event.keyCode == 13)) " +
       "{document.getElementById('" + txtDiasCalcDep.ClientID +
       "').focus();return false;}} else {return true}; ");

            txtDiasCalcDep.Attributes.Add("onkeydown",
     "if(event.which || event.keyCode)" +
     "{if ((event.which == 13) || (event.keyCode == 13)) " +
     "{document.getElementById('" + txtDepPeriodo.ClientID +
     "').focus();return false;}} else {return true}; ");

            txtDepPeriodo.Attributes.Add("onkeydown",
   "if(event.which || event.keyCode)" +
   "{if ((event.which == 13) || (event.keyCode == 13)) " +
   "{document.getElementById('" + txtAlimentacion.ClientID +
   "').focus();return false;}} else {return true}; ");
        }


        void focoNC()
        {
            txtSerieCompra.Attributes.Add("onkeydown",
       "if(event.which || event.keyCode)" +
       "{if ((event.which == 13) || (event.keyCode == 13)) " +
       "{document.getElementById('" + txtNumFacCompra.ClientID +
       "').focus();return false;}} else {return true}; ");
            txtNumFacCompra.Attributes.Add("onkeydown",
     "if(event.which || event.keyCode)" +
     "{if ((event.which == 13) || (event.keyCode == 13)) " +
     "{document.getElementById('" + txtFechaCompra.ClientID +
     "').focus();return false;}} else {return true}; ");
            txtFechaCompra.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtNumIdenCompra.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtNumIdenCompra.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRazonCompra.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRazonCompra.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtConceptoCompra.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtConceptoCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSerieFacCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            lstConcepto.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSerieFacCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            txtSerieFacCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtNumFacCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            txtNumFacCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlCasillaCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlCasillaCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlTarifaCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlTarifaCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtBaseCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            txtBaseCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtIvaCompra.ClientID +
"').focus();return false;}} else {return true}; ");
            txtIvaCompra.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + btnGrabaCompra.ClientID +
"').focus();return false;}} else {return true}; ");
        }
        void focosRete()
        {

            txtSerieRet.Attributes.Add("onkeydown",
       "if(event.which || event.keyCode)" +
       "{if ((event.which == 13) || (event.keyCode == 13)) " +
       "{document.getElementById('" + txtNumCompr.ClientID +
       "').focus();return false;}} else {return true}; ");
            txtNumCompr.Attributes.Add("onkeydown",
     "if(event.which || event.keyCode)" +
     "{if ((event.which == 13) || (event.keyCode == 13)) " +
     "{document.getElementById('" + txtNumAut.ClientID +
     "').focus();return false;}} else {return true}; ");
            txtNumAut.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtFechaRet.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtFechaRet.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRucAgenteRet.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRucAgenteRet.Attributes.Add("onkeydown",
  "if(event.which || event.keyCode)" +
  "{if ((event.which == 13) || (event.keyCode == 13)) " +
  "{document.getElementById('" + txtRazonSocialRet.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtRazonSocialRet.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtBaseImp.ClientID +
"').focus();return false;}} else {return true}; ");
            txtBaseImp.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtPorRetRenta.ClientID +
"').focus();return false;}} else {return true}; ");
            txtPorRetRenta.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtValorRet.ClientID +
"').focus();return false;}} else {return true}; ");
            txtValorRet.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtBaseIva.ClientID +
"').focus();return false;}} else {return true}; ");
            txtBaseIva.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtPorRetIva.ClientID +
"').focus();return false;}} else {return true}; ");
            txtPorRetIva.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtValorRetIva.ClientID +
"').focus();return false;}} else {return true}; ");
            txtValorRetIva.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtSerieFacRet.ClientID +
"').focus();return false;}} else {return true}; ");
            txtSerieFacRet.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + txtFacturaAsociadaRet.ClientID +
"').focus();return false;}} else {return true}; ");
            txtFacturaAsociadaRet.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + ddlTipoIngreso.ClientID +
"').focus();return false;}} else {return true}; ");
            ddlTipoIngreso.Attributes.Add("onkeydown",
"if(event.which || event.keyCode)" +
"{if ((event.which == 13) || (event.keyCode == 13)) " +
"{document.getElementById('" + btnGrabaRet.ClientID +
"').focus();return false;}} else {return true}; ");
        }
        void revisaFaltantes()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
                "serie, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from gtingresos where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by fechaEmision", null).Tables[0];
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
                                Datos.GTINGRESOS ing = new Datos.GTINGRESOS();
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
                                ing.tipo = "RENTA";
                                db.GTINGRESOS.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }
        void revisaFaltantesNC()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
                "serie,numNotaCred, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                "valorIva,numDocumento from gtNotasCredito where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
            rdgCompra.DataSource = dt;
            rdgCompra.DataBind();
            for (int i = 0; i < rdgCompra.Items.Count; i++)
            {
                int numDoc = v.validaNumInt(rdgCompra.Items[i]["numDocumento"].Text);
                Label txtSerieGrid = (Label)rdgCompra.Items[i].FindControl("txtSerieGrid");
                if (i < rdgCompra.Items.Count - 1)
                {
                    int diferencia = v.validaNumInt(rdgCompra.Items[i + 1]["numDocumento"].Text) - numDoc;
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

                                db.GTCOMPRAS.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }
        void cargaInformacion()
        {
            string cond = "";
            if (chkTodas.Checked == false)
            {
                if (chkSinRegistro.Checked == true)
                {
                    cond = " and concepto = 'Sin registros'";
                }
                if (chkRevisados.Checked == true)
                {
                    cond = " and (tipoFacturacion IS NOT NULL and  tipoFacturacion <> 0) AND (casilla IS NOT NULL and casilla <> '')";
                }
                if (chkSinRevisar.Checked == true)
                {
                    cond = " and ((tipoFacturacion IS NULL OR  tipoFacturacion = 0) or (casilla IS NULL OR casilla = '')) and concepto <> 'Sin registros'";
                }
            }
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            string union = " select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
                "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento,tipo from gtingresos where " +
                "idCliente = " + lblIdCli.Text + " and estado = 'true' and year(fechaEmision) = " + lblAnio.Text + " and month(fechaEmision) = " + ddlMesInicio.SelectedValue + " order by fechaEmision ";//and tipo = 'IVA'aumentar el año a mostrar
            dt = sql.EjecutarConsulta(union, null).Tables[0];

            //dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
            //    "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
            //    "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from gtingresos where " +
            //    "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' " + cond + " " + union + " ", null).Tables[0];




            rdgFactura.DataSource = dt;
            rdgFactura.DataBind();
            for (int i = 0; i < rdgFactura.Items.Count; i++)
            {
                string lblIdTipoFactura = rdgFactura.Items[i]["tipoFacturacion"].Text;
                string lblIdCasilla = rdgFactura.Items[i]["casilla"].Text;
                string lblIdTarifa = rdgFactura.Items[i]["tarifa"].Text;
                string tipo = rdgFactura.Items[i]["tipo"].Text;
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
                if (tipo == "RENTA")
                {
                    rdgFactura.Items[i].BackColor = System.Drawing.Color.Yellow;

                }
                else
                {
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

            RadFileExplorer3.InitialPath = Page.ResolveUrl("/GestionTributaria/archivosXml/" + Session["userName"].ToString());
            RadFileExplorer3.Configuration.ViewPaths = url;
            RadFileExplorer3.Configuration.UploadPaths = url;
            RadFileExplorer3.Configuration.DeletePaths = url;
            RadFileExplorer3.AllowPaging = true;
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
        void cargaTipoAsociado()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTipoIngreso.DataTextField = "descripcion";
                ddlTipoIngreso.DataValueField = "idTipoIngresoAsociado";
                ddlTipoIngreso.DataSource = db.GTTIPOINGRESOASOCIADOPARAM.Where(b => b.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlTipoIngreso.DataBind();
                ddlTipoIngreso.Items.Insert(0, "Ingrese tipo");

                ddlTipoIngreso0.DataTextField = "descripcion";
                ddlTipoIngreso0.DataValueField = "idTipoIngresoAsociado";
                ddlTipoIngreso0.DataSource = db.GTTIPOINGRESOASOCIADOPARAM.Where(b => b.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlTipoIngreso0.DataBind();
                ddlTipoIngreso0.Items.Insert(0, "Ingrese tipo");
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

                ddlTarifa0.DataTextField = "descripcion";
                ddlTarifa0.DataValueField = "valor";
                ddlTarifa0.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                ddlTarifa0.DataBind();

                ddlTarifaCompra.DataTextField = "descripcion";
                ddlTarifaCompra.DataValueField = "valor";
                ddlTarifaCompra.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                ddlTarifaCompra.DataBind();

                ddlTarifaCompra0.DataTextField = "descripcion";
                ddlTarifaCompra0.DataValueField = "valor";
                ddlTarifaCompra0.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                ddlTarifaCompra0.DataBind();
            }
        }

        void cargaCasillas()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlCasilla.DataTextField = "idCasilla";
                ddlCasilla.DataValueField = "idCasilla";
                ddlCasilla.DataSource = db.GTCASILLAS.Where(b => b.ventas == true).ToList().OrderBy(a => a.idCasilla);
                ddlCasilla.DataBind();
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
        void cargaCasillasNC()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlCasillaCompra.DataTextField = "idCasilla";
                ddlCasillaCompra.DataValueField = "idCasilla";
                ddlCasillaCompra.DataSource = db.GTCASILLAS.Where(b => b.compras == true).ToList().OrderBy(a => a.idCasilla);
                ddlCasillaCompra.DataBind();
                ddlCasillaCompra.Items.Insert(0, "Seleccione casilla");
                if (ddlCasillaCompra.SelectedIndex != 0)
                {
                    string idCasilla = ddlCasillaCompra.SelectedValue;
                    lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                }
                else
                    lblCasilla.Text = "";
            }
        }
        void cargaTipoFac()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTipoFac.DataTextField = "descripcion";
                ddlTipoFac.DataValueField = "idActividad";
                ddlTipoFac.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFac.DataBind();
                ddlTipoFac.Items.Insert(0, "Seleccione tipo");

                ddlTipoFac1.DataTextField = "descripcion";
                ddlTipoFac1.DataValueField = "idActividad";
                ddlTipoFac1.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFac1.DataBind();
                ddlTipoFac1.Items.Insert(0, "Seleccione tipo");

                ddlTipoFacturacioCompra.DataTextField = "descripcion";
                ddlTipoFacturacioCompra.DataValueField = "idActividad";
                ddlTipoFacturacioCompra.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "C" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFacturacioCompra.DataBind();
                ddlTipoFacturacioCompra.Items.Insert(0, "Seleccione tipo");

                ddlTipoFacDep.DataTextField = "descripcion";
                ddlTipoFacDep.DataValueField = "idActividad";
                ddlTipoFacDep.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFacDep.DataBind();
                ddlTipoFacDep.Items.Insert(0, "Seleccione tipo");

                ddlTipoFacSV.DataTextField = "descripcion";
                ddlTipoFacSV.DataValueField = "idActividad";
                ddlTipoFacSV.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "C" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFacSV.DataBind();
                ddlTipoFacSV.Items.Insert(0, "Seleccione tipo");

                ddlTipoFacEmp.DataTextField = "descripcion";
                ddlTipoFacEmp.DataValueField = "idActividad";
                ddlTipoFacEmp.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                ddlTipoFacEmp.DataBind();
                ddlTipoFacEmp.Items.Insert(0, "Seleccione tipo");

            }
        }
        protected void cbx_opcion_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
        protected void txtNombreC_DataSourceSelect1(object sender, Telerik.Web.UI.AutoCompleteBoxDataSourceSelectEventArgs e)
        {

        }
        protected void txtNombreC_EntryAdded1(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {

        }
        void limpiar()
        {
            chkAnulado.Checked = false;
            txtBase.Text = "";
            txtBaseCompra.Text = "";
            txtBaseIva.Text = "";
            txtBaseImp.Text = "";
            txtConcepto.Text = "";
            txtConceptoAct.Text = "";
            txtConceptoCompra.Text = "";
            txtNumAut.Text = "";
            txtNumCompr.Text = "";
            txtNumFac.Text = "";
            txtNumFacCompra.Text = "";
            txtNumIdenCompra.Text = "";
            txtPorRetRenta.Text = "";
            txtPorRetIva.Text = "";
            txtRucAgenteRet.Text = "";
            txtIva.Text = "";
            txtValorIva.Text = "";
            txtValorRet.Text = "";
            txtVentasCredito.Text = "";
            txtValorRetIva.Text = "";
            lblIdIngreso.Text = "";
            txtRazonSocial.Text = "";
            txtRazonCompra.Text = "";
            txtRazonSocialRet.Text = "";
            txtSerie.Text = "";
            txtSerieFacCompra.Text = "";
            txtSerieFacRet.Text = "";
            txtFechaRet.SelectedDate = null;
            txtFechaEmi0.SelectedDate = null;
            txtFechaCompra.SelectedDate = null;
            txtRuc.Text = "";
            txtNumIdenCompra.Text = "";
            txtNumCompra.Text = "";
            txtIvaCompra.Text = "";
            txtRazonSocialRet.Text = "";
            lstConcepto.Items.Clear();
            lstConceptoAct.Items.Clear();
            lstConceptoCompra.Items.Clear();
            ddlCasilla.SelectedIndex = 0;
            txtBase1.Text = "";
            lblCasilla.Text = "";
            lblCasillaF.Text = "";
            lblCasillaCompra.Text = "";
            txtIva0.Text = "";
            txtConceptoCompra0.Text = "";
            txtIvaCompra0.Text = "";
            txtBaseComprasSV .Text = "";
        }
        protected void ddlCasilla_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idCasilla = ddlCasilla.SelectedValue;
                    lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                    ddlTarifa.Focus();
                }
                catch
                {
                    lblCasilla.Text = "";
                }

            }
        }
        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            limpiar();
        }
        public int validaSerieFactura()
        {
            Datos.GTINGRESOS f = new Datos.GTINGRESOS();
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
                    f = db.GTINGRESOS.Single(a => a.numFactura == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == tarifa && a.estado == true && a.tipo == "RENTA");

                    return 1;
                }
            }
            catch (Exception)
            {
                return 0;
                throw;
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
            grabarRegistro("registro");
            cargaInformacion();
            cargaMeses();
            cargaSoloValores();
            limpiar();
            ddlTipoFac.Focus();
            //pnlInfMensual.Visible = false;
            //rdbDetalladaIng.Checked = false;
            //rdgFactura.Visible = false;
        }
        //void grabaCred()
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {
        //        int idMov = v.validaNumInt(lblIdMovimiento.Text);
        //        int id = v.validaNumInt(lblIdIngreso.Text);
        //        var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
        //        int numMeses = v.validaNumInt(Ini.casilla486.ToString());
        //        DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + Ini.desdeMesNum + "/01");
        //        DateTime fechaPagar = fechaInicio.AddMonths(numMeses);
        //        decimal valor = v.validaNumInt(txtValorIva.Text);
        //        Datos.GTPAGOCREDITO p = new Datos.GTPAGOCREDITO();
        //        Boolean graba = false;
        //        try
        //        {
        //            p = db.GTPAGOCREDITO.Single(a => a.idMovimiento == id);
        //        }
        //        catch
        //        {
        //            graba = true;
        //        }

        //        p.fechaPago = fechaPagar;
        //        p.idMovimiento = id;
        //        p.valor = valor;
        //        p.idCli = v.validaNumInt(lblIdCli.Text);

        //        if (graba == true)
        //        {
        //            db.GTPAGOCREDITO.Add(p);
        //        }
        //        db.SaveChanges();
        //    }
        //}
        void grabarRegistro(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + ddlMesInicio.SelectedValue + "/01");
                Datos.GTINGRESOS c = new Datos.GTINGRESOS();
                Boolean graba = false;
                string serie = txtSerie.Text;
                string nFac = numFac(txtNumFac.Text);
                string numId = txtRuc.Text;
                int tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTINGRESOS.Single(a => a.serie == serie && a.numFactura == nFac && a.ruc == numId && a.tarifa == tarifa && a.estado == true && a.tipo == "RENTA");
                    c = db.GTINGRESOS.Single(a => a.sec == idIngreso);
                    if (tipo == "xml")
                    {
                        return;
                    }
                }
                catch
                {
                    graba = true;
                }
                if (tipo == "valores")
                {
                    if (ddlTipoFac1.SelectedIndex != 0)
                        c.tipoFacturacion = v.validaNumInt(ddlTipoFac1.SelectedValue);
                    c.@base = v.validaNum(txtBase1.Text);
                    c.concepto = txtConcepto0.Text;
                    c.tarifa = v.validaNumInt(ddlTarifa0.SelectedValue);
                    c.valorAlIva = v.validaNum(txtIva0.Text);
                }
                else
                {
                    if (ddlTipoFac.SelectedIndex != 0)
                        c.tipoFacturacion = v.validaNumInt(ddlTipoFac.SelectedValue);
                    c.@base = v.validaNum(txtBase.Text);
                    c.concepto = txtConcepto.Text;
                    c.tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                    c.valorAlIva = v.validaNum(txtIva.Text);
                }
                if (ddlCasilla.SelectedIndex != 0)
                    c.casilla = ddlCasilla.SelectedValue;
                else
                    c.casilla = "";

                c.ventasCredIva = v.validaNum(txtVentasCredito.Text);

                c.anulados = chkAnulado.Checked;

                c.fechaEmision = fechaInicio;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.numFactura = nFac;
                c.ruc = txtRuc.Text;

                c.valorIva = v.validaNum(txtValorIva.Text);
                c.idMovimiento = idMovimiento;
                c.razonSocial = txtRazonSocial.Text;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.serie = txtSerie.Text;
                c.numDocumento = v.validaNumInt(txtNumFac.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                if (graba == true)
                {
                    c.tipo = "RENTA";
                    c.estado = true;
                    db.GTINGRESOS.Add(c);
                }
                db.SaveChanges();
                lblIdIngreso.Text = c.sec.ToString();
                for (int i = 0; i < lstConcepto.Items.Count; i++)
                {
                    Datos.GTINGRESODETALLE det = new Datos.GTINGRESODETALLE();
                    det.detalle = lstConcepto.Items[i].Value;
                    det.idFactura = c.sec;
                    db.GTINGRESODETALLE.Add(det);
                }
                db.SaveChanges();
            }
        }
        void grabarRegistroValores()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                Datos.GTINGRESOS c = new Datos.GTINGRESOS();
                for (int i = 0; i < rdgValores.Items.Count; i++)
                {

                    DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgValores.Items[i].FindControl("ddlTipoFacturacionGrid");
                    int numMes = v.validaNumInt(rdgValores.Items[i].Cells[2].Text);
                    decimal valor = v.validaNum(((TextBox)rdgValores.Items[i].FindControl("txtTotalGrd")).Text);
                    if (valor > 0)
                    {
                        DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + numMes + "/01");
                        c.tipoFacturacion = v.validaNumInt(ddlTipoFacturacionGrid.SelectedValue);
                        c.concepto = "Valores";
                        c.anulados = false;
                        c.@base = valor;
                        c.fechaEmision = fechaInicio;
                        c.idCliente = v.validaNumInt(lblIdCli.Text);
                        c.idMovimiento = idMovimiento;
                        c.idServicio = v.validaNumInt(lblIdServicio.Text);
                        c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                        c.tipo = "RENTA";
                        c.estado = true;
                        c.valorAlIva = 0;
                        c.valorIva = 0;
                        c.tarifa = 0;
                        c.ruc = "";
                        c.serie = "";
                        c.numFactura = "";
                        c.numDocumento = 0;
                        c.razonSocial = "";
                        db.GTINGRESOS.Add(c);
                        db.SaveChanges();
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
        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("DeclaracionRenta.aspx");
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

                XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                string Sxml = xmlRootNode.Item(0).InnerText;
                xdoc.LoadXml(Sxml);
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                //txtAutorizacion.Text = NodeAut[0].InnerXml;
                XmlNode rucNode = xdoc.SelectSingleNode("//identificacionComprador");
                txtRuc.Text = rucNode.InnerText;

                //string txtRuc = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocialComprador");
                txtRazonSocial.Text = Server.HtmlDecode(razonSocial.InnerXml);
                //string txtRazon = razonSocial.InnerXml;
                //string txtNomComercial;
                //try
                //{
                //    XmlNode nombreComercial = xdoc.SelectSingleNode("//nombreComercial");
                //    txtNomComercial = nombreComercial.InnerText;
                //}
                //catch
                //{
                //    txtNomComercial = "-";
                //}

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
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                        XmlNode numIden = xdoc.SelectSingleNode("//ruc");
                        string numIdent = numIden.InnerText;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErrores.Text += "Factura Nº " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
                            return null;
                        }

                    }
                    catch
                    {

                    }


                }
                XmlNode identificacionComprador = xdoc.SelectSingleNode("//identificacionComprador");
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


                //DataTable dt;
                ////string scriptext;
                //consulta = "Select ruc from proveedores WHERE RUC = '" + txtTIdentificacion.Text + "' and estado = 'S'";
                //dsdatos = sql.EjecutarConsulta(consulta, null);
                //dt = dsdatos.Tables[0];
                //if (dt.Rows.Count == 0)
                //{
                //    //         string script = "function f(){$find(\"" + rdwProv.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                //    // ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

                //}
            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        protected void ImageButton3_Click(object sender, ImageClickEventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        protected void rdgFactura_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "ChangePageSize")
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
                    lstConceptoAct.DataSource = db.GTINGRESODETALLE.Where(a => a.idFactura == idSec).ToList().OrderBy(b => b.detalle);
                    lstConceptoAct.DataBind();
                }
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update gtIngresos set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                sql.EjecutarComando("delete from gtpagocredito where idMovimiento = " + idSec + "", null);
                cargaInformacion();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoFac.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGrid")).SelectedValue;
                ddlTipoFac1.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGrid")).SelectedValue;
                try
                {
                    ddlCasilla.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlcasillaGrid")).SelectedValue;
                    lblCasilla.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("lblCasillaGrid")).Text);
                }
                catch
                {


                }
                try
                {
                    ddlTarifa.SelectedValue = item["tarifa"].Text;
                    ddlTarifa0.SelectedValue = item["tarifa"].Text;
                }
                catch
                {

                }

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
                txtConcepto0.Text = Server.HtmlDecode(((LinkButton)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtconceptoGrid")).Text);
                txtBase.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtBaseGrid")).Text);
                txtBase1.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtBaseGrid")).Text);
                txtIva.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGrid")).Text);
                txtVentasCredito.Text = Server.HtmlDecode(((TextBox)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtVentasCredIvaGrid")).Text);
                txtValorIva.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorIvaCredGrid")).Text);
                txtIva0.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGrid")).Text);
                chkAnulado.Checked = ((CheckBox)rdgFactura.Items[e.Item.ItemIndex].FindControl("chkAnuladosGrid")).Checked;
                //rdgFactura.Items[e.Item.ItemIndex].BackColor = System.Drawing.Color.White;
            }
        }

        protected void ddlTarifa_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIva();
            calculoIvaCred();
            txtBase.Focus();
        }
        void calculoIva()
        {
            txtIva.Text = decimal.Round((v.validaNum(txtBase.Text) * v.validaNum(ddlTarifa.SelectedValue) / 100), 2).ToString();
        }
        void calculoIvaCred()
        {
            txtValorIva.Text = decimal.Round((v.validaNum(txtVentasCredito.Text) * v.validaNum(ddlTarifa.SelectedValue) / 100), 2).ToString();
        }
        protected void txtBase_TextChanged(object sender, EventArgs e)
        {
            calculoIva();
            txtIva.Focus();
        }
        protected void txtVentasCredito_TextChanged(object sender, EventArgs e)
        {
            calculoIvaCred();
            txtValorIva.Focus();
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
                Datos.GTINGRESOS ing = new Datos.GTINGRESOS();
                ing = db.GTINGRESOS.Single(a => a.sec == id);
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
            else
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }
        protected void txtVentasCredIvaGrid_TextChanged(object sender, EventArgs e)
        {
            TextBox txtVentasCredIvaGrid = (TextBox)sender;
            GridDataItem RowNo = (sender as TextBox).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int tarifa = v.validaNumInt(rdgFactura.Items[idIndex]["tarifa"].Text);
            Label txtValorIvaCredGrid = (Label)rdgFactura.Items[idIndex].FindControl("txtValorIvaCredGrid");
            txtValorIvaCredGrid.Text = decimal.Round((v.validaNum(txtVentasCredIvaGrid.Text) * tarifa / 100), 2).ToString();
            int id = v.validaNumInt(rdgFactura.Items[idIndex]["sec"].Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINGRESOS ing = new Datos.GTINGRESOS();
                ing = db.GTINGRESOS.Single(a => a.sec == id);
                ing.ventasCredIva = v.validaNum(txtVentasCredIvaGrid.Text);
                ing.valorIva = v.validaNum(txtValorIvaCredGrid.Text);
                db.SaveChanges();
            }


            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    int numMeses = v.validaNumInt(Ini.casilla486.ToString());
                    DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + Ini.desdeMesNum + "/01");
                    DateTime fechaPagar = fechaInicio.AddMonths(numMeses);
                    decimal valor = v.validaNum(txtValorIvaCredGrid.Text);
                    Datos.GTPAGOCREDITO p = new Datos.GTPAGOCREDITO();
                    Boolean graba = false;
                    try
                    {
                        p = db.GTPAGOCREDITO.Single(a => a.idMovimiento == id);
                    }
                    catch
                    {
                        graba = true;
                    }

                    p.fechaPago = fechaPagar;
                    p.idMovimiento = id;
                    p.valor = valor;
                    p.idCli = v.validaNumInt(lblIdCli.Text);
                    if (graba == true)
                    {
                        db.GTPAGOCREDITO.Add(p);
                    }
                    db.SaveChanges();
                }
                catch
                {
                }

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
            sql.EjecutarConsulta("update gtingresos set concepto = '" + txtConceptoAct.Text + "' where sec = " + idFac + "", null);
            cargaInformacion();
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
                Datos.GTINGRESOS ing = new Datos.GTINGRESOS();
                ing = db.GTINGRESOS.Single(a => a.sec == id);
                ing.tipoFacturacion = idActividad;
                db.SaveChanges();
            }
            if (ddlcasillaGrid.SelectedIndex != 0 && ddlTipoFacturacionGrid.SelectedIndex != 0)
            {
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.Yellow;
            }
            else
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }
        protected void ddlTipoFacturacionGrid_SelectedIndexChanged0(object sender, EventArgs e)
        {
            DropDownList ddlTipoFacturacionGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgCompra.Items[idIndex]["sec"].Text);
            DropDownList ddlcasillaGrid = (DropDownList)rdgCompra.Items[idIndex].FindControl("ddlcasillaGrid");

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idActividad = v.validaNumInt(ddlTipoFacturacionGrid.SelectedValue);
                Datos.GTCOMPRAS ing = new Datos.GTCOMPRAS();
                ing = db.GTCOMPRAS.Single(a => a.sec == id);
                ing.tipoFacturacion = idActividad;
                db.SaveChanges();
            }
            try
            {
                if (ddlcasillaGrid.SelectedIndex != 0 && ddlTipoFacturacionGrid.SelectedIndex != 0)
                {
                    rdgCompra.Items[idIndex].BackColor = System.Drawing.Color.Yellow;
                }
            }
            catch
            {


            }

        }
        protected void ddlCasillaNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idCasilla = ddlCasillaCompra.SelectedValue;
                lblCasillaCompra.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;
                ddlTarifaCompra.Focus();
            }
        }
        protected void btnGrabaCompra_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNum(txtBaseCompra.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese un valor de base');", true);
                return;
            }
            if (validaSerieNC() == 1)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Nota de Crédito ya fue registrada');", true);
                return;
            }
            if (txtSerieCompra.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie NC');", true);
                return;
            }
            if (txtNumCompra.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº NC');", true);
                return;
            }
            grabarRegistroCompra("registro");
            cargaMesesC();
            cargaInformacionCompra();
            limpiar();
            //pnlMensualComp.Visible = false;
        }
        void grabarRegistroValoresC()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                Datos.GTCOMPRAS c = new Datos.GTCOMPRAS();
                Boolean graba = false;
                try
                {
                    //c = db.GTCOMPRAS.Single(a => a.serie == serie && a.numFactura == nFac && a.ruc == numId && a.tarifa == tarifa && a.estado == true);
                    c = db.GTCOMPRAS.Single(a => a.sec == idIngreso);
                    //if (tipo == "xml")
                    //{
                    //    return;
                    //}
                }
                catch
                {
                    graba = true;
                }
                DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + ddlMesCompra.SelectedValue + "/01");
               
                c.tipoFacturacion = v.validaNumInt(ddlTipoFacSV.SelectedValue);
                c.@base = v.validaNum(txtBaseComprasSV.Text);
                c.fechaEmision = fechaInicio;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.idMovimiento = idMovimiento;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                c.valorAlIva = v.validaNum(txtIvaCompra0.Text);
                c.concepto = txtConceptoCompra0.Text;
                c.tarifa = v.validaNumInt(ddlTarifaCompra0.SelectedValue);
                c.tipo = "RENTA";
                c.estado = true;
                if (graba == true)
                {
                     db.GTCOMPRAS.Add(c);
                }
                db.SaveChanges();
                for (int i = 0; i < lstConceptoCompra.Items.Count; i++)
                {
                    Datos.GTCOMPRASDETALLE det = new Datos.GTCOMPRASDETALLE();
                    det.detalle = lstConceptoCompra.Items[i].Value;
                    det.idFactura = c.sec;
                    db.GTCOMPRASDETALLE.Add(det);
                }
                db.SaveChanges();
            }
        }
        void validaExisteFac()
        {
            if (txtSerieFacCompra.Text.Trim() != "" && txtNumFacCompra.Text.Trim() != "" && txtNumIdenCompra.Text != "")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string serie = txtSerieFacCompra.Text;
                    string numFactura = numFac(txtNumFacCompra.Text);
                    string numIden = txtNumIdenCompra.Text;

                    var facExiste = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFactura && a.ruc == numIden && a.tipo == "RENTA");
                    if (facExiste.Count() > 0)
                    {
                        foreach (var a in facExiste)
                        {
                            try
                            {
                                string casilla = db.GTCASILLAS.Single(b => b.idCasilla == a.casilla).casillaAsociada;
                                ddlCasillaCompra.SelectedValue = casilla;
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
                        ddlCasillaCompra.SelectedIndex = 0;
                    }
                }
            }
        }
        void validaExisteFacRet()
        {
            if (txtSerieFacRet.Text.Trim() != "" && txtFacturaAsociadaRet.Text.Trim() != "" && txtRucAgenteRet.Text != "")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string serie = txtSerieFacRet.Text;
                    string numFactura = numFac(txtFacturaAsociadaRet.Text);
                    string numIden = txtRucAgenteRet.Text;
                    var facExiste = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFactura && a.ruc == numIden && a.tipo == "RENTA");
                    if (facExiste.Count() > 0)
                    {
                        foreach (var a in facExiste)
                        {
                            try
                            {
                                txtBaseImp.Text = a.@base.ToString();
                                txtBaseIva.Text = a.valorAlIva.ToString();
                                txtRazonSocialRet.Text = a.razonSocial;
                                lblVerificaFacRet.Text = "";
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
                        lblVerificaFacRet.Text = "Factura no está registrada";
                    }
                }
            }
        }
        void cargaInformacionCompra()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            //dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
            //    "serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
            //    " valorIva, numDocumento,numfactura from gtNotasCredito where " +
            //    "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'RENTA' order by numDocumento", null).Tables[0];
            string union = " select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
            "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
            "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento,tipo from GTCOMPRAS where " +
            "idCliente = " + lblIdCli.Text + " and estado = 'true' and year(fechaEmision) = " + lblAnio.Text + " and month(fechaEmision) = " + ddlMesCompra.SelectedValue + " order by fechaEmision";// and tipo = 'IVA' aumentar el año a mostrar
            dt = sql.EjecutarConsulta(union, null).Tables[0];
            //dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
            //  "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
            //  "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from GTCOMPRAS where " +
            //  "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' " + union + " order by fechaEmision", null).Tables[0];


            rdgCompra.DataSource = dt;
            rdgCompra.DataBind();
            for (int i = 0; i < rdgCompra.Items.Count; i++)
            {

                string lblIdCasilla = rdgCompra.Items[i]["casilla"].Text;
                string lblIdTarifa = rdgCompra.Items[i]["tarifa"].Text;

                Label lblCasillaGrid = (Label)rdgCompra.Items[i].FindControl("lblCasillaGridNC");
                LinkButton txtconceptoGrid = (LinkButton)rdgCompra.Items[i].FindControl("txtconceptoGridNC");
                DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgCompra.Items[i].FindControl("ddlTipoFacturacionGridCompra");
                string lblIdTipoFactura = rdgCompra.Items[i]["tipoFacturacion"].Text;
                string tipo = rdgCompra.Items[i]["tipo"].Text;
                ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");
                try
                {
                    ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura;
                }
                catch
                {

                }

                DropDownList ddlcasillaGrid = (DropDownList)rdgCompra.Items[i].FindControl("ddlcasillaGridNC");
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
                if (tipo == "RENTA")
                {
                    rdgCompra.Items[i].BackColor = System.Drawing.Color.Yellow;

                }
                else
                {
                    if (txtconceptoGrid.Text == "Sin registros")
                    {
                        rdgCompra.Items[i].BackColor = System.Drawing.Color.LightPink;
                    }


                    if (ddlcasillaGrid.SelectedIndex == 0)
                    {

                        rdgCompra.Items[i].BackColor = System.Drawing.Color.LightBlue;

                    }
                    else
                    {
                        rdgCompra.Items[i].BackColor = System.Drawing.Color.White;
                    }
                }

            }
        }
        void grabarRegistroCompra(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + ddlMesCompra.SelectedValue + "/01");
                Datos.GTCOMPRAS c = new Datos.GTCOMPRAS();
                Boolean graba = false;
                string serie = txtSerieCompra.Text;
                string nNC = numFac(txtNumCompra.Text);
                string numId = txtNumIdenCompra.Text;
                int tarifa = v.validaNumInt(ddlTarifaCompra.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTCOMPRAS.Single(a => a.serie == serie && a.numFactura == nNC && a.ruc == numId && a.tarifa == tarifa && a.estado == true && a.tipo == "RENTA");
                    c = db.GTCOMPRAS.Single(a => a.sec == idIngreso);
                    if (tipo == "xml")
                    {
                        return;
                    }
                }
                catch
                {
                    graba = true;
                }
                if (tipo != "xml")
                {
                    if (ddlCasillaCompra.SelectedIndex != 0)
                        c.casilla = ddlCasillaCompra.SelectedValue;
                    else
                        c.casilla = "";
                }
                c.tipoFacturacion = v.validaNumInt(ddlTipoFacturacioCompra.SelectedValue);
                c.concepto = txtConceptoCompra.Text;
                c.@base = v.validaNum(txtBaseCompra.Text);
                c.fechaEmision = fechaInicio;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.numFactura = nNC;
                c.ruc = txtNumIdenCompra.Text;
                c.tarifa = v.validaNumInt(ddlTarifaCompra.SelectedValue);
                c.valorAlIva = v.validaNum(txtIvaCompra.Text);
                c.idMovimiento = idMovimiento;
                c.razonSocial = txtRazonCompra.Text;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.serie = txtSerieCompra.Text;
                c.numFactura = txtSerieFacCompra.Text + numFac(txtNumFacCompra.Text);
                c.numDocumento = v.validaNumInt(txtNumCompra.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                if (graba == true)
                {
                    c.tipo = "RENTA";
                    c.estado = true;
                    db.GTCOMPRAS.Add(c);
                }
                db.SaveChanges();
                for (int i = 0; i < lstConceptoCompra.Items.Count; i++)
                {
                    Datos.GTCOMPRASDETALLE det = new Datos.GTCOMPRASDETALLE();
                    det.detalle = lstConceptoCompra.Items[i].Value;
                    det.idFactura = c.sec;
                    db.GTCOMPRASDETALLE.Add(det);
                }
                db.SaveChanges();
            }
        }
        public int validaSerieNC()
        {
            Datos.GTCOMPRAS f = new Datos.GTCOMPRAS();
            string numFac = txtNumCompra.Text;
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
                    string ruc = txtNumIdenCompra.Text;
                    string serie = txtSerieCompra.Text;
                    int tarifa = v.validaNumInt(ddlTarifaCompra.SelectedValue);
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
                    lstConceptoAct.DataSource = db.GTNOTASCREDITODETALLES.Where(a => a.idNC == idSec).ToList().OrderBy(b => b.detalle);
                    lstConceptoAct.DataBind();
                }
                string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update gtCompras set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                cargaInformacionCompra();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoFacturacioCompra.SelectedValue = ((DropDownList)rdgCompra.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGridCompra")).SelectedValue;
                ddlTipoFacSV.SelectedValue = ((DropDownList)rdgCompra.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGridCompra")).SelectedValue;
                try
                {
                    ddlCasillaCompra.SelectedValue = ((DropDownList)rdgCompra.Items[e.Item.ItemIndex].FindControl("ddlcasillaGridNC")).SelectedValue;
                    lblCasillaCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("lblCasillaGridNC")).Text);
                }
                catch
                {


                }
                try
                {
                    ddlTarifaCompra.SelectedValue = item["tarifa"].Text;
                    ddlTarifaCompra0.SelectedValue = item["tarifa"].Text;
                }
                catch 
                {

                }
                
                txtSerieCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtSerieGridNC")).Text);
                txtNumCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtnumCredGridNC")).Text);
                try
                {
                    txtFechaCompra.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
                }
                catch
                {


                }

                txtNumIdenCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtRucGridNC")).Text);
                txtRazonCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtRazonSocialGridNC")).Text);
                txtConceptoCompra.Text = Server.HtmlDecode(((LinkButton)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtconceptoGridNC")).Text);
                txtConceptoCompra0.Text = Server.HtmlDecode(((LinkButton)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtconceptoGridNC")).Text);
                txtBaseCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtBaseGridNC")).Text);
                txtBaseComprasSV.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtBaseGridNC")).Text);
                txtIvaCompra.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGridNC")).Text);
                txtIvaCompra0.Text = Server.HtmlDecode(((Label)rdgCompra.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGridNC")).Text);
            }
        }
        protected void ddlTarifaNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIvaNC();
            txtBaseCompra.Focus();
        }
        void calculoIvaNC()
        {
            txtIvaCompra.Text = decimal.Round((v.validaNum(txtBaseCompra.Text) * v.validaNum(ddlTarifaCompra.SelectedValue) / 100), 2).ToString();
        }
        protected void txtBaseNC_TextChanged(object sender, EventArgs e)
        {
            calculoIvaNC();
            txtIvaCompra.Focus();
        }
        protected void ddlcasillaGridNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlcasillaGrid = (DropDownList)sender;

            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgCompra.Items[idIndex]["sec"].Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Label lblCasillaGrid = (Label)rdgCompra.Items[idIndex].FindControl("lblCasillaGridNC");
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
            if (ddlcasillaGrid.SelectedIndex != 0)
            {
                rdgCompra.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
            else
                rdgCompra.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }
        protected void btnGrabaRet_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNum(txtBaseImp.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese un valor de base');", true);
                return;
            }
            if (v.validaNum(txtPorRetRenta.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese el porcentaje de renta');", true);
                return;
            }
            if (v.validaNum(txtValorRet.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese valor de la renta');", true);
                return;
            }
            if (validaSerieRet() == 1)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Retención ya fue registrada');", true);
                return;
            }
            if (txtSerieRet.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie retención');", true);
                return;
            }
            if (txtNumCompr.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº retención');", true);
                return;
            }
            if (txtFechaRet.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisión retención');", true);
                return;
            }
            if (txtRucAgenteRet.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº de identificación retención');", true);
                return;
            }
            grabarRegistroRet("registro");
            cargaMesesRet();
            cargaInformacionRet();
            limpiar();
            //pnlMensualRet.Visible = false;
        }
        public int validaSerieRet()
        {
            Datos.GTINGRESORETE f = new Datos.GTINGRESORETE();
            string numFac = txtNumCompr.Text;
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
                    string ruc = txtRucAgenteRet.Text;
                    string serie = txtSerieRet.Text;
                    decimal porRet = v.validaNum(txtPorRetRenta.Text);
                    decimal porRetIva = v.validaNum(txtPorRetIva.Text);
                    f = db.GTINGRESORETE.Single(a => a.numComprobRetencion == numFac && a.serie == serie && a.ruc == ruc && a.estado == true && (a.porRete == porRet || a.porRetIva == porRetIva) && a.tipo == "RENTA");
                    return 1;
                }
            }
            catch
            {
                return 0;

            }

        }
        void grabarRegistroRet(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + ddlMesRet.SelectedValue + "/01");
                Datos.GTINGRESORETE c = new Datos.GTINGRESORETE();
                Boolean graba = false;
                string serie = txtSerieRet.Text;
                string numRet = numFac(txtNumCompr.Text);
                string numId = txtRucAgenteRet.Text;
                decimal porRet = v.validaNum(txtPorRetRenta.Text);
                decimal porRetIva = v.validaNum(txtPorRetIva.Text);
                int idcli = v.validaNumInt(lblIdCli.Text);
                int idRegistro = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTINGRESORETE.Single(a => a.serie == serie && a.numComprobRetencion == numRet && a.ruc == numId && a.estado == true && (a.porRete == porRet || a.porRetIva == porRetIva) && a.tipo == "RENTA");
                    c = db.GTINGRESORETE.Single(a => a.sec == idRegistro);
                    if (tipo == "xml")
                    {
                        return;
                    }
                }
                catch
                {
                    graba = true;
                }

                try
                {
                    c.serie = txtSerieRet.Text;
                    c.serieFac = txtSerieFacRet.Text;
                    c.baseIva = v.validaNum(txtBaseIva.Text);
                    c.baseRet = v.validaNum(txtBaseImp.Text);
                    c.numAutorizacion = txtNumAut.Text;
                    c.numComprobRetencion = txtNumCompr.Text;
                    c.porRete = v.validaNum(txtPorRetRenta.Text);
                    c.porRetIva = v.validaNum(txtPorRetIva.Text);
                    c.ruc = txtRucAgenteRet.Text;
                    c.valorRetRenta = v.validaNum(txtValorRet.Text);
                    c.valorRetIva = v.validaNum(txtValorRetIva.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.razonSocial = txtRazonSocialRet.Text;
                    try
                    {
                        c.fechaEmision = fechaInicio;
                    }
                    catch
                    {

                    }

                    c.numFactura = txtFacturaAsociadaRet.Text;
                    c.tipoIngresoAsociado = v.validaNumInt(ddlTipoIngreso.SelectedValue);
                    c.idCliente = idcli;
                    if (graba == true)
                    {
                        c.estado = true;
                        c.tipo = "RENTA";
                        db.GTINGRESORETE.Add(c);
                    }
                    db.SaveChanges();

                }
                catch (Exception ex)
                {
                    string ver = ex.Message;
                }
            }
        }
        void grabarRegistroValoresRet()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMovimiento);
                DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + ddlMesRet.SelectedValue + "/01");
                Datos.GTINGRESORETE c = new Datos.GTINGRESORETE();
                try
                {
                    c.fechaEmision = fechaInicio;
                }
                catch
                {

                }
                int idcli = v.validaNumInt(lblIdCli.Text);
                try
                {

                    c.baseRet = v.validaNum(txtBaseImp0.Text);
                    c.porRete = v.validaNum(txtPorRetRenta0.Text);
                    c.valorRetRenta = v.validaNum(txtValorRet0.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.tipoIngresoAsociado = v.validaNumInt(ddlTipoIngreso0.SelectedValue);
                    c.idCliente = idcli;
                    c.estado = true;
                    c.tipo = "RENTA";
                    db.GTINGRESORETE.Add(c);
                    db.SaveChanges();

                }
                catch (Exception ex)
                {
                    string ver = ex.Message;
                }
            }
        }
        //void revisaFaltantesRet()
        //{
        //    sqlMetodos sql = new sqlMetodos();
        //    DataTable dt;
        //    dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
        //        "serie,numComprobRetencion, numFactura, fechaEmision, ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva," +
        //        "porRetIva,valorRetIva,tipoIngresoAsociado from gtingresoRete where " +
        //        "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
        //    rdgCompra.DataSource = dt;
        //    rdgCompra.DataBind();
        //    for (int i = 0; i < rdgCompra.Items.Count; i++)
        //    {
        //        int numDoc = v.validaNumInt(rdgCompra.Items[i]["numDocumento"].Text);
        //        Label txtSerieGrid = (Label)rdgCompra.Items[i].FindControl("txtSerieGrid");
        //        if (i < rdgCompra.Items.Count - 1)
        //        {
        //            int diferencia = v.validaNumInt(rdgCompra.Items[i + 1]["numDocumento"].Text) - numDoc;
        //            if (diferencia > 1)
        //            {
        //                for (int j = numDoc + 1; j <= numDoc + diferencia - 1; j++)
        //                {
        //                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //                    {
        //                        Datos.GTINGRESORETE ing = new Datos.GTINGRESORETE();
        //                        ing.numDocumento = j;
        //                        ing.numFactura = numFac(j.ToString());
        //                        ing.serie = txtSerieGrid.Text;
        //                        ing.estado = true;
        //                        ing.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
        //                        ing.idCliente = v.validaNumInt(lblIdCli.Text);
        //                        ing.idServicio = v.validaNumInt(lblIdServicio.Text);
        //                        ing.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
        //                        db.GTINGRESORETE.Add(ing);
        //                        db.SaveChanges();
        //                    }
        //                }
        //            }
        //        }
        //    }
        //}
        void cargaInformacionRet()
        {
            //revisaFaltantesRet();
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            string union = "  select sec, idMovimiento, idServicio, idCliente," +
           "serie,numComprobRetencion, numFactura, fechaEmision, ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva," +
           "porRetIva,valorRetIva,tipoIngresoAsociado,numAutorizacion,tipo,serieFac from gtingresoRete where " +
           "idCliente = " + lblIdCli.Text + " and estado = 'true' and year(fechaEmision) = " + lblAnio.Text + " and month(fechaEmision) = " + ddlMesRet.SelectedValue + " order by fechaEmision ";//union and tipo = 'IVA' aumentar el año a mostrar
            dt = sql.EjecutarConsulta(union, null).Tables[0];

            //dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
            //    "serie,numComprobRetencion, numFactura, fechaEmision, ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva," +
            //    "porRetIva,valorRetIva,tipoIngresoAsociado,numAutorizacion,tipo from gtingresoRete where " +
            //    "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' " + union + " order by numComprobRetencion", null).Tables[0];
            rdgRet.DataSource = dt;
            rdgRet.DataBind();
            for (int i = 0; i < rdgRet.Items.Count; i++)
            {
                string lbltipoIngresoAsociado = rdgRet.Items[i]["tipoIngresoAsociado"].Text;
                string tipo = rdgRet.Items[i]["tipo"].Text;
                DropDownList ddltipoIngresoAsociadoGrid = (DropDownList)rdgRet.Items[i].FindControl("ddltipoIngresoAsociadoGrid");
                ddltipoIngresoAsociadoGrid.Items.Insert(0, "Seleccione tipo");
                try
                {
                    ddltipoIngresoAsociadoGrid.SelectedValue = lbltipoIngresoAsociado;
                }
                catch
                {

                }
                if (tipo == "RENTA")
                    rdgRet.Items[i].BackColor = System.Drawing.Color.Yellow;
                else
                {
                    if (ddltipoIngresoAsociadoGrid.SelectedIndex == 0)
                    {

                        rdgRet.Items[i].BackColor = System.Drawing.Color.LightBlue;
                    }
                }

            }
        }

        protected void rdgFactura_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            cargaInformacion();
        }

        protected void rdgFactura_PageSizeChanged(object sender, GridPageSizeChangedEventArgs e)
        {
            cargaInformacion();
        }

        protected void chkSinRegistro_CheckedChanged(object sender, EventArgs e)
        {
            cargaInformacion();
        }

        protected void chkRevisados_CheckedChanged(object sender, EventArgs e)
        {
            cargaInformacion();
        }

        protected void chkSinRevisar_CheckedChanged(object sender, EventArgs e)
        {
            cargaInformacion();
        }

        protected void chkTodas_CheckedChanged(object sender, EventArgs e)
        {
            cargaInformacion();
        }

        protected void RadButton1_Click(object sender, EventArgs e)
        {
            revisaFaltantes();
        }

        protected void RadButton2_Click(object sender, EventArgs e)
        {
            revisaFaltantesNC();
        }

        protected void txtNumFacNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
            ddlCasilla.Focus();
        }

        protected void txtSerieFacNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
            txtNumFacCompra.Focus();
        }

        protected void ddltipoIngresoAsociadoGrid_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddltipoIngresoAsociadoGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgRet.Items[idIndex]["sec"].Text);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idTipoIngreso = v.validaNumInt(ddltipoIngresoAsociadoGrid.SelectedValue);
                Datos.GTINGRESORETE ing = new Datos.GTINGRESORETE();
                ing = db.GTINGRESORETE.Single(a => a.sec == id);
                ing.tipoIngresoAsociado = idTipoIngreso;
                db.SaveChanges();
            }
            if (ddltipoIngresoAsociadoGrid.SelectedIndex != 0)
            {
                rdgRet.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
            else
                rdgRet.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }

        protected void txtNumIdenNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();
            string numIden = txtNumIdenCompra.Text;
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    txtRazonCompra.Text = db.GTNOTASCREDITO.Where(a => a.ruc == numIden).Last().razonSocial;
                }
            }
            catch
            {

            }
        }

        protected void txtRuc_TextChanged(object sender, EventArgs e)
        {
            string numIden = txtRuc.Text;
            try
            {
                Clases.sqlMetodos sql = new sqlMetodos();
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    txtRazonSocial.Text = sql.EjecutarConsulta("select razonSocial from GTINGRESOS where ruc = '" + numIden + "'", null).Tables[0].Rows[0][0].ToString();
                }
            }
            catch (Exception ex)
            {
                string error = ex.Message;
            }
        }

        protected void ImageButton8_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("renta1.aspx");
        }

        protected void txtSerieFacRet_TextChanged(object sender, EventArgs e)
        {
            validaExisteFacRet();
            txtFacturaAsociadaRet.Focus();
        }

        protected void txtFacturaAsociadaRet_TextChanged(object sender, EventArgs e)
        {
            validaExisteFacRet();
            txtRucAgenteRet.Focus();
        }
        void calculoPorRetRenta()
        {
            txtValorRet.Text = decimal.Round((v.validaNum(txtBaseImp.Text) * v.validaNum(txtPorRetRenta.Text) / 100), 2).ToString();
        }
        void calculoPorRetIva()
        {
            txtValorRetIva.Text = decimal.Round((v.validaNum(txtBaseIva.Text) * v.validaNum(txtPorRetIva.Text) / 100), 2).ToString();
        }

        protected void txtBaseImp_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetRenta();
            txtPorRetRenta.Focus();
        }

        protected void txtPorRetRenta_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetRenta();
            txtValorRet.Focus();
        }

        protected void txtBaseIva_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetIva();
            txtPorRetIva.Focus();
        }

        protected void txtPorRetIva_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetIva();
            txtValorRetIva.Focus();
        }

        protected void txtRucAgenteRet_TextChanged(object sender, EventArgs e)
        {
            validaExisteFacRet();
            string numIden = txtRucAgenteRet.Text;
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    txtRazonSocialRet.Text = db.GTINGRESORETE.Where(a => a.ruc == numIden).Last().razonSocial;
                }
            }
            catch
            {

            }
        }

        protected void ImageButton2_Click(object sender, ImageClickEventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow3.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void ImageButton6_Click(object sender, ImageClickEventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow4.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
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
            cargaInformacionCompra();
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

                XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                string Sxml = xmlRootNode.Item(0).InnerText;
                xdoc.LoadXml(Sxml);
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                XmlNode rucNode = xdoc.SelectSingleNode("//identificacionComprador");
                txtNumIdenCompra.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocialComprador");
                txtRazonCompra.Text = Server.HtmlDecode(razonSocial.InnerXml);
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
                    txtFechaCompra.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerieCompra.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                string txtDirNC = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumCompra.Text = nodeSec.InnerText;
                XmlNode txtSFNC = xdoc.SelectSingleNode("//numDocModificado");
                txtSerieFacCompra.Text = txtSFNC.InnerText.Substring(0, 3) + txtSFNC.InnerText.Substring(4, 3);
                txtNumFacCompra.Text = txtSFNC.InnerText.Substring(8, 9);
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                        XmlNode numIden = xdoc.SelectSingleNode("//ruc");
                        string numIdent = numIden.InnerText;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErroresNC.Text += "Nota Crédito Nº " + txtSerieCompra.Text + txtNumCompra.Text + " del cliente " + txtRazonCompra.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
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
                        txtConceptoCompra.Text = det.Descripcion;
                    cont += 1;
                }
                lstConceptoCompra.DataTextField = "Descripcion";
                lstConceptoCompra.DataValueField = "Descripcion";
                lstConceptoCompra.DataSource = listaDetalle;
                lstConceptoCompra.DataBind();
                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        baseIVA = v.validaNum(n["baseImponible"].InnerText.ToString());
                        txtBaseCompra.Text = baseIVA.ToString();
                        txtIvaCompra.Text = sumaIVA.ToString();
                        if (n["codigoPorcentaje"].InnerText.ToString() == "2")
                        {
                            ddlTarifaCompra.SelectedValue = "12";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "4")
                        {
                            ddlTarifaCompra.SelectedValue = "15";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "5")
                        {
                            ddlTarifaCompra.SelectedValue = "5";
                        }
                        if (n["codigoPorcentaje"].InnerText.ToString() == "8")
                        {
                            ddlTarifaCompra.SelectedValue = "8";
                        }
                        grabarRegistroCompra("xml");

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {
                        txtIvaCompra.Text = "0";
                        ddlTarifaCompra.SelectedValue = "0";
                        txtBaseCompra.Text = n["baseImponible"].InnerText.ToString();
                        grabarRegistroCompra("xml");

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

        protected void btnEjecutarRet_Click(object sender, EventArgs e)
        {
            DirectoryInfo di = new DirectoryInfo(Server.MapPath(@"archivosXml\" + Session["userName"].ToString()));

            foreach (var fi in di.GetFiles())
            {

                //leer archivo y hacerlo datatab
                cargaArchivosRet(fi.FullName);

            }
            string path = Server.MapPath("archivosXml/" + Session["userName"].ToString());
            DirectoryInfo directory = new DirectoryInfo(path);
            foreach (FileInfo file in directory.EnumerateFiles())
            {
                file.Delete();
            }
            cargaInformacionRet();
            limpiar();
        }
        public void cargaArchivosRet(string path)
        {
            var sql = new sqlMetodos();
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
                cargarObjetoRet(doc, fullName);
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public void cargarObjetoRet(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            //DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            //string consulta = "";
            var listaRet = new List<ret>();
            try
            {
                var xdoc = new XmlDocument();

                XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                string Sxml = xmlRootNode.Item(0).InnerText;
                xdoc.LoadXml(Sxml);
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                txtNumAut.Text = NodeAut.Item(0).InnerText;
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtRucAgenteRet.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//nombreComercial");
                txtRazonSocialRet.Text = Server.HtmlDecode(razonSocial.InnerXml);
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
                    txtFechaRet.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerieRet.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                string txtDirNC = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumCompr.Text = nodeSec.InnerText;
                XmlNode txtSFNC = xdoc.SelectSingleNode("//numDocSustento");
                txtSerieFacRet.Text = txtSFNC.InnerText.Substring(0, 3) + txtSFNC.InnerText.Substring(3, 3);
                txtFacturaAsociadaRet.Text = txtSFNC.InnerText.Substring(6, 9);
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    try
                    {
                        XmlNode numIden = xdoc.SelectSingleNode("//identificacionSujetoRetenido");
                        string numIdent = numIden.InnerText;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErroresRet.Text += "Retencion Nº " + txtSerieRet.Text + txtNumCompr.Text + " del cliente " + txtRazonSocialRet.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
                        }
                    }
                    catch
                    {

                    }
                }

                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//retenciones");
                int cont = 0;
                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new ret();
                    det.codigo = n["codigo"].InnerText;
                    det.codigoRetencion = Server.HtmlDecode(n["codigoRetencion"].InnerText);
                    det.baseImponible = n["baseImponible"].InnerText;
                    det.porcentajeRetener = n["porcentajeRetener"].InnerText;
                    det.valorRetenido = n["valorRetenido"].InnerText;
                    if (v.validaNumInt(det.codigoRetencion) < 11)
                    {
                        det.tipo = "RENTA";
                    }
                    listaRet.Add(det);
                    cont += 1;
                }
                if (listaRet.Count == 1)
                {
                    if (v.validaNumInt(listaRet[0].codigoRetencion) > 0 && v.validaNumInt(listaRet[0].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[0].BaseImponible;
                        txtPorRetIva.Text = listaRet[0].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[0].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[0].BaseImponible;
                        txtPorRetRenta.Text = listaRet[0].PorcentajeRetener;
                        txtValorRet.Text = listaRet[0].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                }
                if (listaRet.Count == 2)
                {
                    if (v.validaNumInt(listaRet[0].codigoRetencion) > 0 && v.validaNumInt(listaRet[0].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[0].BaseImponible;
                        txtPorRetIva.Text = listaRet[0].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[0].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[0].BaseImponible;
                        txtPorRetRenta.Text = listaRet[0].PorcentajeRetener;
                        txtValorRet.Text = listaRet[0].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[1].codigoRetencion) > 0 && v.validaNumInt(listaRet[1].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[1].BaseImponible;
                        txtPorRetIva.Text = listaRet[1].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[1].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[1].BaseImponible;
                        txtPorRetRenta.Text = listaRet[1].PorcentajeRetener;
                        txtValorRet.Text = listaRet[1].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                }
                if (listaRet.Count == 3)
                {
                    if (v.validaNumInt(listaRet[0].codigoRetencion) > 0 && v.validaNumInt(listaRet[0].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[0].BaseImponible;
                        txtPorRetIva.Text = listaRet[0].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[0].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[0].BaseImponible;
                        txtPorRetRenta.Text = listaRet[0].PorcentajeRetener;
                        txtValorRet.Text = listaRet[0].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[1].codigoRetencion) > 0 && v.validaNumInt(listaRet[1].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[1].BaseImponible;
                        txtPorRetIva.Text = listaRet[1].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[1].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[1].BaseImponible;
                        txtPorRetRenta.Text = listaRet[1].PorcentajeRetener;
                        txtValorRet.Text = listaRet[1].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                    if (v.validaNumInt(listaRet[2].codigoRetencion) > 0 && v.validaNumInt(listaRet[2].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[2].BaseImponible;
                        txtPorRetIva.Text = listaRet[2].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[2].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[2].BaseImponible;
                        txtPorRetRenta.Text = listaRet[2].PorcentajeRetener;
                        txtValorRet.Text = listaRet[2].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                }
                if (listaRet.Count == 4)
                {
                    if (v.validaNumInt(listaRet[0].codigoRetencion) > 0 && v.validaNumInt(listaRet[0].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[0].BaseImponible;
                        txtPorRetIva.Text = listaRet[0].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[0].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[0].BaseImponible;
                        txtPorRetRenta.Text = listaRet[0].PorcentajeRetener;
                        txtValorRet.Text = listaRet[0].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[1].codigoRetencion) > 0 && v.validaNumInt(listaRet[1].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[1].BaseImponible;
                        txtPorRetIva.Text = listaRet[1].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[1].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[1].BaseImponible;
                        txtPorRetRenta.Text = listaRet[1].PorcentajeRetener;
                        txtValorRet.Text = listaRet[1].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                    if (v.validaNumInt(listaRet[2].codigoRetencion) > 0 && v.validaNumInt(listaRet[2].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[2].BaseImponible;
                        txtPorRetIva.Text = listaRet[2].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[2].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[2].BaseImponible;
                        txtPorRetRenta.Text = listaRet[2].PorcentajeRetener;
                        txtValorRet.Text = listaRet[2].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[3].codigoRetencion) > 0 && v.validaNumInt(listaRet[3].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[3].BaseImponible;
                        txtPorRetIva.Text = listaRet[3].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[3].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[3].BaseImponible;
                        txtPorRetRenta.Text = listaRet[3].PorcentajeRetener;
                        txtValorRet.Text = listaRet[3].ValorRetenido;

                    }
                    grabarRegistroRet("xml");
                }
                limpiar();
            }

            catch (Exception ex)
            {
                var e = ex;
            }

        }

        protected void rdgRet_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "ChangePageSize")
            {
                return;
            }
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            int idSec = v.validaNumInt(item["sec"].Text);
            lblIdIngreso.Text = idSec.ToString();
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update gtIngresoRete set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                cargaInformacionRet();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoIngreso.SelectedValue = ((DropDownList)rdgRet.Items[e.Item.ItemIndex].FindControl("ddltipoIngresoAsociadoGrid")).SelectedValue;

                txtSerieFacRet.Text = Server.HtmlDecode(item["serieFac"].Text);
                txtFacturaAsociadaRet.Text = Server.HtmlDecode(item["numFactura"].Text);
                try
                {
                    txtFechaRet.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
                }
                catch
                {


                }

                txtRucAgenteRet.Text = Server.HtmlDecode(item["ruc"].Text);
                txtRazonSocialRet.Text = Server.HtmlDecode(item["razonSocial"].Text);
                txtSerieRet.Text = Server.HtmlDecode(item["serie"].Text);
                txtNumCompr.Text = Server.HtmlDecode(item["numComprobRetencion"].Text);
                txtNumAut.Text = Server.HtmlDecode(item["numAutorizacion"].Text);
                txtBaseImp.Text = Server.HtmlDecode(item["baseRet"].Text);
                txtPorRetRenta.Text = Server.HtmlDecode(item["porRete"].Text);
                txtValorRet.Text = Server.HtmlDecode(item["valorRetRenta"].Text);
                txtBaseIva.Text = Server.HtmlDecode(item["baseIva"].Text);
                txtPorRetIva.Text = Server.HtmlDecode(item["porRetIva"].Text);
                txtValorRetIva.Text = Server.HtmlDecode(item["valorRetIva"].Text);
                rdgRet.Items[e.Item.ItemIndex].BackColor = System.Drawing.Color.White;
            }
        }

        protected void imgIngRelDep_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINGRESOSRELDEP c = new Datos.GTINGRESOSRELDEP();
                if (v.validaNumInt (lblIdOtrosIngresos.Text) > 0)
                {
                    int idSec = v.validaNumInt(lblIdOtrosIngresos.Text);
                    c = db.GTINGRESOSRELDEP.Single(a => a.sec == idSec);
                }
                c.aporte = v.validaNum(txtAporte.Text);
                c.BaseImp = v.validaNum(txtBaseImpGra.Text);
                c.ImpRentaRebaja = v.validaNum(txtImpRentaRebaja.Text);
                c.decimoCuarto = v.validaNum(txtDecimoCuarto.Text);
                c.decimoTercer = v.validaNum(txtDecimoTer.Text);
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.diferencia = v.validaNum(txtDif.Text);
                c.empresa = txtEmpresa.Text;
                c.exoDis = v.validaNum(txtExoneracionDis.Text);
                c.exoTer = v.validaNum(txtExoneracionTer.Text);
                c.Fondo = v.validaNum(txtFondo.Text);
                c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.ImpRenta = v.validaNum(txtImpuestoRenta.Text);
                c.otrosIng = v.validaNum(txtOtros.Text);
                c.participacion = v.validaNum(txtParticipacion.Text);
                c.sobresueldos = v.validaNum(txtSobresueldos.Text);
                c.suedos = v.validaNum(txtSueldos.Text);
                c.valorImpEmp = v.validaNum(txtValorImpAsuEmp.Text);
                c.valorImpTra = v.validaNum(txtValorImpAsuTra.Text);
                c.valorRetOtros = v.validaNum(txtValorImpRet.Text);
                if (v.validaNumInt(lblIdOtrosIngresos.Text) == 0)
                {
                    db.GTINGRESOSRELDEP.Add(c);
                }
                db.SaveChanges();
                cargarIngRelDep();

            }
        }
        void cargarIngRelDep()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                rdgIngRelDep.DataSource = db.GTINGRESOSRELDEP.Where(a => a.idMovimiento == idMov).ToList();
                rdgIngRelDep.DataBind();
            }
        }
        protected void rdgIngRelDep_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            lblIdOtrosIngresos.Text = id.ToString();
            if (e.CommandName == "Eliminar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("delete from GTINGRESOSRELDEP where sec = " + id + "", null); 
                    cargarIngRelDep();
                }
                catch
                {
                }
            }

            if (e.CommandName == "Editar")
            {
              
                try
                {
                    txtEmpresa .Text = Server.HtmlDecode(item["empresa"].Text);
                    txtSueldos.Text = Server.HtmlDecode(item["suedos"].Text);
                    txtSobresueldos .Text = Server.HtmlDecode(item["sobresueldos"].Text);
                    txtParticipacion.Text = Server.HtmlDecode(item["participacion"].Text);
                    txtDecimoTer.Text = Server.HtmlDecode(item["decimoTercer"].Text);
                    txtDecimoCuarto.Text = Server.HtmlDecode(item["decimoCuarto"].Text);
                    txtFondo.Text = Server.HtmlDecode(item["Fondo"].Text);
                    txtOtros.Text = Server.HtmlDecode(item["otrosIng"].Text);
                    txtAporte.Text = Server.HtmlDecode(item["aporte"].Text);
                    txtExoneracionDis.Text = Server.HtmlDecode(item["exoDis"].Text);
                    txtExoneracionTer.Text = Server.HtmlDecode(item["exoTer"].Text);
                    txtImpuestoRenta.Text = Server.HtmlDecode(item["ImpRenta"].Text);
                    txtBaseImpGra.Text = Server.HtmlDecode(item["BaseImp"].Text);
                    txtImpRentaRebaja.Text = Server.HtmlDecode(item["ImpRentaRebaja"].Text);
                    txtValorImpRet.Text = Server.HtmlDecode(item["valorRetOtros"].Text);
                    txtValorImpAsuEmp.Text = Server.HtmlDecode(item["valorImpEmp"].Text);
                    txtValorImpAsuTra.Text = Server.HtmlDecode(item["valorImpTra"].Text);
                    txtDif.Text = Server.HtmlDecode(item["diferencia"].Text);
                }
                catch
                {

                }

            }
        }

        protected void imgGasBieInm_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTGASTOSBIENES c = new Datos.GTGASTOSBIENES();

                c.avaluo = v.validaNum(txtAvaluoG.Text);
                c.avaluoRenta = v.validaNum(txtAvaluoRenta.Text);
                c.avaluoOtrosActivos = v.validaNum(txtAvalutosOtros.Text);
                c.clave = txtClaveCat.Text;
                c.detalle = ddlDetBie.SelectedValue;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.predio = txtPredio.Text;
                c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                db.GTGASTOSBIENES.Add(c);
                db.SaveChanges();
                cargarGasBienInm();
            }
        }
        void cargarGasBienInm()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                rdgGastosInm.DataSource = db.GTGASTOSBIENES.Where(a => a.idMovimiento == idMov).ToList();
                rdgGastosInm.DataBind();
            }
        }

        protected void rdgGastosInm_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("delete from GTGASTOSBIENES where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarGasBienInm();
        }


        void extraeInfoPersonal()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                List<int?> c = new List<int?>();
                DateTime fecInicial = Convert.ToDateTime(lblAnio.Text + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(lblAnio.Text + "/12" + "/31 23:59:59");
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                c = act("775", 1);
                txtAlimentacion.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();

                c = act("776", 1);
                txtVivienda.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();

                c = act("773", 1);
                txtEducacion.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();

                c = act("774", 1);
                txtSalud.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();

                c = act("777", 1);
                txtVestimenta.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();

                c = act("796", 1);
                txtTurismo.Text = db.GTCOMPRAS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla != "434" && c.Contains(a.tipoFacturacion)).Sum(b => b.@base).ToString();


            }
        }
        public List<int?> act(string casilla, int tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                List<int?> c = new List<int?>();
                if (tipo == 1)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaVentas == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 2)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaCompras == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 3)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaVentas1 == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                if (tipo == 4)
                {
                    var tf = db.GTACTIVIDADESPARAM.Where(a => a.casillaRentaCompras1 == casilla);
                    foreach (var a in tf)
                    {
                        c.Add(a.idActividad);
                    }
                }
                return c;
            }
        }

        protected void InfMensual_CheckedChanged(object sender, EventArgs e)
        {
            if (rdbDetalladaIng.Checked == true)
            {
                pnlInfMensual.Visible = true;
                pnlSoloValores.Visible = false;
            }

            else
            {
                pnlSoloValores.Visible = true;
                pnlInfMensual.Visible = false;
            }

        }

        protected void SoloValores_CheckedChanged(object sender, EventArgs e)
        {

            if (rdbDetalladaIng.Checked == true)
            {
                pnlInfMensual.Visible = true;
                pnlSoloValores.Visible = false;
            }

            else
            {
                pnlSoloValores.Visible = true;
                pnlInfMensual.Visible = false;
            }
        }

        protected void rdbMensualRet_CheckedChanged(object sender, EventArgs e)
        {
            if (rdbSoloValoresRet.Checked == true)
            {
                pnlMensualRet.Visible = false;
                pnlValoresRet.Visible = true;
            }
            else
            {
                pnlMensualRet.Visible = true;
                pnlValoresRet.Visible = false;
            }
        }

        protected void rdbValoresRet_CheckedChanged(object sender, EventArgs e)
        {
            if (rdbSoloValoresRet.Checked == true)
            {
                pnlMensualRet.Visible = false;
                pnlValoresRet.Visible = true;
            }
            else
            {
                pnlMensualRet.Visible = true;
                pnlValoresRet.Visible = false;
            }
        }

        protected void RadioButton1_CheckedChanged(object sender, EventArgs e)
        {
            if (rdbDetalladaCompra.Checked == true)
            {
                pnlMensualComp.Visible = true;
                pnlValoresCompra.Visible = false;
            }

            else
            {
                pnlMensualComp.Visible = true;
                pnlValoresCompra.Visible = false;
            }
        }

        protected void RadioButton2_CheckedChanged(object sender, EventArgs e)
        {
            if (rdbSoloValoresCompra.Checked == true)
            {
                pnlMensualComp.Visible = false;
                pnlValoresCompra.Visible = true;
            }

            else
            {
                pnlMensualComp.Visible = true;
                pnlValoresCompra.Visible = false;
            }
        }

        protected void rdgMeses_ItemCommand(object sender, GridCommandEventArgs e)
        {

            GridDataItem item = e.Item as GridDataItem;
            int numMes = v.validaNumInt(item["NumMes"].Text);
            ddlMesInicio.SelectedValue = numMes.ToString();
            lblMesIngresos.Text = "MES: " + ddlMesInicio.SelectedItem.Text;
            //if (e.CommandName == "agregar")
            //{
            //    if (SoloValores.Checked == false && InfMensual.Checked == false)
            //    {
            //        ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Seleccione una opción en agregar información');", true);
            //        return;
            //    }

            //}
            if (e.CommandName == "detalles")
            {
                cargaInformacion();
                rdgFactura.Visible = true;

                //string script = "function f(){$find(\"" + rdwFactura.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                //ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            }

        }

        protected void rdgMenRet_ItemCommand(object sender, GridCommandEventArgs e)
        {

            GridDataItem item = e.Item as GridDataItem;
            int numMes = v.validaNumInt(item["NumMes"].Text);
            ddlMesRet.SelectedValue = numMes.ToString();
            lblMesRete.Text = "MES: " + ddlMesRet.SelectedItem.Text;
            //if (e.CommandName == "agregar")
            //{
            //    if (rdbMensualRet.Checked == false && rdbValoresRet.Checked == false)
            //    {
            //        ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Seleccione una opción en agregar información');", true);
            //        return;
            //    }

            //}
            if (e.CommandName == "detalles")
            {
                cargaInformacionRet();
                rdgRet.Visible = true;
            }
        }

        protected void ImageButton4_Click(object sender, ImageClickEventArgs e)
        {
            if (ddlTipoFac1.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Seleccione tipo de factura');", true);
                return;

            }
            //grabarRegistroValores();
            grabarRegistro("valores");
            cargaInformacion();
            cargaMeses();
            cargaSoloValores();
            limpiar();
            ddlTipoFac1.Focus();
            //pnlSoloValores.Visible = false;
            //rdbSoloValoresIng.Checked = false;
            //rdgFactura.Visible = false;
        }

        protected void btnOtroTipoIng_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINGRESOSOTROS c = new Datos.GTINGRESOSOTROS();
                int idMov = v.validaNumInt(lblIdMovimiento.Text);

                try
                {
                    c = db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov);
                    c.divNoRes = v.validaNum(txtDividendosNoRes.Text);
                    c.divRes = v.validaNum(txtDividendosRes.Text);
                    c.rendFin = v.validaNum(txtRendFin.Text);
                    c.ingExt = v.validaNum(txtIngProv.Text);
                    c.ingresoCFC = v.validaNum(txtIngCFC.Text);
                    c.otros = v.validaNum(txtOtrasRentas.Text);
                    c.regalias = v.validaNum(txtRegalias.Text);
                    c.valorRetenidoExt = v.validaNum(txtRetencionesExt.Text);
                }

                catch
                {
                    c.divNoRes = v.validaNum(txtDividendosNoRes.Text);
                    c.divRes = v.validaNum(txtDividendosRes.Text);
                    c.rendFin = v.validaNum(txtRendFin.Text);
                    c.ingExt = v.validaNum(txtIngProv.Text);
                    c.ingresoCFC = v.validaNum(txtIngCFC.Text);
                    c.otros = v.validaNum(txtOtrasRentas.Text);
                    c.regalias = v.validaNum(txtRegalias.Text);
                    c.valorRetenidoExt = v.validaNum(txtRetencionesExt.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    db.GTINGRESOSOTROS.Add(c);
                }
                db.SaveChanges();
            }
        }
        void cargaOtroTipoIng()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTINGRESOSOTROS c = new Datos.GTINGRESOSOTROS();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTINGRESOSOTROS.Single(a => a.idMovimiento == idMov);
                    txtDividendosNoRes.Text = c.divNoRes.ToString();
                    txtDividendosRes.Text = c.divRes.ToString();
                    txtRendFin.Text = c.rendFin.ToString();
                    txtIngProv.Text = c.ingExt.ToString();
                    txtIngCFC.Text = c.ingresoCFC.ToString();
                    txtOtrasRentas.Text = c.otros.ToString();
                    txtRegalias.Text = c.regalias.ToString();
                    txtRetencionesExt.Text = c.valorRetenidoExt.ToString();
                }
                catch
                {

                }

            }
        }


        protected void btnInformativo_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINGRESOINFORMATIVO c = new Datos.GTINGRESOINFORMATIVO();
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                try
                {

                    c = db.GTINGRESOINFORMATIVO.Single(a => a.idMovimiento == idMov);
                    c.informativo = v.validaNum(txtVentas.Text);

                }
                catch
                {
                    c.informativo = v.validaNum(txtVentas.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    db.GTINGRESOINFORMATIVO.Add(c);

                }
                db.SaveChanges();
            }
        }
        void cargaInformativo()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTINGRESOINFORMATIVO c = new Datos.GTINGRESOINFORMATIVO();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTINGRESOINFORMATIVO.Single(a => a.idMovimiento == idMov);
                    txtVentas.Text = c.informativo.ToString();
                }
                catch
                {

                }

            }
        }

        protected void btnRentaExcenta_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTRENTASEXENTAS c = new Datos.GTRENTASEXENTAS();
                try
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTRENTASEXENTAS.Single(a => a.idMovimiento == idMov);
                    c.loteria = v.validaNum(txtIngLoteria.Text);
                    c.bonificacion = v.validaNum(txtBonificacion.Text);
                    c.decimo = v.validaNum(txtDecimo.Text);
                    c.exoneracion1 = v.validaNum(txtExo1.Text);
                    c.exoneracion2 = v.validaNum(txtExo2.Text);
                    c.ExoBananera = v.validaNum(txtExoBan.Text);
                    c.ExoAgroExp = v.validaNum(txtExoAgro.Text);
                    c.herencia = v.validaNum(txtHerencia.Text);
                    c.impHerencia = v.validaNum(txtHerenciaImp.Text);
                    c.impLoteria = v.validaNum(txtInglotImp.Text);
                    c.otros = v.validaNum(txtOtrosIngEx.Text);
                    c.pensiones = v.validaNum(txtPensiones.Text);
                    c.pronosticoDep = v.validaNum(txtPronosticosDep.Text);
                    c.rendimientos = v.validaNum(txtRendimiento.Text);



                }
                catch
                {
                    c.loteria = v.validaNum(txtIngLoteria.Text);
                    c.bonificacion = v.validaNum(txtBonificacion.Text);
                    c.decimo = v.validaNum(txtDecimo.Text);
                    c.exoneracion1 = v.validaNum(txtExo1.Text);
                    c.exoneracion2 = v.validaNum(txtExo2.Text);
                    c.ExoBananera = v.validaNum(txtExoBan.Text);
                    c.ExoAgroExp = v.validaNum(txtExoAgro.Text);
                    c.herencia = v.validaNum(txtHerencia.Text);
                    c.impHerencia = v.validaNum(txtHerenciaImp.Text);
                    c.impLoteria = v.validaNum(txtInglotImp.Text);
                    c.otros = v.validaNum(txtOtrosIngEx.Text);
                    c.pensiones = v.validaNum(txtPensiones.Text);
                    c.pronosticoDep = v.validaNum(txtPronosticosDep.Text);
                    c.rendimientos = v.validaNum(txtRendimiento.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    db.GTRENTASEXENTAS.Add(c);
                }
                db.SaveChanges();
            }
        }
        void cargaRentExcenta()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTRENTASEXENTAS c = new Datos.GTRENTASEXENTAS();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTRENTASEXENTAS.Single(a => a.idMovimiento == idMov);
                    txtIngLoteria.Text = c.loteria.ToString();
                    txtBonificacion.Text = c.bonificacion.ToString();
                    txtDecimo.Text = c.decimo.ToString();
                    txtExo1.Text = c.exoneracion1.ToString();
                    txtExo2.Text = c.exoneracion2.ToString();
                    txtExoBan.Text = c.ExoBananera.ToString();
                    txtExoAgro.Text = c.ExoAgroExp.ToString();
                    txtHerencia.Text = c.herencia.ToString();
                    txtHerenciaImp.Text = c.impHerencia.ToString();
                    txtInglotImp.Text = c.impLoteria.ToString();
                    txtOtrosIngEx.Text = c.otros.ToString();
                    txtPensiones.Text = c.pensiones.ToString();


                    txtRendimiento.Text = c.rendimientos.ToString();
                }
                catch
                {

                }
                DateTime fecInicial = Convert.ToDateTime(lblAnio.Text + "/01" + "/01 00:00:00");
                DateTime fecFinal = Convert.ToDateTime(lblAnio.Text + "/12" + "/31 23:59:59");
                int idCli = v.validaNumInt(lblIdCli.Text);


                decimal ingresos = v.validaNum(db.GTINGRESOS.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "688").Sum(b => b.@base).ToString());
                decimal egresos = v.validaNum(db.GTNOTASCREDITO.Where(a => a.fechaEmision >= fecInicial && a.fechaEmision <= fecFinal && a.estado == true && a.idCliente == idCli && a.casilla == "688").Sum(b => b.@base).ToString());

                txtPronosticosDep.Text = (ingresos - egresos).ToString();//c.pronosticoDep.ToString();
            }
        }

        protected void btnGastosEmpleados_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTGASTOSEMP c = new Datos.GTGASTOSEMP();
                try
                {

                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSEMP.Single(a => a.idMovimiento == idMov);
                    c.aporteP = v.validaNum(txtAportePat.Text);
                    c.decimos = v.validaNum(txtDec.Text);
                    c.numEmpleados = v.validaNumInt(txtNumEmp.Text);
                    c.sueldo = v.validaNum(txtSueldosCom.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    c.tipoFacturacion = v.validaNumInt(ddlTipoFacEmp.SelectedValue);
                    c.fondosReseva = v.validaNum(txtFondos.Text);

                }
                catch
                {
                    c.aporteP = v.validaNum(txtAportePat.Text);
                    c.decimos = v.validaNum(txtDec.Text);
                    c.numEmpleados = v.validaNumInt(txtNumEmp.Text);
                    c.sueldo = v.validaNum(txtSueldosCom.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    c.fondosReseva = v.validaNum(txtFondos.Text);
                    c.tipoFacturacion = v.validaNumInt(ddlTipoFacEmp.SelectedValue);
                    db.GTGASTOSEMP.Add(c);

                }
                db.SaveChanges();
            }
        }
        void cargaGastosEmp()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTGASTOSEMP c = new Datos.GTGASTOSEMP();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSEMP.Single(a => a.idMovimiento == idMov);
                    txtAportePat.Text = c.aporteP.ToString();
                    txtDec.Text = c.decimos.ToString();
                    txtNumEmp.Text = c.numEmpleados.ToString();
                    txtSueldosCom.Text = c.sueldo.ToString();
                    ddlTipoFacEmp.SelectedValue = c.tipoFacturacion.ToString();
                    txtFondos.Text = c.fondosReseva.ToString();
                    lblTotalGastosDep.Text = (c.aporteP+ c.decimos+ c.sueldo+ c.fondosReseva).ToString();
                }
                catch
                {

                }

            }
        }
        protected void imgTipoActivo_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTGASTOSDEPRECIACION c = new Datos.GTGASTOSDEPRECIACION();
                    c.idTipoActivo = ddlTipoActivo.SelectedValue;
                    c.detalleEspecifico = txtDetalleEsp.Text;
                    c.detalleGeneral = txtDetalleGen.Text;
                    c.fecha = txtFechaCompraDep.SelectedDate;
                    c.valor = v.validaNum(txtValorCompra.Text.Replace(".", ","));
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    c.depAcum = v.validaNum(txtDepAcum.Text);
                    c.depAnios = v.validaNumInt(txtDepAnios.Text);
                    c.depAun = ddlDepAun.SelectedValue;
                    c.depDias = v.validaNumInt(txtDepDias.Text);
                    c.depDiasResta = v.validaNumInt(txtDiasRestDep.Text);
                    c.depDiasTrans = v.validaNumInt(txtDiasDep.Text);
                    c.depMeses = v.validaNumInt(txtDepMeses.Text);
                    c.depPeriodoAna = v.validaNum(txtDepPeriodo.Text);
                    c.depSaldo = v.validaNum(txtSaldoDep.Text);
                    c.diasCalc = v.validaNumInt(txtDiasCalcDep.Text);
                    c.fecActDep = txtFecActDep.SelectedDate;
                    try
                    {

                        c.fecFinDep = Convert.ToDateTime(txtFecFinDepT.Text);

                    }
                    catch
                    {

                    }

                    c.porDep = v.validaNum(txtPorDep.Text);
                    c.tipoFacturacion = v.validaNumInt(ddlTipoFacDep.SelectedValue);
                    c.valorDepAnual = v.validaNum(txtValorDepAnual.Text);
                    db.GTGASTOSDEPRECIACION.Add(c);
                    db.SaveChanges();
                    cargarGasTipoActivo();
                }
                catch
                {

                }

            }
        }
        void cargarGasTipoActivo()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                rdgGasDep.DataSource = db.GTGASTOSDEPRECIACION.Where(a => a.idMovimiento == idMov).ToList();
                rdgGasDep.DataBind();

                for (int i = 0; i < rdgGasDep.Items.Count; i++)
                {
                    string lblIdTipoFactura = rdgGasDep.Items[i]["tipoFacturacion"].Text;

                    DropDownList ddlTipoFacturacionGrid = (DropDownList)rdgGasDep.Items[i].FindControl("ddlTipoFacturacionGrid");

                    ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");
                    try
                    {
                        ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura;
                    }
                    catch
                    {

                    }


                    if (ddlTipoFacturacionGrid.SelectedIndex == 0)
                    {

                        rdgGasDep.Items[i].BackColor = System.Drawing.Color.LightBlue;
                    }
                    else
                    {

                        rdgGasDep.Items[i].BackColor = System.Drawing.Color.White;

                    }

                }
            }
        }
        protected void rdgGasDep_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("delete from GTGASTOSDEPRECIACION where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarGasTipoActivo();
        }


        protected void btnGastosPers_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTGASTOSPERSONALES c = new Datos.GTGASTOSPERSONALES();
                try
                {

                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov);
                    c.alimentacion = v.validaNum(txtAlimentacion.Text);
                    c.aplicaTituloPregunta = ddlTitPre.SelectedValue;
                    c.cargasFamPregunta = ddlCargasFam.SelectedValue;
                    c.educacion = v.validaNum(txtEducacion.Text);
                    c.ejercicioFiscalPregunta = ddlEjerFis.SelectedValue;
                    c.numCargas = v.validaNumInt(ddlNumCargasFam.Text);
                    c.salud = v.validaNum(txtSalud.Text);
                    c.turismo = v.validaNum(txtTurismo.Text);
                    c.vestimenta = v.validaNum(txtVestimenta.Text);
                    c.vivienda = v.validaNum(txtVivienda.Text);
                    c.informacion = ddlInfo.SelectedValue;
                }
                catch
                {
                    c.alimentacion = v.validaNum(txtAlimentacion.Text);
                    c.aplicaTituloPregunta = ddlTitPre.SelectedValue;
                    c.cargasFamPregunta = ddlCargasFam.SelectedValue;
                    c.educacion = v.validaNum(txtEducacion.Text);
                    c.ejercicioFiscalPregunta = ddlEjerFis.SelectedValue;
                    c.numCargas = v.validaNumInt(ddlNumCargasFam.Text);
                    c.salud = v.validaNum(txtSalud.Text);
                    c.turismo = v.validaNum(txtTurismo.Text);
                    c.vestimenta = v.validaNum(txtVestimenta.Text);
                    c.vivienda = v.validaNum(txtVivienda.Text);
                    c.informacion = ddlInfo.SelectedValue;
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    db.GTGASTOSPERSONALES.Add(c);

                }
                db.SaveChanges();
            }
        }
        void cargaGastosPer()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTGASTOSPERSONALES c = new Datos.GTGASTOSPERSONALES();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSPERSONALES.Single(a => a.idMovimiento == idMov);
                    txtAlimentacion.Text = c.alimentacion.ToString();
                    ddlTitPre.SelectedValue = c.aplicaTituloPregunta;
                    ddlCargasFam.SelectedValue = c.cargasFamPregunta;
                    txtEducacion.Text = c.educacion.ToString();
                    ddlEjerFis.SelectedValue = c.ejercicioFiscalPregunta;
                    ddlNumCargasFam.Text = c.numCargas.ToString();
                    txtSalud.Text = c.salud.ToString();
                    txtTurismo.Text = c.turismo.ToString();
                    txtVestimenta.Text = c.vestimenta.ToString();
                    txtVivienda.Text = c.vivienda.ToString();
                    ddlInfo.SelectedValue = c.informacion;
                    cargaTipoFacEmp();
                }
                catch
                {

                }

            }
        }

        protected void btnRebaja_Click(object sender, ImageClickEventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTGASTOSREBAJAS c = new Datos.GTGASTOSREBAJAS();
                try
                {

                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSREBAJAS.Single(a => a.idMovimiento == idMov);
                    c.exoneracion = v.validaNum(txtExone.Text);
                    c.rentasExterior = v.validaNum(txtOtrasRentasExt.Text);
                    c.rentasLocales = v.validaNum(txtOtrasRentasLoc.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);

                }
                catch
                {
                    c.exoneracion = v.validaNum(txtExone.Text);
                    c.rentasExterior = v.validaNum(txtOtrasRentasExt.Text);
                    c.rentasLocales = v.validaNum(txtOtrasRentasLoc.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    db.GTGASTOSREBAJAS.Add(c);

                }
                db.SaveChanges();
            }
        }
        void cargaRebajas()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.GTGASTOSREBAJAS c = new Datos.GTGASTOSREBAJAS();
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    c = db.GTGASTOSREBAJAS.Single(a => a.idMovimiento == idMov);
                    txtExone.Text = c.exoneracion.ToString();
                    txtOtrasRentasExt.Text = c.rentasExterior.ToString();
                    txtOtrasRentasLoc.Text = c.rentasLocales.ToString();
                }
                catch
                {

                }

            }
        }

        protected void btnGrabaRet0_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNum(txtBaseImp0.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese un valor de base');", true);
                return;
            }
            if (v.validaNum(txtPorRetRenta0.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese el porcentaje de renta');", true);
                return;
            }
            if (v.validaNum(txtValorRet0.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese valor de la renta');", true);
                return;
            }
            grabarRegistroValoresRet();
            cargaMesesRet();
            cargaInformacionRet();
            txtBaseImp0.Text = "";
            txtPorRetRenta0.Text = "";
            txtValorRet0.Text = "";
            pnlValoresRet.Visible = false;
        }

        protected void txtBaseImp0_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetRentaSV();
            txtPorRetRenta0.Focus();
        }
        void calculoPorRetRentaSV()
        {
            txtValorRet0.Text = decimal.Round((v.validaNum(txtBaseImp0.Text) * v.validaNum(txtPorRetRenta0.Text) / 100), 2).ToString();
        }

        protected void txtPorRetRenta0_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetRentaSV();
            txtValorRet0.Focus();
        }

        protected void btnGrabaCompraSV_Click(object sender, ImageClickEventArgs e)
        {

            if (v.validaNum(txtBaseComprasSV.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese un valor de base');", true);
                return;
            }
            grabarRegistroValoresC();
            cargaMesesC();
            cargaInformacionCompra();
            limpiar();
            //pnlValoresRet.Visible = false;
        }

        protected void rdgMesCom_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int numMes = v.validaNumInt(item["NumMes"].Text);
            ddlMesCompra.SelectedValue = numMes.ToString();
            lblMesCompra.Text = "MES: " + ddlMesCompra.SelectedItem.Text;
            //if (e.CommandName == "agregar")
            //{
            //    if (rdbMensualRet.Checked == false && rdbValoresRet.Checked == false)
            //    {
            //        ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Seleccione una opción en agregar información');", true);
            //        return;
            //    }

            //}
            if (e.CommandName == "detalles")
            {
                cargaInformacionCompra();
                rdgCompra.Visible = true;
            }
        }

        protected void ddlTipoActivo_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaInfoDep();
                verificarIngresosCliente();
        }
        void cargaInfoDep()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int id = v.validaNumInt(ddlTipoActivo.SelectedValue);
                Datos.GTACTIVOSFIJOSPARAM af = new Datos.GTACTIVOSFIJOSPARAM();
                af = db.GTACTIVOSFIJOSPARAM.Single(a => a.idTipoActivo == id);
                txtPorDep.Text = af.porcentaje.ToString();
                txtDepAnios.Text = af.vidaUtil.ToString();
                txtDepMeses.Text = af.meses.ToString();
                txtDepDias.Text = af.dias.ToString();
                decimal diasActual = v.validaNum(txtDiasDep.Text);
                decimal diasTotalDep = v.validaNum(txtDepDias.Text);
                decimal diasRestantes = diasTotalDep - diasActual;
                txtDiasRestDep.Text = diasRestantes.ToString();
            }
        }
        void cargaAf()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {

                ddlTipoActivo.DataSource = db.GTACTIVOSFIJOSPARAM.ToList();
                ddlTipoActivo.DataTextField = "descripcion";
                ddlTipoActivo.DataValueField = "idTipoActivo";
                ddlTipoActivo.DataBind();

            }
        }

        protected void ddlTipoFacturacionGridDep_SelectedIndexChanged(object sender, EventArgs e)
        {
            DropDownList ddlTipoFacturacionGrid = (DropDownList)sender;
            GridDataItem RowNo = (sender as DropDownList).Parent.Parent as GridDataItem;
            int index = RowNo.RowIndex;
            int idIndex = RowNo.ItemIndex;
            int id = v.validaNumInt(rdgGasDep.Items[idIndex]["sec"].Text);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idActividad = v.validaNumInt(ddlTipoFacturacionGrid.SelectedValue);
                Datos.GTGASTOSDEPRECIACION ing = new Datos.GTGASTOSDEPRECIACION();
                ing = db.GTGASTOSDEPRECIACION.Single(a => a.sec == id);
                ing.tipoFacturacion = idActividad;
                db.SaveChanges();
            }
            if (ddlTipoFacturacionGrid.SelectedIndex != 0)
            {
                rdgGasDep.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
            else
                rdgGasDep.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
        }

        protected void ddlTarifa0_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIvaValores();
        }
        void calculoIvaValores()
        {
            txtIva0.Text = decimal.Round((v.validaNum(txtBase1.Text) * v.validaNum(ddlTarifa0.SelectedValue) / 100), 2).ToString();
        }

        protected void txtBase1_TextChanged(object sender, EventArgs e)
        {
            calculoIvaValores();
        }

        protected void txtBaseComprasSV_TextChanged(object sender, EventArgs e)
        {
            calculoIvaCSV();
        }

        protected void ddlTarifaCompra0_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIvaCSV();
        }
        void calculoIvaCSV()
        {
            txtIvaCompra0.Text = decimal.Round((v.validaNum(txtBaseComprasSV.Text) * v.validaNum(ddlTarifaCompra0.SelectedValue) / 100), 2).ToString();
        }

        protected void ddlInfo_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaTipoFacEmp();
        }
        void cargaTipoFacEmp()
        {
            if (ddlInfo.SelectedValue == "Automatico")
            {
                ddlNumCargasFam.Enabled = false;
                txtAlimentacion.Enabled = false;
                txtVivienda.Enabled = false;
                txtEducacion.Enabled = false;
                txtVestimenta.Enabled = false;
                txtSalud.Enabled = false;
                txtTurismo.Enabled = false;
            }
            if (ddlInfo.SelectedValue == "Manual")
            {
                ddlNumCargasFam.Enabled = true;
                txtAlimentacion.Enabled = true;
                txtVivienda.Enabled = true;
                txtEducacion.Enabled = true;
                txtVestimenta.Enabled = true;
                txtSalud.Enabled = true;
                txtTurismo.Enabled = true;
            }
        }
    }
}

