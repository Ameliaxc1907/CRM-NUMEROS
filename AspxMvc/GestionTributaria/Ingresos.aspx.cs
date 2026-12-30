using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml; // Para XmlDocument
using Telerik.Web.UI;
using System.Xml.Linq;
namespace AspxMvc.GestionTributaria
{
    public partial class Ingresos : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();

        private Dictionary<string, string> descripcionesCasillas;

        private sealed class ActividadCatalogo
        {
            public int idActividad { get; set; }
            public string descripcion { get; set; }
        }

        private sealed class TarifaCatalogo
        {
            public string descripcion { get; set; }
            public string valor { get; set; }
        }

        private sealed class CasillaCatalogo
        {
            public string idCasilla { get; set; }
            public string descripcion { get; set; }
            public bool? ventas { get; set; }
            public bool? notasCredVentas { get; set; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            var btnExportarExcelGeneral = RadMultiPage2.FindControl("INGRESO")?.FindControl("btnExportarExcelGeneral");
            if (btnExportarExcelGeneral != null)
            {
                ScriptManager.GetCurrent(this)?.RegisterPostBackControl(btnExportarExcelGeneral);
            }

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
                lblIdCli.Text = Session["idCliente"].ToString();
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                lblIdServicio.Text = Session["idServicio"].ToString();
                lblIdMovimiento.Text = Session["idMovimiento"].ToString();
                if (ArrastreIvaSriService.EsModoAgenteHabilitado())
                {
                    IntentarRecuperarRetencionesAgentePendiente(idCli, v.validaNumInt(lblIdMovimiento.Text));
                }

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMovi = v.validaNumInt(lblIdMovimiento.Text);
                    db.GTINICIAL.AsNoTracking().Where(a => a.sec == idMovi).Select(a => a.sec).Single();

                    List<TarifaCatalogo> tarifas = db.PORCENTAJEIVA.AsNoTracking()
                        .Where(a => a.estadoTributario == "A")
                        .OrderBy(a => a.Valor)
                        .Select(a => new TarifaCatalogo { descripcion = a.descripcion, valor = a.Valor })
                        .ToList();
                    List<ActividadCatalogo> actividades = db.GTACTIVIDADESPARAM.AsNoTracking()
                        .Where(a => a.tipo == "I" || a.tipo == "T")
                        .OrderBy(a => a.descripcion)
                        .Select(a => new ActividadCatalogo { idActividad = a.idActividad, descripcion = a.descripcion })
                        .ToList();
                    List<CasillaCatalogo> casillas = db.GTCASILLAS.AsNoTracking()
                        .OrderBy(a => a.idCasilla)
                        .Select(a => new CasillaCatalogo
                        {
                            idCasilla = a.idCasilla,
                            descripcion = a.descripcion,
                            ventas = a.ventas,
                            notasCredVentas = a.notasCredVentas
                        })
                        .ToList();

                    descripcionesCasillas = casillas
                        .Where(a => !string.IsNullOrEmpty(a.idCasilla))
                        .GroupBy(a => a.idCasilla)
                        .ToDictionary(a => a.Key, a => a.Select(b => b.descripcion).FirstOrDefault() ?? "");

                    cargaTarifa(tarifas);
                    cargaTarifaNC(tarifas);
                    cargaCasillas(casillas);
                    cargaCasillasNC(casillas);
                    cargaTipoFac(actividades);
                    cargaCliente(db, idCli);
                    cargaTipoAsociado(actividades);
                }
                focos();
                focoNC();
                focosRete();
                ConfigArchivos();
                cargaInformacion();
                cargaInformacionNC();
                cargaInformacionRet();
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
  "{document.getElementById('" + txtFechaEmi.ClientID +
  "').focus();return false;}} else {return true}; ");
            txtFechaEmi.Attributes.Add("onkeydown",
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
                "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from gtingresos where " +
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
                                ing.tipo = "IVA";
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
                "serie,numNotaCred, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                "valorIva,numDocumento,serieFac from gtNotasCredito where " +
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
                                Datos.GTNOTASCREDITO ing = new Datos.GTNOTASCREDITO();
                                ing.numDocumento = j;
                                ing.numFactura = numFac(j.ToString());
                                ing.serie = txtSerieGrid.Text;
                                ing.concepto = "Sin registros";
                                ing.estado = true;
                                ing.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                                ing.idCliente = v.validaNumInt(lblIdCli.Text);
                                ing.idServicio = v.validaNumInt(lblIdServicio.Text);
                                ing.idUserIngreso = v.validaNumInt(Session["userId"].ToString());

                                db.GTNOTASCREDITO.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }
        DataTable GetIngresosDataTable()
        {
            string cond = "";
            if (chkTodas.Checked == false)
            {
                //if (chkSinRegistro.Checked == true)
                //{
                //    cond = " and concepto = 'Sin registros'";
                //}
                if (chkRevisados.Checked == true)
                {
                    cond = " and (tipoFacturacion IS NOT NULL and  tipoFacturacion <> 0) AND (casilla IS NOT NULL and casilla <> '')";
                }
                if (chkSinRevisar.Checked == true)
                {
                    cond = " and ((tipoFacturacion IS NULL OR  tipoFacturacion = 0) or (casilla IS NULL OR casilla = '')) and concepto <> 'Sin registros'";
                }
            }
            if (!string.IsNullOrEmpty(txtFiltroNum_Fac.Text)) {
                string f = txtFiltroNum_Fac.Text.Trim();
                cond += " and (numFactura like '%" + f + "%' or CAST(numDocumento AS VARCHAR) like '%" + f + "%' or serie like '%" + f + "%')";
            }
            if (!string.IsNullOrEmpty(txtFiltroRazon_Fac.Text)) {
                cond += " and razonSocial like '%" + txtFiltroRazon_Fac.Text.Trim() + "%'";
            }
            if (!string.IsNullOrEmpty(txtFiltroConcepto_Fac.Text)) {
                cond += " and concepto like '%" + txtFiltroConcepto_Fac.Text.Trim() + "%'";
            }
            string orderBy = "order by numDocumento";
            if (chkOrdenarRuc.Checked && chkOrdenarFecha.Checked)
            {
                orderBy = "order by CASE WHEN TRY_CAST(ruc AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(ruc AS decimal(18,0)) " + ddlDirRuc.SelectedValue + ", fechaEmision " + ddlDirFecha.SelectedValue;
            }
            else if (chkOrdenarRuc.Checked)
            {
                orderBy = "order by CASE WHEN TRY_CAST(ruc AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(ruc AS decimal(18,0)) " + ddlDirRuc.SelectedValue;
            }
            else if (chkOrdenarFecha.Checked)
            {
                orderBy = "order by fechaEmision " + ddlDirFecha.SelectedValue;
            }

            sqlMetodos sql = new sqlMetodos();
            return sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion," +
                "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva," +
                "ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from gtingresos where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' " + cond + " " + orderBy, null).Tables[0];
        }

        protected void rdgFactura_NeedDataSource(object sender, Telerik.Web.UI.GridNeedDataSourceEventArgs e)
        {
            try
            {
                rdgFactura.DataSource = GetIngresosDataTable();
            }
            catch { }
        }

                void cargaInformacion()
        {
            rdgFactura.Rebind();
        }

        protected void rdgFactura_ItemDataBound(object sender, Telerik.Web.UI.GridItemEventArgs e)
        {
            try
            {
                if (e.Item is Telerik.Web.UI.GridDataItem)
                {
                    Telerik.Web.UI.GridDataItem item = (Telerik.Web.UI.GridDataItem)e.Item;
                    if (item.IsInEditMode)
                    {
                        Telerik.Web.UI.GridEditableItem editItem = item as Telerik.Web.UI.GridEditableItem;
                        if (editItem != null)
                        {
                            DropDownList ddlTipoFacturacionGridEdit = editItem.FindControl("ddlTipoFacturacionGridEdit") as DropDownList;
                            DropDownList ddlcasillaGridEdit = editItem.FindControl("ddlcasillaGridEdit") as DropDownList;
                            DropDownList ddlTarifaGridEdit = editItem.FindControl("ddlTarifaGridEdit") as DropDownList;
                            CheckBox credito = (CheckBox)editItem.FindControl("chkGridVentaCreditoEdit");
                            TextBox txtValorIvaCredGridEdit = (TextBox)editItem.FindControl("txtValorIvaCredGridEdit");
                            TextBox txtValorAlIvaGridEdit = (TextBox)editItem.FindControl("txtValorAlIvaGridEdit");
                            TextBox txtBaseGridEdit = (TextBox)editItem.FindControl("txtBaseGridEdit");
                            TextBox txtBaseGridEditCred = (TextBox)editItem.FindControl("txtBaseGridEditCred");
                            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                            {
                                if(credito.Checked == true)
                                {
                                    txtValorIvaCredGridEdit.Visible = true;
                                    txtBaseGridEditCred.Visible = true;
                                    txtValorAlIvaGridEdit.Visible = false;
                                    txtBaseGridEdit.Visible = false;
                                }
                                else
                                {
                                    txtValorIvaCredGridEdit.Visible = false;
                                    txtBaseGridEditCred.Visible = false;
                                    txtValorAlIvaGridEdit.Visible = true;
                                    txtBaseGridEdit.Visible = true;
                                }
                                if (ddlTarifaGridEdit != null)
                                {
                                    ddlTarifaGridEdit.DataTextField = "descripcion";
                                    ddlTarifaGridEdit.DataValueField = "valor";
                                    ddlTarifaGridEdit.DataSource = db.PORCENTAJEIVA.Where(b => b.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                                    ddlTarifaGridEdit.DataBind();
                                    ddlTarifaGridEdit.Items.Insert(0, new ListItem("0", "0"));
                                    try { ddlTarifaGridEdit.SelectedValue = DataBinder.Eval(item.DataItem, "tarifa").ToString(); } catch { }
                                }
                                if (ddlcasillaGridEdit != null)
                                {
                                    ddlcasillaGridEdit.DataTextField = "idCasilla";
                                    ddlcasillaGridEdit.DataValueField = "idCasilla";
                                    ddlcasillaGridEdit.DataSource = db.GTCASILLAS.Where(b => b.ventas == true).ToList().OrderBy(a => a.idCasilla);
                                    ddlcasillaGridEdit.DataBind();
                                    ddlcasillaGridEdit.Items.Insert(0, new ListItem("", "0"));
                                    //ddlcasillaGridEdit.Items.Insert(1, new ListItem("", ""));
                                    //ddlcasillaGridEdit.Items.Insert(2, new ListItem("", "&nbsp;"));
                                    try { ddlcasillaGridEdit.SelectedValue = DataBinder.Eval(item.DataItem, "casilla").ToString(); } catch { }
                                }
                                if (ddlTipoFacturacionGridEdit != null)
                                {
                                    ddlTipoFacturacionGridEdit.DataTextField = "descripcion";
                                    ddlTipoFacturacionGridEdit.DataValueField = "idActividad";
                                    ddlTipoFacturacionGridEdit.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.tipo == "I" || a.tipo == "T").ToList().OrderBy(a => a.descripcion);
                                    ddlTipoFacturacionGridEdit.DataBind();
                                    ddlTipoFacturacionGridEdit.Items.Insert(0, new ListItem("", "0"));
                                    //ddlTipoFacturacionGridEdit.Items.Insert(1, new ListItem("", ""));
                                    //ddlTipoFacturacionGridEdit.Items.Insert(2, new ListItem("", "&nbsp;"));
                                    try { ddlTipoFacturacionGridEdit.SelectedValue = DataBinder.Eval(item.DataItem, "tipoFacturacion").ToString(); } catch { }
                                }
                            }
                        }
                    }
                    else
                    {
                        string lblIdTipoFactura = item["tipoFacturacion"].Text;
                        string lblIdCasilla = item["casilla"].Text;
                        if (lblIdTipoFactura == "&nbsp;") lblIdTipoFactura = "";
                        if (lblIdCasilla == "&nbsp;") lblIdCasilla = "";

                        Label lblCasillaGrid = (Label)item.FindControl("lblCasillaGrid");
                        LinkButton txtconceptoGrid = (LinkButton)item.FindControl("txtconceptoGrid");
                        DropDownList ddlTipoFacturacionGrid = (DropDownList)item.FindControl("ddlTipoFacturacionGrid");
                        DropDownList ddlcasillaGrid = (DropDownList)item.FindControl("ddlcasillaGrid");

                        if (ddlTipoFacturacionGrid != null)
                        {
                            ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");
                            try { ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura; } catch { }
                        }

                        if (ddlcasillaGrid != null)
                        {
                            ddlcasillaGrid.Items.Insert(0, "Seleccione casilla");
                            try
                            {
                                ddlcasillaGrid.SelectedValue = lblIdCasilla;
                                if (ddlcasillaGrid.SelectedIndex != 0 && lblCasillaGrid != null)
                                {
                                    string idCasilla = ddlcasillaGrid.SelectedValue;
                                    string descripcion = obtenerDescripcionCasilla(idCasilla);
                                    lblCasillaGrid.Text = descripcion;
                                    ddlcasillaGrid.ToolTip = "Casilla " + idCasilla + ": " + descripcion;
                                }
                                else if (lblCasillaGrid != null) lblCasillaGrid.Text = "";
                            }
                            catch { }
                        }

                        // Logic for displaying Credit vs Normal values
                        CheckBox ventasCredIva = null;
                        try { ventasCredIva = (CheckBox)item.FindControl("chkGridVentaCredito"); } catch { }
                        Label txtBaseGrid = (Label)item.FindControl("txtBaseGrid");
                        Label txtBaseGridCred = (Label)item.FindControl("txtBaseGridCred");
                        Label txtValorAlIvaGrid = (Label)item.FindControl("txtValorAlIvaGrid");
                        Label txtValorIvaCredGrid = (Label)item.FindControl("txtValorIvaCredGrid");
                        //Label txtVentasCredIvaGrid = (Label)item.FindControl("txtVentasCredIvaGrid");

                        if (ventasCredIva.Checked == true)
                        {
                            if (txtBaseGrid != null) txtBaseGrid.Visible = false;
                            if (txtBaseGridCred != null) txtBaseGridCred.Visible = true;
                            if (txtValorAlIvaGrid != null) txtValorAlIvaGrid.Visible = false;
                            if (txtValorIvaCredGrid != null) txtValorIvaCredGrid.Visible = true;
                            //if (txtVentasCredIvaGrid != null) txtVentasCredIvaGrid.Visible = true;
                        }
                        else
                        {
                            if (txtBaseGrid != null) txtBaseGrid.Visible = true;
                            if (txtBaseGridCred != null) txtBaseGridCred.Visible = false;
                            if (txtValorAlIvaGrid != null) txtValorAlIvaGrid.Visible = true;
                            if (txtValorIvaCredGrid != null) txtValorIvaCredGrid.Visible = false;
                            //if (txtVentasCredIvaGrid != null) txtVentasCredIvaGrid.Visible = false;
                        }

                        if (txtconceptoGrid != null && txtconceptoGrid.Text == "Sin registros")
                        {
                            item.BackColor = System.Drawing.Color.LightPink;
                        }
                        else
                        {
                            if (ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.SelectedIndex <= 0)
                                item.BackColor = System.Drawing.Color.LightBlue;
                            else if (ddlcasillaGrid != null && ddlcasillaGrid.SelectedIndex <= 0)
                                item.BackColor = System.Drawing.Color.LightBlue;
                            else
                                item.BackColor = System.Drawing.Color.White;
                        }
                    }
                }
            }
            catch { }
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
        void cargaCliente(Datos.DB_9AE444_facturacionAvEntities db, int idCli)
        {
            lblNombre.Text = db.CLIENTES.AsNoTracking()
                .Where(a => a.codCliente == idCli)
                .Select(a => a.nombreRazonSocial)
                .Single();
        }
        void cargaTipoAsociado(IEnumerable<ActividadCatalogo> actividades)
        {
            ddlTipoIngreso.DataTextField = "descripcion";
            ddlTipoIngreso.DataValueField = "idActividad";
            ddlTipoIngreso.DataSource = actividades;
            ddlTipoIngreso.DataBind();
            ddlTipoIngreso.Items.Insert(0, "Ingrese tipo");
        }
        void cargaTarifa(IEnumerable<TarifaCatalogo> tarifas)
        {
            ddlTarifa.DataTextField = "descripcion";
            ddlTarifa.DataValueField = "valor";
            ddlTarifa.DataSource = tarifas;
            ddlTarifa.DataBind();
        }
        void cargaTarifaNC(IEnumerable<TarifaCatalogo> tarifas)
        {
            ddlTarifaNC.DataTextField = "descripcion";
            ddlTarifaNC.DataValueField = "valor";
            ddlTarifaNC.DataSource = tarifas;
            ddlTarifaNC.DataBind();
        }
        void cargaCasillas(IEnumerable<CasillaCatalogo> casillas)
        {
            ddlCasilla.DataTextField = "idCasilla";
            ddlCasilla.DataValueField = "idCasilla";
            ddlCasilla.DataSource = casillas.Where(a => a.ventas == true).OrderBy(a => a.idCasilla);
            ddlCasilla.DataBind();
            ddlCasilla.Items.Insert(0, "Seleccione casilla");
            if (ddlCasilla.SelectedIndex != 0)
            {
                lblCasilla.Text = obtenerDescripcionCasilla(ddlCasilla.SelectedValue);
            }
            else
                lblCasilla.Text = "";
        }
        void cargaCasillasNC(IEnumerable<CasillaCatalogo> casillas)
        {
            ddlCasillaNC.DataTextField = "idCasilla";
            ddlCasillaNC.DataValueField = "idCasilla";
            ddlCasillaNC.DataSource = casillas.Where(a => a.notasCredVentas == true).OrderBy(a => a.idCasilla);
            ddlCasillaNC.DataBind();
            ddlCasillaNC.Items.Insert(0, "Seleccione casilla");
            if (ddlCasillaNC.SelectedIndex != 0)
            {
                lblCasilla.Text = obtenerDescripcionCasilla(ddlCasillaNC.SelectedValue);
            }
            else
                lblCasilla.Text = "";
        }
        void cargaTipoFac(IEnumerable<ActividadCatalogo> actividades)
        {
            ddlTipoFac.DataTextField = "descripcion";
            ddlTipoFac.DataValueField = "idActividad";
            ddlTipoFac.DataSource = actividades;
            ddlTipoFac.DataBind();
            ddlTipoFac.Items.Insert(0, "Seleccione tipo");

            ddlTipoFac0.DataTextField = "descripcion";
            ddlTipoFac0.DataValueField = "idActividad";
            ddlTipoFac0.DataSource = actividades;
            ddlTipoFac0.DataBind();
            ddlTipoFac0.Items.Insert(0, "Seleccione tipo");
        }

        private string obtenerDescripcionCasilla(string idCasilla)
        {
            if (string.IsNullOrEmpty(idCasilla))
                return "";

            if (descripcionesCasillas == null)
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    descripcionesCasillas = db.GTCASILLAS.AsNoTracking()
                        .Where(a => a.idCasilla != null)
                        .Select(a => new { a.idCasilla, a.descripcion })
                        .ToList()
                        .GroupBy(a => a.idCasilla)
                        .ToDictionary(a => a.Key, a => a.Select(b => b.descripcion).FirstOrDefault() ?? "");
                }
            }

            string descripcion;
            return descripcionesCasillas.TryGetValue(idCasilla, out descripcion) ? descripcion : "";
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
            txtBaseNC.Text = "";
            txtBaseIva.Text = "";
            txtBaseImp.Text = "";
            txtConcepto.Text = "";
            txtConceptoAct.Text = "";
            txtConceptoNC.Text = "";
            txtNumAut.Text = "";
            txtNumCompr.Text = "";
            txtNumFac.Text = "";
            txtNumFacNC.Text = "";
            txtNumIdenNC.Text = "";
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
            txtRazonNC.Text = "";
            txtRazonSocialRet.Text = "";
            txtSerie.Text = "";
            txtSerieFacNC.Text = "";
            txtSerieFacRet.Text = "";
            txtFechaEmi.SelectedDate = null;
            txtFechaEmi0.SelectedDate = null;
            txtFechaNC.SelectedDate = null;
            txtRuc.Text = "";
            txtNumIdenNC.Text = "";
            txtNumNC.Text = "";
            txtIvaNC.Text = "";
            txtRazonSocialRet.Text = "";
            lstConcepto.Items.Clear();
            lstConceptoAct.Items.Clear();
            lstConceptoNC.Items.Clear();
            ddlCasilla.SelectedIndex = 0;
            txtSerieRet.Text = "";
            lblVerificaFac.Text = "";
            lblVerificaFacRet.Text = "";
            lblMensajeTipoAct.Text = "";
            lblValidaFecha.Text = "";
            lblCasilla.Text = "";
            lblCasillaNC.Text = "";
        }
        protected void ddlCasilla_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idCasilla = ddlCasilla.SelectedValue;
                    lblCasilla.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;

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
                    f = db.GTINGRESOS.Single(a => a.numFactura == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == tarifa && a.estado == true);
                    return 1;
                }
            }
            catch (Exception)
            {
                return 0;
                throw;
            }

        }
                protected void btnMostrarFormularioNC_Click(object sender, EventArgs e)
        {
            limpiar();
            lblCasillaNC.Text = "";
            lblErroresNC.Text = "";
            lblIdIngreso.Text = "0";
            pnlFormularioNuevoNC.Visible = true;
            cargaInformacionNC();
        }

        protected void btnOcultarFormularioNC_Click(object sender, EventArgs e)
        {
            pnlFormularioNuevoNC.Visible = false;
            limpiar();
            cargaInformacionNC();
        }

        protected void btnMostrarFormularioRet_Click(object sender, EventArgs e)
        {
            limpiar();
            lblIdIngreso.Text = "0";
            pnlFormularioNuevoRet.Visible = true;
            cargaInformacionRet();
        }

        protected void btnOcultarFormularioRet_Click(object sender, EventArgs e)
        {
            pnlFormularioNuevoRet.Visible = false;
            limpiar();
            cargaInformacionRet();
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
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� factura');", true);
                return;
            }
            if (txtFechaEmi0.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisi�n');", true);
                return;
            }
            if (txtRuc.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� de identificaci�n');", true);
                return;
            }
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
            grabarRegistro("registro");
            //ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", true);
            grabaCred();
            cargaInformacion();
            limpiar();

        }
        void grabaCred()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                int id = v.validaNumInt(lblIdIngreso.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int numMeses = v.validaNumInt(Ini.casilla486.ToString());
                try
                {
                    DateTime fechaInicio = Convert.ToDateTime(Ini.anio + "/" + Ini.desdeMesNum + "/01");
                    DateTime fechaPagar = fechaInicio.AddMonths(numMeses);
                    decimal valor = v.validaNumInt(txtValorIva.Text);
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
                    p.idInicio = idMov;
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
        void grabarRegistro(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTINGRESOS c = new Datos.GTINGRESOS();
                Boolean graba = false;
                string serie = txtSerie.Text;
                string nFac = numFac(txtNumFac.Text);
                string numId = txtRuc.Text;
                int tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTINGRESOS.Single(a => a.serie == serie && a.numFactura == nFac && a.ruc == numId && a.tarifa == tarifa && a.estado == true);
                    c = db.GTINGRESOS.Single(a => a.sec == idIngreso);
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
                    if (ddlCasilla.SelectedIndex != 0)
                        c.casilla = ddlCasilla.SelectedValue;
                    else
                        c.casilla = "";
                    if (ddlTipoFac.SelectedIndex != 0)
                        c.tipoFacturacion = v.validaNumInt(ddlTipoFac.SelectedValue);
                    if (chkVentasCredito.Checked)
                    {
                        c.ventasCredIva = c.@base; c.valorIva = c.valorAlIva; // FIXED MAPPING
                    }
                    else
                    {
                        c.ventasCredIva = v.validaNum(txtVentasCredito.Text);
                    }
                }
                c.concepto = txtConcepto.Text;
                c.anulados = chkAnulado.Checked;
                
                c.fechaEmision = txtFechaEmi0.SelectedDate;
                c.idCliente = v.validaNumInt(lblIdCli.Text);
                c.numFactura = nFac;
                c.ruc = txtRuc.Text;
                c.tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
                
                if (chkVentasCredito .Checked && tipo != "xml")
                {
                    c.@base = 0;
                    c.valorAlIva = 0;
                    c.ventasCredIva = v.validaNum(txtBase.Text);
                    c.valorIva = v.validaNum(txtIva.Text);
                    c.credito = true;
                    //c.baseIva = v.validaNum(txtBaseIvaFac.Text) ;
                }
                else
                {
                    c.ventasCredIva = 0;
                    c.valorIva = 0;
                    c.@base = v.validaNum(txtBase.Text);
                    c.valorAlIva = v.validaNum(txtIva.Text);
                    c.credito = false;
                    //c.baseIva = v.validaNum(txtBaseIvaFac.Text);
                }
                
                c.idMovimiento = idMovimiento;
                c.razonSocial = txtRazonSocial.Text;
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.serie = txtSerie.Text;
                c.numDocumento = v.validaNumInt(txtNumFac.Text);
                c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                if (graba == true)
                {
                    c.tipo = "IVA";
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
                try { ContabilidadTributariaService.ContabilizarFacturaVenta(c.sec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }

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
            Response.Redirect("Compras.aspx");
        }
        protected void btnConsultarSRI_Click(object sender, EventArgs e)
        {
            lblErrores.Text = "";

            try
            {
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);

                if (idCli <= 0 || idMovimiento <= 0)
                {
                    lblErrores.Text = "Error: ID de cliente o movimiento no v�lido.";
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

                    // Buscar a�o y mes
                    var ini = db.GTINICIAL.FirstOrDefault(a => a.sec == idMovimiento);
                    if (ini == null)
                    {
                        lblErrores.Text = "No se encontr� el registro inicial de movimiento.";
                        return;
                    }
                    anio = ini.anio ?? 0;
                    mes = ini.desdeMesNum ?? 0;
                }

                if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
                {
                    lblErrores.Text = "Error: El usuario o clave de SRI est�n vac�os.";
                    return;
                }

                int mesInicial = mes;
                int mesFinal = mes;

                if (mes == 13)
                {
                    mesInicial = 1;
                    mesFinal = 6;
                }
                else if (mes == 14)
                {
                    mesInicial = 7;
                    mesFinal = 12;
                }
                else if (mes <= 0 || mes > 12)
                {
                    lblErrores.Text = "Error: Mes del movimiento no v�lido.";
                    return;
                }

                if (anio <= 0)
                {
                    lblErrores.Text = "Error: A�o del movimiento no v�lido.";
                    return;
                }

                // Invocamos la API del Scraper para Facturas Emitidas
                for (int m = mesInicial; m <= mesFinal; m++)
                {
                    ProcesarComprobantesEmitidosDesdeApi(usuario, password, anio, m);
                }

                cargaInformacion();
                limpiar();
            }
            catch (Exception ex)
            {
                lblErrores.Text = "Error al consultar SRI: " + ex.Message;
            }
        }

        protected void btnConsultarSRIRet_Click(object sender, EventArgs e)
        {
            lblErrores.Text = "";

            try
            {
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);

                if (idCli <= 0 || idMovimiento <= 0)
                {
                    lblErrores.Text = "Error: ID de cliente o movimiento no v�lido.";
                    return;
                }

                string usuario = "";
                string password = "";
                string adicional = "";
                int anio = 0;
                int mes = 0;

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cp = System.Linq.Queryable.FirstOrDefault(db.CLIENTEPASSWORD, a => a.idCliente == idCli && a.Institucion.Contains("SRI"));
                    if (cp == null)
                    {
                        lblErrores.Text = "No se encontraron credenciales SRI para el cliente.";
                        return;
                    }
                    usuario = cp.NombreUsuario;
                    password = cp.Password;
                    adicional = cp.adicional;

                    var ini = System.Linq.Queryable.FirstOrDefault(db.GTINICIAL, a => a.sec == idMovimiento);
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
                    lblErrores.Text = "Error: El usuario o clave de SRI est�n vac�os.";
                    return;
                }

                int mesInicial = mes;
                int mesFinal = mes;

                if (mes == 13)
                {
                    mesInicial = 1;
                    mesFinal = 6;
                }
                else if (mes == 14)
                {
                    mesInicial = 7;
                    mesFinal = 12;
                }
                else if (mes <= 0 || mes > 12)
                {
                    lblErrores.Text = "Error: Mes del movimiento no válido.";
                    return;
                }

                if (anio <= 0)
                {
                    lblErrores.Text = "Error: Año del movimiento no válido.";
                    return;
                }

                ProcesarComprobantesDesdeApi(usuario, password, anio, mesInicial, mesFinal, 6, adicional); // 6 = Retención
                cargaInformacionRet();
            }
            catch (Exception ex)
            {
                lblErrores.Text = "Error al consultar SRI (Ret): " + ex.Message;
            }
        }

        private sealed class ReferenciaTrabajoAgenteDeclIvaDto
        {
            public string JobId { get; set; }
            public int ClienteId { get; set; }
            public int MovimientoId { get; set; }
            public string Ruc { get; set; }
            public string IdempotencyKey { get; set; }
            public DateTime FechaEncoladoUtc { get; set; }
            public bool Sincronizado { get; set; }
        }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> RecuperacionesDeclIvaEnCurso =
            new System.Collections.Concurrent.ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);

        private string RutaReferenciaAgenteDeclIva(int idCli, int idMovimiento)
        {
            string dir = Server.MapPath("~/App_Data/SriAgentJobs");
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            return System.IO.Path.Combine(dir, "decl_iva_c" + idCli.ToString(CultureInfo.InvariantCulture) + "_m" + idMovimiento.ToString(CultureInfo.InvariantCulture) + ".json");
        }

        private void GuardarReferenciaAgenteDeclIva(ReferenciaTrabajoAgenteDeclIvaDto dto)
        {
            string path = RutaReferenciaAgenteDeclIva(dto.ClienteId, dto.MovimientoId);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                System.IO.File.WriteAllText(tmp, Newtonsoft.Json.JsonConvert.SerializeObject(dto), System.Text.Encoding.UTF8);
                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);
                System.IO.File.Move(tmp, path);
            }
            finally
            {
                try { if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp); } catch { }
            }
        }

        private ReferenciaTrabajoAgenteDeclIvaDto LeerReferenciaAgenteDeclIva(int idCli, int idMovimiento)
        {
            string path = RutaReferenciaAgenteDeclIva(idCli, idMovimiento);
            if (!System.IO.File.Exists(path)) return null;
            try
            {
                return Newtonsoft.Json.JsonConvert.DeserializeObject<ReferenciaTrabajoAgenteDeclIvaDto>(
                    System.IO.File.ReadAllText(path, System.Text.Encoding.UTF8));
            }
            catch
            {
                return null;
            }
        }

        private void IntentarRecuperarRetencionesAgentePendiente(int idCli, int idMovimiento)
        {
            if (idCli <= 0) return;
            var refLocal = LeerReferenciaAgenteDeclIva(idCli, idMovimiento);
            if (refLocal == null || refLocal.Sincronizado || string.IsNullOrWhiteSpace(refLocal.JobId))
                return;
            if (refLocal.ClienteId != idCli || refLocal.MovimientoId != idMovimiento)
                return;

            string lockKey = idCli.ToString(CultureInfo.InvariantCulture) + ":" + idMovimiento.ToString(CultureInfo.InvariantCulture) + ":" + refLocal.JobId;
            if (!RecuperacionesDeclIvaEnCurso.TryAdd(lockKey, 0))
                return;

            try
            {
                var estado = Clases.SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(
                    refLocal.JobId, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                if (estado == null || !estado.Ok)
                    return;

                string st = (estado.Estado ?? string.Empty).Trim().ToUpperInvariant();
                if (st == "PENDIENTE" || st == "ASIGNADO" || st == "EN_PROCESO")
                {
                    lblErrores.Text += "Consulta de retenciones en progreso en agente SRI (Job " + refLocal.JobId + ", estado: " + st + ").<br>";
                    return;
                }

                bool esCompletado = st == "COMPLETADO";
                bool esFallidoConDocs = st == "FALLIDO" && estado.DocumentReferences != null && estado.DocumentReferences.Count > 0;
                if (!esCompletado && !esFallidoConDocs)
                {
                    lblErrores.Text += "Consulta tipo 6 terminó en " + st
                        + (!string.IsNullOrWhiteSpace(estado.ErrorMessage) ? ": " + estado.ErrorMessage : string.Empty) + "<br>";
                    return;
                }

                string carpetaAppData = Server.MapPath("~/App_Data/SriRecibidos");
                var sync = Clases.SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                    refLocal.JobId, refLocal.Ruc, estado.DocumentReferences, carpetaAppData, System.Threading.CancellationToken.None).GetAwaiter().GetResult();

                string rucLimpio = new string((refLocal.Ruc ?? string.Empty).Where(char.IsDigit).ToArray());
                string dirCliente = System.IO.Path.Combine(carpetaAppData, rucLimpio);
                var clavesProcesadas = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
                foreach (string rawRef in estado.DocumentReferences ?? new System.Collections.Generic.List<string>())
                {
                    string fileName = System.IO.Path.GetFileName((rawRef ?? string.Empty).Replace('\\', '/').Trim());
                    string clave = System.IO.Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
                    if (string.IsNullOrWhiteSpace(clave) || clave.Length != 49 || !clavesProcesadas.Add(clave))
                        continue;

                    string localXml = System.IO.Path.Combine(dirCliente, clave + ".xml");
                    if (System.IO.File.Exists(localXml))
                        cargaArchivosRet(localXml);
                }

                if (esCompletado && sync.ErroresDescarga == 0)
                {
                    refLocal.Sincronizado = true;
                    GuardarReferenciaAgenteDeclIva(refLocal);
                    lblErrores.Text += "Retenciones sincronizadas desde agente SRI (Job " + refLocal.JobId + ": " + sync.Sincronizados + " nuevo(s), " + sync.DuplicadosOmitidos + " existente(s)).<br>";
                }
                else
                {
                    lblErrores.Text += "Consulta parcial tipo 6 (Job " + refLocal.JobId + "): " + (estado.ErrorMessage ?? "Quedaron períodos pendientes.") + "<br>";
                }
            }
            catch (Exception ex)
            {
                lblErrores.Text += "Error recuperando trabajo de retenciones: " + ex.Message + "<br>";
            }
            finally
            {
                RecuperacionesDeclIvaEnCurso.TryRemove(lockKey, out _);
            }
        }

        private void ProcesarRetencionesDesdeAgente(string usuario, string password, int anio, int mesDesde, int mesHasta, string adicional)
        {
            try
            {
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                int usuarioId = v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0");

                if (idCli <= 0)
                {
                    lblErrores.Text += "Error consultando tipo 6: ClienteId válido es obligatorio.<br>";
                    return;
                }

                // Verificar si ya existe un trabajo en progreso o pendiente de sincronizar (evita encolamientos duplicados).
                var refExistente = LeerReferenciaAgenteDeclIva(idCli, idMovimiento);
                if (refExistente != null && !refExistente.Sincronizado && !string.IsNullOrWhiteSpace(refExistente.JobId))
                {
                    var estadoActual = Clases.SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(
                        refExistente.JobId, System.Threading.CancellationToken.None).GetAwaiter().GetResult();
                    if (estadoActual != null && estadoActual.Ok)
                    {
                        string st = (estadoActual.Estado ?? string.Empty).Trim().ToUpperInvariant();
                        if (st == "PENDIENTE" || st == "ASIGNADO" || st == "EN_PROCESO")
                        {
                            lblErrores.Text += "Ya existe una consulta de retenciones en progreso (Job " + refExistente.JobId + ", estado: " + st + "). Vuelva a consultar en unos momentos.<br>";
                            return;
                        }
                        if (st == "COMPLETADO" || (st == "FALLIDO" && estadoActual.DocumentReferences != null && estadoActual.DocumentReferences.Count > 0))
                        {
                            IntentarRecuperarRetencionesAgentePendiente(idCli, idMovimiento);
                            return;
                        }
                    }
                }

                var periodos = new System.Collections.Generic.List<Tuple<int, int>>();
                for (int m = mesDesde; m <= mesHasta; m++)
                {
                    if (m >= 1 && m <= 12)
                        periodos.Add(Tuple.Create(anio, m));
                }

                if (periodos.Count == 0)
                {
                    lblErrores.Text += "Error consultando tipo 6: No hay períodos válidos.<br>";
                    return;
                }

                var peticion = new Clases.SriConsultaPeticion
                {
                    Usuario = (usuario ?? string.Empty).Trim(),
                    UsuarioAdicional = adicional ?? string.Empty,
                    Password = password,
                    TipoComprobante = 6,
                    DescargarXml = true
                };

                string idempotencyKey = string.Format(
                    System.Globalization.CultureInfo.InvariantCulture,
                    "crm-decl-iva-c{0}-m{1}-{2}",
                    idCli,
                    idMovimiento,
                    string.Join("_", periodos.Select(p => p.Item1.ToString(System.Globalization.CultureInfo.InvariantCulture) + p.Item2.ToString("00", System.Globalization.CultureInfo.InvariantCulture))));

                var enq = Clases.SriComprobantesApiClient.EncolarTrabajoAgenteAsync(
                    0,
                    idMovimiento,
                    idCli,
                    usuarioId,
                    peticion,
                    periodos,
                    System.Threading.CancellationToken.None,
                    idempotencyKey).GetAwaiter().GetResult();

                if (!enq.Aceptado || string.IsNullOrWhiteSpace(enq.JobId))
                {
                    lblErrores.Text += "Error consultando tipo 6: " + enq.Mensaje + "<br>";
                    return;
                }

                GuardarReferenciaAgenteDeclIva(new ReferenciaTrabajoAgenteDeclIvaDto
                {
                    JobId = enq.JobId,
                    ClienteId = idCli,
                    MovimientoId = idMovimiento,
                    Ruc = peticion.Usuario,
                    IdempotencyKey = idempotencyKey,
                    FechaEncoladoUtc = DateTime.UtcNow,
                    Sincronizado = false
                });

                lblErrores.Text += "Consulta de retenciones encolada en el agente SRI (Job " + enq.JobId + "). Recargue o vuelva a consultar para sincronizar los XML descargados.<br>";
            }
            catch (Exception ex)
            {
                lblErrores.Text += "Error consultando tipo 6: " + ex.Message + "<br>";
            }
        }

        private void ProcesarComprobantesDesdeApi(string usuario, string password, int anio, int mesDesde, int mesHasta, int comprobante, string adicional)
        {
            if (comprobante == 6 && ArrastreIvaSriService.EsModoAgenteHabilitado())
            {
                ProcesarRetencionesDesdeAgente(usuario, password, anio, mesDesde, mesHasta, adicional);
                return;
            }

            try
            {
                Server.ScriptTimeout = 3600;
                string url = "http://68.178.204.190:8081/api/consultacomprobantes2/consultar";
                var request = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                request.Timeout = 3600000; // 1 hora
                request.ReadWriteTimeout = 3600000; // 1 hora
                request.Method = "POST";
                request.ContentType = "application/json";
                if (adicional == null)
                    adicional = "";

                var periodos = new System.Collections.Generic.List<object>();
                for (int m = mesDesde; m <= mesHasta; m++)
                {
                    periodos.Add(new { Anio = anio.ToString(), Mes = m });
                }

                var postData = new
                {
                    Usuario = usuario,
                    UsuarioAdicional = adicional,
                    Password = password,
                    Dia = 0,
                    Anio = anio.ToString(),
                    Mes = mesDesde,
                    Comprobante = comprobante,
                    XMLpdf = true,
                    Periodos = periodos
                };
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(postData);
                byte[] data = System.Text.Encoding.UTF8.GetBytes(json);
                request.ContentLength = data.Length;

                using (var requestStream = request.GetRequestStream())
                {
                    requestStream.Write(data, 0, data.Length);
                }

                using (var response = (System.Net.HttpWebResponse)request.GetResponse())
                using (var stream = response.GetResponseStream())
                using (var reader = new System.IO.StreamReader(stream))
                {
                    string body = reader.ReadToEnd();
                    if (!string.IsNullOrWhiteSpace(body))
                    {
                        var dto = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(body);
                        string mensaje = dto.mensaje;
                        if (!string.IsNullOrEmpty(mensaje) && !mensaje.StartsWith("Proceso completo"))
                        {
                            lblErrores.Text += "Error consultando tipo " + comprobante + ": " + mensaje + "<br>";
                            return;
                        }

                        var lista = dto.listaComprobantes ?? dto.ListaComprobantes;
                        if (lista != null)
                        {
                            foreach (var item in lista)
                            {
                                string xmlLink = (string)(item.xmlLink ?? item.XmlLink);
                                //if (!string.IsNullOrEmpty(xmlLink) && File.Exists(xmlLink))
                                //{
                                    if (comprobante == 6)
                                        cargaArchivosRet(xmlLink);
                                //}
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

        private void ProcesarComprobantesEmitidosDesdeApi(string usuario, string password, int anio, int mes)
        {
            try
            {
                Server.ScriptTimeout = 3600; // 1 hora
                string apiUrl = "http://localhost:3000/api/descargar-sri";
                var httpWebRequest = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(apiUrl);
                httpWebRequest.ContentType = "application/json";
                httpWebRequest.Method = "POST";
                httpWebRequest.Timeout = 3600000; // 1 hora
                httpWebRequest.ReadWriteTimeout = 3600000; // 1 hora

                var payload = new
                {
                    ruc = usuario,
                    pass = password,
                    year = anio,
                    month = mes,
                    mode = "EMITIDOS",
                    type = "1" // Facturas
                };

                string jsonPayload = Newtonsoft.Json.JsonConvert.SerializeObject(payload);

                using (var streamWriter = new System.IO.StreamWriter(httpWebRequest.GetRequestStream()))
                {
                    streamWriter.Write(jsonPayload);
                }

                string jsonResponse = "";
                using (var httpResponse = (System.Net.HttpWebResponse)httpWebRequest.GetResponse())
                using (var streamReader = new System.IO.StreamReader(httpResponse.GetResponseStream()))
                {
                    jsonResponse = streamReader.ReadToEnd();
                }

                // Copiar XMLs descargados desde SRI_Descargas a la carpeta de usuario
                string monthStr = string.Format("{0}_{1}", anio, mes);
                string xmlDir = System.IO.Path.Combine(@"C:\sistemas\SRI_Descargas", usuario, anio.ToString(), monthStr, "FACTURAS_EMITIDAS", "XML");

                string targetFolder = Server.MapPath("archivosXml/" + Session["userName"].ToString());
                if (!System.IO.Directory.Exists(targetFolder))
                {
                    System.IO.Directory.CreateDirectory(targetFolder);
                }

                if (System.IO.Directory.Exists(xmlDir))
                {
                    string[] xmlFiles = System.IO.Directory.GetFiles(xmlDir, "*.xml", System.IO.SearchOption.AllDirectories);
                    foreach (string file in xmlFiles)
                    {
                        string destFile = System.IO.Path.Combine(targetFolder, System.IO.Path.GetFileName(file));
                        System.IO.File.Copy(file, destFile, true);
                    }
                }

                // Cargar e insertar en base de datos
                DirectoryInfo di = new DirectoryInfo(targetFolder);
                foreach (var fi in di.GetFiles("*.xml"))
                {
                    cargaArchivos(fi.FullName);
                }

                // Limpiar carpeta temporal
                foreach (FileInfo file in di.EnumerateFiles())
                {
                    file.Delete();
                }
            }
            catch (Exception ex)
            {
                lblErrores.Text += "Error consultando comprobantes emitidos SRI: " + ex.Message + "<br>";
            }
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
                XmlNode rucNode = xdoc.SelectSingleNode("//identificacionComprador");
                txtRuc.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocialComprador");
                txtRazonSocial.Text = Server.HtmlDecode(razonSocial.InnerXml);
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

                            lblErrores.Text += "Factura N� " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " no pertenece al ruc asignado en el sistema, por lo tanto no se registr�.<br>";
                            return null;
                        }
                        string serie = txtSerie.Text;
                        string numFac = txtNumFac.Text;
                        var ing = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFac && a.idCliente == idCli && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErrores.Text += "Factura N� " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " ya se encuantra registrada.<br>";
                            return null;
                        }
                    }
                    catch
                    {

                    }


                }
                XmlNode identificacionComprador = xdoc.SelectSingleNode("//identificacionComprador");
                XmlNode totalSinImpuestos = xdoc.SelectSingleNode("//totalSinImpuestos");
                XmlNode totalDescuento = xdoc.SelectSingleNode("//totalDescuento");
                XmlNode iva = xdoc.SelectSingleNode("//valor");
                XmlNode importeTotal = xdoc.SelectSingleNode("//importeTotal");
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


                txtRuc.Text = (from item in FacturaXML.Descendants("identificacionComprador")
                               select item.Value).FirstOrDefault();
                txtRazonSocial.Text = (from item in FacturaXML.Descendants("razonSocialComprador")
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
                        string numIdent = (from item in FacturaXML.Descendants("ruc")
                                          select item.Value).FirstOrDefault();
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {

                            lblErrores.Text += "Factura N� " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " no pertenece al ruc asignado en el sistema, por lo tanto no se registr�.<br>";
                            return null;
                        }
                        string serie = txtSerie.Text;
                        string numFac = txtNumFac.Text;
                        var ing = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFac && a.idCliente == idCli && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErrores.Text += "Factura N� " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " ya se encuantra registrada.<br>";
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
        protected void ImageButton3_Click(object sender, System.Web.UI.ImageClickEventArgs e)
        {
            lnkSubirExcel_Click(sender, e);
        }

        protected void lnkSubirExcel_Click(object sender, EventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            sql.eliminarArchivos(Server.MapPath("archivosXml/" + Session["userName"].ToString()));
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
        }
        protected void rdgFactura_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "ChangePageSize" || e.CommandName == "Edit" || e.CommandName == "Update" || e.CommandName == "Cancel")
            {
                return;
            }
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            if (item == null) return;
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
                bool esReembolsoFac = false;
                int idUsrAnula = v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0");
                string csReemb = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (var cnR = new System.Data.SqlClient.SqlConnection(csReemb))
                {
                    cnR.Open();
                    using (var cmdR = new System.Data.SqlClient.SqlCommand(@"
IF COL_LENGTH('dbo.GTINGRESOS', 'esReembolso') IS NOT NULL
    SELECT CAST(ISNULL(esReembolso, 0) AS bit) FROM dbo.GTINGRESOS WHERE sec = @sec;
ELSE
    SELECT CAST(0 AS bit);", cnR))
                    {
                        cmdR.Parameters.AddWithValue("@sec", idSec);
                        object oR = cmdR.ExecuteScalar();
                        esReembolsoFac = oR != null && oR != DBNull.Value && Convert.ToBoolean(oR);
                    }

                    if (esReembolsoFac)
                    {
                        // Anulación atómica de factura de reembolso + reverso contable (sin DELETE ni catch silencioso).
                        using (var trR = cnR.BeginTransaction(System.Data.IsolationLevel.Serializable))
                        {
                            try
                            {
                                using (var cmdUpdFac = new System.Data.SqlClient.SqlCommand(
                                    "UPDATE dbo.GTINGRESOS SET estado = 0, idUserElimina = @u WHERE sec = @sec AND ISNULL(estado, 0) = 1;", cnR, trR))
                                {
                                    cmdUpdFac.Parameters.AddWithValue("@u", idUsrAnula);
                                    cmdUpdFac.Parameters.AddWithValue("@sec", idSec);
                                    if (cmdUpdFac.ExecuteNonQuery() != 1)
                                    {
                                        trR.Rollback();
                                        cargaInformacion();
                                        return;
                                    }
                                }

                                using (var cmdDelCred = new System.Data.SqlClient.SqlCommand(
                                    "DELETE FROM dbo.gtpagocredito WHERE idMovimiento = @sec;", cnR, trR))
                                {
                                    cmdDelCred.Parameters.AddWithValue("@sec", idSec);
                                    cmdDelCred.ExecuteNonQuery();
                                }

                                string numAsientoReemb = null;
                                using (var cmdA = new System.Data.SqlClient.SqlCommand(@"
SELECT TOP 1 numAsiento FROM dbo.CONTASIENTOS WITH (UPDLOCK, HOLDLOCK)
WHERE idMovimiento = @sec AND origen = 'Liquidaciones' AND tipo = 'FACT_REEMBOLSO' AND estado = 1 AND ISNULL(cerrado, 0) = 0
ORDER BY sec DESC;", cnR, trR))
                                {
                                    cmdA.Parameters.AddWithValue("@sec", idSec);
                                    object oA = cmdA.ExecuteScalar();
                                    if (oA != null && oA != DBNull.Value) numAsientoReemb = Convert.ToString(oA).Trim();
                                }

                                if (!string.IsNullOrWhiteSpace(numAsientoReemb))
                                {
                                    string resRev = ContabilidadTributariaService.ReversarAsientoEnTransaccion(
                                        cnR, trR, numAsientoReemb, idUsrAnula, "Anulación factura de reembolso #" + idSec);
                                    if (!resRev.StartsWith("OK:"))
                                        throw new InvalidOperationException("No se pudo reversar el asiento contable de la factura de reembolso: " + resRev);
                                }

                                trR.Commit();
                            }
                            catch (Exception ex)
                            {
                                try { trR.Rollback(); } catch { }
                                throw new InvalidOperationException("Error al anular la factura de reembolso (rollback aplicado): " + ex.Message, ex);
                            }
                        }
                        cargaInformacion();
                        return;
                    }
                }

                sql.EjecutarConsulta("update gtIngresos set estado='false', idUserElimina = " + idUsrAnula + " where sec = " + idSec + "", null);
                sql.EjecutarComando("delete from gtpagocredito where idMovimiento = " + idSec + "", null);
                try { ContabilidadTributariaService.EliminarAsientoTransaccion(idSec, "Ventas", "Factura"); } catch { }
                cargaInformacion();
            }
                        if (e.CommandName == "Editar")
            {
                pnlFormularioNuevo.Visible = true;
                ddlTipoFac.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlTipoFacturacionGrid")).SelectedValue;
                try
                {
                    ddlCasilla.SelectedValue = ((DropDownList)rdgFactura.Items[e.Item.ItemIndex].FindControl("ddlcasillaGrid")).SelectedValue;
                    lblCasilla.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("lblCasillaGrid")).Text);
                }
                catch { }
                try
                {
                    ddlTarifa.SelectedValue = item["tarifa"].Text;
                }
                catch { }

                txtSerie.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtSerieGrid")).Text);
                txtNumFac.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtnumFacturaGrid")).Text);
                try
                {
                    txtFechaEmi0.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
                }
                catch { }

                txtRuc.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtRucGrid")).Text);
                txtRazonSocial.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtRazonSocialGrid")).Text);
                txtConcepto.Text = Server.HtmlDecode(((LinkButton)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtconceptoGrid")).Text);
                txtBase.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtBaseGrid")).Text);
                txtIva.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorAlIvaGrid")).Text);
                txtVentasCredito.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtVentasCredIvaGrid")).Text);
                txtValorIva.Text = Server.HtmlDecode(((Label)rdgFactura.Items[e.Item.ItemIndex].FindControl("txtValorIvaCredGrid")).Text);
                
                try {
                    decimal vCred = v.validaNum(txtVentasCredito.Text);
                    chkVentasCredito.Checked = vCred > 0;
                } catch { }

                cargaInformacion();
            }
        }
        protected void ddlTarifa_SelectedIndexChanged(object sender, EventArgs e)
        {
            calculoIva();
            calculoIvaCred();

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

        }
                        protected void btnMostrarFormulario_Click(object sender, EventArgs e)
        {
            limpiar();
            lblIdIngreso.Text = "0";
            pnlFormularioNuevo.Visible = true;
            cargaInformacion();
        }

        protected void btnOcultarFormulario_Click(object sender, EventArgs e)
        {
            pnlFormularioNuevo.Visible = false;
            limpiar();
            cargaInformacion();
        }

        protected void chkGridVentaCredito_CheckedChanged(object sender, EventArgs e)
        {
            System.Web.UI.WebControls.CheckBox chk = sender as System.Web.UI.WebControls.CheckBox;
            if (chk != null)
            {
                Telerik.Web.UI.GridDataItem item = chk.NamingContainer as Telerik.Web.UI.GridDataItem;
                if (item != null)
                {
                    int idSec = v.validaNumInt(item["sec"].Text);
                    bool isChecked = chk.Checked;

                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        Datos.GTINGRESOS c = db.GTINGRESOS.SingleOrDefault(a => a.sec == idSec);
                        if (c != null)
                        {
                            if (isChecked)
                              {
                                  c.ventasCredIva = c.@base;
                                  c.valorIva = c.valorAlIva; // FIXED MAPPING
                                  c.@base = 0;
                                  c.valorAlIva = 0;
                                  c.credito = true;
                              }
                              else
                              {                               
                                      c.valorAlIva = c.valorIva ;
                                      c.@base = c.ventasCredIva;                                 
                                  c.ventasCredIva = 0;
                                c.valorIva = 0;
                                  c.credito = false;
                              }
                            db.SaveChanges();
                        }
                    }
                    cargaInformacion();
                }
            }
        }

        protected void chkVentasCredito_CheckedChanged(object sender, EventArgs e)
        {
            if (chkVentasCredito.Checked)
            {
                txtVentasCredito.Text = txtIva.Text;
                calculoIvaCred();
            }
            else
            {
                txtVentasCredito.Text = "0";
                txtValorIva.Text = "0";
            }
        }

                protected void rdgFactura_CancelCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
            rdgFactura.EditIndexes.Clear();
            rdgFactura.Rebind();
        }

        protected void rdgFactura_InsertCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Telerik.Web.UI.GridEditableItem item = e.Item as Telerik.Web.UI.GridEditableItem;
            if (item != null)
            {
                Telerik.Web.UI.RadDatePicker dtpFecha = item.FindControl("dtpFechaEmisionEdit") as Telerik.Web.UI.RadDatePicker;
                System.Web.UI.WebControls.TextBox txtSerieEdit = item.FindControl("txtSerieGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtNumFacEdit = item.FindControl("txtnumFacturaGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtRucEdit = item.FindControl("txtRucGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtRazonSocialEdit = item.FindControl("txtRazonSocialGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtConceptoEdit = item.FindControl("txtconceptoGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtBaseEdit = item.FindControl("txtBaseGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorAlIvaEdit = item.FindControl("txtValorAlIvaGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorIvaEdit = item.FindControl("txtValorIvaCredGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.DropDownList ddlCasillaEdit = item.FindControl("ddlcasillaGridEdit") as System.Web.UI.WebControls.DropDownList;
                System.Web.UI.WebControls.DropDownList ddlTipoFacEdit = item.FindControl("ddlTipoFacturacionGridEdit") as System.Web.UI.WebControls.DropDownList;
                System.Web.UI.WebControls.CheckBox chkCreditoEdit = item.FindControl("chkGridVentaCreditoEdit") as System.Web.UI.WebControls.CheckBox;

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTINGRESOS c = new Datos.GTINGRESOS();
                    c.idServicio = v.validaNumInt(lblIdServicio.Text);
                    c.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                    c.idCliente = v.validaNumInt(lblIdCli.Text);
                    c.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                    c.tipo = "IVA";
                    c.estado = true;

                    if (dtpFecha != null && dtpFecha.SelectedDate != null) c.fechaEmision = dtpFecha.SelectedDate;
                    if (txtSerieEdit != null) c.serie = txtSerieEdit.Text;
                    if (txtNumFacEdit != null)
                    {
                        c.numFactura = numFac(txtNumFacEdit.Text);
                        c.numDocumento = v.validaNumInt(txtNumFacEdit.Text);
                    }
                    if (txtRucEdit != null) c.ruc = txtRucEdit.Text;
                    if (txtRazonSocialEdit != null) c.razonSocial = txtRazonSocialEdit.Text;
                    if (txtConceptoEdit != null) c.concepto = txtConceptoEdit.Text;
                    if (txtBaseEdit != null) c.@base = v.validaNum(txtBaseEdit.Text);
                    if (txtValorAlIvaEdit != null) c.valorAlIva = v.validaNum(txtValorAlIvaEdit.Text);
                    if (txtValorIvaEdit != null) c.valorIva = v.validaNum(txtValorIvaEdit.Text);
                        DropDownList ddlTarifaEdit = item.FindControl("ddlTarifaGridEdit") as DropDownList;
                        if (ddlTarifaEdit != null && ddlTarifaEdit.SelectedIndex >= 0) c.tarifa = v.validaNumInt(ddlTarifaEdit.SelectedValue);
                    if (ddlCasillaEdit != null && ddlCasillaEdit.SelectedIndex >= 0) c.casilla = ddlCasillaEdit.SelectedValue;
                    if (ddlTipoFacEdit != null && ddlTipoFacEdit.SelectedIndex >= 0) c.tipoFacturacion = v.validaNumInt(ddlTipoFacEdit.SelectedValue);

                    if (chkCreditoEdit != null)
                    {
                        if (chkCreditoEdit.Checked)
                            {
                                c.ventasCredIva = c.@base; c.valorIva = c.valorAlIva; // FIXED MAPPING
                                c.@base = 0;
                                c.valorAlIva = 0;
                                c.credito = true;
                            }
                            else
                            {
                                c.ventasCredIva = 0;
                                c.credito = false;
                            }
                    }

                    db.GTINGRESOS.Add(c);
                    db.SaveChanges();
                }
                cargaInformacion();
            }
        }

        protected void rdgFactura_UpdateCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Telerik.Web.UI.GridEditableItem item = e.Item as Telerik.Web.UI.GridEditableItem;
            if (item != null)
            {
                int idSec = v.validaNumInt(item.GetDataKeyValue("sec").ToString());

                Telerik.Web.UI.RadDatePicker dtpFecha = item.FindControl("dtpFechaEmisionEdit") as Telerik.Web.UI.RadDatePicker;
                System.Web.UI.WebControls.TextBox txtSerieEdit = item.FindControl("txtSerieGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtNumFacEdit = item.FindControl("txtnumFacturaGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtRucEdit = item.FindControl("txtRucGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtRazonSocialEdit = item.FindControl("txtRazonSocialGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtConceptoEdit = item.FindControl("txtconceptoGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtBaseEdit = item.FindControl("txtBaseGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtBaseCredEdit = item.FindControl("txtBaseGridEditCred") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorAlIvaEdit = item.FindControl("txtValorAlIvaGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorIvaEdit = item.FindControl("txtValorIvaCredGridEdit") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.DropDownList ddlCasillaEdit = item.FindControl("ddlcasillaGridEdit") as System.Web.UI.WebControls.DropDownList;
                System.Web.UI.WebControls.DropDownList ddlTipoFacEdit = item.FindControl("ddlTipoFacturacionGridEdit") as System.Web.UI.WebControls.DropDownList;
                System.Web.UI.WebControls.CheckBox chkCreditoEdit = item.FindControl("chkGridVentaCreditoEdit") as System.Web.UI.WebControls.CheckBox;

                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTINGRESOS c = db.GTINGRESOS.SingleOrDefault(a => a.sec == idSec);
                    if (c != null)
                    {
                        if (dtpFecha != null && dtpFecha.SelectedDate != null)
                            c.fechaEmision = dtpFecha.SelectedDate;
                        if (txtSerieEdit != null) c.serie = txtSerieEdit.Text;
                        if (txtNumFacEdit != null)
                        {
                            c.numFactura = numFac(txtNumFacEdit.Text);
                            c.numDocumento = v.validaNumInt(txtNumFacEdit.Text);
                        }
                        if (txtRucEdit != null) c.ruc = txtRucEdit.Text;
                        if (txtRazonSocialEdit != null) c.razonSocial = txtRazonSocialEdit.Text;
                        if (txtConceptoEdit != null) c.concepto = txtConceptoEdit.Text;
                        if (txtBaseEdit != null) c.@base = v.validaNum(txtBaseEdit.Text);
                        if (txtValorAlIvaEdit != null) c.valorAlIva = v.validaNum(txtValorAlIvaEdit.Text);
                        if (txtValorIvaEdit != null) c.valorIva = v.validaNum(txtValorIvaEdit.Text);
                        DropDownList ddlTarifaEdit = item.FindControl("ddlTarifaGridEdit") as DropDownList;
                        if (ddlTarifaEdit != null && ddlTarifaEdit.SelectedIndex >= 0) c.tarifa = v.validaNumInt(ddlTarifaEdit.SelectedValue);
                        if (ddlCasillaEdit != null && ddlCasillaEdit.SelectedIndex >= 0) c.casilla = ddlCasillaEdit.SelectedValue;
                        if (ddlTipoFacEdit != null && ddlTipoFacEdit.SelectedIndex >= 0) c.tipoFacturacion = v.validaNumInt(ddlTipoFacEdit.SelectedValue);
                        
                        if (chkCreditoEdit != null)
                        {
                            if (chkCreditoEdit.Checked)
                            {
                                c.ventasCredIva = v.validaNum(txtBaseCredEdit.Text); 
                                c.valorIva = v.validaNum(txtValorIvaEdit.Text); // FIXED MAPPING
                                c.@base = 0;
                                c.valorAlIva = 0;
                                c.credito = true;
                            }
                            else
                            {
                                c.@base = v.validaNum(txtBaseEdit.Text);
                                c.valorAlIva = v.validaNum(txtValorAlIvaEdit.Text); // FIXED MAPPING
                                c.ventasCredIva = 0;
                                c.valorIva = 0;
                                c.credito = false;
                            }
                        }

                        db.SaveChanges();
                        try { ContabilidadTributariaService.ContabilizarFacturaVenta(idSec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
                    }
                }
                cargaInformacion();
            }
        }

        protected void txtVentasCredito_TextChanged(object sender, EventArgs e)
        {
            calculoIvaCred();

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
                    var casObj = db.GTCASILLAS.FirstOrDefault(a => a.idCasilla == idCasilla); if (casObj != null) { lblCasillaGrid.Text = casObj.descripcion; ddlcasillaGrid.ToolTip = "Casilla " + idCasilla + ": " + casObj.descripcion; }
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
                p.idInicio = idMov;
                if (graba == true)
                {
                    db.GTPAGOCREDITO.Add(p);
                }
                db.SaveChanges();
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
                protected void ddlTarifaGridEdit_SelectedIndexChanged(object sender, EventArgs e)
        {
            System.Web.UI.WebControls.DropDownList ddlTarifa = sender as System.Web.UI.WebControls.DropDownList;
            if (ddlTarifa != null)
            {
                Telerik.Web.UI.GridEditableItem item = ddlTarifa.NamingContainer as Telerik.Web.UI.GridEditableItem;
                if (item != null)
                {
                    System.Web.UI.WebControls.TextBox txtBaseGridEdit = item.FindControl("txtBaseGridEdit") as System.Web.UI.WebControls.TextBox;
                    System.Web.UI.WebControls.TextBox txtValorAlIvaGridEdit = item.FindControl("txtValorAlIvaGridEdit") as System.Web.UI.WebControls.TextBox;
                    System.Web.UI.WebControls.TextBox txtValorIvaCredGridEdit = item.FindControl("txtValorIvaCredGridEdit") as System.Web.UI.WebControls.TextBox;
                    System.Web.UI.WebControls.CheckBox chkGridVentaCreditoEdit = item.FindControl("chkGridVentaCreditoEdit") as System.Web.UI.WebControls.CheckBox;

                    System.Web.UI.WebControls.TextBox txtBaseGridEditCred = item.FindControl("txtBaseGridEditCred") as System.Web.UI.WebControls.TextBox;
                    
                    if (ddlTarifa != null)
                    {
                        decimal tarifa = v.validaNum(ddlTarifa.SelectedValue);
                        if (chkGridVentaCreditoEdit != null && chkGridVentaCreditoEdit.Checked)
                        {
                            if (txtBaseGridEditCred != null)
                            {
                                decimal baseValue = v.validaNum(txtBaseGridEditCred.Text);
                                decimal ivaValue = decimal.Round(baseValue * tarifa / 100, 2);
                                if (txtValorIvaCredGridEdit != null) txtValorIvaCredGridEdit.Text = ivaValue.ToString();
                            }
                        }
                        else
                        {
                            if (txtBaseGridEdit != null)
                            {
                                decimal baseValue = v.validaNum(txtBaseGridEdit.Text);
                                decimal ivaValue = decimal.Round(baseValue * tarifa / 100, 2);
                                if (txtValorAlIvaGridEdit != null) txtValorAlIvaGridEdit.Text = ivaValue.ToString();
                            }
                        }
                    }
                }
            }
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
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.White;
            }
            else
                rdgFactura.Items[idIndex].BackColor = System.Drawing.Color.LightBlue;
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
                Datos.GTNOTASCREDITO ing = new Datos.GTNOTASCREDITO();
                ing = db.GTNOTASCREDITO.Single(a => a.sec == id);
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
        protected void ddlCasillaNC_SelectedIndexChanged(object sender, EventArgs e)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idCasilla = ddlCasillaNC.SelectedValue;
                    lblCasillaNC.Text = db.GTCASILLAS.Single(a => a.idCasilla == idCasilla).descripcion;

                }
                catch
                {
                    lblCasillaNC.Text = "";

                }

            }
        }
        protected void btnGranaNC_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdIngreso.Text) == 0)
            {
                if (validaSerieNC() == 1)
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Nota de Cr�dito ya fue registrada');", true);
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
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� NC');", true);
                return;
            }
            if (txtFechaNC.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisi�n NC');", true);
                return;
            }
            if (txtNumIdenNC.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� de identificaci�n NC');", true);
                return;
            }
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
            grabarRegistroNC("registro");
            // ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", true);
            cargaInformacionNC();
            limpiar();
        }
        void validaExisteFac()
        {
            if (txtSerieFacNC.Text.Trim() != "" && txtNumFacNC.Text.Trim() != "")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string serie = txtSerieFacNC.Text;
                    string numFactura = numFac(txtNumFacNC.Text);


                    var facExiste = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFactura);
                    if (facExiste.Count() > 0)
                    {
                        foreach (var a in facExiste)
                        {
                            try
                            {
                                string casilla = db.GTCASILLAS.Single(b => b.idCasilla == a.casilla).casillaAsociada;
                                ddlCasillaNC.SelectedValue = casilla;
                                txtNumIdenNC.Text = a.ruc;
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
                        lblVerificaFac.Text = "<br>Factura no esta registrada";
                        ddlCasillaNC.SelectedIndex = 0;
                    }
                }
            }
        }
        void validaExisteFacRet()
        {
            if (txtSerieFacRet.Text.Trim() != "" && txtFacturaAsociadaRet.Text.Trim() != "")//&& txtRucAgenteRet.Text != ""
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string serie = txtSerieFacRet.Text;
                    string numFactura = numFac(txtFacturaAsociadaRet.Text);
                    string numIden = txtRucAgenteRet.Text;
                    var facExiste = db.GTINGRESOS.Where(a => a.serie == serie && a.numFactura == numFactura);//&& a.ruc == numIden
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
                                ddlTipoIngreso.SelectedValue = a.tipoFacturacion.ToString();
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
                        lblVerificaFacRet.Text = "Factura no esta registrada";
                    }
                }
            }
        }
        protected void rdgNC_NeedDataSource(object sender, Telerik.Web.UI.GridNeedDataSourceEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            rdgNC.DataSource = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente,tipoFacturacion, " +
                "serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                " valorIva, numDocumento,numfactura,serieFac from gtNotasCredito where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
        }

        void cargaInformacionNC()
        {
            rdgNC.Rebind();
        }void grabarRegistroNC(string tipo)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(Session["idServicio"].ToString());
                int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                Datos.GTNOTASCREDITO c = new Datos.GTNOTASCREDITO();
                Boolean graba = false;
                string serie = txtSerieNC.Text;
                string nNC = numFac(txtNumNC.Text);
                string numId = txtNumIdenNC.Text;
                int tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
                int idIngreso = v.validaNumInt(lblIdIngreso.Text);
                try
                {
                    //c = db.GTNOTASCREDITO.Single(a => a.serie == serie && a.numNotaCred == nNC && a.ruc == numId && a.tarifa == tarifa && a.estado == true);
                    c = db.GTNOTASCREDITO.Single(a => a.sec == idIngreso);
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
                    db.GTNOTASCREDITO.Add(c);
                }
                db.SaveChanges();
                for (int i = 0; i < lstConceptoNC.Items.Count; i++)
                {
                    Datos.GTNOTASCREDITODETALLES det = new Datos.GTNOTASCREDITODETALLES();
                    det.detalle = lstConceptoNC.Items[i].Value;
                    det.idNC = c.sec;
                    db.GTNOTASCREDITODETALLES.Add(det);
                }
                db.SaveChanges();
                try { ContabilidadTributariaService.ContabilizarNotaCreditoVenta(c.sec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
            }
        }
        public int validaSerieNC()
        {
            Datos.GTNOTASCREDITO f = new Datos.GTNOTASCREDITO();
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
                    f = db.GTNOTASCREDITO.Single(a => a.numNotaCred == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == tarifa && a.estado == true);
                    return 1;
                }
            }
            catch (Exception)
            {
                return 0;
                throw;
            }

        }
                protected void txtBaseGridEditNC_TextChanged(object sender, EventArgs e)
        {
            System.Web.UI.Control ctrl = (System.Web.UI.Control)sender;
            Telerik.Web.UI.GridEditableItem item = ctrl.NamingContainer as Telerik.Web.UI.GridEditableItem;
            if (item != null)
            {
                System.Web.UI.WebControls.TextBox txtBaseEdit = (System.Web.UI.WebControls.TextBox)item.FindControl("txtBaseGridEditNC");
                System.Web.UI.WebControls.TextBox txtIva = (System.Web.UI.WebControls.TextBox)item.FindControl("txtValorIvaGridEditNC");
                System.Web.UI.WebControls.DropDownList ddlTarifa = (System.Web.UI.WebControls.DropDownList)item.FindControl("ddlTarifaGridEditNC");
                
                if (txtBaseEdit != null && txtBaseEdit.Text.Trim() != "")
                {
                    decimal baseImp = v.validaNum(txtBaseEdit.Text);
                    decimal tarifa = 0;
                    if (ddlTarifa != null) tarifa = v.validaNum(ddlTarifa.SelectedValue);
                    
                    if (tarifa > 0 && txtIva != null)
                    {
                        decimal ivaValue = decimal.Round(baseImp * tarifa / 100, 2);
                        txtIva.Text = ivaValue.ToString();
                    }
                    else if (txtIva != null)
                    {
                        txtIva.Text = "0.00";
                    }
                }
            }
        }

        protected void rdgNC_ItemDataBound(object sender, Telerik.Web.UI.GridItemEventArgs e)
        {
            if (e.Item is Telerik.Web.UI.GridEditableItem && e.Item.IsInEditMode)
            {
                Telerik.Web.UI.GridEditableItem editItem = (Telerik.Web.UI.GridEditableItem)e.Item;
                System.Web.UI.WebControls.DropDownList ddlTarifaGridEditNC = (System.Web.UI.WebControls.DropDownList)editItem.FindControl("ddlTarifaGridEditNC");
                if (ddlTarifaGridEditNC != null)
                {
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        ddlTarifaGridEditNC.DataTextField = "descripcion";
                        ddlTarifaGridEditNC.DataValueField = "Valor";
                        ddlTarifaGridEditNC.DataSource = db.PORCENTAJEIVA.Where(a => a.estadoTributario == "A").ToList().OrderBy(a => a.Valor);
                        ddlTarifaGridEditNC.DataBind();
                        try { ddlTarifaGridEditNC.SelectedValue = DataBinder.Eval(editItem.DataItem, "tarifa").ToString(); } catch { }
                    }
                }
            }
        
            if (e.Item is Telerik.Web.UI.GridDataItem && !e.Item.IsInEditMode)
            {
                Telerik.Web.UI.GridDataItem dataItem = (Telerik.Web.UI.GridDataItem)e.Item;
                try {
                    string lblIdCasilla = DataBinder.Eval(dataItem.DataItem, "casilla")?.ToString();
                    string lblIdTarifa = DataBinder.Eval(dataItem.DataItem, "tarifa")?.ToString();
                    string lblIdTipoFactura = DataBinder.Eval(dataItem.DataItem, "tipoFacturacion")?.ToString();
                    System.Web.UI.WebControls.Label lblCasillaGrid = (System.Web.UI.WebControls.Label)dataItem.FindControl("lblCasillaGridNC");
                    System.Web.UI.WebControls.LinkButton txtconceptoGrid = (System.Web.UI.WebControls.LinkButton)dataItem.FindControl("txtconceptoGridNC");
                    System.Web.UI.WebControls.DropDownList ddlcasillaGrid = (System.Web.UI.WebControls.DropDownList)dataItem.FindControl("ddlcasillaGridNC");
                    System.Web.UI.WebControls.DropDownList ddlTipoFacturacionGrid = (System.Web.UI.WebControls.DropDownList)dataItem.FindControl("ddlTipoFacturacionGrid");
                    
                    if (ddlcasillaGrid != null && ddlcasillaGrid.Items.Count > 0 && ddlcasillaGrid.Items[0].Text != "Seleccione casilla")
                        ddlcasillaGrid.Items.Insert(0, "Seleccione casilla");
                    if (ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.Items.Count > 0 && ddlTipoFacturacionGrid.Items[0].Text != "Seleccione tipo")
                        ddlTipoFacturacionGrid.Items.Insert(0, "Seleccione tipo");

                    try { if(ddlTipoFacturacionGrid != null) ddlTipoFacturacionGrid.SelectedValue = lblIdTipoFactura; } catch { }
                    
                    try
                    {
                        if(ddlcasillaGrid != null) {
                            ddlcasillaGrid.SelectedValue = lblIdCasilla;
                            if (ddlcasillaGrid.SelectedIndex != 0)
                            {
                                string idCasilla = ddlcasillaGrid.SelectedValue;
                                string descripcion = obtenerDescripcionCasilla(idCasilla);
                                lblCasillaGrid.Text = descripcion;
                                ddlcasillaGrid.ToolTip = "Casilla " + idCasilla + ": " + descripcion;
                            }
                            else lblCasillaGrid.Text = "";
                        }
                    }
                    catch { }

                    if (txtconceptoGrid != null && txtconceptoGrid.Text == "Sin registros")
                        dataItem.BackColor = System.Drawing.Color.LightPink;
                    else if (ddlcasillaGrid != null && ddlcasillaGrid.SelectedIndex == 0)
                        dataItem.BackColor = System.Drawing.Color.LightBlue;
                    else
                        dataItem.BackColor = System.Drawing.Color.White;
                } catch { }
            }
        }protected void rdgNC_UpdateCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Telerik.Web.UI.GridEditableItem item = e.Item as Telerik.Web.UI.GridEditableItem;
            if (item != null)
            {
                int idSec = v.validaNumInt(item.GetDataKeyValue("sec").ToString());
                System.Web.UI.WebControls.TextBox txtBaseEdit = item.FindControl("txtBaseGridEditNC") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtIvaEdit = item.FindControl("txtValorIvaGridEditNC") as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.DropDownList ddlTarifaEdit = item.FindControl("ddlTarifaGridEditNC") as System.Web.UI.WebControls.DropDownList;
                System.Web.UI.WebControls.TextBox txtRucEdit = item.FindControl("txtEdit_ruc") as System.Web.UI.WebControls.TextBox;
                
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTNOTASCREDITO c = db.GTNOTASCREDITO.SingleOrDefault(a => a.sec == idSec);
                    if (c != null)
                    {
                        if (txtBaseEdit != null) c.@base = v.validaNum(txtBaseEdit.Text);
                        if (txtIvaEdit != null) c.valorIva = v.validaNum(txtIvaEdit.Text);
                        if (ddlTarifaEdit != null) c.tarifa = v.validaNumInt(ddlTarifaEdit.SelectedValue);
                        if (txtRucEdit != null) c.ruc = txtRucEdit.Text;
                        
                        db.SaveChanges();
                        try { ContabilidadTributariaService.ContabilizarNotaCreditoVenta(idSec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
                    }
                }
            }
        }

        protected void rdgNC_CancelCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
        }
		protected void rdgNC_ItemCommand(object sender, GridCommandEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            if (item == null) return;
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
                sql.EjecutarConsulta("update gtNotasCredito set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                try { ContabilidadTributariaService.EliminarAsientoTransaccion(idSec, "Ventas", "NCRED"); } catch { }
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
                    var casObj = db.GTCASILLAS.FirstOrDefault(a => a.idCasilla == idCasilla); if (casObj != null) { lblCasillaGrid.Text = casObj.descripcion; ddlcasillaGrid.ToolTip = "Casilla " + idCasilla + ": " + casObj.descripcion; }
                }
                catch
                {
                    lblCasillaGrid.Text = "";
                }

                Datos.GTNOTASCREDITO ing = new Datos.GTNOTASCREDITO();
                ing = db.GTNOTASCREDITO.Single(a => a.sec == id);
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
        protected void btnGrabaRet_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdIngreso.Text) == 0)
            {
                if (validaSerieRet() == 1)
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Retenci�n ya fue registrada');", true);
                    return;
                }
            }
            if (txtSerieRet.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie retenci�n');", true);
                return;
            }
            if (txtNumCompr.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� retenci�n');", true);
                return;
            }
            if (txtFechaEmi.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisi�n retenci�n');", true);
                return;
            }
            if (txtRucAgenteRet.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese N� de identificaci�n retenci�n');", true);
                return;
            }
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
            grabarRegistroRet("registro");
            //ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", true);
            cargaInformacionRet();
            limpiar();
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
                    int idCli = v.validaNumInt(lblIdCli.Text);
                    f = db.GTINGRESORETE.Single(a => a.numComprobRetencion == numFac && a.serie == serie && a.ruc == ruc && a.estado == true && (a.porRete == porRet || a.porRetIva == porRetIva) && a.idCliente == idCli);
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
                int idcli = v.validaNumInt(lblIdCli.Text);
                Datos.GTINGRESORETE c = new Datos.GTINGRESORETE();
                Boolean graba = false;
                string serie = txtSerieRet.Text;
                string numRet = numFac(txtNumCompr.Text);
                string numId = txtRucAgenteRet.Text;
                decimal porRet = v.validaNum(txtPorRetRenta.Text);
                decimal porRetIva = v.validaNum(txtPorRetIva.Text);
                int idRegistro = v.validaNumInt(lblIdIngreso.Text);


                try
                {
                    //c = db.GTINGRESORETE.Single(a => a.serie == serie && a.numComprobRetencion == numRet && a.ruc == numId && a.estado == true && (a.porRete == porRet || a.porRetIva == porRetIva));
                    c = db.GTINGRESORETE.Single(a => a.sec == idRegistro);
                    if (tipo == "xml")
                    {
                        graba = true;
                    }
                }
                catch
                {
                    graba = true;
                }

                try
                {
                    c.serie = txtSerieRet.Text;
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
                        c.fechaEmision = txtFechaEmi.SelectedDate;
                    }
                    catch
                    {

                    }
                    c.serieFac = txtSerieFacRet.Text;
                    c.numFactura = txtFacturaAsociadaRet.Text;
                    c.tipoIngresoAsociado = v.validaNumInt(ddlTipoIngreso.SelectedValue);
                    c.idCliente = idcli;
                    if (graba == true)
                    {
                        c.estado = true;
                        c.tipo = "IVA";
                        db.GTINGRESORETE.Add(c);
                    }
                    db.SaveChanges();
                    try { ContabilidadTributariaService.ContabilizarRetencionVenta(c.sec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }

                }
                catch (Exception ex)
                {
                    string ver = ex.Message;
                }
            }
        }
        void revisaFaltantesRet()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
                "serie,numComprobRetencion, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, baseRet, porRet, valorRetRenta, baseIva," +
                "porRetIva,valorRetIva,tipoIngresoAsociado,serieFac from gtingresoRete where " +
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
                                Datos.GTNOTASCREDITO ing = new Datos.GTNOTASCREDITO();
                                ing.numDocumento = j;
                                ing.numFactura = numFac(j.ToString());
                                ing.serie = txtSerieGrid.Text;
                                ing.concepto = "Sin registros";
                                ing.estado = true;
                                ing.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
                                ing.idCliente = v.validaNumInt(lblIdCli.Text);
                                ing.idServicio = v.validaNumInt(lblIdServicio.Text);
                                ing.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
                                db.GTNOTASCREDITO.Add(ing);
                                db.SaveChanges();
                            }
                        }
                    }
                }
            }
        }
        protected void rdgRet_NeedDataSource(object sender, Telerik.Web.UI.GridNeedDataSourceEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            rdgRet.DataSource = sql.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente," +
                "serie,numComprobRetencion, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva," +
                "porRetIva,valorRetIva,tipoIngresoAsociado,numAutorizacion,serieFac from gtingresoRete where " +
                "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' order by numDocumento", null).Tables[0];
        }

        void cargaInformacionRet()
        {
            rdgRet.Rebind();
        }

        protected void rdgRet_ItemDataBound(object sender, Telerik.Web.UI.GridItemEventArgs e)
        {
            if (e.Item is Telerik.Web.UI.GridDataItem && !e.Item.IsInEditMode)
            {
                Telerik.Web.UI.GridDataItem dataItem = (Telerik.Web.UI.GridDataItem)e.Item;
                try {
                    string lbltipoIngresoAsociado = DataBinder.Eval(dataItem.DataItem, "tipoIngresoAsociado")?.ToString();
                    System.Web.UI.WebControls.DropDownList ddltipoIngresoAsociadoGrid = (System.Web.UI.WebControls.DropDownList)dataItem.FindControl("ddltipoIngresoAsociadoGrid");
                    if (ddltipoIngresoAsociadoGrid != null) {
                        if (ddltipoIngresoAsociadoGrid.Items.Count > 0 && ddltipoIngresoAsociadoGrid.Items[0].Text != "Seleccione tipo")
                            ddltipoIngresoAsociadoGrid.Items.Insert(0, "Seleccione tipo");
                        try { ddltipoIngresoAsociadoGrid.SelectedValue = lbltipoIngresoAsociado; } catch { }
                        
                        if (ddltipoIngresoAsociadoGrid.SelectedIndex == 0)
                        {
                            dataItem.BackColor = System.Drawing.Color.LightBlue;
                        }
                    }
                } catch { }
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

        //protected void chkSinRegistro_CheckedChanged(object sender, EventArgs e)
        //{
        //    cargaInformacion();
        //}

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

        protected void chkOrdenar_CheckedChanged(object sender, EventArgs e)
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

        }

        protected void txtSerieFacNC_TextChanged(object sender, EventArgs e)
        {
            validaExisteFac();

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
            if (txtRazonSocial.Text == "" && txtRuc.Text.Length == 13)
            {
                Clases.DatosPersonaSri d = new DatosPersonaSri();
                Clases.CConsultaSri r = new Clases.CConsultaSri();
                d = r.GetRucSri(txtRuc.Text);
                txtRazonSocial.Text = d.razonSocial;
            }
        }

        protected void ImageButton8_Click(object sender, ImageClickEventArgs e)
        {
            Response.Redirect("Inicio.aspx");
        }

        protected void txtSerieFacRet_TextChanged(object sender, EventArgs e)
        {
            validaExisteFacRet();

        }

        protected void txtFacturaAsociadaRet_TextChanged(object sender, EventArgs e)
        {
            validaExisteFacRet();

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

        }

        protected void txtPorRetRenta_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetRenta();

        }

        protected void txtBaseIva_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetIva();

        }

        protected void txtPorRetIva_TextChanged(object sender, EventArgs e)
        {
            calculoPorRetIva();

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
            if (txtRazonSocialRet.Text == "" && txtRucAgenteRet.Text.Length == 13)
            {
                Clases.DatosPersonaSri d = new DatosPersonaSri();
                Clases.CConsultaSri r = new Clases.CConsultaSri();
                d = r.GetRucSri(txtRucAgenteRet.Text);
                txtRazonSocialRet.Text = d.razonSocial;
            }
        }

        protected void ImageButton2_Click(object sender, ImageClickEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            sql.eliminarArchivos(Server.MapPath("archivosXml/" + Session["userName"].ToString()));
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
            string script = "function f(){$find(\"" + RadWindow3.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void ImageButton6_Click(object sender, ImageClickEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            sql.eliminarArchivos(Server.MapPath("archivosXml/" + Session["userName"].ToString()));
            lblErrores.Text = "";
            lblErroresNC.Text = "";
            lblErroresRet.Text = "";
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
                    if (xmlRootNode.Count > 0 && xmlRootNode.Item(0).InnerText.Contains("notaCredito"))
                    {
                        xdoc.LoadXml(xmlRootNode.Item(0).InnerText);
                    }
                    else if (d.DocumentElement != null && d.DocumentElement.Name == "notaCredito")
                    {
                        xdoc = d;
                    }
                    else
                    {
                        lblErroresNC.Text += "Xml no corresponde a una Nota de Cr�dito.<br>";
                        return null;
                    }
                }
                catch
                {
                    lblErroresNC.Text += "Formato Incorrecto.<br>";
                    return null;
                }
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                XmlNode rucNode = xdoc.SelectSingleNode("//identificacionComprador");
                txtNumIdenNC.Text = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocialComprador");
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
                        XmlNode numIden = xdoc.SelectSingleNode("//ruc");
                        string numIdent = numIden.InnerText;
                        int idCli = v.validaNumInt(lblIdCli.Text);
                        string cedula = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                        if (cedula.Substring(0, 10) != numIdent.Substring(0, 10))

                        {
                            lblErroresNC.Text += "Nota Cr�dito N� " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registro.<br>";
                            return null;
                        }
                        string serie = txtSerieNC.Text;
                        string numFac = txtNumNC.Text;
                        var ing = db.GTNOTASCREDITO.Where(a => a.serie == serie && a.numFactura == numFac && a.idCliente == idCli && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErroresNC.Text += "Nota Cr�dito N� " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + " ya se encuantra registrada.<br>";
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


                try
                {

                    XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                    if (xmlRootNode.Count > 0)
                    {
                        string Sxml = xmlRootNode.Item(0).InnerText;
                        if (Sxml.Contains("comprobanteRetencion") == false)
                        {
                            lblErroresRet.Text += "Xml no corresponde a retención.<br>";
                            return;
                        }
                        xdoc.LoadXml(Sxml);
                    }
                    else if (d.DocumentElement != null && d.DocumentElement.Name == "comprobanteRetencion")
                    {
                        xdoc = d;
                    }
                    else
                    {
                        lblErroresRet.Text += "Xml no corresponde a retención.<br>";
                        return;
                    }
                }
                catch
                {
                    lblErroresRet.Text += "Formato Incorrecto.<br>";
                    return;
                }
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                if (NodeAut.Count > 0)
                {
                    txtNumAut.Text = NodeAut.Item(0).InnerText;
                }
                else
                {
                    XmlNode NodeClave = xdoc.SelectSingleNode("//claveAcceso");
                    if (NodeClave != null)
                        txtNumAut.Text = NodeClave.InnerText;
                }
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtRucAgenteRet.Text = rucNode.InnerText;
                try
                {
                    XmlNode razonSocial = xdoc.SelectSingleNode("//nombreComercial");
                    txtRazonSocialRet.Text = Server.HtmlDecode(razonSocial.InnerXml);
                }
                catch
                {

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
                    var fechaArr = fechaEmision.InnerText.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaEmi.SelectedDate = Convert.ToDateTime(fechaEmision1);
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
                if (txtSFNC != null)
                txtSerieFacRet.Text = txtSFNC.InnerText.Substring(0, 3) + txtSFNC.InnerText.Substring(3, 3);
                else
                    txtSerieFacRet.Text = "999999";
                try
                {
                    txtFacturaAsociadaRet.Text = txtSFNC.InnerText.Substring(6, 9);
                }
                catch 
                {
                    txtFacturaAsociadaRet.Text = "999999999";
                }
                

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
                            lblErroresRet.Text += "Retencion Nº " + txtSerieRet.Text + txtNumCompr.Text + " del cliente " + txtRazonSocialRet.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registro.<br>";
                            return;
                        }
                        string serie = txtSerieRet.Text;
                        string numFac = txtNumCompr.Text;
                        string ruc = txtRucAgenteRet.Text;
                        var ing = db.GTINGRESORETE.Where(a => a.serie == serie && a.numComprobRetencion == numFac && a.ruc == ruc && a.estado == true);
                        if (ing.ToList().Count > 0)
                        {
                            lblErroresRet.Text += "Retencion Nº " + txtSerieRet.Text + txtNumCompr.Text + " del cliente " + txtRazonNC.Text + " ya se encuentra registrada.<br>";
                            return;
                        }
                    }
                    catch
                    {

                    }
                }

                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//retenciones");
                if (nodeInfoDetalles == null)
                    nodeInfoDetalles = xdoc.SelectSingleNode("//impuestos");

                int cont = 0;
                if (nodeInfoDetalles != null)
                {
                    foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                    {
                        if (n.Name == "#text") continue; // Ignorar nodos de texto vacios si los hay
                        
                        var det = new ret();
                        det.codigo = n["codigo"] != null ? n["codigo"].InnerText : "";
                        det.codigoRetencion = n["codigoRetencion"] != null ? Server.HtmlDecode(n["codigoRetencion"].InnerText) : "";
                        det.baseImponible = n["baseImponible"] != null ? n["baseImponible"].InnerText : "0";
                        det.porcentajeRetener = n["porcentajeRetener"] != null ? n["porcentajeRetener"].InnerText : "0";
                        det.valorRetenido = n["valorRetenido"] != null ? n["valorRetenido"].InnerText : "0";
                        if (v.validaNumInt(det.codigoRetencion) < 11)
                        {
                            det.tipo = "IVA";
                        }
                        listaRet.Add(det);
                        cont += 1;
                    }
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



                if (listaRet.Count == 5)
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
                    if (v.validaNumInt(listaRet[4].codigoRetencion) > 0 && v.validaNumInt(listaRet[4].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[4].BaseImponible;
                        txtPorRetIva.Text = listaRet[4].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[4].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[4].BaseImponible;
                        txtPorRetRenta.Text = listaRet[4].PorcentajeRetener;
                        txtValorRet.Text = listaRet[4].ValorRetenido;

                    }
                    grabarRegistroRet("xml");

                }

                if (listaRet.Count == 6)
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
                    if (v.validaNumInt(listaRet[4].codigoRetencion) > 0 && v.validaNumInt(listaRet[4].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[4].BaseImponible;
                        txtPorRetIva.Text = listaRet[4].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[4].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[4].BaseImponible;
                        txtPorRetRenta.Text = listaRet[4].PorcentajeRetener;
                        txtValorRet.Text = listaRet[4].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[5].codigoRetencion) > 0 && v.validaNumInt(listaRet[5].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[5].BaseImponible;
                        txtPorRetIva.Text = listaRet[5].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[5].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[5].BaseImponible;
                        txtPorRetRenta.Text = listaRet[5].PorcentajeRetener;
                        txtValorRet.Text = listaRet[5].ValorRetenido;

                    }
                  
                    grabarRegistroRet("xml");
                }
                if (listaRet.Count == 7)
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
                    if (v.validaNumInt(listaRet[4].codigoRetencion) > 0 && v.validaNumInt(listaRet[4].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[4].BaseImponible;
                        txtPorRetIva.Text = listaRet[4].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[4].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[4].BaseImponible;
                        txtPorRetRenta.Text = listaRet[4].PorcentajeRetener;
                        txtValorRet.Text = listaRet[4].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[5].codigoRetencion) > 0 && v.validaNumInt(listaRet[5].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[5].BaseImponible;
                        txtPorRetIva.Text = listaRet[5].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[5].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[5].BaseImponible;
                        txtPorRetRenta.Text = listaRet[5].PorcentajeRetener;
                        txtValorRet.Text = listaRet[5].ValorRetenido;

                    }

                    grabarRegistroRet("xml");
                    if (v.validaNumInt(listaRet[6].codigoRetencion) > 0 && v.validaNumInt(listaRet[6].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[6].BaseImponible;
                        txtPorRetIva.Text = listaRet[6].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[6].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[6].BaseImponible;
                        txtPorRetRenta.Text = listaRet[6].PorcentajeRetener;
                        txtValorRet.Text = listaRet[6].ValorRetenido;

                    }

                    grabarRegistroRet("xml");
                }
                if (listaRet.Count == 8)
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
                    if (v.validaNumInt(listaRet[4].codigoRetencion) > 0 && v.validaNumInt(listaRet[4].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[4].BaseImponible;
                        txtPorRetIva.Text = listaRet[4].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[4].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[4].BaseImponible;
                        txtPorRetRenta.Text = listaRet[4].PorcentajeRetener;
                        txtValorRet.Text = listaRet[4].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[5].codigoRetencion) > 0 && v.validaNumInt(listaRet[5].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[5].BaseImponible;
                        txtPorRetIva.Text = listaRet[5].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[5].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[5].BaseImponible;
                        txtPorRetRenta.Text = listaRet[5].PorcentajeRetener;
                        txtValorRet.Text = listaRet[5].ValorRetenido;

                    }

                    grabarRegistroRet("xml");
                    if (v.validaNumInt(listaRet[6].codigoRetencion) > 0 && v.validaNumInt(listaRet[6].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[6].BaseImponible;
                        txtPorRetIva.Text = listaRet[6].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[6].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[6].BaseImponible;
                        txtPorRetRenta.Text = listaRet[6].PorcentajeRetener;
                        txtValorRet.Text = listaRet[6].ValorRetenido;

                    }
                    if (v.validaNumInt(listaRet[7].codigoRetencion) > 0 && v.validaNumInt(listaRet[7].codigoRetencion) < 12)
                    {
                        txtBaseIva.Text = listaRet[7].BaseImponible;
                        txtPorRetIva.Text = listaRet[7].PorcentajeRetener;
                        txtValorRetIva.Text = listaRet[7].ValorRetenido;
                    }
                    else
                    {
                        txtBaseImp.Text = listaRet[7].BaseImponible;
                        txtPorRetRenta.Text = listaRet[7].PorcentajeRetener;
                        txtValorRet.Text = listaRet[7].ValorRetenido;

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

                protected void rdgRet_UpdateCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Telerik.Web.UI.GridEditableItem item = e.Item as Telerik.Web.UI.GridEditableItem;
            if (item != null)
            {
                int idSec = v.validaNumInt(item.GetDataKeyValue("sec").ToString());
                
                System.Web.UI.WebControls.TextBox txtBaseRetEdit = item["baseRet"].Controls[0] as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtPorReteEdit = item["porRete"].Controls[0] as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorRetRentaEdit = item["valorRetRenta"].Controls[0] as System.Web.UI.WebControls.TextBox;
                
                System.Web.UI.WebControls.TextBox txtBaseIvaEdit = item["baseIva"].Controls[0] as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtPorRetIvaEdit = item["porRetIva"].Controls[0] as System.Web.UI.WebControls.TextBox;
                System.Web.UI.WebControls.TextBox txtValorRetIvaEdit = item["valorRetIva"].Controls[0] as System.Web.UI.WebControls.TextBox;
                
                System.Web.UI.WebControls.DropDownList ddltipoIngresoEdit = item.FindControl("ddltipoIngresoAsociadoGrid") as System.Web.UI.WebControls.DropDownList;
                
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.GTINGRESORETE c = db.GTINGRESORETE.SingleOrDefault(a => a.sec == idSec);
                    if (c != null)
                    {
                        if (txtBaseRetEdit != null) c.baseRet = v.validaNum(txtBaseRetEdit.Text);
                        if (txtPorReteEdit != null) c.porRete = v.validaNum(txtPorReteEdit.Text);
                        if (txtValorRetRentaEdit != null) c.valorRetRenta = v.validaNum(txtValorRetRentaEdit.Text);
                        
                        if (txtBaseIvaEdit != null) c.baseIva = v.validaNum(txtBaseIvaEdit.Text);
                        if (txtPorRetIvaEdit != null) c.porRetIva = v.validaNum(txtPorRetIvaEdit.Text);
                        if (txtValorRetIvaEdit != null) c.valorRetIva = v.validaNum(txtValorRetIvaEdit.Text);
                        
                        if (ddltipoIngresoEdit != null) c.tipoIngresoAsociado = v.validaNumInt(ddltipoIngresoEdit.SelectedValue);
                        
                        db.SaveChanges();
                        try { ContabilidadTributariaService.ContabilizarRetencionVenta(idSec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
                    }
                }
            }
        }

        protected void rdgRet_CancelCommand(object source, Telerik.Web.UI.GridCommandEventArgs e)
        {
        }
		protected void rdgRet_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "Page" || e.CommandName == "ChangePageSize" || e.CommandName == "Edit" || e.CommandName == "Update" || e.CommandName == "Cancel")
            {
                return;
            }
            sqlMetodos sql = new sqlMetodos();
            GridDataItem item = e.Item as GridDataItem;
            if (item == null) return;
            int idSec = v.validaNumInt(item["sec"].Text);
            lblIdIngreso.Text = idSec.ToString();
            if (e.CommandName == "Eliminar")
            {
                sql.EjecutarConsulta("update gtIngresoRete set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec + "", null);
                try { ContabilidadTributariaService.EliminarAsientoTransaccion(idSec, "Ventas", "RETENCION"); } catch { }
                cargaInformacionRet();
            }
            if (e.CommandName == "Editar")
            {
                ddlTipoIngreso.SelectedValue = ((DropDownList)rdgRet.Items[e.Item.ItemIndex].FindControl("ddltipoIngresoAsociadoGrid")).SelectedValue;

                txtSerieFacRet.Text = Server.HtmlDecode(item["serieFac"].Text);
                txtFacturaAsociadaRet.Text = Server.HtmlDecode(item["numFactura"].Text);
                try
                {
                    txtFechaEmi.SelectedDate = Convert.ToDateTime(item["fechaEmision"].Text);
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
        void verificaActividadIngresos()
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

        protected void ddlTipoFac_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlTipoFac.SelectedIndex != 0)
                verificaActividadIngresos();
            else
            {
                lblMensajeTipoAct.Text = "";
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

        protected void txtBaseGridEdit_TextChanged(object sender, EventArgs e)
        {
             System.Web.UI.WebControls.TextBox txtBaseGridEdit = sender as System.Web.UI.WebControls.TextBox;
            if (txtBaseGridEdit != null)
            {
                Telerik.Web.UI.GridEditableItem item = txtBaseGridEdit.NamingContainer as Telerik.Web.UI.GridEditableItem;
                if (item != null)
                {
                    System.Web.UI.WebControls.DropDownList ddlTarifa = item.FindControl("ddlTarifaGridEdit") as System.Web.UI.WebControls.DropDownList;
                    System.Web.UI.WebControls.TextBox txtValorAlIvaGridEdit = item.FindControl("txtValorAlIvaGridEdit") as System.Web.UI.WebControls.TextBox;
                    System.Web.UI.WebControls.TextBox txtValorIvaCredGridEdit = item.FindControl("txtValorIvaCredGridEdit") as System.Web.UI.WebControls.TextBox;
                    System.Web.UI.WebControls.CheckBox chkGridVentaCreditoEdit = item.FindControl("chkGridVentaCreditoEdit") as System.Web.UI.WebControls.CheckBox;

                    System.Web.UI.WebControls.TextBox txtBaseGridEditCred = item.FindControl("txtBaseGridEditCred") as System.Web.UI.WebControls.TextBox;
                    
                    if (ddlTarifa != null)
                    {
                        decimal tarifa = v.validaNum(ddlTarifa.SelectedValue);
                        if (chkGridVentaCreditoEdit != null && chkGridVentaCreditoEdit.Checked)
                        {
                            if (txtBaseGridEditCred != null)
                            {
                                decimal baseValue = v.validaNum(txtBaseGridEditCred.Text);
                                decimal ivaValue = decimal.Round(baseValue * tarifa / 100, 2);
                                if (txtValorIvaCredGridEdit != null) txtValorIvaCredGridEdit.Text = ivaValue.ToString();
                            }
                        }
                        else
                        {
                            if (txtBaseGridEdit != null)
                            {
                                decimal baseValue = v.validaNum(txtBaseGridEdit.Text);
                                decimal ivaValue = decimal.Round(baseValue * tarifa / 100, 2);
                                if (txtValorAlIvaGridEdit != null) txtValorAlIvaGridEdit.Text = ivaValue.ToString();
                            }
                        }
                    }
                }
            }
        }
            protected void btnExportarExcelGeneral_Click(object sender, EventArgs e)
        {
            try
            {
                
                using (OfficeOpenXml.ExcelPackage excel = new OfficeOpenXml.ExcelPackage())
                {
                    // 1. Facturas
                    System.Data.DataTable dtFac = GetIngresosDataTable();
                    if (dtFac != null)
                    {
                        var wsFac = excel.Workbook.Worksheets.Add("Facturas");
                        wsFac.Cells["A1"].LoadFromDataTable(dtFac, true);
                        wsFac.Cells[wsFac.Dimension.Address].AutoFitColumns();
                    }

                    // 2. Notas de Cr�dito
                    sqlMetodos sql = new sqlMetodos();
                    string qNC = "select sec, idMovimiento, idServicio, idCliente, tipoFacturacion, " +
                        "serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base," +
                        " valorIva, numDocumento,numfactura,serieFac from gtNotasCredito where " +
                        "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento";
                    System.Data.DataTable dtNC = sql.EjecutarConsulta(qNC, null).Tables[0];
                    if (dtNC != null)
                    {
                        var wsNC = excel.Workbook.Worksheets.Add("Notas de Cr�dito");
                        wsNC.Cells["A1"].LoadFromDataTable(dtNC, true);
                        wsNC.Cells[wsNC.Dimension.Address].AutoFitColumns();
                    }

                    // 3. Retenciones
                    string qRet = "select sec, idMovimiento, idServicio, idCliente," +
                        "serie,numComprobRetencion, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva," +
                        "porRetIva,valorRetIva,tipoIngresoAsociado,numAutorizacion,serieFac from gtingresoRete where " +
                        "idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' order by numDocumento";
                    System.Data.DataTable dtRet = sql.EjecutarConsulta(qRet, null).Tables[0];
                    if (dtRet != null)
                    {
                        var wsRet = excel.Workbook.Worksheets.Add("Retenciones");
                        wsRet.Cells["A1"].LoadFromDataTable(dtRet, true);
                        wsRet.Cells[wsRet.Dimension.Address].AutoFitColumns();
                    }

                    string fileName = "Ingresos_" + lblIdMovimiento.Text + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";

                    Response.Clear();
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    Response.AddHeader("content-disposition", "attachment; filename=" + fileName);
                    
                    var bytes = excel.GetAsByteArray();
                    Response.BinaryWrite(bytes);
                    Response.End();
                }
            }
            catch (System.Threading.ThreadAbortException)
            {
                // Ignorar
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "err", "alert('Error al generar Excel: " + ex.Message.Replace("'", "\\'") + "');", true);
            }
        }
            protected void btnBuscarFac_Click(object sender, EventArgs e) { rdgFactura.Rebind(); }
        protected void btnLimpiarFac_Click(object sender, EventArgs e) { txtFiltroNum_Fac.Text = ""; txtFiltroRazon_Fac.Text = ""; txtFiltroConcepto_Fac.Text = ""; rdgFactura.Rebind(); }
        protected void btnBuscarNC_Click(object sender, EventArgs e) { rdgNC.Rebind(); }
        protected void btnLimpiarNC_Click(object sender, EventArgs e) { txtFiltroNum_NC.Text = ""; txtFiltroRazon_NC.Text = ""; txtFiltroConcepto_NC.Text = ""; rdgNC.Rebind(); }
        protected void btnBuscarRet_Click(object sender, EventArgs e) { rdgRet.Rebind(); }
        protected void btnLimpiarRet_Click(object sender, EventArgs e) { txtFiltroNum_Ret.Text = ""; txtFiltroRazon_Ret.Text = ""; rdgRet.Rebind(); }}
}
public class ret
{
    public string codigo;
    public string codigoRetencion;
    public string baseImponible;
    public string porcentajeRetener;
    public string valorRetenido;
    public string tipo;

    public string Codigo { get => codigo; set => codigo = value; }
    public string CodigoRetencion { get => codigoRetencion; set => codigoRetencion = value; }
    public string BaseImponible { get => baseImponible; set => baseImponible = value; }
    public string PorcentajeRetener { get => porcentajeRetener; set => porcentajeRetener = value; }
    public string ValorRetenido { get => valorRetenido; set => valorRetenido = value; }
    public string Tipo { get => tipo; set => tipo = value; 




}
}