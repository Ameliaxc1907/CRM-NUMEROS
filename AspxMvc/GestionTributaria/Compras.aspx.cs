using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.Xml;
using System.Xml.Linq;
using AspxMvc.Clases;
using AspxMvc.Datos;
using Newtonsoft.Json;
using Telerik.Web.UI;
using Telerik.Web.UI.Calendar;

namespace AspxMvc.GestionTributaria
{
	public partial class Compras : System.Web.UI.Page
	{
		private valida v = new valida();

		private string numIdent;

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
			public bool? compras { get; set; }
			public bool? notasCredCompras { get; set; }
		}

		private void AgregarItemNumericoSiNoExiste(DropDownList combo, string valor, string texto)
		{
			if (combo.Items.FindByValue(valor) != null)
			{
				return;
			}
			combo.Items.Add(new ListItem(texto, valor));
			List<ListItem> source = combo.Items.Cast<ListItem>().ToList();
			combo.Items.Clear();
			foreach (ListItem item in from a in source
				where a.Value != ""
				orderby v.validaNum(a.Value)
				select a)
			{
				combo.Items.Add(item);
			}
		}

		protected void Page_Load(object sender, EventArgs e)
		{
			if (Session["userName"] == null)
			{
				base.Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
			}
			if (base.IsPostBack)
			{
				return;
			}
			if (Session["idMovimiento"] == null || Session["idMovimiento"].ToString() == "")
			{
				Session["sinId"] = "";
				base.Response.Redirect("Inicio.aspx");
				return;
			}
			lblIdCli.Text = Session["idCliente"].ToString();
			int idCli = v.validaNumInt(lblIdCli.Text);
			int num = v.validaNumInt(Session["idServicio"].ToString());
			lblIdServicio.Text = Session["idServicio"].ToString();
			lblIdMovimiento.Text = Session["idMovimiento"].ToString();
			using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
			{
				int idMovi = v.validaNumInt(lblIdMovimiento.Text);
				db.GTINICIAL.AsNoTracking().Where(a => a.sec == idMovi).Select(a => a.sec).Single();

				List<TarifaCatalogo> tarifas = db.PORCENTAJEIVA.AsNoTracking()
					.Where(a => a.estadoTributario == "A")
					.OrderBy(a => a.Valor)
					.Select(a => new TarifaCatalogo { descripcion = a.descripcion, valor = a.Valor })
					.ToList();
				List<ActividadCatalogo> actividades = db.GTACTIVIDADESPARAM.AsNoTracking()
					.Where(a => a.tipo == "C" || a.tipo == "T" || a.tipo == "I")
					.OrderBy(a => a.descripcion)
					.Select(a => new ActividadCatalogo { idActividad = a.idActividad, descripcion = a.descripcion })
					.ToList();
				List<CasillaCatalogo> casillas = db.GTCASILLAS.AsNoTracking()
					.OrderBy(a => a.idCasilla)
					.Select(a => new CasillaCatalogo
					{
						idCasilla = a.idCasilla,
						descripcion = a.descripcion,
						compras = a.compras,
						notasCredCompras = a.notasCredCompras
					})
					.ToList();

				descripcionesCasillas = casillas
					.Where(a => !string.IsNullOrEmpty(a.idCasilla))
					.GroupBy(a => a.idCasilla)
					.ToDictionary(a => a.Key, a => a.Select(b => b.descripcion).FirstOrDefault() ?? "");

				cargaTarifa(tarifas);
				cargaCasillas(casillas);
				cargaTipoFac(actividades);
				cargaCliente(db, idCli);
				cargaTarifaNC(tarifas);
				cargaCasillasNC(casillas);
			}
			focos();
			focoNC();
			ConfigArchivos();
			cargaInformacion();
			cargaInformacionNC();
		}

		private void focos()
		{
			ddlTipoFac.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtSerie.ClientID + "').focus();return false;}} else {return true}; ");
			txtSerie.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtNumFac.ClientID + "').focus();return false;}} else {return true}; ");
			txtNumFac.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ((Control)(object)txtFechaEmi0).ClientID + "').focus();return false;}} else {return true}; ");
			((WebControl)(object)txtFechaEmi0).Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtRuc.ClientID + "').focus();return false;}} else {return true}; ");
			txtRuc.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtRazonSocial.ClientID + "').focus();return false;}} else {return true}; ");
			txtRazonSocial.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtConcepto.ClientID + "').focus();return false;}} else {return true}; ");
			txtConcepto.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ddlCasilla.ClientID + "').focus();return false;}} else {return true}; ");
			lstConcepto.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ddlCasilla.ClientID + "').focus();return false;}} else {return true}; ");
			ddlCasilla.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ddlTarifa.ClientID + "').focus();return false;}} else {return true}; ");
			ddlTarifa.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtBase.ClientID + "').focus();return false;}} else {return true}; ");
			txtBase.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtIva.ClientID + "').focus();return false;}} else {return true}; ");
			txtIva.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + btnGrabarFac.ClientID + "').focus();return false;}} else {return true}; ");
		}

		private void focoNC()
		{
			txtSerieNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtNumFacNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtNumFacNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ((Control)(object)txtFechaNC).ClientID + "').focus();return false;}} else {return true}; ");
			((WebControl)(object)txtFechaNC).Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtNumIdenNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtNumIdenNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtRazonNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtRazonNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtConceptoNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtConceptoNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtSerieFacNC.ClientID + "').focus();return false;}} else {return true}; ");
			lstConcepto.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtSerieFacNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtSerieFacNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtNumFacNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtNumFacNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ddlCasillaNC.ClientID + "').focus();return false;}} else {return true}; ");
			ddlCasillaNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + ddlTarifaNC.ClientID + "').focus();return false;}} else {return true}; ");
			ddlTarifaNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtBaseNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtBaseNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + txtIvaNC.ClientID + "').focus();return false;}} else {return true}; ");
			txtIvaNC.Attributes.Add("onkeydown", "if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {document.getElementById('" + btnGranaNC.ClientID + "').focus();return false;}} else {return true}; ");
		}

		private void ConfigArchivos()
		{
			string[] array = new string[1] { "/GestionTributaria/archivosXml/" + Session["userName"].ToString() };
			string path = base.Server.MapPath("archivosXml/" + Session["userName"].ToString());
			if (!Directory.Exists(path))
			{
				Directory.CreateDirectory(path);
			}
			RadFileExplorer1.InitialPath = Page.ResolveUrl("/GestionTributaria/archivosXml/" + Session["userName"].ToString());
			RadFileExplorer1.Configuration.ViewPaths = array;
			RadFileExplorer1.Configuration.UploadPaths = array;
			RadFileExplorer1.Configuration.DeletePaths = array;
			RadFileExplorer1.AllowPaging = true;
			RadFileExplorer2.InitialPath = Page.ResolveUrl("/GestionTributaria/archivosXml/" + Session["userName"].ToString());
			RadFileExplorer2.Configuration.ViewPaths = array;
			RadFileExplorer2.Configuration.UploadPaths = array;
			RadFileExplorer2.Configuration.DeletePaths = array;
			RadFileExplorer2.AllowPaging = true;
		}

		private void cargaCliente(DB_9AE444_facturacionAvEntities db, int idCli)
		{
			lblNombre.Text = db.CLIENTES.AsNoTracking()
				.Where(a => a.codCliente == idCli)
				.Select(a => a.nombreRazonSocial)
				.Single();
		}

		private void cargaTipoFac(IEnumerable<ActividadCatalogo> actividades)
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

		private void cargaTarifa(IEnumerable<TarifaCatalogo> tarifas)
		{
			ddlTarifa.DataTextField = "descripcion";
			ddlTarifa.DataValueField = "valor";
			ddlTarifa.DataSource = tarifas;
			ddlTarifa.DataBind();
			AgregarItemNumericoSiNoExiste(ddlTarifa, "5", "5%");
			AgregarItemNumericoSiNoExiste(ddlTarifa, "8", "8%");
		}

		private void cargaCasillas(IEnumerable<CasillaCatalogo> casillas)
		{
			ddlCasilla.DataTextField = "idCasilla";
			ddlCasilla.DataValueField = "idCasilla";
			ddlCasilla.DataSource = casillas.Where(a => a.compras == true).OrderBy(a => a.idCasilla);
			ddlCasilla.DataBind();
			AgregarItemNumericoSiNoExiste(ddlCasilla, "530", "530");
			ddlCasilla.Items.Insert(0, "Seleccione casilla");
			if (ddlCasilla.SelectedIndex != 0)
			{
				lblCasilla.Text = obtenerDescripcionCasilla(ddlCasilla.SelectedValue);
			}
			else
			{
				lblCasilla.Text = "";
			}
		}

		protected void btnGrabarFac_Click(object sender, ImageClickEventArgs e)
		{
			if (v.validaNumInt(lblIdIngreso.Text) == 0 && validaSerieFactura() == 1)
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Factura ya fue registrada');", addScriptTags: true);
				return;
			}
			if (txtSerie.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie');", addScriptTags: true);
				return;
			}
			if (txtNumFac.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº factura');", addScriptTags: true);
				return;
			}
			if (!txtFechaEmi0.SelectedDate.HasValue)
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisión');", addScriptTags: true);
				return;
			}
			if (txtRuc.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº de identificación');", addScriptTags: true);
				return;
			}
			grabarRegistro("registro");
			ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", addScriptTags: true);
			cargaInformacion();
			limpiar();
			lblErrores.Text = "";
			lblErroresNC.Text = "";
		}

		private void cargaInformacion()
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			string text = "order by numDocumento";
			if (chkOrdenarRuc.Checked && chkOrdenarFecha.Checked)
			{
				text = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue + ", fechaEmision " + ddlDirFecha.SelectedValue;
			}
			else if (chkOrdenarRuc.Checked)
			{
				text = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue;
			}
			else if (chkOrdenarFecha.Checked)
			{
				text = "order by fechaEmision " + ddlDirFecha.SelectedValue;
			}
			DataTable dataSource = sqlMetodos2.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion,serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva,ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento,identificacionComprador from GTCOMPRAS where idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' " + text, null).Tables[0];
			((BaseDataBoundControl)(object)rdgFactura).DataSource = dataSource;
			((Control)(object)rdgFactura).DataBind();
			
		}

		private void revisaFaltantes()
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			DataTable dataSource = sqlMetodos2.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion,serie, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva,ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento from GTCOMPRAS where idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
			((BaseDataBoundControl)(object)rdgFactura).DataSource = dataSource;
			((Control)(object)rdgFactura).DataBind();
			for (int i = 0; i < ((GridItemCollection)rdgFactura.Items).Count; i++)
			{
				int num = v.validaNumInt(((GridEditableItem)rdgFactura.Items[i])["numDocumento"].Text);
				Label label = (Label)((Control)(object)rdgFactura.Items[i]).FindControl("txtSerieGrid");
				if (i >= ((GridItemCollection)rdgFactura.Items).Count - 1)
				{
					continue;
				}
				int num2 = v.validaNumInt(((GridEditableItem)rdgFactura.Items[i + 1])["numDocumento"].Text) - num;
				if (num2 <= 1)
				{
					continue;
				}
				for (int j = num + 1; j <= num + num2 - 1; j++)
				{
					DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
					try
					{
						GTCOMPRAS gTCOMPRAS = new GTCOMPRAS();
						gTCOMPRAS.numDocumento = j;
						gTCOMPRAS.numFactura = numFac(j.ToString());
						gTCOMPRAS.serie = label.Text;
						gTCOMPRAS.concepto = "Sin registros";
						gTCOMPRAS.estado = true;
						gTCOMPRAS.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
						gTCOMPRAS.idCliente = v.validaNumInt(lblIdCli.Text);
						gTCOMPRAS.idServicio = v.validaNumInt(lblIdServicio.Text);
						gTCOMPRAS.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
						gTCOMPRAS.anulados = false;
						gTCOMPRAS.tipo = "IVA";
						dB_9AE444_facturacionAvEntities.GTCOMPRAS.Add(gTCOMPRAS);
						((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
					}
					finally
					{
						((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
					}
				}
			}
		}

		public string numFac(string numFac)
		{
			int length = numFac.Length;
			if (numFac.Length < 9)
			{
				for (int i = 0; i < 9 - length; i++)
				{
					numFac = "0" + numFac;
				}
			}
			return numFac;
		}

		public int validaSerieFactura()
		{
			GTCOMPRAS gTCOMPRAS = new GTCOMPRAS();
			string numFac = txtNumFac.Text;
			int length = numFac.Length;
			if (numFac.Length < 9)
			{
				for (int i = 0; i < 9 - length; i++)
				{
					numFac = "0" + numFac;
				}
			}
			try
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					string ruc = txtRuc.Text;
					string serie = txtSerie.Text;
					int tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
					gTCOMPRAS = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Single((GTCOMPRAS a) => a.numFactura == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == (int?)tarifa && a.estado == (bool?)true);
					return 1;
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
			}
			catch (Exception)
			{
				return 0;
			}
		}

		private void grabarRegistro(string tipo)
		{
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				int num = v.validaNumInt(Session["idServicio"].ToString());
				int value = v.validaNumInt(lblIdMovimiento.Text);
				GTCOMPRAS gTCOMPRAS = new GTCOMPRAS();
				bool flag = false;
				string text = txtSerie.Text;
				string numFactura = numFac(txtNumFac.Text);
				string text2 = txtRuc.Text;
				int num2 = v.validaNumInt(ddlTarifa.SelectedValue);
				int idIngreso = v.validaNumInt(lblIdIngreso.Text);
				try
				{
					gTCOMPRAS = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Single((GTCOMPRAS a) => a.sec == idIngreso);
					if (tipo == "xml")
					{
						flag = true;
					}
				}
				catch
				{
					flag = true;
				}
				if (tipo != "xml")
				{
					if (ddlCasilla.SelectedIndex != 0)
					{
						gTCOMPRAS.casilla = ddlCasilla.SelectedValue;
					}
					else
					{
						gTCOMPRAS.casilla = "";
					}
					if (ddlTipoFac.SelectedIndex != 0)
					{
						gTCOMPRAS.tipoFacturacion = v.validaNumInt(ddlTipoFac.SelectedValue);
					}
				}
				gTCOMPRAS.concepto = txtConcepto.Text;
				gTCOMPRAS.@base = v.validaNum(txtBase.Text);
				gTCOMPRAS.fechaEmision = txtFechaEmi0.SelectedDate;
				gTCOMPRAS.idCliente = v.validaNumInt(lblIdCli.Text);
				gTCOMPRAS.numFactura = numFactura;
				gTCOMPRAS.ruc = txtRuc.Text;
				gTCOMPRAS.tarifa = v.validaNumInt(ddlTarifa.SelectedValue);
				gTCOMPRAS.valorAlIva = v.validaNum(txtIva.Text);
				gTCOMPRAS.idMovimiento = value;
				gTCOMPRAS.razonSocial = txtRazonSocial.Text;
				gTCOMPRAS.idServicio = v.validaNumInt(lblIdServicio.Text);
				gTCOMPRAS.serie = txtSerie.Text;
				gTCOMPRAS.numDocumento = v.validaNumInt(txtNumFac.Text);
				gTCOMPRAS.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
				gTCOMPRAS.identificacionComprador = numIdent;
				if (flag)
				{
					gTCOMPRAS.tipo = "IVA";
					gTCOMPRAS.estado = true;
					dB_9AE444_facturacionAvEntities.GTCOMPRAS.Add(gTCOMPRAS);
				}
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
				lblIdIngreso.Text = gTCOMPRAS.sec.ToString();
				for (int num3 = 0; num3 < lstConcepto.Items.Count; num3++)
				{
					GTCOMPRASDETALLE gTCOMPRASDETALLE = new GTCOMPRASDETALLE();
					gTCOMPRASDETALLE.detalle = lstConcepto.Items[num3].Value;
					gTCOMPRASDETALLE.idFactura = gTCOMPRAS.sec;
					dB_9AE444_facturacionAvEntities.GTCOMPRASDETALLE.Add(gTCOMPRASDETALLE);
				}
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
				try { ContabilidadTributariaService.ContabilizarFacturaCompra(gTCOMPRAS.sec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
		}

		protected void ImageButton5_Click(object sender, ImageClickEventArgs e)
		{
			lblErrores.Text = "";
			lblErroresNC.Text = "";
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			sqlMetodos2.eliminarArchivos(base.Server.MapPath("archivosXml/" + Session["userName"].ToString()));
			string script = "function f(){$find(\"" + ((Control)(object)RadWindow1).ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
			ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, addScriptTags: true);
		}

		protected void btnEjecutar_Click(object sender, EventArgs e)
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(base.Server.MapPath("archivosXml\\" + Session["userName"].ToString()));
			FileInfo[] files = directoryInfo.GetFiles();
			foreach (FileInfo fileInfo in files)
			{
				cargaArchivos(fileInfo.FullName);
			}
			string path = base.Server.MapPath("archivosXml/" + Session["userName"].ToString());
			DirectoryInfo directoryInfo2 = new DirectoryInfo(path);
			foreach (FileInfo item in directoryInfo2.EnumerateFiles())
			{
				item.Delete();
			}
			cargaInformacion();
			limpiar();
		}

		public void cargaArchivos(string path)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			List<DetalleFacturaCompraObj> list = new List<DetalleFacturaCompraObj>();
			List<DetalleFacturaCompraObj> list2 = new List<DetalleFacturaCompraObj>();
			XmlDocument xmlDocument = new XmlDocument();
			try
			{
				xmlDocument.Load(path);
			}
			catch
			{
			}
			try
			{
				list = cargarObjeto(xmlDocument, path);
			}
			catch (Exception ex)
			{
				string message = ex.Message;
			}
		}

		public List<DetalleFacturaCompraObj> cargarObjeto(XmlDocument d, string nombreArchivo)
		{
			CultureInfo cultureInfo = new CultureInfo("en-US", useUserOverride: false);
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			List<DetalleFacturaCompraObj> list = new List<DetalleFacturaCompraObj>();
			try
			{
				XmlDocument xmlDocument = new XmlDocument();
				try
				{
					XmlNodeList elementsByTagName = d.GetElementsByTagName("comprobante");
					string innerText = elementsByTagName.Item(0).InnerText;
					if (!innerText.Contains("factura"))
					{
						lblErrores.Text += "Xml no corresponde a una factura.<br>";
						return null;
					}
					xmlDocument.LoadXml(innerText);
				}
				catch
				{
					cargarObjetoFormato2(d, nombreArchivo);
					return null;
				}
				XmlNodeList elementsByTagName2 = d.GetElementsByTagName("numeroAutorizacion");
				XmlNode xmlNode = xmlDocument.SelectSingleNode("//ruc");
				txtRuc.Text = xmlNode.InnerText;
				XmlNode xmlNode2 = xmlDocument.SelectSingleNode("//razonSocial");
				txtRazonSocial.Text = base.Server.HtmlDecode(xmlNode2.InnerXml);
				try
				{
					XmlNode xmlNode3 = xmlDocument.SelectSingleNode("//nombreComercial");
					string innerText2 = xmlNode3.InnerText;
				}
				catch
				{
					string innerText2 = "-";
				}
				XmlNode xmlNode4 = xmlDocument.SelectSingleNode("//fechaEmision");
				string text = "";
				try
				{
					XmlNode xmlNode5 = xmlDocument.SelectSingleNode("//codDoc");
					text = xmlNode5.InnerXml;
				}
				catch
				{
				}
				try
				{
					string[] array = xmlNode4.InnerText.Split('/');
					DateTime value = new DateTime(v.validaNumInt(array[2]), v.validaNumInt(array[1]), v.validaNumInt(array[0]));
					txtFechaEmi0.SelectedDate = Convert.ToDateTime(value);
				}
				catch
				{
				}
				XmlNode xmlNode6 = xmlDocument.SelectSingleNode("//estab");
				XmlNode xmlNode7 = xmlDocument.SelectSingleNode("//ptoEmi");
				txtSerie.Text = xmlNode6.InnerXml + xmlNode7.InnerXml;
				XmlNode xmlNode8 = xmlDocument.SelectSingleNode("//dirMatriz");
				string innerText3 = xmlNode8.InnerText;
				XmlNode xmlNode9 = xmlDocument.SelectSingleNode("//secuencial");
				txtNumFac.Text = xmlNode9.InnerText;
				XmlNode xmlNode10 = xmlDocument.SelectSingleNode("//identificacionComprador");
				numIdent = xmlNode10.InnerText;
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					string ruc = txtRuc.Text;
					int idCli = v.validaNumInt(lblIdCli.Text);
					string numeroIdentificacion = ((IQueryable<CLIENTES>)dB_9AE444_facturacionAvEntities.CLIENTES).Single((CLIENTES a) => a.codCliente == idCli).numeroIdentificacion;
					if (numeroIdentificacion.Substring(0, 10) != numIdent.Substring(0, 10))
					{
						Label label = lblErrores;
						label.Text = label.Text + "Factura Nº " + txtSerie.Text + txtNumFac.Text + " emitida por " + txtRazonSocial.Text + "  no pertenece al ruc del cliente asignado en el sistema, por lo tanto no se registró.<br>";
						return null;
					}
					string serie = txtSerie.Text;
					string numFac = txtNumFac.Text;
					IQueryable<GTCOMPRAS> source = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Where((GTCOMPRAS a) => a.serie == serie && a.numFactura == numFac && a.ruc == ruc && a.estado == (bool?)true);
					if (source.ToList().Count > 0)
					{
						Label label = lblErrores;
						label.Text = label.Text + "Factura Nº " + txtSerie.Text + txtNumFac.Text + " emitida por " + txtRazonSocial.Text + " ya se encuantra registrada.<br>";
						return null;
					}
				}
				catch
				{
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				XmlNode xmlNode11 = xmlDocument.SelectSingleNode("//totalSinImpuestos");
				XmlNode xmlNode12 = xmlDocument.SelectSingleNode("//totalDescuento");
				XmlNode xmlNode13 = xmlDocument.SelectSingleNode("//valor");
				XmlNode xmlNode14 = xmlDocument.SelectSingleNode("//importeTotal");
				XmlNode xmlNode15 = xmlDocument.SelectSingleNode("//detalles");
				decimal num = 0m;
				XmlNode xmlNode16 = xmlDocument.SelectSingleNode("//totalConImpuestos");
				decimal num2 = 0m;
				int num3 = 0;
				foreach (XmlNode childNode in xmlNode15.ChildNodes)
				{
					DetalleFacturaCompraObj detalleFacturaCompraObj = new DetalleFacturaCompraObj();
					detalleFacturaCompraObj.Codigoprincipal = childNode["codigoPrincipal"].InnerText;
					detalleFacturaCompraObj.Descripcion = base.Server.HtmlDecode(childNode["descripcion"].InnerText);
					detalleFacturaCompraObj.Cantidad = childNode["cantidad"].InnerText;
					detalleFacturaCompraObj.PrecioUnitario = childNode["precioUnitario"].InnerText;
					detalleFacturaCompraObj.Descuento = childNode["descuento"].InnerText;
					detalleFacturaCompraObj.PrecioTotalSinImpuesto = childNode["precioTotalSinImpuesto"].InnerText;
					detalleFacturaCompraObj.BaseImponible = childNode["impuestos"]["impuesto"]["baseImponible"].InnerText;
					detalleFacturaCompraObj.Valor = childNode["impuestos"]["impuesto"]["valor"].InnerText;
					detalleFacturaCompraObj.Tarifa = childNode["impuestos"]["impuesto"]["tarifa"].InnerText;
					list.Add(detalleFacturaCompraObj);
					if (num3 == 0)
					{
						txtConcepto.Text = detalleFacturaCompraObj.Descripcion;
					}
					num3++;
				}
				lstConcepto.DataTextField = "Descripcion";
				lstConcepto.DataValueField = "Descripcion";
				lstConcepto.DataSource = list;
				lstConcepto.DataBind();
				foreach (XmlNode childNode2 in xmlNode16.ChildNodes)
				{
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2" || childNode2["codigoPorcentaje"].InnerText.ToString() == "4" || childNode2["codigoPorcentaje"].InnerText.ToString() == "5" || childNode2["codigoPorcentaje"].InnerText.ToString() == "8" || childNode2["codigoPorcentaje"].InnerText.ToString() == "3610" || childNode2["codigoPorcentaje"].InnerText.ToString() == "10")
					{
						num = v.validaNum(childNode2["valor"].InnerText.ToString());
						num2 = v.validaNum(childNode2["baseImponible"].InnerText.ToString());
						txtBase.Text = num2.ToString();
						txtIva.Text = num.ToString();
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2")
						{
							ddlTarifa.SelectedValue = "12";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "4")
						{
							ddlTarifa.SelectedValue = "15";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "5")
						{
							ddlTarifa.SelectedValue = "5";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "8")
						{
							ddlTarifa.SelectedValue = "8";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "3610")
						{
							ddlTarifa.SelectedValue = "20";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "10")
						{
							ddlTarifa.SelectedValue = "13";
						}
						grabarRegistro("xml");
					}
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "0")
					{
						txtIva.Text = "0";
						ddlTarifa.SelectedValue = "0";
						txtBase.Text = childNode2["baseImponible"].InnerText.ToString();
						grabarRegistro("xml");
					}
				}
				limpiar();
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
			}
			return list;
		}

		public List<DetalleFacturaCompraObj> cargarObjetoFormato2(XmlDocument d, string nombreArchivo)
		{
			CultureInfo cultureInfo = new CultureInfo("en-US", useUserOverride: false);
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			List<DetalleFacturaCompraObj> list = new List<DetalleFacturaCompraObj>();
			XDocument xDocument = d.ToXDocument();
			try
			{
				XmlDocument xmlDocument = new XmlDocument();
				try
				{
					if (!xDocument.ToString().Contains("factura"))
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
				string text = (from item in xDocument.Descendants("numeroAutorizacion")
					select item.Value).FirstOrDefault();
				txtRuc.Text = (from item in xDocument.Descendants("ruc")
					select item.Value).FirstOrDefault();
				txtRazonSocial.Text = (from item in xDocument.Descendants("razonSocial")
					select item.Value).FirstOrDefault();
				string text2 = (from item in xDocument.Descendants("fechaEmision")
					select item.Value).FirstOrDefault();
				string text3 = "";
				try
				{
					XmlNode xmlNode = xmlDocument.SelectSingleNode("//codDoc");
					text3 = xmlNode.InnerXml;
				}
				catch
				{
				}
				try
				{
					string[] array = text2.Split('/');
					DateTime value = new DateTime(v.validaNumInt(array[2]), v.validaNumInt(array[1]), v.validaNumInt(array[0]));
					txtFechaEmi0.SelectedDate = Convert.ToDateTime(value);
				}
				catch
				{
				}
				string text4 = (from item in xDocument.Descendants("estab")
					select item.Value).FirstOrDefault();
				string text5 = (from item in xDocument.Descendants("ptoEmi")
					select item.Value).FirstOrDefault();
				txtSerie.Text = text4 + text5;
				string text6 = (from item in xDocument.Descendants("dirMatriz")
					select item.Value).FirstOrDefault();
				string text7 = text6;
				string text8 = (from item in xDocument.Descendants("secuencial")
					select item.Value).FirstOrDefault();
				txtNumFac.Text = text8;
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					string text9 = (from item in xDocument.Descendants("identificacionComprador")
						select item.Value).FirstOrDefault();
					numIdent = text9;
					int idCli = v.validaNumInt(lblIdCli.Text);
					string numeroIdentificacion = ((IQueryable<CLIENTES>)dB_9AE444_facturacionAvEntities.CLIENTES).Single((CLIENTES a) => a.codCliente == idCli).numeroIdentificacion;
					if (numeroIdentificacion.Substring(0, 10) != text9.Substring(0, 10))
					{
						Label label = lblErrores;
						label.Text = label.Text + "Factura Nº " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
						return null;
					}
					string serie = txtSerie.Text;
					string numFac = txtNumFac.Text;
					string ruc = txtRuc.Text;

                    IQueryable<GTCOMPRAS> source = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Where((GTCOMPRAS a) => a.serie == serie && a.numFactura == numFac && a.ruc == ruc && a.estado == (bool?)true);
					if (source.ToList().Count > 0)
					{
						Label label = lblErrores;
						label.Text = label.Text + "Factura Nº " + txtSerie.Text + txtNumFac.Text + " del cliente " + txtRazonSocial.Text + " ya se encuentra registrada.<br>";
						return null;
					}
				}
				catch
				{
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				//string text10 = (from item in xDocument.Descendants("identificacionComprador")
				//	select item.Value).FirstOrDefault();
				string text11 = (from item in xDocument.Descendants("totalSinImpuestos")
					select item.Value).FirstOrDefault();
				string text12 = (from item in xDocument.Descendants("totalDescuento")
					select item.Value).FirstOrDefault();
				string text13 = (from item in xDocument.Descendants("valor")
					select item.Value).FirstOrDefault();
				string text14 = (from item in xDocument.Descendants("importeTotal")
					select item.Value).FirstOrDefault();
				decimal num = 0m;
				decimal num2 = 0m;
				int num3 = 0;
				XmlNode xmlNode2 = d.SelectSingleNode("//detalles");
				string text15 = "";
				foreach (XmlNode childNode in xmlNode2.ChildNodes)
				{
					DetalleFacturaCompraObj detalleFacturaCompraObj = new DetalleFacturaCompraObj();
					detalleFacturaCompraObj.Codigoprincipal = childNode["codigoPrincipal"].InnerText;
					detalleFacturaCompraObj.Descripcion = base.Server.HtmlDecode(childNode["descripcion"].InnerText);
					detalleFacturaCompraObj.Cantidad = childNode["cantidad"].InnerText;
					detalleFacturaCompraObj.PrecioUnitario = childNode["precioUnitario"].InnerText;
					detalleFacturaCompraObj.Descuento = childNode["descuento"].InnerText;
					detalleFacturaCompraObj.PrecioTotalSinImpuesto = childNode["precioTotalSinImpuesto"].InnerText;
					detalleFacturaCompraObj.BaseImponible = childNode["impuestos"]["impuesto"]["baseImponible"].InnerText;
					detalleFacturaCompraObj.Valor = childNode["impuestos"]["impuesto"]["valor"].InnerText;
					detalleFacturaCompraObj.Tarifa = childNode["impuestos"]["impuesto"]["tarifa"].InnerText;
					list.Add(detalleFacturaCompraObj);
					if (num3 == 0)
					{
						txtConcepto.Text = detalleFacturaCompraObj.Descripcion;
					}
					num3++;
				}
				lstConcepto.DataTextField = "Descripcion";
				lstConcepto.DataValueField = "Descripcion";
				lstConcepto.DataSource = list;
				lstConcepto.DataBind();
				XmlNode xmlNode4 = d.SelectSingleNode("//totalConImpuestos");
				foreach (XmlNode childNode2 in xmlNode4.ChildNodes)
				{
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2" || childNode2["codigoPorcentaje"].InnerText.ToString() == "4" || childNode2["codigoPorcentaje"].InnerText.ToString() == "5" || childNode2["codigoPorcentaje"].InnerText.ToString() == "8")
					{
						num = v.validaNum(childNode2["valor"].InnerText.ToString());
						num2 = v.validaNum(childNode2["baseImponible"].InnerText.ToString());
						txtBase.Text = num2.ToString();
						txtIva.Text = num.ToString();
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2")
						{
							ddlTarifa.SelectedValue = "12";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "4")
						{
							ddlTarifa.SelectedValue = "15";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "5")
						{
							ddlTarifa.SelectedValue = "5";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "8")
						{
							ddlTarifa.SelectedValue = "8";
						}
						grabarRegistro("xml");
					}
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "0")
					{
						txtIva.Text = "0";
						ddlTarifa.SelectedValue = "0";
						txtBase.Text = childNode2["baseImponible"].InnerText.ToString();
						grabarRegistro("xml");
					}
				}
				limpiar();
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
			}
			return list;
		}

		private void limpiar()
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
			lblValidaFecha.Text = "";
			lblCasilla.Text = "";
			lblCasillaNC.Text = "";
		}

		protected void ddlTipoFacturacionGrid_SelectedIndexChanged(object sender, EventArgs e)
		{
			DropDownList dropDownList = (DropDownList)sender;
			Control parent = (sender as DropDownList).Parent.Parent;
			GridDataItem val = (GridDataItem)(object)((parent is GridDataItem) ? parent : null);
			int rowIndex = ((GridItem)val).RowIndex;
			int itemIndex = ((GridItem)val).ItemIndex;
			int id = v.validaNumInt(((GridEditableItem)rdgFactura.Items[itemIndex]).GetDataKeyValue("sec").ToString());
			DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlcasillaGrid") ?? (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlcasillaGridEdit");
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				int value = v.validaNumInt(dropDownList.SelectedValue);
				GTCOMPRAS gTCOMPRAS = new GTCOMPRAS();
				gTCOMPRAS = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Single((GTCOMPRAS a) => a.sec == id);
				gTCOMPRAS.tipoFacturacion = value;
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)
			{
				((WebControl)(object)rdgFactura.Items[itemIndex]).BackColor = Color.White;
			}
		}

		protected void ddlcasillaGrid_SelectedIndexChanged(object sender, EventArgs e)
		{
			DropDownList dropDownList = (DropDownList)sender;
			Control parent = (sender as DropDownList).Parent.Parent;
			GridDataItem val = (GridDataItem)(object)((parent is GridDataItem) ? parent : null);
			int rowIndex = ((GridItem)val).RowIndex;
			int itemIndex = ((GridItem)val).ItemIndex;
			int id = v.validaNumInt(((GridEditableItem)rdgFactura.Items[itemIndex]).GetDataKeyValue("sec").ToString());
			DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlTipoFacturacionGrid") ?? (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlTipoFacturacionGridEdit");
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				Label label = (Label)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("lblCasillaGrid") ?? (Label)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("lblCasillaGridEdit");
				string idCasilla = dropDownList.SelectedValue;
				try
				{
					if (label != null) label.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;
				}
				catch
				{
					if (label != null) label.Text = "";
				}
				GTCOMPRAS gTCOMPRAS = new GTCOMPRAS();
				gTCOMPRAS = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Single((GTCOMPRAS a) => a.sec == id);
				if (dropDownList.SelectedIndex != 0)
				{
					gTCOMPRAS.casilla = idCasilla;
				}
				else
				{
					gTCOMPRAS.casilla = "";
				}
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			if (dropDownList.SelectedIndex != 0 && dropDownList2.SelectedIndex != 0)
			{
				((WebControl)(object)rdgFactura.Items[itemIndex]).BackColor = Color.White;
			}
		}

		protected void rdgFactura_ItemCommand(object sender, GridCommandEventArgs e)
		{
			if (((CommandEventArgs)(object)e).CommandName == "Sort")
			{
				return;
			}
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			GridItem item = e.Item;
			GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);
			if (val == null) return;
			lblIdIngreso.Text = ((GridEditableItem)val).GetDataKeyValue("sec").ToString();
			int idSec = v.validaNumInt(lblIdIngreso.Text);
			if (((CommandEventArgs)(object)e).CommandName == "concepto")
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					lstConceptoAct.DataValueField = "detalle";
					lstConceptoAct.DataTextField = "detalle";
					lstConceptoAct.DataSource = from b in ((IQueryable<GTCOMPRASDETALLE>)dB_9AE444_facturacionAvEntities.GTCOMPRASDETALLE).Where((GTCOMPRASDETALLE a) => a.idFactura == (int?)idSec).ToList()
						orderby b.detalle
						select b;
					lstConceptoAct.DataBind();
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				string script = "function f(){$find(\"" + ((Control)(object)RadWindow2).ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
				ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, addScriptTags: true);
			}
			if (((CommandEventArgs)(object)e).CommandName == "Eliminar")
			{
				sqlMetodos2.EjecutarConsulta("update GTCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec, null);
				cargaInformacion();
			}
			if (((CommandEventArgs)(object)e).CommandName == "Editar")
			{
				ddlTipoFac.SelectedValue = ((DropDownList)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("ddlTipoFacturacionGrid")).SelectedValue;
				try
				{
					ddlCasilla.SelectedValue = ((DropDownList)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("ddlcasillaGrid")).SelectedValue;
					lblCasilla.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("lblCasillaGrid")).Text);
				}
				catch
				{
				}
				ddlTarifa.SelectedValue = ((GridEditableItem)val)["tarifa"].Text;
				txtSerie.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtSerieGrid")).Text);
				txtNumFac.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtnumFacturaGrid")).Text);
				try
				{
					txtFechaEmi0.SelectedDate = Convert.ToDateTime(((GridEditableItem)val)["fechaEmision"].Text);
				}
				catch
				{
				}
				txtRuc.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtRucGrid")).Text);
				txtRazonSocial.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtRazonSocialGrid")).Text);
				txtConcepto.Text = base.Server.HtmlDecode(((LinkButton)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtconceptoGrid")).Text);
				txtBase.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtBaseGrid")).Text);
				txtIva.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgFactura.Items[e.Item.ItemIndex]).FindControl("txtValorAlIvaGrid")).Text);
				((WebControl)(object)rdgFactura.Items[e.Item.ItemIndex]).BackColor = Color.White;
			}
		}

		protected void lstConceptoAct_SelectedIndexChanged(object sender, EventArgs e)
		{
			txtConceptoAct.Text = lstConceptoAct.SelectedValue;
			string script = "function f(){$find(\"" + ((Control)(object)RadWindow2).ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
			ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, addScriptTags: true);
		}

		protected void btnActualizar_Click2(object sender, EventArgs e)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			int num = v.validaNumInt(lblIdIngreso.Text);
			sqlMetodos2.EjecutarConsulta("update GTCOMPRAS set concepto = '" + txtConceptoAct.Text + "' where sec = " + num, null);
			cargaInformacion();
		}

		protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
		{
			base.Response.Redirect("DeclaracionIva.aspx");
		}

		protected void RadButton1_Click(object sender, EventArgs e)
		{
			revisaFaltantes();
		}

		private void cargaTarifaNC(IEnumerable<TarifaCatalogo> tarifas)
		{
			ddlTarifaNC.DataTextField = "descripcion";
			ddlTarifaNC.DataValueField = "valor";
			ddlTarifaNC.DataSource = tarifas;
			ddlTarifaNC.DataBind();
			AgregarItemNumericoSiNoExiste(ddlTarifaNC, "5", "5%");
			AgregarItemNumericoSiNoExiste(ddlTarifaNC, "8", "8%");
		}

		private void cargaCasillasNC(IEnumerable<CasillaCatalogo> casillas)
		{
			ddlCasillaNC.DataTextField = "idCasilla";
			ddlCasillaNC.DataValueField = "idCasilla";
			ddlCasillaNC.DataSource = casillas.Where(a => a.notasCredCompras == true).OrderBy(a => a.idCasilla);
			ddlCasillaNC.DataBind();
			ddlCasillaNC.Items.Insert(0, "Seleccione casilla");
			if (ddlCasillaNC.SelectedIndex != 0)
			{
				lblCasilla.Text = obtenerDescripcionCasilla(ddlCasillaNC.SelectedValue);
			}
			else
			{
				lblCasilla.Text = "";
			}
		}

		private string obtenerDescripcionCasilla(string idCasilla)
		{
			if (string.IsNullOrEmpty(idCasilla))
			{
				return "";
			}

			if (descripcionesCasillas == null)
			{
				using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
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

		protected void ddlCasillaNC_SelectedIndexChanged(object sender, EventArgs e)
		{
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				string idCasilla = ddlCasillaNC.SelectedValue;
				lblCasillaNC.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
		}

		protected void btnGranaNC_Click(object sender, ImageClickEventArgs e)
		{
			if (v.validaNumInt(lblIdIngreso.Text) == 0 && validaSerieNC() == 1)
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Nota de Crédito ya fue registrada');", addScriptTags: true);
				return;
			}
			if (txtSerieNC.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese serie NC');", addScriptTags: true);
				return;
			}
			if (txtNumFacNC.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº NC');", addScriptTags: true);
				return;
			}
			if (!txtFechaNC.SelectedDate.HasValue)
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese fecha de emisión NC');", addScriptTags: true);
				return;
			}
			if (txtNumIdenNC.Text.Trim() == "")
			{
				ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese Nº de identificación NC');", addScriptTags: true);
				return;
			}
			grabarRegistroNC("registro");
			ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registro exitoso');", addScriptTags: true);
			cargaInformacionNC();
			limpiar();
			lblErrores.Text = "";
			lblErroresNC.Text = "";
		}

		private void validaExisteFac()
		{
			if (!(txtSerieFacNC.Text.Trim() != "") || !(txtNumFacNC.Text.Trim() != "") || !(txtNumIdenNC.Text != ""))
			{
				return;
			}
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				string serie = txtSerieFacNC.Text;
				string numFactura = numFac(txtNumFacNC.Text);
				string numIden = txtNumIdenNC.Text;
				IQueryable<GTCOMPRAS> queryable = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).Where((GTCOMPRAS gTCOMPRAS) => gTCOMPRAS.serie == serie && gTCOMPRAS.numFactura == numFactura && gTCOMPRAS.ruc == numIden);
				if (queryable.Count() > 0)
				{
					using (IEnumerator<GTCOMPRAS> enumerator = queryable.GetEnumerator())
					{
						if (enumerator.MoveNext())
						{
							GTCOMPRAS a = enumerator.Current;
							try
							{
								string casillaAsociada = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS b) => b.idCasilla == a.casilla).casillaAsociada;
								ddlCasillaNC.SelectedValue = casillaAsociada;
								txtRazonNC.Text = a.razonSocial;
								lblVerificaFac.Text = "";
								return;
							}
							catch
							{
								return;
							}
						}
						return;
					}
				}
				lblVerificaFac.Text = "<br>Factura no está registrada";
				ddlCasillaNC.SelectedIndex = 0;
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
		}

		private void cargaInformacionNC()
		{
			rdgNC.Rebind();
		}

		protected void rdgNC_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
		{
			try
			{
				sqlMetodos sqlMetodos2 = new sqlMetodos();
				DataTable dataSource = sqlMetodos2.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente,tipoFacturacion,serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorIva, numDocumento,numfactura,serieFac from GTNOTASCREDITOCOMPRAS where idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
				((BaseDataBoundControl)(object)rdgNC).DataSource = dataSource;
			}
			catch (Exception)
			{
			}
		}

		private void grabarRegistroNC(string tipo)
		{
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				int num = v.validaNumInt(Session["idServicio"].ToString());
				int value = v.validaNumInt(lblIdMovimiento.Text);
				GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = new GTNOTASCREDITOCOMPRAS();
				bool flag = false;
				string text = txtSerieNC.Text;
				string numNotaCred = numFac(txtNumNC.Text);
				string text2 = txtNumIdenNC.Text;
				int num2 = v.validaNumInt(ddlTarifaNC.SelectedValue);
				int idIngreso = v.validaNumInt(lblIdIngreso.Text);
				try
				{
					gTNOTASCREDITOCOMPRAS = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).Single((GTNOTASCREDITOCOMPRAS a) => a.sec == idIngreso);
					if (tipo == "xml")
					{
						flag = true;
					}
				}
				catch
				{
					flag = true;
				}
				if (tipo != "xml")
				{
					if (ddlCasillaNC.SelectedIndex != 0)
					{
						gTNOTASCREDITOCOMPRAS.casilla = ddlCasillaNC.SelectedValue;
					}
					else
					{
						gTNOTASCREDITOCOMPRAS.casilla = "";
					}
				}
				if (ddlTipoFac0.SelectedIndex != 0)
				{
					gTNOTASCREDITOCOMPRAS.tipoFacturacion = v.validaNumInt(ddlTipoFac0.SelectedValue);
				}
				gTNOTASCREDITOCOMPRAS.concepto = txtConceptoNC.Text;
				gTNOTASCREDITOCOMPRAS.@base = v.validaNum(txtBaseNC.Text);
				gTNOTASCREDITOCOMPRAS.fechaEmision = txtFechaNC.SelectedDate;
				gTNOTASCREDITOCOMPRAS.idCliente = v.validaNumInt(lblIdCli.Text);
				gTNOTASCREDITOCOMPRAS.numNotaCred = numNotaCred;
				gTNOTASCREDITOCOMPRAS.ruc = txtNumIdenNC.Text;
				gTNOTASCREDITOCOMPRAS.tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
				gTNOTASCREDITOCOMPRAS.valorIva = v.validaNum(txtIvaNC.Text);
				gTNOTASCREDITOCOMPRAS.idMovimiento = value;
				gTNOTASCREDITOCOMPRAS.razonSocial = txtRazonNC.Text;
				gTNOTASCREDITOCOMPRAS.idServicio = v.validaNumInt(lblIdServicio.Text);
				gTNOTASCREDITOCOMPRAS.serie = txtSerieNC.Text;
				gTNOTASCREDITOCOMPRAS.numFactura = numFac(txtNumFacNC.Text);
				gTNOTASCREDITOCOMPRAS.serieFac = txtSerieFacNC.Text;
				gTNOTASCREDITOCOMPRAS.numDocumento = v.validaNumInt(txtNumNC.Text);
				gTNOTASCREDITOCOMPRAS.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
				if (flag)
				{
					gTNOTASCREDITOCOMPRAS.estado = true;
					dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS.Add(gTNOTASCREDITOCOMPRAS);
				}
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
				
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
				try { ContabilidadTributariaService.ContabilizarNotaCreditoCompra(gTNOTASCREDITOCOMPRAS.sec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
		}

		public int validaSerieNC()
		{
			GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = new GTNOTASCREDITOCOMPRAS();
			string numFac = txtNumNC.Text;
			int length = numFac.Length;
			if (numFac.Length < 9)
			{
				for (int i = 0; i < 9 - length; i++)
				{
					numFac = "0" + numFac;
				}
			}
			try
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					string ruc = txtNumIdenNC.Text;
					string serie = txtSerieNC.Text;
					int tarifa = v.validaNumInt(ddlTarifaNC.SelectedValue);
					gTNOTASCREDITOCOMPRAS = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).Single((GTNOTASCREDITOCOMPRAS a) => a.numNotaCred == numFac && a.serie == serie && a.ruc == ruc && a.tarifa == (int?)tarifa && a.estado == (bool?)true);
					return 1;
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
			}
			catch (Exception)
			{
				return 0;
			}
		}

		protected void rdgNC_ItemCommand(object sender, GridCommandEventArgs e)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			GridItem item = e.Item;
			GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);
			if (val == null) return;
			lblIdIngreso.Text = ((GridEditableItem)val).GetDataKeyValue("sec").ToString();
			int idSec = v.validaNumInt(lblIdIngreso.Text);
			if (((CommandEventArgs)(object)e).CommandName == "concepto")
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					lstConceptoAct.DataValueField = "detalle";
					lstConceptoAct.DataTextField = "detalle";
					lstConceptoAct.DataSource = from b in ((IQueryable<GTNOTASCREDITOCOMPRASDETALLES>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRASDETALLES).Where((GTNOTASCREDITOCOMPRASDETALLES a) => a.idNC == (int?)idSec).ToList()
						orderby b.detalle
						select b;
					lstConceptoAct.DataBind();
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				string script = "function f(){$find(\"" + ((Control)(object)RadWindow2).ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
				ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, addScriptTags: true);
			}
			if (((CommandEventArgs)(object)e).CommandName == "Eliminar")
			{
				sqlMetodos2.EjecutarConsulta("update GTNOTASCREDITOCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + idSec, null);
				cargaInformacionNC();
			}
			if (((CommandEventArgs)(object)e).CommandName == "Editar")
			{
				ddlTipoFac0.SelectedValue = ((DropDownList)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("ddlTipoFacturacionGrid")).SelectedValue;
				try
				{
					ddlCasillaNC.SelectedValue = ((DropDownList)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("ddlcasillaGridNC")).SelectedValue;
					lblCasillaNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("lblCasillaGridNC")).Text);
				}
				catch
				{
				}
				try
				{
					ddlTarifaNC.SelectedValue = ((GridEditableItem)val)["tarifa"].Text;
				}
				catch
				{
				}
				txtSerieNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtSerieGridNC")).Text);
				txtNumNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtnumCredGridNC")).Text);
				txtSerieFacNC.Text = base.Server.HtmlDecode(((GridEditableItem)val)["serieFac"].Text);
				txtNumFacNC.Text = base.Server.HtmlDecode(((GridEditableItem)val)["numFactura"].Text);
				try
				{
					txtFechaNC.SelectedDate = Convert.ToDateTime(((GridEditableItem)val)["fechaEmision"].Text);
				}
				catch
				{
				}
				txtNumIdenNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtRucGridNC")).Text);
				txtRazonNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtRazonSocialGridNC")).Text);
				txtConceptoNC.Text = base.Server.HtmlDecode(((LinkButton)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtconceptoGridNC")).Text);
				txtBaseNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtBaseGridNC")).Text);
				txtIvaNC.Text = base.Server.HtmlDecode(((Label)((Control)(object)rdgNC.Items[e.Item.ItemIndex]).FindControl("txtValorAlIvaGridNC")).Text);
				((WebControl)(object)rdgNC.Items[e.Item.ItemIndex]).BackColor = Color.White;
			}
		}

		protected void ddlTarifaNC_SelectedIndexChanged(object sender, EventArgs e)
		{
			calculoIvaNC();
		}

		private void calculoIvaNC()
		{
			txtIvaNC.Text = decimal.Round(v.validaNum(txtBaseNC.Text) * v.validaNum(ddlTarifaNC.SelectedValue) / 100m, 2).ToString();
		}

		protected void txtBaseNC_TextChanged(object sender, EventArgs e)
		{
			calculoIvaNC();
		}

		protected void ddlcasillaGridNC_SelectedIndexChanged(object sender, EventArgs e)
		{
			DropDownList dropDownList = (DropDownList)sender;
			Control parent = (sender as DropDownList).Parent.Parent;
			GridDataItem val = (GridDataItem)(object)((parent is GridDataItem) ? parent : null);
			int rowIndex = ((GridItem)val).RowIndex;
			int itemIndex = ((GridItem)val).ItemIndex;
			int id = v.validaNumInt(((GridEditableItem)rdgNC.Items[itemIndex]).GetDataKeyValue("sec").ToString());
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				Label label = (Label)((Control)(object)rdgNC.Items[itemIndex]).FindControl("lblCasillaGridNC") ?? (Label)((Control)(object)rdgNC.Items[itemIndex]).FindControl("lblCasillaGridEditNC");
				string idCasilla = dropDownList.SelectedValue;
				try
				{
					if (label != null) label.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;
				}
				catch
				{
					if (label != null) label.Text = "";
				}
				GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = new GTNOTASCREDITOCOMPRAS();
				gTNOTASCREDITOCOMPRAS = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).Single((GTNOTASCREDITOCOMPRAS a) => a.sec == id);
				if (dropDownList.SelectedIndex != 0)
				{
					gTNOTASCREDITOCOMPRAS.casilla = idCasilla;
				}
				else
				{
					gTNOTASCREDITOCOMPRAS.casilla = "";
				}
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			if (dropDownList.SelectedIndex != 0)
			{
				((WebControl)(object)rdgNC.Items[itemIndex]).BackColor = Color.White;
			}
			else
			{
				((WebControl)(object)rdgNC.Items[itemIndex]).BackColor = Color.LightBlue;
			}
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

		private void revisaFaltantesNC()
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			DataTable dataSource = sqlMetodos2.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente,serie,numNotaCred, numFactura, fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base,valorIva,numDocumento from gtNotasCreditoCompras where idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' order by numDocumento", null).Tables[0];
			((BaseDataBoundControl)(object)rdgNC).DataSource = dataSource;
			((Control)(object)rdgNC).DataBind();
			for (int i = 0; i < ((GridItemCollection)rdgNC.Items).Count; i++)
			{
				int num = v.validaNumInt(((GridEditableItem)rdgNC.Items[i])["numDocumento"].Text);
				Label label = (Label)((Control)(object)rdgNC.Items[i]).FindControl("txtSerieGrid");
				if (i >= ((GridItemCollection)rdgNC.Items).Count - 1)
				{
					continue;
				}
				int num2 = v.validaNumInt(((GridEditableItem)rdgNC.Items[i + 1])["numDocumento"].Text) - num;
				if (num2 <= 1)
				{
					continue;
				}
				for (int j = num + 1; j <= num + num2 - 1; j++)
				{
					DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
					try
					{
						GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = new GTNOTASCREDITOCOMPRAS();
						gTNOTASCREDITOCOMPRAS.numDocumento = j;
						gTNOTASCREDITOCOMPRAS.numFactura = numFac(j.ToString());
						gTNOTASCREDITOCOMPRAS.serie = label.Text;
						gTNOTASCREDITOCOMPRAS.concepto = "Sin registros";
						gTNOTASCREDITOCOMPRAS.estado = true;
						gTNOTASCREDITOCOMPRAS.idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
						gTNOTASCREDITOCOMPRAS.idCliente = v.validaNumInt(lblIdCli.Text);
						gTNOTASCREDITOCOMPRAS.idServicio = v.validaNumInt(lblIdServicio.Text);
						gTNOTASCREDITOCOMPRAS.idUserIngreso = v.validaNumInt(Session["userId"].ToString());
						dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS.Add(gTNOTASCREDITOCOMPRAS);
						((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
					}
					finally
					{
						((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
					}
				}
			}
		}

		protected void txtNumIdenNC_TextChanged(object sender, EventArgs e)
		{
			validaExisteFac();
			if (!(txtRazonNC.Text.Trim() != ""))
			{
				return;
			}
			string numIden = txtNumIdenNC.Text;
			try
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					txtRazonNC.Text = ((IQueryable<GTNOTASCREDITO>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITO).Where((GTNOTASCREDITO a) => a.ruc == numIden).Last().razonSocial;
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
			}
			catch (Exception ex)
			{
				string message = ex.Message;
			}
			if (txtRazonNC.Text == "" && txtNumIdenNC.Text.Length == 13)
			{
				DatosPersonaSri datosPersonaSri = new DatosPersonaSri();
				CConsultaSri cConsultaSri = new CConsultaSri();
				datosPersonaSri = cConsultaSri.GetRucSri(txtNumIdenNC.Text);
				txtRazonNC.Text = datosPersonaSri.razonSocial;
			}
		}

		protected void ImageButton8_Click(object sender, ImageClickEventArgs e)
		{
			base.Response.Redirect("Ingresos.aspx");
		}

		protected void ddlTarifa_SelectedIndexChanged(object sender, EventArgs e)
		{
			calculoIva();
		}

		private void calculoIva()
		{
			txtIva.Text = decimal.Round(v.validaNum(txtBase.Text) * v.validaNum(ddlTarifa.SelectedValue) / 100m, 2).ToString();
		}

		protected void txtBase_TextChanged(object sender, EventArgs e)
		{
			calculoIva();
		}

		protected void ddlCasilla_SelectedIndexChanged(object sender, EventArgs e)
		{
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				string idCasilla = ddlCasilla.SelectedValue;
				lblCasilla.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;
				ddlTarifa.Focus();
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
		}

		protected void txtRuc_TextChanged(object sender, EventArgs e)
		{
			validaExisteFac();
			string numIden = txtRuc.Text;
			try
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					txtRazonSocial.Text = ((IQueryable<GTINGRESOS>)dB_9AE444_facturacionAvEntities.GTINGRESOS).Where((GTINGRESOS a) => a.ruc == numIden).Last().razonSocial;
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
			}
			catch
			{
			}
			if (txtRazonSocial.Text == "" && txtRuc.Text.Length == 13)
			{
				DatosPersonaSri datosPersonaSri = new DatosPersonaSri();
				CConsultaSri cConsultaSri = new CConsultaSri();
				datosPersonaSri = cConsultaSri.GetRucSri(txtRuc.Text);
				txtRazonSocial.Text = datosPersonaSri.razonSocial;
			}
		}

		protected void btnEjecutarNC_Click(object sender, EventArgs e)
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(base.Server.MapPath("archivosXml\\" + Session["userName"].ToString()));
			FileInfo[] files = directoryInfo.GetFiles();
			foreach (FileInfo fileInfo in files)
			{
				cargaArchivosNC(fileInfo.FullName);
			}
			string path = base.Server.MapPath("archivosXml/" + Session["userName"].ToString());
			DirectoryInfo directoryInfo2 = new DirectoryInfo(path);
			foreach (FileInfo item in directoryInfo2.EnumerateFiles())
			{
				item.Delete();
			}
			cargaInformacionNC();
			limpiar();
		}

		public void cargaArchivosNC(string path)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			List<DetalleFacturaCompraObj> list = new List<DetalleFacturaCompraObj>();
			List<DetalleFacturaCompraObj> list2 = new List<DetalleFacturaCompraObj>();
			XmlDocument xmlDocument = new XmlDocument();
			try
			{
				xmlDocument.Load(path);
			}
			catch
			{
			}
			try
			{
				list = cargarObjetoNC(xmlDocument, path);
			}
			catch (Exception ex)
			{
				string message = ex.Message;
			}
		}

		public List<DetalleFacturaCompraObj> cargarObjetoNC(XmlDocument d, string nombreArchivo)
		{
			CultureInfo cultureInfo = new CultureInfo("en-US", useUserOverride: false);
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			List<DetalleFacturaCompraObj> list = new List<DetalleFacturaCompraObj>();
			try
			{
				XmlDocument xmlDocument = new XmlDocument();
				try
				{
					XmlNodeList elementsByTagName = d.GetElementsByTagName("comprobante");
					if (elementsByTagName.Count > 0 && elementsByTagName.Item(0).InnerText.Contains("notaCredito"))
					{
						xmlDocument.LoadXml(elementsByTagName.Item(0).InnerText);
					}
					else if (d.DocumentElement != null && d.DocumentElement.Name == "notaCredito")
					{
						xmlDocument = d;
					}
					else
					{
						lblErroresNC.Text += "Xml no corresponde a una Nota de Crédito.<br>";
						return null;
					}
				}
				catch
				{
					lblErrores.Text += "Formato Incorrecto.<br>";
					return null;
				}
				XmlNodeList elementsByTagName2 = d.GetElementsByTagName("numeroAutorizacion");
				XmlNode xmlNode = xmlDocument.SelectSingleNode("//ruc");
				txtNumIdenNC.Text = xmlNode.InnerText;
				XmlNode xmlNode2 = xmlDocument.SelectSingleNode("//razonSocial");
				txtRazonNC.Text = base.Server.HtmlDecode(xmlNode2.InnerXml);
				XmlNode xmlNode3 = xmlDocument.SelectSingleNode("//fechaEmision");
				string text = "";
				try
				{
					XmlNode xmlNode4 = xmlDocument.SelectSingleNode("//codDoc");
					text = xmlNode4.InnerXml;
				}
				catch
				{
				}
				try
				{
					string[] array = xmlNode3.InnerText.Split('/');
					DateTime value = new DateTime(v.validaNumInt(array[2]), v.validaNumInt(array[1]), v.validaNumInt(array[0]));
					txtFechaNC.SelectedDate = Convert.ToDateTime(value);
				}
				catch
				{
				}
				XmlNode xmlNode5 = xmlDocument.SelectSingleNode("//estab");
				XmlNode xmlNode6 = xmlDocument.SelectSingleNode("//ptoEmi");
				txtSerieNC.Text = xmlNode5.InnerXml + xmlNode6.InnerXml;
				XmlNode xmlNode7 = xmlDocument.SelectSingleNode("//dirMatriz");
				string innerText2 = xmlNode7.InnerText;
				XmlNode xmlNode8 = xmlDocument.SelectSingleNode("//secuencial");
				txtNumNC.Text = xmlNode8.InnerText;
				XmlNode xmlNode9 = xmlDocument.SelectSingleNode("//numDocModificado");
				txtSerieFacNC.Text = xmlNode9.InnerText.Substring(0, 3) + xmlNode9.InnerText.Substring(4, 3);
				txtNumFacNC.Text = xmlNode9.InnerText.Substring(8, 9);
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					XmlNode xmlNode10 = xmlDocument.SelectSingleNode("//identificacionComprador");
					string innerText3 = xmlNode10.InnerText;
					int idCli = v.validaNumInt(lblIdCli.Text);
					string numeroIdentificacion = ((IQueryable<CLIENTES>)dB_9AE444_facturacionAvEntities.CLIENTES).Single((CLIENTES a) => a.codCliente == idCli).numeroIdentificacion;
					if (numeroIdentificacion.Substring(0, 10) != innerText3.Substring(0, 10))
					{
						Label label = lblErroresNC;
						label.Text = label.Text + "Nota Crédito Nº " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
						return null;
					}
					string serie = txtSerieNC.Text;
					string numFac = txtNumNC.Text;
					IQueryable<GTNOTASCREDITOCOMPRAS> source = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).Where((GTNOTASCREDITOCOMPRAS a) => a.serie == serie && a.numFactura == numFac && a.idCliente == (int?)idCli && a.estado == (bool?)true);
					if (source.ToList().Count > 0)
					{
						Label label = lblErroresNC;
						label.Text = label.Text + "Nota Crédito Nº " + txtSerieNC.Text + txtNumNC.Text + " del cliente " + txtRazonNC.Text + " ya se encuantra registrada.<br>";
						return null;
					}
				}
				catch
				{
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				XmlNode xmlNode11 = xmlDocument.SelectSingleNode("//detalles");
				decimal num = 0m;
				XmlNode xmlNode12 = xmlDocument.SelectSingleNode("//totalConImpuestos");
				decimal num2 = 0m;
				int num3 = 0;
				foreach (XmlNode childNode in xmlNode11.ChildNodes)
				{
					DetalleFacturaCompraObj detalleFacturaCompraObj = new DetalleFacturaCompraObj();
					detalleFacturaCompraObj.Codigoprincipal = childNode["codigoInterno"].InnerText;
					detalleFacturaCompraObj.Descripcion = base.Server.HtmlDecode(childNode["descripcion"].InnerText);
					detalleFacturaCompraObj.Cantidad = childNode["cantidad"].InnerText;
					detalleFacturaCompraObj.PrecioUnitario = childNode["precioUnitario"].InnerText;
					detalleFacturaCompraObj.Descuento = childNode["descuento"].InnerText;
					detalleFacturaCompraObj.PrecioTotalSinImpuesto = childNode["precioTotalSinImpuesto"].InnerText;
					detalleFacturaCompraObj.BaseImponible = childNode["impuestos"]["impuesto"]["baseImponible"].InnerText;
					detalleFacturaCompraObj.Valor = childNode["impuestos"]["impuesto"]["valor"].InnerText;
					detalleFacturaCompraObj.Tarifa = childNode["impuestos"]["impuesto"]["tarifa"].InnerText;
					list.Add(detalleFacturaCompraObj);
					if (num3 == 0)
					{
						txtConceptoNC.Text = detalleFacturaCompraObj.Descripcion;
					}
					num3++;
				}
				lstConceptoNC.DataTextField = "Descripcion";
				lstConceptoNC.DataValueField = "Descripcion";
				lstConceptoNC.DataSource = list;
				lstConceptoNC.DataBind();
				foreach (XmlNode childNode2 in xmlNode12.ChildNodes)
				{
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2" || childNode2["codigoPorcentaje"].InnerText.ToString() == "4" || childNode2["codigoPorcentaje"].InnerText.ToString() == "5" || childNode2["codigoPorcentaje"].InnerText.ToString() == "8")
					{
						num = v.validaNum(childNode2["valor"].InnerText.ToString());
						num2 = v.validaNum(childNode2["baseImponible"].InnerText.ToString());
						txtBaseNC.Text = num2.ToString();
						txtIvaNC.Text = num.ToString();
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "2")
						{
							ddlTarifaNC.SelectedValue = "12";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "4")
						{
							ddlTarifaNC.SelectedValue = "15";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "5")
						{
							ddlTarifaNC.SelectedValue = "5";
						}
						if (childNode2["codigoPorcentaje"].InnerText.ToString() == "8")
						{
							ddlTarifaNC.SelectedValue = "8";
						}
						grabarRegistroNC("xml");
					}
					if (childNode2["codigoPorcentaje"].InnerText.ToString() == "0")
					{
						txtIvaNC.Text = "0";
						ddlTarifaNC.SelectedValue = "0";
						txtBaseNC.Text = childNode2["baseImponible"].InnerText.ToString();
						grabarRegistroNC("xml");
					}
				}
				limpiar();
			}
			catch (Exception ex)
			{
				Exception ex2 = ex;
			}
			return list;
		}

		protected void ImageButton2_Click(object sender, ImageClickEventArgs e)
		{
			lblErrores.Text = "";
			lblErroresNC.Text = "";
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			sqlMetodos2.eliminarArchivos(base.Server.MapPath("archivosXml/" + Session["userName"].ToString()));
			string script = "function f(){$find(\"" + ((Control)(object)RadWindow3).ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
			ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, addScriptTags: true);
		}

		protected void ddlTipoFacturacionGrid0_SelectedIndexChanged(object sender, EventArgs e)
		{
			DropDownList dropDownList = (DropDownList)sender;
			Control parent = (sender as DropDownList).Parent.Parent;
			GridDataItem val = (GridDataItem)(object)((parent is GridDataItem) ? parent : null);
			int rowIndex = ((GridItem)val).RowIndex;
			int itemIndex = ((GridItem)val).ItemIndex;
			int id = v.validaNumInt(((GridEditableItem)rdgNC.Items[itemIndex]).GetDataKeyValue("sec").ToString());
			DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlcasillaGridNC") ?? (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlcasillaGridEditNC");
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				int value = v.validaNumInt(dropDownList.SelectedValue);
				GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = new GTNOTASCREDITOCOMPRAS();
				gTNOTASCREDITOCOMPRAS = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).Single((GTNOTASCREDITOCOMPRAS a) => a.sec == id);
				gTNOTASCREDITOCOMPRAS.tipoFacturacion = value;
				((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			try
			{
				if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)
				{
					((WebControl)(object)rdgNC.Items[itemIndex]).BackColor = Color.White;
				}
				else
				{
					((WebControl)(object)rdgNC.Items[itemIndex]).BackColor = Color.LightBlue;
				}
			}
			catch
			{
			}
		}

		protected void ddlTipoFac_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (ddlTipoFac.SelectedIndex != 0)
			{
				verificaActividadEgresos();
			}
			else
			{
				lblMensajeTipoAct.Text = "";
			}
		}

		private void verificaActividadEgresos()
		{
			try
			{
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					int idMov = v.validaNumInt(lblIdMovimiento.Text);
					GTINICIAL gTINICIAL = ((IQueryable<GTINICIAL>)dB_9AE444_facturacionAvEntities.GTINICIAL).Single((GTINICIAL a) => a.sec == idMov);
					sqlMetodos sqlMetodos2 = new sqlMetodos();
					if (ddlTipoFac.SelectedValue != gTINICIAL.actividad && ddlTipoFac.SelectedValue != gTINICIAL.actividad2)
					{
						lblMensajeTipoAct.Text = "Tipo de actividad seleccionada es diferente a las registradas";
					}
					else
					{
						lblMensajeTipoAct.Text = "";
					}
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
			}
			catch
			{
			}
		}

		protected void txtFechaEmi0_SelectedDateChanged(object sender, SelectedDateChangedEventArgs e)
		{
			try
			{
				lblValidaFecha.Text = "";
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					int idMov = v.validaNumInt(lblIdMovimiento.Text);
					GTINICIAL gTINICIAL = ((IQueryable<GTINICIAL>)dB_9AE444_facturacionAvEntities.GTINICIAL).Single((GTINICIAL a) => a.sec == idMov);
					sqlMetodos sqlMetodos2 = new sqlMetodos();
					if (gTINICIAL.desdeMesNum > 0 && gTINICIAL.desdeMesNum < 13)
					{
						if (Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month != gTINICIAL.desdeMesNum)
						{
							lblValidaFecha.Text = "Error, mes debe ser " + sqlMetodos2.DevuelveMes(v.validaNumInt(gTINICIAL.desdeMesNum.ToString()));
						}
						return;
					}
					if (gTINICIAL.desdeMesNum == 13 && Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month > 6)
					{
						lblValidaFecha.Text = "Semestre equivocado, fecha debe pertenecer al primer semestre";
					}
					if (gTINICIAL.desdeMesNum == 14 && Convert.ToDateTime(txtFechaEmi0.SelectedDate).Month < 7)
					{
						lblValidaFecha.Text = "Semestre equivocado, fecha debe pertenecer al segundo semestre";
					}
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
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
			for (int i = 0; i < ((GridItemCollection)rdgFactura.Items).Count; i++)
			{
				sqlMetodos sqlMetodos2 = new sqlMetodos();
				CheckBox checkBox = (CheckBox)((Control)(object)rdgFactura.Items[i]).FindControl("chkEliminar");
				int num = v.validaNumInt(((GridEditableItem)rdgFactura.Items[i]).GetDataKeyValue("sec").ToString());
				if (checkBox.Checked)
				{
					sqlMetodos2.EjecutarConsulta("update GTCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + num, null);
			try { ContabilidadTributariaService.EliminarAsientoTransaccion(num, "Compras", "Factura"); } catch { }
				}
			}
			cargaInformacion();
		}

		protected void chkSeleccionar_CheckedChanged(object sender, EventArgs e)
		{
			for (int i = 0; i < ((GridItemCollection)rdgFactura.Items).Count; i++)
			{
				sqlMetodos sqlMetodos2 = new sqlMetodos();
				CheckBox checkBox = (CheckBox)((Control)(object)rdgFactura.Items[i]).FindControl("chkEliminar");
				if (chkSeleccionar.Checked)
				{
					checkBox.Checked = true;
				}
				else
				{
					checkBox.Checked = false;
				}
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
				string text = "";
				string text2 = "";
				string adicional = "";
				int num = 0;
				int num2 = 0;
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					CLIENTEPASSWORD cLIENTEPASSWORD = ((IQueryable<CLIENTEPASSWORD>)dB_9AE444_facturacionAvEntities.CLIENTEPASSWORD).FirstOrDefault((CLIENTEPASSWORD a) => a.idCliente == (int?)idCli && a.Institucion.Contains("SRI"));
					if (cLIENTEPASSWORD == null)
					{
						lblErrores.Text = "No se encontraron credenciales SRI para el cliente.";
						return;
					}
					text = cLIENTEPASSWORD.NombreUsuario;
					text2 = cLIENTEPASSWORD.Password;
					adicional = cLIENTEPASSWORD.adicional;
					GTINICIAL gTINICIAL = ((IQueryable<GTINICIAL>)dB_9AE444_facturacionAvEntities.GTINICIAL).FirstOrDefault((GTINICIAL a) => a.sec == idMovimiento);
					if (gTINICIAL == null)
					{
						lblErrores.Text = "No se encontró el registro inicial de movimiento.";
						return;
					}
					num = gTINICIAL.anio.GetValueOrDefault();
					num2 = gTINICIAL.desdeMesNum.GetValueOrDefault();
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
				{
					lblErrores.Text = "Error: El usuario o clave de SRI están vacíos.";
					return;
				}
				int num3 = num2;
				int num4 = num2;
				switch (num2)
				{
				case 13:
					num3 = 1;
					num4 = 6;
					break;
				case 14:
					num3 = 7;
					num4 = 12;
					break;
				default:
					lblErrores.Text = "Error: Mes del movimiento no válido.";
					return;
				case 1:
				case 2:
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 8:
				case 9:
				case 10:
				case 11:
				case 12:
					break;
				}
				if (num <= 0)
				{
					lblErrores.Text = "Error: Año del movimiento no válido.";
					return;
				}
				ProcesarComprobantesDesdeApi(text, text2, num, num3, num4, 1, adicional);
				cargaInformacion();
				limpiar();
			}
			catch (Exception ex)
			{
				lblErrores.Text = "Error al consultar SRI: " + ex.Message;
			}
		}

		protected void btnConsultarSRINC_Click(object sender, EventArgs e)
		{
			lblErrores.Text = "";
			try
			{
				int idCli = v.validaNumInt(lblIdCli.Text);
				int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
				if (idCli <= 0 || idMovimiento <= 0)
				{
					lblErrores.Text = "Error: ID de cliente o movimiento no válido.";
					return;
				}
				string text = "";
				string text2 = "";
				string adicional = "";
				int num = 0;
				int num2 = 0;
				DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
				try
				{
					CLIENTEPASSWORD cLIENTEPASSWORD = ((IQueryable<CLIENTEPASSWORD>)dB_9AE444_facturacionAvEntities.CLIENTEPASSWORD).FirstOrDefault((CLIENTEPASSWORD a) => a.idCliente == (int?)idCli && a.Institucion.Contains("SRI"));
					if (cLIENTEPASSWORD == null)
					{
						lblErrores.Text = "No se encontraron credenciales SRI para el cliente.";
						return;
					}
					text = cLIENTEPASSWORD.NombreUsuario;
					text2 = cLIENTEPASSWORD.Password;
					adicional = cLIENTEPASSWORD.adicional;
					GTINICIAL gTINICIAL = ((IQueryable<GTINICIAL>)dB_9AE444_facturacionAvEntities.GTINICIAL).FirstOrDefault((GTINICIAL a) => a.sec == idMovimiento);
					if (gTINICIAL == null)
					{
						lblErrores.Text = "No se encontró el registro inicial de movimiento.";
						return;
					}
					num = gTINICIAL.anio.GetValueOrDefault();
					num2 = gTINICIAL.desdeMesNum.GetValueOrDefault();
				}
				finally
				{
					((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
				}
				if (string.IsNullOrWhiteSpace(text) || string.IsNullOrWhiteSpace(text2))
				{
					lblErrores.Text = "Error: El usuario o clave de SRI están vacíos.";
					return;
				}
				int num3 = num2;
				int num4 = num2;
				switch (num2)
				{
				case 13:
					num3 = 1;
					num4 = 6;
					break;
				case 14:
					num3 = 7;
					num4 = 12;
					break;
				default:
					lblErrores.Text = "Error: Mes del movimiento no válido.";
					return;
				case 1:
				case 2:
				case 3:
				case 4:
				case 5:
				case 6:
				case 7:
				case 8:
				case 9:
				case 10:
				case 11:
				case 12:
					break;
				}
				if (num <= 0)
				{
					lblErrores.Text = "Error: Año del movimiento no válido.";
					return;
				}
				ProcesarComprobantesDesdeApi(text, text2, num, num3, num4, 3, adicional);
				cargaInformacionNC();
				limpiar();
			}
			catch (Exception ex)
			{
				lblErrores.Text = "Error al consultar SRI (N.C.): " + ex.Message;
			}
		}

		private void ProcesarComprobantesDesdeApi(string usuario, string password, int anio, int mesDesde, int mesHasta, int comprobante, string adicional)
		{
			try
			{
				base.Server.ScriptTimeout = 3600;
				string requestUriString = "http://68.178.204.190:8081/api/consultacomprobantes2/consultar";
				HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(requestUriString);
				httpWebRequest.Timeout = 3600000;
				httpWebRequest.ReadWriteTimeout = 3600000;
				httpWebRequest.Method = "POST";
				httpWebRequest.ContentType = "application/json";
				if (adicional == null)
				{
					adicional = "";
				}
				var periodos = new System.Collections.Generic.List<object>();
				for (int m = mesDesde; m <= mesHasta; m++)
				{
					periodos.Add(new { Anio = anio.ToString(), Mes = m });
				}
				var anon = new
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
				string s = JsonConvert.SerializeObject((object)anon);
				byte[] bytes = Encoding.UTF8.GetBytes(s);
				httpWebRequest.ContentLength = bytes.Length;
				using (Stream stream = httpWebRequest.GetRequestStream())
				{
					stream.Write(bytes, 0, bytes.Length);
				}
				using (HttpWebResponse httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse())
				{
					using (Stream stream2 = httpWebResponse.GetResponseStream())
					{
						using (StreamReader streamReader = new StreamReader(stream2))
						{
							string text = streamReader.ReadToEnd();
							if (string.IsNullOrWhiteSpace(text))
							{
								return;
							}
							dynamic val = JsonConvert.DeserializeObject<object>(text);
							dynamic val2 = val.listaComprobantes ?? val.ListaComprobantes;
							if (!((val2 != null) ? true : false))
							{
								return;
							}
							foreach (dynamic item in val2)
							{
								string text2 = (string)(item.xmlLink ?? item.XmlLink);
								string text3 = text2;
								if (!string.IsNullOrWhiteSpace(text2) && File.Exists(text2))
								{
									switch (comprobante)
									{
									case 1:
										cargaArchivos(text2);
										break;
									case 3:
										cargaArchivosNC(text2);
										break;
									}
								}
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				Label label = lblErrores;
				label.Text = label.Text + "Error consultando tipo " + comprobante + ": " + ex.Message + "<br>";
			}
		}

		protected void rdgFactura_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
		{
			try
			{
				sqlMetodos sqlMetodos2 = new sqlMetodos();
				string text = "order by numDocumento";
				if (chkOrdenarRuc.Checked && chkOrdenarFecha.Checked)
				{
					text = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue + ", fechaEmision " + ddlDirFecha.SelectedValue;
				}
				else if (chkOrdenarRuc.Checked)
				{
					text = "order by CASE WHEN TRY_CAST(identificacionComprador AS decimal(18,0)) IS NULL THEN 1 ELSE 0 END ASC, TRY_CAST(identificacionComprador AS decimal(18,0)) " + ddlDirRuc.SelectedValue;
				}
				else if (chkOrdenarFecha.Checked)
				{
					text = "order by fechaEmision " + ddlDirFecha.SelectedValue;
				}
				DataTable dataSource = sqlMetodos2.EjecutarConsulta("select sec, idMovimiento, idServicio, idCliente, tipoFacturacion,serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, concepto, casilla, tarifa, base, valorAlIva,ventasCredIva, valorIva, anulados, ivaDevuelto,numDocumento,identificacionComprador from GTCOMPRAS where idMovimiento = " + lblIdMovimiento.Text + " and estado = 'true' and tipo = 'IVA' " + text, null).Tables[0];
				((BaseDataBoundControl)(object)rdgFactura).DataSource = dataSource;
			}
			catch
			{
			}
		}

		protected void btnNuevo_Click(object sender, EventArgs e)
		{
			lblIdIngreso.Text = "";
			txtSerie.Text = "";
			txtNumFac.Text = "";
			txtRuc.Text = "";
			txtRazonSocial.Text = "";
			txtConcepto.Text = "";
			txtBase.Text = "";
			txtIva.Text = "";
			pnlFormularioNuevo.Visible = true;
		}

		protected void rdgFactura_UpdateCommand(object source, GridCommandEventArgs e)
		{
			GridItem item = e.Item;
			GridEditableItem val = (GridEditableItem)(object)((item is GridEditableItem) ? item : null);
			if (val == null)
			{
				return;
			}
			int idSec = v.validaNumInt(val.GetDataKeyValue("sec").ToString());
			TextBox textBox = ((Control)(object)val).FindControl("txtSerieGridEdit") as TextBox;
			TextBox textBox2 = ((Control)(object)val).FindControl("txtnumFacturaGridEdit") as TextBox;
			TextBox textBox3 = ((Control)(object)val).FindControl("txtRucGridEdit") as TextBox;
			TextBox textBox4 = ((Control)(object)val).FindControl("txtRazonSocialGridEdit") as TextBox;
			TextBox textBox5 = ((Control)(object)val).FindControl("txtconceptoGridEdit") as TextBox;
			TextBox textBox6 = ((Control)(object)val).FindControl("txtBaseGridEdit") as TextBox;
			TextBox textBox7 = ((Control)(object)val).FindControl("txtValorAlIvaGridEdit") as TextBox;
			DropDownList dropDownList = ((Control)(object)val).FindControl("ddlcasillaGridEdit") as DropDownList;
			DropDownList dropDownList2 = ((Control)(object)val).FindControl("ddlTipoFacturacionGrid") as DropDownList;
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				GTCOMPRAS gTCOMPRAS = ((IQueryable<GTCOMPRAS>)dB_9AE444_facturacionAvEntities.GTCOMPRAS).SingleOrDefault((GTCOMPRAS a) => a.sec == idSec);
				if (gTCOMPRAS != null)
				{
					if (textBox != null)
					{
						gTCOMPRAS.serie = textBox.Text;
					}
					if (textBox2 != null)
					{
						gTCOMPRAS.numFactura = numFac(textBox2.Text);
						gTCOMPRAS.numDocumento = v.validaNumInt(textBox2.Text);
					}
					if (textBox3 != null)
					{
						gTCOMPRAS.ruc = textBox3.Text;
					}
					if (textBox4 != null)
					{
						gTCOMPRAS.razonSocial = textBox4.Text;
					}
					if (textBox5 != null)
					{
						gTCOMPRAS.concepto = textBox5.Text;
					}
					if (textBox6 != null)
					{
						gTCOMPRAS.@base = v.validaNum(textBox6.Text);
					}
					if (textBox7 != null)
					{
						gTCOMPRAS.valorAlIva = v.validaNum(textBox7.Text);
					}
					if (dropDownList != null && dropDownList.SelectedIndex >= 0)
					{
						gTCOMPRAS.casilla = dropDownList.SelectedValue;
					}
					if (dropDownList2 != null && dropDownList2.SelectedIndex >= 0)
					{
						gTCOMPRAS.tipoFacturacion = v.validaNumInt(dropDownList2.SelectedValue);
					}
					((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
					try { ContabilidadTributariaService.ContabilizarFacturaCompra(idSec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
				}
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			cargaInformacion();
		}

		protected void rdgFactura_DeleteCommand(object source, GridCommandEventArgs e)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			GridItem item = e.Item;
			GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);
			int num = v.validaNumInt(((GridEditableItem)val).GetDataKeyValue("sec").ToString());
			sqlMetodos2.EjecutarConsulta("update GTCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + num, null);
			cargaInformacion();
		}

		protected void rdgFactura_ItemDataBound(object sender, GridItemEventArgs e)
		{
			if (e.Item is GridDataItem)
			{
				GridDataItem dataItem = (GridDataItem)e.Item;
				if (!(dataItem.DataItem is System.Data.DataRowView dataRowView)) return;

				string idCasilla = dataRowView["casilla"].ToString();
				string idTipoFactura = dataRowView["tipoFacturacion"].ToString();
				string concepto = dataRowView["concepto"].ToString();

				if (e.Item.IsInEditMode)
				{
					DropDownList ddlcasillaGridEdit = (DropDownList)dataItem.FindControl("ddlcasillaGridEdit");
					if (ddlcasillaGridEdit != null)
					{
						try { ddlcasillaGridEdit.SelectedValue = idCasilla; } catch { }
					}
				}
				else
				{
					Label label = (Label)dataItem.FindControl("lblCasillaGrid");
					if (label != null && !string.IsNullOrEmpty(idCasilla))
					{
						label.Text = obtenerDescripcionCasilla(idCasilla);
					}
				}

				DropDownList ddlTipoFacturacionGrid = (DropDownList)dataItem.FindControl("ddlTipoFacturacionGrid");
				if (ddlTipoFacturacionGrid != null)
				{
					try { ddlTipoFacturacionGrid.SelectedValue = idTipoFactura; } catch { }
				}

				DropDownList ddlcasillaGrid = (DropDownList)dataItem.FindControl("ddlcasillaGrid");
				if (ddlcasillaGrid != null)
				{
					try { ddlcasillaGrid.SelectedValue = idCasilla; } catch { }
				}

				// Set BackColor logic
				if (concepto == "Sin registros")
				{
					dataItem.BackColor = System.Drawing.Color.LightPink;
				}
				else if ((ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.SelectedIndex <= 0) || (ddlcasillaGrid != null && ddlcasillaGrid.SelectedIndex <= 0))
				{
					dataItem.BackColor = System.Drawing.Color.LightBlue;
				}
				else
				{
					dataItem.BackColor = System.Drawing.Color.White;
				}
			}
		}

		protected void rdgNC_UpdateCommand(object source, GridCommandEventArgs e)
		{
			GridItem item = e.Item;
			GridEditableItem val = (GridEditableItem)(object)((item is GridEditableItem) ? item : null);
			if (val == null)
			{
				return;
			}
			int idSec = v.validaNumInt(val.GetDataKeyValue("sec").ToString());
			TextBox textBox = ((Control)(object)val).FindControl("txtSerieGridEditNC") as TextBox;
			TextBox textBox2 = ((Control)(object)val).FindControl("txtnumCredGridEditNC") as TextBox;
			TextBox textBox3 = ((Control)(object)val).FindControl("txtRucGridEditNC") as TextBox;
			TextBox textBox4 = ((Control)(object)val).FindControl("txtRazonSocialGridEditNC") as TextBox;
			TextBox textBox5 = ((Control)(object)val).FindControl("txtconceptoGridEditNC") as TextBox;
			TextBox textBox6 = ((Control)(object)val).FindControl("txtBaseGridEditNC") as TextBox;
			TextBox textBox7 = ((Control)(object)val).FindControl("txtValorAlIvaGridEditNC") as TextBox;
			DropDownList dropDownList = ((Control)(object)val).FindControl("ddlcasillaGridEditNC") as DropDownList;
			DB_9AE444_facturacionAvEntities dB_9AE444_facturacionAvEntities = new DB_9AE444_facturacionAvEntities();
			try
			{
				GTNOTASCREDITOCOMPRAS gTNOTASCREDITOCOMPRAS = ((IQueryable<GTNOTASCREDITOCOMPRAS>)dB_9AE444_facturacionAvEntities.GTNOTASCREDITOCOMPRAS).SingleOrDefault((GTNOTASCREDITOCOMPRAS a) => a.sec == idSec);
				if (gTNOTASCREDITOCOMPRAS != null)
				{
					if (textBox != null)
					{
						gTNOTASCREDITOCOMPRAS.serie = textBox.Text;
					}
					if (textBox2 != null)
					{
						gTNOTASCREDITOCOMPRAS.numNotaCred = numFac(textBox2.Text);
						gTNOTASCREDITOCOMPRAS.numDocumento = v.validaNumInt(textBox2.Text);
					}
					if (textBox3 != null)
					{
						gTNOTASCREDITOCOMPRAS.ruc = textBox3.Text;
					}
					if (textBox4 != null)
					{
						gTNOTASCREDITOCOMPRAS.razonSocial = textBox4.Text;
					}
					if (textBox5 != null)
					{
						gTNOTASCREDITOCOMPRAS.concepto = textBox5.Text;
					}
					if (textBox6 != null)
					{
						gTNOTASCREDITOCOMPRAS.@base = v.validaNum(textBox6.Text);
					}
					if (textBox7 != null)
					{
						gTNOTASCREDITOCOMPRAS.valorIva = v.validaNum(textBox7.Text);
					}
					if (dropDownList != null && dropDownList.SelectedIndex >= 0)
					{
						gTNOTASCREDITOCOMPRAS.casilla = dropDownList.SelectedValue;
					}
					((DbContext)dB_9AE444_facturacionAvEntities).SaveChanges();
					try { ContabilidadTributariaService.ContabilizarNotaCreditoCompra(idSec, v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")); } catch { }
				}
			}
			finally
			{
				((IDisposable)dB_9AE444_facturacionAvEntities)?.Dispose();
			}
			cargaInformacionNC();
		}

		protected void rdgNC_DeleteCommand(object source, GridCommandEventArgs e)
		{
			sqlMetodos sqlMetodos2 = new sqlMetodos();
			GridItem item = e.Item;
			GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);
			int num = v.validaNumInt(((GridEditableItem)val).GetDataKeyValue("sec").ToString());
			sqlMetodos2.EjecutarConsulta("update GTNOTASCREDITOCOMPRAS set estado='false', idUserElimina = " + v.validaNumInt(Session["userId"].ToString()) + " where sec = " + num, null);
			try { ContabilidadTributariaService.EliminarAsientoTransaccion(num, "Compras", "NCRED"); } catch { }
			cargaInformacionNC();
		}

		protected void rdgNC_ItemDataBound(object sender, GridItemEventArgs e)
		{
			if (e.Item is GridDataItem)
			{
				GridDataItem dataItem = (GridDataItem)e.Item;
				if (!(dataItem.DataItem is System.Data.DataRowView dataRowView)) return;

				string idCasilla = dataRowView["casilla"].ToString();
				string idTipoFactura = dataRowView["tipoFacturacion"].ToString();
				string concepto = dataRowView["concepto"].ToString();

				if (e.Item.IsInEditMode)
				{
					DropDownList ddlcasillaGridEditNC = (DropDownList)dataItem.FindControl("ddlcasillaGridEditNC");
					if (ddlcasillaGridEditNC != null)
					{
						try { ddlcasillaGridEditNC.SelectedValue = idCasilla; } catch { }
					}
				}
				else
				{
					Label label = (Label)dataItem.FindControl("lblCasillaGridNC");
					if (label != null && !string.IsNullOrEmpty(idCasilla))
					{
						label.Text = obtenerDescripcionCasilla(idCasilla);
					}
				}

				DropDownList ddlTipoFacturacionGrid = (DropDownList)dataItem.FindControl("ddlTipoFacturacionGrid");
				if (ddlTipoFacturacionGrid != null)
				{
					try { ddlTipoFacturacionGrid.SelectedValue = idTipoFactura; } catch { }
				}

				DropDownList ddlcasillaGridNC = (DropDownList)dataItem.FindControl("ddlcasillaGridNC");
				if (ddlcasillaGridNC != null)
				{
					try { ddlcasillaGridNC.SelectedValue = idCasilla; } catch { }
				}

				// Set BackColor logic
				if (concepto == "Sin registros")
				{
					dataItem.BackColor = System.Drawing.Color.LightPink;
				}
				else if ((ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.SelectedIndex <= 0) || (ddlcasillaGridNC != null && ddlcasillaGridNC.SelectedIndex <= 0))
				{
					dataItem.BackColor = System.Drawing.Color.LightBlue;
				}
				else
				{
					dataItem.BackColor = System.Drawing.Color.White;
				}
			}
		}

		protected void btnOcultarFormulario_Click(object sender, EventArgs e)
		{
			pnlFormularioNuevo.Visible = false;
			cargaInformacion();
		}

		protected void btnOcultarFormularioNC_Click(object sender, EventArgs e)
		{
			pnlFormularioNuevoNC.Visible = false;
			cargaInformacionNC();
		}

		protected void btnNuevoNC_Click(object sender, EventArgs e)
		{
			lblIdIngreso.Text = "";
			txtSerieNC.Text = "";
			txtNumNC.Text = "";
			txtNumIdenNC.Text = "";
			txtRazonNC.Text = "";
			txtConceptoNC.Text = "";
			txtBaseNC.Text = "";
			txtIvaNC.Text = "";
			pnlFormularioNuevoNC.Visible = true;
		}

		        protected void btnBuscarFac_Click(object sender, EventArgs e) { rdgFactura.Rebind(); }
        protected void btnLimpiarFac_Click(object sender, EventArgs e) { txtFiltroNum_Fac.Text = ""; txtFiltroRazon_Fac.Text = ""; txtFiltroConcepto_Fac.Text = ""; rdgFactura.Rebind(); }
        protected void btnBuscarNC_Click(object sender, EventArgs e) { rdgNC.Rebind(); }
        protected void btnLimpiarNC_Click(object sender, EventArgs e) { txtFiltroNum_NC.Text = ""; txtFiltroRazon_NC.Text = ""; txtFiltroConcepto_NC.Text = ""; rdgNC.Rebind(); }}
}
