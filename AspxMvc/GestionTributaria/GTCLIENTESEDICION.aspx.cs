using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class GTCLIENTESEDICION : System.Web.UI.Page
    {
        private const string ValorOtraInstitucion = "__OTROS__";
        private const string ValorOtroSistemaFacturacion = "__OTRO_SISTEMA__";
        private const string SeparadorSistemaFacturacion = " | Sistema de facturacion: ";
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        private const bool OmitirValidacionesFormularioTemporalmente = true;
        private static readonly string[] OpcionesReferenciaRelacion = new string[]
        {
            "hija de", "hijo de", "sobrina de", "sobrino de", "padre de", "madre de",
            "hermana de", "hermano de", "tia de", "tio de", "prima de", "primo de",
            "abuela de", "abuelo de", "nieta de", "nieto de", "esposa de", "esposo de"
        };
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            ConfiguraAutoAgregado();
            if (Page.IsPostBack == false)
            {
                try
                {
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    string url = HttpContext.Current.Request.Url.AbsolutePath;
                    int idUser = (int)Session["userId"];
                    string[] formato = url.Split('.');
                    if (formato.Length == 1)
                    {
                        url = url + ".aspx";
                    }
                    Session["url"] = url;
                    if (sql.ValidaIngresoAspx(url, idUser) == false)
                    {
                        Response.Redirect("../InicialSoloFactura.aspx");
                        return;
                    }
                    txtFechaIngreso.SelectedDate = null;
                    cargarTipoIdent();
                    cargarTipoCliente();
                    cargaRegimen();
                    cargaActividades();
                    cargaPeriodicidad();
                    cargaCanal();
                    cargaGrupo();
                    SeleccionarInstitucion("Servicio de Rentas Internas (SRI)");
                    cargaVendedor();
                    cargaPuntoVenta();
                    cargaCausaInac();
                    //cargaTarifa();
                    lblIdCliente.Text = Request.QueryString["nhcl"];
                    txtFechaIngreso.SelectedDate = null;
                    rdgCorreo.MasterTableView.EnableNoRecordsTemplate = false;
                    rdgCorreo0.MasterTableView.EnableNoRecordsTemplate = false;
                    rdgTelfFijo.MasterTableView.EnableNoRecordsTemplate = false;
                    rdgTelfFijo0.MasterTableView.EnableNoRecordsTemplate = false;
                    rdgTelfMovil.MasterTableView.EnableNoRecordsTemplate = false;
                    rdgTelfMovil0.MasterTableView.EnableNoRecordsTemplate = false;
                    RadGrid2.MasterTableView.EnableNoRecordsTemplate = false;
                    RadGrid3.MasterTableView.EnableNoRecordsTemplate = false;
                    cargaPeriodicidad();
                    cargaEjecutivo();
                    cargaTipoServicio();
                    cargaServicios();
                    int idClienteInicial = v.validaNumInt(lblIdCliente.Text);
                    if (idClienteInicial > 0)
                        cargaCliente(idClienteInicial);
                }
                catch
                {


                }


            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "credencialesInstitucion", "inicializarCamposInstitucion();", true);
            base.OnPreRender(e);
        }

        void ConfiguraAutoAgregado()
        {
            ConfiguraAutoAgregado(txtCorreoNat, btnCorreo, txtCorreoNat);
            ConfiguraAutoAgregado(txtTelfCNat, btnTelfFijo, txtTelfCNat);
            ConfiguraAutoAgregado(txtMovilNat, btnTelfMovil, txtMovilNat);
            ConfiguraAutoAgregado(txtEmailSoc, btnCorreo0, txtPersonaContactoSoc, txtEmailSoc);
            ConfiguraAutoAgregado(txtTelefonoSoc, btnTelfFijo0, txtPersonaContactoSoc, txtTelefonoSoc);
            ConfiguraAutoAgregado(txtMovilSoc, btnTelfMovil0, txtPersonaContactoSoc, txtMovilSoc);
            ConfiguraAutoAgregadoSoloEnter(txtUsuario, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtAdicional, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtDatosAdicionales, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtContrasena, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtOtroSistemaFacturacion, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregado(txtObs, ImageButton5, ddlPeriodicidad, cbxServicios, txtInicioServicio);
        }

        void ConfiguraAutoAgregado(WebControl control, WebControl boton, params Control[] requeridos)
        {
            string ids = string.Join(",", requeridos.Select(a => a.ClientID));
            control.Attributes["onkeydown"] = "return gtAutoAdd(event, '" + boton.ClientID + "', '" + ids + "');";
            control.Attributes["onblur"] = "gtAutoAddBlur('" + boton.ClientID + "', '" + ids + "');";
        }

        void ConfiguraAutoAgregadoSoloEnter(WebControl control, WebControl boton, params Control[] requeridos)
        {
            string ids = string.Join(",", requeridos.Select(a => a.ClientID));
            control.Attributes["onkeydown"] = "return gtAutoAddEnterOnly(event, '" + boton.ClientID + "', '" + ids + "');";
            control.Attributes.Remove("onblur");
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
            ddlEjecutivoCuenta.Items.Insert(0, new ListItem("Seleccione un ejecutivo", ""));
            SeleccionarEjecutivoConMenosClientes();
        }

        void SeleccionarEjecutivoConMenosClientes()
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable dt = sql.EjecutarConsulta("select top 1 u.usu_secuencial from usuario u left join clientes c on c.idEjecutivoCuenta = u.usu_secuencial and isnull(c.estado,'A') <> 'I' where u.tipoUsuario in(5,8) group by u.usu_secuencial, u.usu_nombre order by count(c.codCliente), u.usu_nombre", null).Tables[0];
                if (dt.Rows.Count > 0)
                {
                    string idEjecutivo = dt.Rows[0][0].ToString();
                    if (ddlEjecutivoCuenta.Items.FindByValue(idEjecutivo) != null)
                        ddlEjecutivoCuenta.SelectedValue = idEjecutivo;
                }
            }
            catch
            {
            }
        }

        void cargaPuntoVenta()
        {
            cbxOrigen.DataTextField = "descripcion";
            cbxOrigen.DataValueField = "idPuntoVenta";
            cbxOrigen.DataSource = db.GTPUNTOVENTAPARAM.Where(a => a.estado == true && a.descripcion.ToUpper().Contains("MATRIZ")).ToList();
            cbxOrigen.DataBind();
            cbxOrigen.Items.Insert(0, "Seleccione Punto de Venta");
        }
        void cargaCausaInac()
        {
            ddlCausaInac.DataTextField = "descripcion";
            ddlCausaInac.DataValueField = "idCausaInac";
            ddlCausaInac.DataSource = db.GTCAUSAINACPARAM.Where(a => a.estado == true).ToList();
            ddlCausaInac.DataBind();
            ddlCausaInac.Items.Insert(0, "Seleccione Causa Inactividad");
        }
        void cargaVendedor()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(2, 3, 6, 13);
            cbxVendedor.DataTextField = "usu_nombre";
            cbxVendedor.DataValueField = "usu_secuencial";
            cbxVendedor.DataSource = dt;
            cbxVendedor.DataBind();
            cbxVendedor.Items.Insert(0, new ListItem("Seleccione un vendedor", ""));
        }
        void cargaPeriodicidad()
        {
            var p = db.GTIVAPERIODICIDAD.Where(a => a.estado == true).ToList();
            ddlContabilidad.DataTextField = "descripcion";
            ddlContabilidad.DataValueField = "idPeriodicidad";
            ddlContabilidad.DataSource = p;
            ddlContabilidad.DataBind();
            ddlContabilidad.Items.Insert(0, "Seleccione Contabilidad");

            ddlDevolucion1.DataTextField = "descripcion";
            ddlDevolucion1.DataValueField = "idPeriodicidad";
            ddlDevolucion1.DataSource = p;
            ddlDevolucion1.DataBind();
            ddlDevolucion1.Items.Insert(0, "Seleccione Declaración");

            ddlDevolucion2.DataTextField = "descripcion";
            ddlDevolucion2.DataValueField = "idPeriodicidad";
            ddlDevolucion2.DataSource = p;
            ddlDevolucion2.DataBind();
            ddlDevolucion2.Items.Insert(0, "Seleccione Devolución");

            ddlIngEgr.DataTextField = "descripcion";
            ddlIngEgr.DataValueField = "idPeriodicidad";
            ddlIngEgr.DataSource = p;
            ddlIngEgr.DataBind();
            ddlIngEgr.Items.Insert(0, "Seleccione Reporte");

            ddlNomina.DataTextField = "descripcion";
            ddlNomina.DataValueField = "idPeriodicidad";
            ddlNomina.DataSource = p;
            ddlNomina.DataBind();
            ddlNomina.Items.Insert(0, "Seleccione Nomina");

            ddlPeriodicidad.DataTextField = "descripcion";
            ddlPeriodicidad.DataValueField = "idPeriodicidad";
            ddlPeriodicidad.DataSource = p;
            ddlPeriodicidad.DataBind();
            ddlPeriodicidad.Items.Insert(0, "Seleccione periodicidad");
        }
        void cargaRegimen()
        {
            ddlRegimenSoc.DataTextField = "descripcion";
            ddlRegimenSoc.DataValueField = "sec";
            ddlRegimenSoc.DataSource = db.GTREGIMENPARAM.Where(a => a.estado == true).ToList();
            ddlRegimenSoc.DataBind();
            ddlRegimenSoc.Items.Insert(0, "Seleccione Régimen");

            ddlRegimenNat.DataTextField = "descripcion";
            ddlRegimenNat.DataValueField = "sec";
            ddlRegimenNat.DataSource = db.GTREGIMENPARAM.Where(a => a.estado == true).ToList();
            ddlRegimenNat.DataBind();
            ddlRegimenNat.Items.Insert(0, "Seleccione Régimen");
        }
        void cargaCanal()
        {
            ddlCanal.DataTextField = "descripcion";
            ddlCanal.DataValueField = "idCanal";
            ddlCanal.DataSource = db.GTCANAL.Where(a => a.estado == true).ToList();
            ddlCanal.DataBind();
            ddlCanal.Items.Insert(0, "Seleccione Canal");
        }
        void cargaGrupo()
        {
            var grupos = db.CLIENTES.Where(c => c.grupo != null && c.grupo.Trim() != "").Select(c => c.grupo.Trim()).Distinct().OrderBy(g => g).ToList();
            txtGrupo.Items.Clear();
            txtGrupo.Items.Add(new ListItem("Seleccione grupo", ""));
            foreach (string grupo in grupos)
                txtGrupo.Items.Add(new ListItem(grupo, grupo));
        }

        void SeleccionarGrupo(string grupo)
        {
            string valor = (grupo ?? "").Trim();
            if (txtGrupo.Items.FindByValue(valor) == null && valor != "")
                txtGrupo.Items.Add(new ListItem(valor, valor));
            txtGrupo.SelectedValue = valor;
        }

        void SeleccionarInstitucion(string institucion)
        {
            string valor = NormalizarInstitucion(institucion);
            string nombreInstitucion = valor;
            string sistemaFacturacion = "";
            int separador = valor.IndexOf(SeparadorSistemaFacturacion, StringComparison.OrdinalIgnoreCase);
            if (separador >= 0)
            {
                nombreInstitucion = valor.Substring(0, separador).Trim();
                sistemaFacturacion = valor.Substring(separador + SeparadorSistemaFacturacion.Length).Trim();
            }

            ListItem opcion = BuscarOpcionInstitucion(nombreInstitucion);

            ddlSistemaFacturacion.ClearSelection();
            ddlSistemaFacturacion.SelectedIndex = 0;
            txtOtroSistemaFacturacion.Text = "";
            if (opcion != null || valor == "")
            {
                ddlInstitucion.ClearSelection();
                ddlInstitucion.SelectedValue = opcion == null ? "" : opcion.Value;
                txtNomInst.Text = opcion == null ? "" : opcion.Value;
                return;
            }

            if (sistemaFacturacion == "" && EsSistemaFacturacion(nombreInstitucion))
            {
                sistemaFacturacion = nombreInstitucion;
                nombreInstitucion = "FACTURADOR";
            }

            if (sistemaFacturacion != "" || string.Equals(nombreInstitucion, "FACTURADOR", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(nombreInstitucion, ValorOtraInstitucion, StringComparison.OrdinalIgnoreCase))
            {
                ddlInstitucion.ClearSelection();
                ddlInstitucion.SelectedValue = ValorOtraInstitucion;
                txtNomInst.Text = "FACTURADOR";
                ListItem sistema = ddlSistemaFacturacion.Items.Cast<ListItem>().FirstOrDefault(a =>
                    string.Equals(a.Value, sistemaFacturacion, StringComparison.OrdinalIgnoreCase));
                if (sistema != null)
                    ddlSistemaFacturacion.SelectedValue = sistema.Value;
                else if (sistemaFacturacion != "")
                {
                    ddlSistemaFacturacion.SelectedValue = ValorOtroSistemaFacturacion;
                    txtOtroSistemaFacturacion.Text = sistemaFacturacion;
                }
            }
            else
            {
                int indexOtros = ddlInstitucion.Items.IndexOf(ddlInstitucion.Items.FindByValue(ValorOtraInstitucion));
                ListItem nuevoItem = new ListItem(nombreInstitucion, nombreInstitucion);
                if (indexOtros >= 0)
                    ddlInstitucion.Items.Insert(indexOtros, nuevoItem);
                else
                    ddlInstitucion.Items.Add(nuevoItem);
                ddlInstitucion.ClearSelection();
                ddlInstitucion.SelectedValue = nuevoItem.Value;
                txtNomInst.Text = nuevoItem.Value;
            }
        }

        private ListItem BuscarOpcionInstitucion(string nombreInstitucion)
        {
            if (string.IsNullOrWhiteSpace(nombreInstitucion))
                return null;

            var items = ddlInstitucion.Items.Cast<ListItem>()
                .Where(a => !string.IsNullOrEmpty(a.Value) && a.Value != ValorOtraInstitucion)
                .ToList();

            string textoLimpio = LimpiarTextoInstitucion(nombreInstitucion);

            // 1. Coincidencia exacta por Value o Text
            ListItem opcion = items.FirstOrDefault(a =>
                string.Equals(LimpiarTextoInstitucion(a.Value), textoLimpio, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(LimpiarTextoInstitucion(a.Text), textoLimpio, StringComparison.OrdinalIgnoreCase));
            if (opcion != null)
                return opcion;

            // 2. Mapeo especifico por siglas, nombres alternativos o palabras clave conocidas
            if (textoLimpio.Equals("SRI", StringComparison.OrdinalIgnoreCase) ||
                textoLimpio.Contains("SRI") ||
                textoLimpio.Contains("RENTAS INTERNAS"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("SRI"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Contains("DOMESTICO"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("DOMESTICO"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Equals("IESS", StringComparison.OrdinalIgnoreCase) ||
                textoLimpio.Contains("IESS") ||
                textoLimpio.Contains("PATRONAL"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("PATRONAL")) ??
                         items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("IESS"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Contains("MUNICIPIO") || textoLimpio.Contains("DMQ"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("MUNICIPIO") || LimpiarTextoInstitucion(a.Value).Contains("DMQ"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Contains("SUPERCIAS") || textoLimpio.Contains("SUPERINTENDENCIA") || textoLimpio.Contains("COMPA"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("SUPERINTENDENCIA") || LimpiarTextoInstitucion(a.Value).Contains("COMPA"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Contains("SALARIOS") || textoLimpio.Contains("SUT"))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("SALARIOS"));
                if (opcion != null) return opcion;
            }

            if (textoLimpio.Contains("TRABAJO") || textoLimpio.Contains("MINISTERIO") ||
                textoLimpio.Equals("MDT", StringComparison.OrdinalIgnoreCase) || textoLimpio.Equals("MRL", StringComparison.OrdinalIgnoreCase))
            {
                opcion = items.FirstOrDefault(a => LimpiarTextoInstitucion(a.Value).Contains("TRABAJO") || LimpiarTextoInstitucion(a.Value).Contains("MINISTERIO"));
                if (opcion != null) return opcion;
            }

            // 3. Coincidencia por contencion mutua si el texto es representativo (minimo 4 caracteres)
            if (textoLimpio.Length >= 4)
            {
                opcion = items.FirstOrDefault(a =>
                {
                    string valLimpio = LimpiarTextoInstitucion(a.Value);
                    return valLimpio.Contains(textoLimpio) || textoLimpio.Contains(valLimpio);
                });
            }

            return opcion;
        }

        private static string LimpiarTextoInstitucion(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            string normalizado = HttpUtility.HtmlDecode(texto).Replace("\u00A0", " ").Trim().ToUpperInvariant();
            normalizado = normalizado.Replace("Á", "A")
                                     .Replace("É", "E")
                                     .Replace("Í", "I")
                                     .Replace("Ó", "O")
                                     .Replace("Ú", "U")
                                     .Replace("Ü", "U")
                                     .Replace("Ñ", "N");
            return Regex.Replace(normalizado, @"\s+", " ");
        }

        string InstitucionSeleccionada()
        {
            if (ddlInstitucion.SelectedValue != ValorOtraInstitucion)
            {
                string valor = NormalizarInstitucion(ddlInstitucion.SelectedValue);
                txtNomInst.Text = valor;
                return valor;
            }

            string nombreInstitucion = "FACTURADOR";
            txtNomInst.Text = "FACTURADOR";
            string sistemaFacturacion = ddlSistemaFacturacion.SelectedValue == ValorOtroSistemaFacturacion
                ? NormalizarInstitucion(txtOtroSistemaFacturacion.Text)
                : NormalizarInstitucion(ddlSistemaFacturacion.SelectedValue);
            return sistemaFacturacion == ""
                ? nombreInstitucion
                : nombreInstitucion + SeparadorSistemaFacturacion + sistemaFacturacion;
        }

        bool InstitucionCredencialCompleta()
        {
            if (ddlInstitucion.SelectedValue == ValorOtraInstitucion)
                return ddlSistemaFacturacion.SelectedValue == ValorOtroSistemaFacturacion
                    ? NormalizarInstitucion(txtOtroSistemaFacturacion.Text) != ""
                    : ddlSistemaFacturacion.SelectedValue != "";
            return ddlInstitucion.SelectedValue != "";
        }

        static bool EsSistemaFacturacion(string valor)
        {
            return new[] { "Efact", "Iconta", "Contifico", "Perseo", "Fenix" }
                .Any(a => string.Equals(a, valor, StringComparison.OrdinalIgnoreCase));
        }

        static string NormalizarInstitucion(string institucion)
        {
            return HttpUtility.HtmlDecode(institucion ?? "").Replace("\u00A0", " ").Trim();
        }

        void NormalizarCamposNombreCliente()
        {
            txtApellidoP.Text = (txtApellidoP.Text ?? "").Trim().ToUpperInvariant();
            txtApellidoM.Text = (txtApellidoM.Text ?? "").Trim().ToUpperInvariant();
            txtNombre1.Text = (txtNombre1.Text ?? "").Trim().ToUpperInvariant();
            txtNombre2.Text = (txtNombre2.Text ?? "").Trim().ToUpperInvariant();
            txtRazonSocialSoc.Text = (txtRazonSocialSoc.Text ?? "").Trim().ToUpperInvariant();
        }
        void cargaActividades()
        {
            chkActividades.DataTextField = "descripcion";
            chkActividades.DataValueField = "sec";
            chkActividades.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.estado == true).ToList();
            chkActividades.DataBind();

            chkActividad.DataTextField = "descripcion";
            chkActividad.DataValueField = "sec";
            chkActividad.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.estado == true).ToList();
            chkActividad.DataBind();
        }
        void cargaractividades(int idCliente)
        {
            for (int i = 0; i < chkActividades.Items.Count - 1; i++)
            {
                int idActividad = v.validaNumInt(chkActividades.Items[i].Value);
                Datos.GTACTIVIDADRELACION ar = new Datos.GTACTIVIDADRELACION();
                try
                {
                    ar = db.GTACTIVIDADRELACION.Single(a => a.idMovimiento == idCliente && a.idActividad == idActividad);
                    chkActividades.Items[i].Selected = true;
                }
                catch (Exception)
                {
                    chkActividades.Items[i].Selected = false;
                }

            }
        }
        void grabaActividades(int idCliente)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("delete from GTACTIVIDADRELACION where idMovimiento = " + idCliente + "", null);
            for (int i = 0; i < chkActividades.Items.Count - 1; i++)
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    if (chkActividades.Items[i].Selected == true)
                    {
                        Datos.GTACTIVIDADRELACION ar = new Datos.GTACTIVIDADRELACION();
                        ar.anio = Convert.ToDateTime(txtFechaIngreso.SelectedDate).Year;
                        ar.idActividad = v.validaNumInt(chkActividades.Items[i].Value);
                        ar.idCliente = idCliente;
                        ar.idMovimiento = idCliente;
                        ar.mes = sql.DevuelveMes(Convert.ToDateTime(txtFechaIngreso.SelectedDate).Month);
                        ar.origen = "CLIENTES";
                        db.GTACTIVIDADRELACION.Add(ar);
                        db.SaveChanges();
                    }
                }
            }
        }
        public void cargarTipoIdent()
        {
            cbxTIdentNat.DataTextField = "ide_descripcion";
            cbxTIdentNat.DataValueField = "ide_codigo";
            cbxTIdentNat.DataSource = db.IDENTIFICACION.ToList();
            cbxTIdentNat.DataBind();
            cbxTIdentNat.Items.Insert(0, "Seleccione");

            ddlTipoIdSoc.DataTextField = "ide_descripcion";
            ddlTipoIdSoc.DataValueField = "ide_codigo";
            ddlTipoIdSoc.DataSource = db.IDENTIFICACION.ToList();
            ddlTipoIdSoc.DataBind();
            ddlTipoIdSoc.Items.Insert(0, "Seleccione");
        }
        public void cargarTipoCliente()
        {
            cbxTCliente.DataTextField = "tcl_descripcion";
            cbxTCliente.DataValueField = "tcl_codigo";
            cbxTCliente.DataSource = db.TIPOCLIENTE.ToList();
            cbxTCliente.DataBind();
            cbxTCliente.Items.Insert(0, "Seleccione");


        }
        protected void btnGrabar_Click(object sender, EventArgs e)
        {

        }

        void Mensaje(string texto)
        {
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + texto.Replace("'", "\\'") + "');", true);
        }

        bool ComboSeleccionado(ListControl control)
        {
            return control.SelectedIndex > 0 && control.SelectedValue != "Seleccione";
        }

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

        bool EsTipoContabilidad()
        {
            return ddlServicio.SelectedItem != null &&
                   ddlServicio.SelectedItem.Text.Trim().ToUpperInvariant().Contains("CONTABILIDAD");
        }

        DataTable AplicarServiciosContabilidad(DataTable datos)
        {
            if (datos == null || datos.Rows.Count == 0)
                return datos;

            DataTable ajustados = datos.Clone();
            int total = Math.Min(datos.Rows.Count, ServiciosContabilidad.Length);
            for (int i = 0; i < total; i++)
            {
                DataRow nueva = ajustados.NewRow();
                nueva.ItemArray = (object[])datos.Rows[i].ItemArray.Clone();
                nueva["descripcion"] = ServiciosContabilidad[i];
                ajustados.Rows.Add(nueva);
            }
            return ajustados;
        }

        const string PendCorreosKey = "PendCorreos";
        const string PendTelefonosKey = "PendTelefonos";
        const string PendClavesKey = "PendClaves";
        const string PendContactosKey = "PendContactos";
        const string PendServiciosKey = "PendServicios";

        DataTable TablaPendiente(string key)
        {
            DataTable dt = ViewState[key] as DataTable;
            if (dt != null)
            {
                if (key == PendClavesKey && !dt.Columns.Contains("adicional"))
                    dt.Columns.Add("adicional", typeof(string));
                if (key == PendClavesKey && !dt.Columns.Contains("datosadicionales"))
                    dt.Columns.Add("datosadicionales", typeof(string));
                return dt;
            }

            dt = new DataTable();
            if (key == PendCorreosKey)
            {
                dt.Columns.Add("sec", typeof(int));
                dt.Columns.Add("descripcion", typeof(string));
                dt.Columns.Add("area", typeof(string));
                dt.Columns.Add("idContacto", typeof(int));
            }
            if (key == PendTelefonosKey)
            {
                dt.Columns.Add("sec", typeof(int));
                dt.Columns.Add("descripcion", typeof(string));
                dt.Columns.Add("area", typeof(string));
                dt.Columns.Add("tipo", typeof(string));
                dt.Columns.Add("idContacto", typeof(int));
            }
            if (key == PendClavesKey)
            {
                dt.Columns.Add("sec", typeof(int));
                dt.Columns.Add("institucion", typeof(string));
                dt.Columns.Add("nombreusuario", typeof(string));
                dt.Columns.Add("adicional", typeof(string));
                dt.Columns.Add("datosadicionales", typeof(string));
                dt.Columns.Add("password", typeof(string));
            }
            if (key == PendContactosKey)
            {
                dt.Columns.Add("sec", typeof(int));
                dt.Columns.Add("nombre", typeof(string));
                dt.Columns.Add("cargo", typeof(string));
                dt.Columns.Add("email", typeof(string));
                dt.Columns.Add("telefono", typeof(string));
                dt.Columns.Add("movil", typeof(string));
                dt.Columns.Add("direccion", typeof(string));
            }
            if (key == PendServiciosKey)
            {
                dt.Columns.Add("sec", typeof(int));
                dt.Columns.Add("periodicidad", typeof(string));
                dt.Columns.Add("ServicioTipo", typeof(string));
                dt.Columns.Add("Servicio", typeof(string));
                dt.Columns.Add("fechaInicioServicio", typeof(string));
                dt.Columns.Add("idPeriodicidad", typeof(int));
                dt.Columns.Add("idServicioTipo", typeof(int));
                dt.Columns.Add("idServicio", typeof(int));
                dt.Columns.Add("observacion", typeof(string));
            }
            ViewState[key] = dt;
            return dt;
        }

        int NuevoSecPendiente(DataTable dt)
        {
            int sec = -1;
            foreach (DataRow row in dt.Rows)
            {
                int actual = v.validaNumInt(row["sec"].ToString());
                if (actual <= sec)
                    sec = actual - 1;
            }
            return sec;
        }

        DataRow FilaPorSec(DataTable dt, int sec)
        {
            foreach (DataRow row in dt.Rows)
            {
                if (v.validaNumInt(row["sec"].ToString()) == sec)
                    return row;
            }
            return null;
        }

        void QuitarPendiente(string key, int sec)
        {
            DataTable dt = TablaPendiente(key);
            DataRow row = FilaPorSec(dt, sec);
            if (row != null)
                dt.Rows.Remove(row);
        }

        void LimpiarPendientes()
        {
            ViewState[PendCorreosKey] = null;
            ViewState[PendTelefonosKey] = null;
            ViewState[PendClavesKey] = null;
            ViewState[PendContactosKey] = null;
            ViewState[PendServiciosKey] = null;
        }

        void LimpiarCamposClaves()
        {
            SeleccionarInstitucion("");
            ddlSistemaFacturacion.SelectedIndex = 0;
            txtOtroSistemaFacturacion.Text = "";
            txtUsuario.Text = "";
            txtAdicional.Text = "";
            txtDatosAdicionales.Text = "";
            txtContrasena.Text = "";
            lblIdClaves.Text = "";
        }

        void LimpiarCamposPendientesEdicion()
        {
            LimpiarPendientes();
            LimpiarCamposClaves();
            lblIdContacto.Text = "";
            txtCorreoNat.Text = "";
            txtTelfCNat.Text = "";
            txtMovilNat.Text = "";
            txtPersonaContactoSoc.Text = "";
            txtCargoSoc.Text = "";
            txtDireccionSoc.Text = "";
            txtEmailSoc.Text = "";
            txtTelefonoSoc.Text = "";
            txtMovilSoc.Text = "";
            lblIdServ.Text = "";
            txtInicioServicio.SelectedDate = null;
            txtObs.Text = "";
            ddlPeriodicidad.ClearSelection();
            ddlServicio.ClearSelection();
            cbxServicios.ClearSelection();
        }
        void AgregarCorreoMemoria(string area, string correo, int idContacto)
        {
            correo = (correo ?? "").Trim();
            if (correo == "")
                return;

            DataTable dt = TablaPendiente(PendCorreosKey);
            DataRow row = dt.NewRow();
            row["sec"] = NuevoSecPendiente(dt);
            row["descripcion"] = correo;
            row["area"] = area;
            row["idContacto"] = idContacto;
            dt.Rows.Add(row);
            cargarCorreos(area);
        }

        void AgregarTelefonoMemoria(string area, string tipo, string telefono, int idContacto)
        {
            telefono = (telefono ?? "").Trim();
            if (telefono == "")
                return;

            DataTable dt = TablaPendiente(PendTelefonosKey);
            DataRow row = dt.NewRow();
            row["sec"] = NuevoSecPendiente(dt);
            row["descripcion"] = telefono;
            row["area"] = area;
            row["tipo"] = tipo;
            row["idContacto"] = idContacto;
            dt.Rows.Add(row);
            cargarTelf(area, tipo);
        }

        int AgregarContactoMemoria(bool incluirDetalles, bool limpiarCampos)
        {
            int sec = v.validaNumInt(lblIdContacto.Text);
            DataTable dt = TablaPendiente(PendContactosKey);
            DataRow row = sec != 0 ? FilaPorSec(dt, sec) : null;
            if (row == null)
            {
                row = dt.NewRow();
                row["sec"] = sec != 0 ? sec : NuevoSecPendiente(dt);
                dt.Rows.Add(row);
            }

            row["nombre"] = txtPersonaContactoSoc.Text.Trim();
            row["cargo"] = txtCargoSoc.Text.Trim();
            row["direccion"] = txtDireccionSoc.Text.Trim();
            lblIdContacto.Text = row["sec"].ToString();

            if (incluirDetalles)
            {
                if (txtEmailSoc.Text.Trim() != "")
                    AgregarCorreoMemoria("sociedad", txtEmailSoc.Text, v.validaNumInt(row["sec"].ToString()));
                if (txtTelefonoSoc.Text.Trim() != "")
                    AgregarTelefonoMemoria("sociedad", "fijo", txtTelefonoSoc.Text, v.validaNumInt(row["sec"].ToString()));
                if (txtMovilSoc.Text.Trim() != "")
                    AgregarTelefonoMemoria("sociedad", "movil", txtMovilSoc.Text, v.validaNumInt(row["sec"].ToString()));
            }

            cargarContactos();
            if (limpiarCampos)
            {
                lblIdContacto.Text = "";
                txtPersonaContactoSoc.Text = "";
                txtCargoSoc.Text = "";
                txtDireccionSoc.Text = "";
                txtEmailSoc.Text = "";
                txtTelefonoSoc.Text = "";
                txtMovilSoc.Text = "";
            }
            return v.validaNumInt(row["sec"].ToString());
        }

        void AgregarClaveMemoria()
        {
            int sec = v.validaNumInt(lblIdClaves.Text);
            if (!InstitucionCredencialCompleta() || txtUsuario.Text.Trim() == "" || (txtContrasena.Text.Trim() == "" && sec <= 0))
                return;
            DataTable dt = TablaPendiente(PendClavesKey);
            DataRow row = sec != 0 ? FilaPorSec(dt, sec) : null;
            string password = txtContrasena.Text.Trim();
            if (row == null)
            {
                row = dt.NewRow();
                row["sec"] = sec != 0 ? sec : NuevoSecPendiente(dt);
                dt.Rows.Add(row);
            }
            else if (password == "")
            {
                password = row["password"].ToString();
            }

            row["institucion"] = InstitucionSeleccionada();
            row["nombreusuario"] = txtUsuario.Text.Trim();
            row["adicional"] = ddlInstitucion.SelectedValue == ValorOtraInstitucion ? "" : txtAdicional.Text.Trim();
            row["datosadicionales"] = ddlInstitucion.SelectedValue == ValorOtraInstitucion
                ? Clases.AccesosFacturacion.DatosAcceso(ddlSistemaFacturacion.SelectedValue, txtDatosAdicionales.Text)
                : txtDatosAdicionales.Text.Trim();
            if (password == "" && sec > 0)
            {
                Datos.CLIENTEPASSWORD clave = db.CLIENTEPASSWORD.FirstOrDefault(a => a.sec == sec);
                if (clave != null)
                    password = clave.Password;
            }
            row["password"] = password;
            cargarUsuarios();
            LimpiarCamposClaves();
        }
        bool AgregarServicioMemoria(bool mostrarMensaje)
        {
            if (!ComboSeleccionado(ddlPeriodicidad) && cbxServicios.SelectedValue == "" && txtInicioServicio.SelectedDate == null && txtObs.Text.Trim() == "")
                return false;
            if (!ComboSeleccionado(ddlPeriodicidad) || cbxServicios.SelectedValue == "")
            {
                if (mostrarMensaje)
                    Mensaje("Seleccione periodicidad y servicio");
                return false;
            }
            if (txtInicioServicio.SelectedDate != null && txtInicioServicio.SelectedDate.Value.Date > DateTime.Today)
            {
                if (mostrarMensaje)
                    Mensaje("La fecha inicio servicio no puede ser futura");
                return false;
            }

            int sec = v.validaNumInt(lblIdServ.Text);
            DataTable dt = TablaPendiente(PendServiciosKey);
            DataRow row = sec != 0 ? FilaPorSec(dt, sec) : null;
            if (row == null)
            {
                row = dt.NewRow();
                row["sec"] = sec != 0 ? sec : NuevoSecPendiente(dt);
                dt.Rows.Add(row);
            }

            row["periodicidad"] = ddlPeriodicidad.SelectedItem.Text;
            row["ServicioTipo"] = ddlServicio.Visible && ComboSeleccionado(ddlServicio) ? ddlServicio.SelectedItem.Text : "";
            row["Servicio"] = cbxServicios.SelectedItem.Text;
            row["fechaInicioServicio"] = txtInicioServicio.SelectedDate == null ? "" : txtInicioServicio.SelectedDate.Value.ToString("dd/MM/yyyy");
            row["idPeriodicidad"] = v.validaNumInt(ddlPeriodicidad.SelectedValue);
            row["idServicioTipo"] = ddlServicio.Visible ? v.validaNumInt(ddlServicio.SelectedValue) : 0;
            row["idServicio"] = v.validaNumInt(cbxServicios.SelectedValue);
            row["observacion"] = txtObs.Text.Trim();

            cargarPeriodicidadServ();
            lblIdServ.Text = "";
            txtInicioServicio.SelectedDate = null;
            txtObs.Text = "";
            return true;
        }

        bool TieneTelefonoPendiente(string area, string tipo)
        {
            foreach (DataRow row in TablaPendiente(PendTelefonosKey).Rows)
            {
                if (row["area"].ToString() == area && row["tipo"].ToString() == tipo)
                    return true;
            }
            return false;
        }

        void CapturarCamposPendientesAntesGuardar()
        {
            if (txtNomInst.Text.Trim() != "" || txtUsuario.Text.Trim() != "" || txtContrasena.Text.Trim() != "" || v.validaNumInt(lblIdClaves.Text) != 0)
                AgregarClaveMemoria();

            if (txtCorreoNat.Text.Trim() != "" && EmailValido(txtCorreoNat.Text))
            {
                AgregarCorreoMemoria("natural", txtCorreoNat.Text, 0);
                txtCorreoNat.Text = "";
            }
            if (txtTelfCNat.Text.Trim() != "")
            {
                AgregarTelefonoMemoria("natural", "fijo", txtTelfCNat.Text, 0);
                txtTelfCNat.Text = "";
            }
            if (txtMovilNat.Text.Trim() != "" && SoloNumeros(txtMovilNat.Text) && txtMovilNat.Text.Trim().Length == 10)
            {
                AgregarTelefonoMemoria("natural", "movil", txtMovilNat.Text, 0);
                txtMovilNat.Text = "";
            }
            if (txtPersonaContactoSoc.Text.Trim() != "")
                AgregarContactoMemoria(true, true);

            AgregarServicioMemoria(false);
        }

        void GuardarPendientesCliente()
        {
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (idCliente == 0)
                return;

            Dictionary<int, int> contactosMap = GuardarContactosPendientes(idCliente);
            GuardarCorreosPendientes(idCliente, contactosMap);
            GuardarTelefonosPendientes(idCliente, contactosMap);
            GuardarClavesPendientes(idCliente);
            GuardarServiciosPendientes(idCliente);
            LimpiarPendientes();
        }

        Dictionary<int, int> GuardarContactosPendientes(int idCliente)
        {
            Dictionary<int, int> mapa = new Dictionary<int, int>();
            foreach (DataRow row in TablaPendiente(PendContactosKey).Rows)
            {
                int sec = v.validaNumInt(row["sec"].ToString());
                Datos.GTCONTACTOS c = null;
                if (sec > 0)
                    c = db.GTCONTACTOS.FirstOrDefault(a => a.sec == sec);
                if (c == null)
                {
                    c = new Datos.GTCONTACTOS();
                    db.GTCONTACTOS.Add(c);
                }
                c.cargo = row["cargo"].ToString();
                c.estado = true;
                c.idCliente = idCliente;
                c.fechaRegistro = DateTime.Today;
                c.nombre = row["nombre"].ToString();
                c.direccion = row["direccion"].ToString();
                db.SaveChanges();
                mapa[sec] = c.sec;
            }
            return mapa;
        }

        int ContactoReal(int idContacto, Dictionary<int, int> contactosMap)
        {
            if (contactosMap.ContainsKey(idContacto))
                return contactosMap[idContacto];
            return idContacto > 0 ? idContacto : 0;
        }

        void GuardarCorreosPendientes(int idCliente, Dictionary<int, int> contactosMap)
        {
            foreach (DataRow row in TablaPendiente(PendCorreosKey).Rows)
            {
                Datos.GTEMAILPARAM c = new Datos.GTEMAILPARAM();
                c.descripcion = row["descripcion"].ToString();
                c.area = row["area"].ToString();
                c.estado = true;
                c.idCliente = idCliente;
                c.idContacto = ContactoReal(v.validaNumInt(row["idContacto"].ToString()), contactosMap);
                db.GTEMAILPARAM.Add(c);
            }
            db.SaveChanges();
        }

        void GuardarTelefonosPendientes(int idCliente, Dictionary<int, int> contactosMap)
        {
            foreach (DataRow row in TablaPendiente(PendTelefonosKey).Rows)
            {
                Datos.GTTELEFONOSPARAM c = new Datos.GTTELEFONOSPARAM();
                c.descripcion = row["descripcion"].ToString();
                c.area = row["area"].ToString();
                c.tipo = row["tipo"].ToString();
                c.estado = true;
                c.idCliente = idCliente;
                c.idContacto = ContactoReal(v.validaNumInt(row["idContacto"].ToString()), contactosMap);
                db.GTTELEFONOSPARAM.Add(c);
            }
            db.SaveChanges();
        }

        void GuardarClavesPendientes(int idCliente)
        {
            foreach (DataRow row in TablaPendiente(PendClavesKey).Rows)
            {
                int sec = v.validaNumInt(row["sec"].ToString());
                Datos.CLIENTEPASSWORD c = null;
                if (sec > 0)
                    c = db.CLIENTEPASSWORD.FirstOrDefault(a => a.sec == sec);
                if (c == null)
                {
                    c = new Datos.CLIENTEPASSWORD();
                    db.CLIENTEPASSWORD.Add(c);
                }
                c.Institucion = row["institucion"].ToString();
                c.NombreUsuario = row["nombreusuario"].ToString();
                c.adicional = row["adicional"].ToString();
                c.DatosAdicionales = row["datosadicionales"].ToString();
                c.Password = row["password"].ToString();
                c.idCliente = idCliente;
            }
            db.SaveChanges();
        }

        void GuardarServiciosPendientes(int idCliente)
        {
            foreach (DataRow row in TablaPendiente(PendServiciosKey).Rows)
            {
                int idPeriodicidad = v.validaNumInt(row["idPeriodicidad"].ToString());
                int idServicio = v.validaNumInt(row["idServicio"].ToString());
                if (idPeriodicidad == 0 || idServicio == 0)
                    continue;

                int sec = v.validaNumInt(row["sec"].ToString());
                Datos.GTCLIENTEPERIODSERV c = null;
                if (sec > 0)
                    c = db.GTCLIENTEPERIODSERV.FirstOrDefault(a => a.sec == sec && a.estado == true);
                if (c == null)
                {
                    c = new Datos.GTCLIENTEPERIODSERV();
                    db.GTCLIENTEPERIODSERV.Add(c);
                }
                c.idPeriodicidad = idPeriodicidad;
                c.idServicioTipo = v.validaNumInt(row["idServicioTipo"].ToString());
                c.idCliente = idCliente;
                c.idServicio = idServicio;
                c.estado = true;
                c.observacion = row["observacion"].ToString();
                c.fechaRegistro = DateTime.Now;
                DateTime fecha;
                if (DateTime.TryParse(row["fechaInicioServicio"].ToString(), out fecha))
                    c.fechaInicioServicio = fecha;
            }
            db.SaveChanges();
        }

        bool SoloNumeros(string valor)
        {
            return Regex.IsMatch((valor ?? "").Trim(), @"^\d+$");
        }

        bool EmailValido(string valor)
        {
            valor = (valor ?? "").Trim();
            return Regex.IsMatch(valor, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        bool EsCedula(ListControl tipoIdentificacion)
        {
            string valor = ((tipoIdentificacion.SelectedValue ?? "") + " " + (tipoIdentificacion.SelectedItem == null ? "" : tipoIdentificacion.SelectedItem.Text)).ToUpper();
            return valor.Contains("CED") || valor.Contains("05");
        }

        bool EsRuc(ListControl tipoIdentificacion)
        {
            string valor = ((tipoIdentificacion.SelectedValue ?? "") + " " + (tipoIdentificacion.SelectedItem == null ? "" : tipoIdentificacion.SelectedItem.Text)).ToUpper();
            return valor.Contains("RUC") || valor.Contains("04");
        }

        bool IdentificacionValida(ListControl tipoIdentificacion, string numero, out string mensaje)
        {
            numero = (numero ?? "").Trim();
            if (!ComboSeleccionado(tipoIdentificacion))
            {
                mensaje = "Seleccione Tipo Identificación";
                return false;
            }
            if (!SoloNumeros(numero))
            {
                mensaje = "El número de identificación debe contener solo números";
                return false;
            }
            if (EsCedula(tipoIdentificacion) && numero.Length != 10)
            {
                mensaje = "La cédula debe tener 10 números";
                return false;
            }
            if (EsRuc(tipoIdentificacion) && (numero.Length != 13 || !numero.EndsWith("001")))
            {
                mensaje = "El RUC debe tener 13 números y terminar en 001";
                return false;
            }
            mensaje = "";
            return true;
        }

        bool ValidaIdentificacionParaGuardar()
        {
            string mensaje;
            if (cbxTCliente.SelectedValue == "1")
            {
                if (IdentificacionValida(cbxTIdentNat, txtNIdentNat.Text, out mensaje))
                    return true;
            }
            else if (cbxTCliente.SelectedValue == "2")
            {
                if (IdentificacionValida(ddlTipoIdSoc, txtNumIdSoc.Text, out mensaje))
                    return true;
            }
            else
            {
                Mensaje("Seleccione Tipo Cliente");
                return false;
            }

            Mensaje(mensaje);
            return false;
        }

        int ClienteExistentePorIdentificacion(string numeroIdentificacion, int idClienteActual)
        {
            numeroIdentificacion = (numeroIdentificacion ?? "").Trim();
            var cliente = db.CLIENTES.FirstOrDefault(a => a.numeroIdentificacion == numeroIdentificacion && a.codCliente != idClienteActual);
            return cliente == null ? 0 : cliente.codCliente;
        }

        bool FechaNacimientoValida()
        {
            if (txtFechaNac.SelectedDate == null)
            {
                Mensaje("Ingrese fecha de nacimiento");
                return false;
            }
            DateTime fecha = txtFechaNac.SelectedDate.Value.Date;
            DateTime hoy = DateTime.Today;
            if (fecha > hoy)
            {
                Mensaje("La fecha de nacimiento no puede ser futura");
                return false;
            }
            int edad = hoy.Year - fecha.Year;
            if (fecha.Date > hoy.AddYears(-edad)) edad--;
            if (edad < 18)
            {
                Mensaje("El cliente debe ser mayor de 18 años");
                return false;
            }
            if (edad > 120)
            {
                Mensaje("Revise la fecha de nacimiento ingresada");
                return false;
            }
            return true;
        }

        bool MovilValido(string movil, string mensajeCampo)
        {
            movil = (movil ?? "").Trim();
            if (!SoloNumeros(movil) || movil.Length != 10)
            {
                Mensaje(mensajeCampo + " debe tener 10 números");
                return false;
            }
            return true;
        }

        bool TieneTelefonoGuardado(string area, string tipo)
        {
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            int idContacto = v.validaNumInt(lblIdContacto.Text);
            return TieneTelefonoPendiente(area, tipo) ||
                db.GTTELEFONOSPARAM.Any(a => a.estado == true && a.area == area && a.tipo == tipo &&
                ((area == "natural" && a.idCliente == idCliente) || (area == "sociedad" && (a.idContacto == idContacto || a.idCliente == idCliente))));
        }

        bool TieneActividadSeleccionada(CheckBoxList lista, string textoActividad)
        {
            return !string.IsNullOrWhiteSpace(textoActividad) || lista.Items.Cast<ListItem>().Any(a => a.Selected);
        }

        bool ValidaGenerales()
        {
            if (lblIdCliente.Text.Trim() == "" || v.validaNumInt(lblIdCliente.Text) == 0)
            {
                Mensaje("Busque un cliente para actualizar su información");
                return false;
            }
            if (txtFechaIngreso.SelectedDate == null)
            {
                Mensaje("Ingrese Fecha de Ingreso");
                return false;
            }
            if (!ComboSeleccionado(ddlCanal))
            {
                Mensaje("Seleccione Canal");
                return false;
            }
            if (txtGrupo.SelectedValue == "")
            {
                Mensaje("Ingrese Grupo");
                return false;
            }
            if (!ComboSeleccionado(cbxVendedor))
            {
                Mensaje("Seleccione un vendedor");
                return false;
            }
            if (!ComboSeleccionado(cbxOrigen))
            {
                Mensaje("Seleccione Punto de Venta");
                return false;
            }
            if (!ComboSeleccionado(ddlEjecutivoCuenta))
            {
                Mensaje("Seleccione un ejecutivo");
                return false;
            }
            if (!ComboSeleccionado(cbxTCliente))
            {
                Mensaje("Seleccione Tipo Cliente");
                return false;
            }
            return true;
        }

        bool ValidaPersonaNatural()
        {
            string mensaje;
            if (!IdentificacionValida(cbxTIdentNat, txtNIdentNat.Text, out mensaje))
            {
                Mensaje(mensaje);
                return false;
            }
            int idActual = v.validaNumInt(lblIdCliente.Text);
            if (ClienteExistentePorIdentificacion(txtNIdentNat.Text, idActual) != 0)
            {
                Mensaje("Cliente existente, revise en edición");
                return false;
            }
            if (txtNombre1.Text.Trim() == "" || txtApellidoP.Text.Trim() == "")
            {
                Mensaje("Ingrese primer nombre y apellido paterno");
                return false;
            }
            if (!FechaNacimientoValida())
                return false;
            if (ddlDiscapacidad.SelectedValue == "SI")
            {
                decimal porcentaje = v.validaNum(txtPorcDiscapacidad.Text);
                if (porcentaje <= 0 || porcentaje > 100)
                {
                    Mensaje("El porcentaje de discapacidad debe ser un número entre 1 y 100");
                    return false;
                }
            }
            if (txtCorreoNat.Text.Trim() != "" && !EmailValido(txtCorreoNat.Text))
            {
                Mensaje("Ingrese un correo electrónico válido");
                return false;
            }
            if (txtMovilNat.Text.Trim() != "" && !MovilValido(txtMovilNat.Text, "El teléfono móvil"))
                return false;
            if (txtMovilNat.Text.Trim() == "" && !TieneTelefonoGuardado("natural", "movil"))
            {
                Mensaje("Ingrese teléfono móvil del cliente");
                return false;
            }
            if (txtDireccionNat.Text.Trim().Length < 10)
            {
                Mensaje("Ingrese una dirección más completa");
                return false;
            }
            if (!ComboSeleccionado(ddlRegimenNat))
            {
                Mensaje("Seleccione Régimen");
                return false;
            }
            if (!TieneActividadSeleccionada(chkActividades, txtActividadNat.Text.Trim()))
            {
                Mensaje("Ingrese Actividad Económica");
                return false;
            }
            return true;
        }

        bool ValidaSociedad()
        {
            string mensaje;
            if (!IdentificacionValida(ddlTipoIdSoc, txtNumIdSoc.Text, out mensaje))
            {
                Mensaje(mensaje);
                return false;
            }
            int idActual = v.validaNumInt(lblIdCliente.Text);
            if (ClienteExistentePorIdentificacion(txtNumIdSoc.Text, idActual) != 0)
            {
                Mensaje("Cliente existente, revise en edición");
                return false;
            }
            if (txtRazonSocialSoc.Text.Trim() == "")
            {
                Mensaje("Ingrese Razón Social");
                return false;
            }
            if (!ComboSeleccionado(ddlRegimenSoc))
            {
                Mensaje("Seleccione Régimen");
                return false;
            }
            if (!TieneActividadSeleccionada(chkActividad, txtActividadSoc.Text.Trim()))
            {
                Mensaje("Ingrese Actividad Económica");
                return false;
            }
            if (txtEmailSoc.Text.Trim() != "" && !EmailValido(txtEmailSoc.Text))
            {
                Mensaje("Ingrese un correo electrónico válido");
                return false;
            }
            if (txtMovilSoc.Text.Trim() == "" && !TieneTelefonoGuardado("sociedad", "movil"))
            {
                Mensaje("Ingrese teléfono móvil del contacto");
                return false;
            }
            if (txtMovilSoc.Text.Trim() != "" && txtPersonaContactoSoc.Text.Trim() == "")
            {
                Mensaje("Ingrese nombre del contacto");
                return false;
            }
            if (txtMovilSoc.Text.Trim() != "" && !MovilValido(txtMovilSoc.Text, "El teléfono móvil del contacto"))
                return false;
            return true;
        }

        bool ValidaClavesPendientes()
        {
            return true;
        }
        bool ValidaServicioPendiente()
        {
            bool tieneDato = TieneServicioPendiente();
            if (!tieneDato)
                return true;
            if (!ComboSeleccionado(ddlPeriodicidad))
            {
                Mensaje("Seleccione periodicidad");
                return false;
            }
            if (ddlServicio.Visible && !ComboSeleccionado(ddlServicio))
            {
                Mensaje("Seleccione tipo de servicio");
                return false;
            }
            if (cbxServicios.SelectedValue == "")
            {
                Mensaje("Seleccione un servicio");
                return false;
            }
            if (txtInicioServicio.SelectedDate == null)
            {
                Mensaje("Ingrese fecha inicio servicio");
                return false;
            }
            if (txtInicioServicio.SelectedDate.Value.Date > DateTime.Today)
            {
                Mensaje("La fecha inicio servicio no puede ser futura");
                return false;
            }
            return true;
        }

        bool TieneServicioPendiente()
        {
            return v.validaNumInt(lblIdServ.Text) > 0 ||
                   ComboSeleccionado(ddlPeriodicidad) ||
                   (ddlServicio.Visible && ComboSeleccionado(ddlServicio)) ||
                   txtObs.Text.Trim() != "";
        }

        Boolean grabarClienteGeneral()
        {
            NormalizarCamposNombreCliente();
            if (!ValidaIdentificacionParaGuardar())
                return false;
            Datos.validaciones va = new Datos.validaciones();
            if (!OmitirValidacionesFormularioTemporalmente)
            {
                if (!ValidaGenerales())
                    return false;
            }
            int idUser = (int)Session["userId"];
            int idEmpresa = (int)Session["idEmpresa"];
            int idSucursal = (int)Session["idSucursal"];
            Datos.ingresoDatos id = new Datos.ingresoDatos();
          
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int IdCLi = v.validaNumInt(lblIdCliente.Text);
            if (cbxTCliente.SelectedValue == "1")
            {
                string nombre = "";
                if (txtApellidoP.Text.Trim() != "")
                    nombre = txtApellidoP.Text.Trim();
                if (txtApellidoM.Text.Trim() != "")
                    nombre += " " + txtApellidoM.Text.Trim();
                if (txtNombre1.Text.Trim() != "")
                    nombre += " " + txtNombre1.Text.Trim();
                if (txtNombre2.Text.Trim() != "")
                    nombre += " " + txtNombre2.Text.Trim();
                txtNombre.Text = nombre;
                if (!OmitirValidacionesFormularioTemporalmente && !ValidaPersonaNatural())
                    return false;
            }
            if (cbxTCliente.SelectedValue == "2")
            {
                txtNombre.Text = txtRazonSocialSoc.Text;
                if (!OmitirValidacionesFormularioTemporalmente && !ValidaSociedad())
                    return false;
            }
            if (!OmitirValidacionesFormularioTemporalmente && !ValidaClavesPendientes())
                return false;
            if (GrabaCliente() == 1)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Registro Actualizado Con exito');", true);
            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Error al registrar cliente');", true);
            }
            return true;
        }
        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            limpiar();
            CleanControl(this.Controls);
        }
        public void CleanControl(ControlCollection controles)
        {
            foreach (Control control in controles)
            {
                if (control is TextBox)
                {
                    ((TextBox)control).Text = string.Empty;
                }

                if (control is DropDownList)
                {
                    ((DropDownList)control).ClearSelection();
                }
                if (control is ListBox)
                {
                    ((ListBox)control).ClearSelection();
                }
                if (control is RadioButtonList)
                {
                    ((RadioButtonList)control).ClearSelection();
                }
                if (control is CheckBoxList)
                {
                    ((CheckBoxList)control).ClearSelection();
                }
                if (control is RadioButton)
                {
                    ((RadioButton)control).Checked = false;
                }
                if (control is CheckBox)
                {
                    ((CheckBox)control).Checked = false;
                }
                if (control.HasControls())
                {
                    CleanControl(control.Controls);
                }
            }
        }
        private string ConstruirReferencia(DropDownList ddlRelacion, TextBox txtNombreReferencia)
        {
            string nombre = txtNombreReferencia.Text.Trim();
            if (nombre == "")
            {
                return "";
            }

            string relacion = ddlRelacion.SelectedValue.Trim();
            if (relacion == "")
            {
                return nombre;
            }

            return relacion + " " + nombre;
        }
        private string ObtenerReferenciaCliente()
        {
            string referenciaNatural = ConstruirReferencia(ddlReferenciaRelacionNat, txtReferenciaNombreNat);
            string referenciaSociedad = ConstruirReferencia(ddlReferenciaRelacionSoc, txtReferenciaNombreSoc);
            string referenciaAcumulada = txtReferidoGT.Text.Trim();

            if (Panel4.Visible)
            {
                return UnirReferencias(referenciaAcumulada, referenciaNatural);
            }

            if (Panel3.Visible)
            {
                return UnirReferencias(referenciaAcumulada, referenciaSociedad);
            }

            return UnirReferencias(referenciaAcumulada, referenciaNatural != "" ? referenciaNatural : referenciaSociedad);
        }
        private string UnirReferencias(string acumulada, string actual)
        {
            string referenciaAcumulada = (acumulada ?? "").Trim();
            string referenciaActual = (actual ?? "").Trim();

            if (referenciaAcumulada == "")
                return referenciaActual;

            if (referenciaActual == "")
                return referenciaAcumulada;

            var referencias = referenciaAcumulada.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .Where(a => a != "")
                .ToList();

            if (!referencias.Any(a => string.Equals(a, referenciaActual, StringComparison.InvariantCultureIgnoreCase)))
                referencias.Add(referenciaActual);

            return string.Join(" | ", referencias);
        }
        private void CargarReferenciaEnCampos(string referencia, DropDownList ddlRelacion, TextBox txtNombreReferencia)
        {
            ddlRelacion.SelectedValue = "";
            txtNombreReferencia.Text = "";

            string referenciaLimpia = (referencia ?? "").Trim();
            if (referenciaLimpia == "")
            {
                return;
            }

            if (referenciaLimpia.Contains(" | "))
            {
                return;
            }

            foreach (string opcion in OpcionesReferenciaRelacion)
            {
                string prefijo = opcion + " ";
                if (referenciaLimpia.StartsWith(prefijo, StringComparison.InvariantCultureIgnoreCase))
                {
                    if (ddlRelacion.Items.FindByValue(opcion) != null)
                    {
                        ddlRelacion.SelectedValue = opcion;
                    }
                    txtNombreReferencia.Text = referenciaLimpia.Substring(prefijo.Length).Trim();
                    return;
                }
            }

            txtNombreReferencia.Text = referenciaLimpia;
        }
        private void CargarReferenciaCliente(string referencia)
        {
            CargarReferenciaEnCampos(referencia, ddlReferenciaRelacionNat, txtReferenciaNombreNat);
            CargarReferenciaEnCampos(referencia, ddlReferenciaRelacionSoc, txtReferenciaNombreSoc);
        }
        private static bool TryParseTarifaOpcional(string texto, decimal? valorActual, bool esNuevo, string etiqueta, out decimal? resultado, out string error)
        {
            error = string.Empty;
            resultado = valorActual;
            string limpio = (texto ?? string.Empty).Trim().Replace(",", ".");
            if (limpio.Length == 0)
            {
                // Cliente existente: conservar tarifa historica almacenada.
                resultado = esNuevo ? (decimal?)null : valorActual;
                return true;
            }
            decimal valor;
            if (!decimal.TryParse(limpio, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out valor) || valor < 0m)
            {
                error = "La tarifa de " + etiqueta + " debe ser un importe numérico mayor o igual a 0.";
                return false;
            }
            resultado = Math.Round(valor, 2);
            return true;
        }

        private void MostrarErrorTarifaSwal(string mensaje)
        {
            string js = string.Format("Swal.fire({{icon:'warning',title:'Tarifa inválida',text:'{0}'}});",
                System.Web.HttpUtility.JavaScriptStringEncode(mensaje ?? string.Empty));
            ScriptManager.RegisterStartupScript(this, GetType(), "swalTarifaInvalida", js, true);
        }

        public int GrabaCliente()
        {
            int codigo = v.validaNumInt(lblIdCliente.Text);
            Boolean graba = false;
            try
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                try
                {
                    c = db.CLIENTES.Single(a => a.codCliente == codigo);
                }
                catch
                {
                    return -1;
                    //graba = true;
                }
                c.canal = ddlCanal.SelectedValue;
                if (ddlCanal.SelectedValue == "2")
                {
                    c.tipoReferido = ddltipoRef.SelectedValue;
                }
                // No sobrescribir fechaIngresoReferido / fechaCaducidadReferido manualmente;
                // se calculan automaticamente en ReferidosRelacionesService solo cuando cambia el referente.
                c.referencia = ObtenerReferenciaCliente();
                txtReferidoGT.Text = c.referencia;
                c.causaInactividad = v.validaNumInt(ddlCausaInac.SelectedValue);
                c.Contabilidad = v.validaNumInt(ddlContabilidad.SelectedValue);
                c.DevolucionIva1 = v.validaNumInt(ddlDevolucion1.SelectedValue);
                c.DevolucionIva2 = v.validaNumInt(ddlDevolucion2.SelectedValue);
                c.estado = cbxEstado.SelectedValue;
                c.origen = v.validaNumInt(cbxOrigen.SelectedValue);
                //c.fechaCaducidadReferido = txtFechaCaducidad.SelectedDate;
                c.fechaDevIva1 = txtFechaDevIva1.SelectedDate;
                c.fechaDevIva2 = txtFechaDevIva2.SelectedDate;
                c.fechaIngreso = txtFechaIngreso.SelectedDate;
                c.fechaNomina = txtFechaNomina.SelectedDate;
                c.fechaReporte = txtFechaIngEgr.SelectedDate;
                c.grupo = txtGrupo.SelectedValue;
                c.nomina = v.validaNumInt(ddlNomina.SelectedValue);
                c.observaciones = txtObservacion.Text.Trim();
                c.reporteIngresosEgresos = v.validaNumInt(ddlIngEgr.SelectedValue);
                decimal? tConta, tIva1, tIva2, tNom, tRep;
                string errTar;
                if (!TryParseTarifaOpcional(txtTarifaConta.Text, c.tarifaConta, false, "Gestión contable", out tConta, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaDevIva1.Text, c.tarifaDevIva1, false, "IVA mensual", out tIva1, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaDevIva2.Text, c.tarifaDevIva2, false, "IVA semestral", out tIva2, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaNomina.Text, c.tarifaNomina, false, "Nómina", out tNom, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaIngEgr.Text, c.tarifaReporte, false, "Reporte de ingresos y egresos", out tRep, out errTar))
                {
                    MostrarErrorTarifaSwal(errTar);
                    return -1;
                }
                c.tarifaConta = tConta;
                c.tarifaDevIva1 = tIva1;
                c.tarifaDevIva2 = tIva2;
                c.tarifaNomina = tNom;
                c.tarifaReporte = tRep;
                c.tipo_cliente = cbxTCliente.SelectedValue;
                //c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                try
                {
                    if (cbxVendedor.SelectedIndex > 0)
                    {
                        c.idVendedor = v.validaNumInt(cbxVendedor.SelectedValue);
                        c.vendedor = cbxVendedor.SelectedItem.Text;
                    }
                }
                catch
                {

                }
                if (cbxTCliente.SelectedValue == "1")
                {
                    c.actividadContribuyente = txtActividadNat.Text.Trim();
                    c.apellidoMaterno = txtApellidoM.Text.Trim();
                    c.apellidoPaterno = txtApellidoP.Text.Trim();
                    c.celular = txtMovilNat.Text;
                    c.correo = txtCorreoNat.Text;
                    c.direccion = txtDireccionNat.Text;
                    c.discapacidad = ddlDiscapacidad.SelectedValue;
                    c.fechaDeclaracionMun = txtFechaDeclaracionMunicipioNat.Text;
                    c.fechaDeclaracionSRI = txtFechaDeclaracionSRINat.Text;
                    c.fechaNacimiento = txtFechaNac.SelectedDate;
                    c.nombre1 = txtNombre1.Text.Trim();
                    c.nombre2 = txtNombre2.Text.Trim();
                    c.nombreRazonSocial = txtNombre.Text;
                    c.numeroIdentificacion = txtNIdentNat.Text;
                    c.personaNatural = "S";
                    c.regimen = v.validaNumInt(ddlRegimenNat.SelectedValue);
                    c.telefonoConvencional = txtTelfCNat.Text;
                    c.tipoIdentificacion = cbxTIdentNat.SelectedValue;
                }
                if (cbxTCliente.SelectedValue == "2")
                {
                    c.actividadContribuyente = txtActividadSoc.Text.Trim();
                    //c.contactoEmpresa = txtPersonaContactoSoc.Text.Trim();
                    //c.direccionOfi = txtDireccionSoc.Text;
                    //c.emailOfi = txtEmailSoc.Text.Trim();
                    c.nombreRazonSocial = txtNombre.Text;
                    c.numeroIdentificacion = txtNumIdSoc.Text;
                    //c.profesion = txtCargoSoc.Text;
                    //c.telefonoOfi = txtTelefonoSoc.Text;
                    c.tipoIdentificacion = ddlTipoIdSoc.SelectedValue;
                    c.fechaDeclaracionMun = lblFechaMunSoc.Text;
                    c.fechaDeclaracionSRI = lblFechaDecSoc.Text;
                    c.regimen = v.validaNumInt(ddlRegimenSoc.SelectedValue);
                }
                c.prDiscapacidad = v.validaNum(txtPorcDiscapacidad.Text);
                if (graba == true)
                {
                    db.CLIENTES.Add(c);
                }
                db.SaveChanges();
                lblIdCliente.Text = c.codCliente.ToString();
                // Referidos independientes del canal (opcional)
                {
                    string msgRef;
                    int usrRef = 0;
                    int.TryParse(Convert.ToString(Session["userId"] ?? "0"), out usrRef);
                    GuardarRelacionReferidoUni(c.codCliente, usrRef, out msgRef);
                }
                //grabaActividades(c.codCliente);
                return 1;
            }
            catch
            {
                return -1;
            }
        }
        protected void btnEliminar_Click(object sender, EventArgs e)
        {
            if (lblIdCliente.Text != "")
            {
                if (eliminarCliente() == 1)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Registro Eliminado')", true);
                    btnLimpiar_Click(null, null);
                }
                else
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Registro no Eliminado')", true);
                }

            }
            cargarUsuarios();
        }
        public int eliminarCliente()
        {
            try
            {
                int codigo = Convert.ToInt32(lblIdCliente.Text);
                Datos.CLIENTES cli = new Datos.CLIENTES();
                cli = db.CLIENTES.Single(a => a.codCliente == codigo);
                cli.estado = "I";
                db.SaveChanges();
                limpiar();
                CleanControl(this.Controls);

                return 1;
            }
            catch
            {
                return -1;
            }

        }
        void limpiar()
        {
            LimpiarPendientes();
            lblIdClaves.Text = "";
            lblIdContacto.Text = "";
            lblIdCliente.Text = "";
            lblTerceraEdad.Text = "";
            lblEdad.Text = "";
            txtFechaDeclaracionMunicipioNat.Text = "";
            txtFechaDeclaracionSRINat.Text = "";
            lblFechaDecSoc.Text = "";
            lblFechaMunSoc.Text = "";
            RadGrid2.DataSource = new string[] { };
            RadGrid2.DataBind();
            if (Panel3.Visible == true)
            {
                RadGrid3.DataSource = new string[] { };
                RadGrid3.DataBind();
                rdgCorreo0.DataSource = new string[] { };
                rdgCorreo0.DataBind();
                rdgTelfFijo0.DataSource = new string[] { };
                rdgTelfFijo0.DataBind();
                rdgTelfMovil0.DataSource = new string[] { };
                rdgTelfMovil0.DataBind();
            }
            if (Panel4.Visible == true)
            {
                rdgCorreo.DataSource = new string[] { };
                rdgCorreo.DataBind();

                rdgTelfFijo.DataSource = new string[] { };
                rdgTelfFijo.DataBind();

                rdgTelfMovil.DataSource = new string[] { };
                rdgTelfMovil.DataBind();
            }
            Panel3.Visible = false;
            Panel4.Visible = false;

            RadGrid4.DataSource = new string[] { };
            RadGrid4.DataBind();
            txtFechaNac.SelectedDate = null;
            txtNombreC.Entries.Clear();
            txtReferenciaNombreNat.Text = "";
            txtReferenciaNombreSoc.Text = "";
            ddlReferenciaRelacionNat.SelectedValue = "";
            ddlReferenciaRelacionSoc.SelectedValue = "";
        }
        void cargaFechaDeclaracionSRI()
        {
            try
            {
                string f = txtNIdentNat.Text.Substring(8, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                txtFechaDeclaracionSRINat.Text = gt.resultado;

            }
            catch
            {

            }

        }
        void cargaFechaDeclaracionMunicipio()
        {
            try
            {
                string f = txtNIdentNat.Text.Substring(9, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                txtFechaDeclaracionMunicipioNat.Text = gt.resultado;

            }
            catch
            {

            }

        }
        void cargaFechaDecSRI()
        {
            try
            {
                string f = txtNumIdSoc.Text.Substring(8, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                lblFechaDecSoc.Text = gt.resultado;

            }
            catch
            {

            }

        }

        void cargaFechaDecMunSoc()
        {
            try
            {
                string f = txtNumIdSoc.Text.Substring(9, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                lblFechaMunSoc.Text = gt.resultado;

            }
            catch
            {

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
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            lblIdCliente.Text = txtNombreC.Entries[0].Value;
            cargaCliente(idCli);

        }
        void MostrarClienteSeleccionado(int idCliente, string nombreCliente)
        {
            txtNombreC.Entries.Clear();
            if (idCliente <= 0 || string.IsNullOrWhiteSpace(nombreCliente))
                return;

            txtNombreC.Entries.Add(new AutoCompleteBoxEntry(nombreCliente, idCliente.ToString()));
        }
        void cargaCliente(int idCli)
        {
            try
            {
                limpiar();
                CleanControl(this.Controls);
                lblIdCliente.Text = idCli.ToString();
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                MostrarClienteSeleccionado(c.codCliente, c.nombreRazonSocial);
                try
                {
                    ddlCanal.SelectedValue = c.canal;
                }
                catch
                {

                }
                tipoRef.Visible = false;
                ddltipoRef.Visible = false;
                fecCad.Visible = false;
                txtFechaCaducidad.Visible = false;
                txtFechaReferido.Visible = false;
                lblReferidoFecIng.Visible = false;
                lblCaducidad.Visible = false;
                lblIngReferido.Visible = false;
                // Referidos independientes del canal: siempre visible y cargado en edicion
                pnlReferidoUnificado.Visible = true;
                txtReferidoGT.Text = c.referencia;
                CargarReferenciaCliente(c.referencia);
                try { ddltipoRef.SelectedValue = c.tipoReferido; } catch { }
                CargarReferidoActualUni(c.codCliente, c.referencia);

                try
                {
                    ddlCausaInac.SelectedValue = c.causaInactividad.ToString();
                }
                catch
                {

                }
                try
                {
                    cbxOrigen.SelectedValue = c.origen.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlContabilidad.SelectedValue = c.Contabilidad.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlDevolucion1.SelectedValue = c.DevolucionIva1.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlDevolucion2.SelectedValue = c.DevolucionIva2.ToString();
                }
                catch
                {

                }
                try
                {
                    cbxEstado.SelectedValue = c.estado;
                }
                catch
                {

                }

                //txtFechaCaducidad.SelectedDate = c.fechaCaducidadReferido;
                txtFechaDevIva1.SelectedDate = c.fechaDevIva1;
                txtFechaDevIva2.SelectedDate = c.fechaDevIva2;
                txtFechaIngreso.SelectedDate = c.fechaIngreso;
                txtFechaNomina.SelectedDate = c.fechaNomina;
                txtFechaIngEgr.SelectedDate = c.fechaReporte;
                SeleccionarGrupo(c.grupo);
                try
                {
                    ddlNomina.SelectedValue = c.nomina.ToString();
                }
                catch
                {

                }

                txtObservacion.Text = c.observaciones;
                txtReferidoGT.Text = c.referencia;
                CargarReferenciaCliente(c.referencia);
                try
                {
                    ddlIngEgr.SelectedValue = c.reporteIngresosEgresos.ToString();
                }
                catch
                {

                }

                txtTarifaConta.Text = c.tarifaConta.ToString();
                txtTarifaDevIva1.Text = c.tarifaDevIva1.ToString();
                txtTarifaDevIva2.Text = c.tarifaDevIva2.ToString();
                txtTarifaNomina.Text = c.tarifaNomina.ToString();
                txtTarifaIngEgr.Text = c.tarifaReporte.ToString();
                //try
                //{
                //    ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                //}
                //catch
                //{

                //}
                try
                {
                    ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                }
                catch
                {

                }
                try
                {
                    cbxTCliente.SelectedValue = c.tipo_cliente;
                }
                catch
                {

                }
                try
                {
                    cbxVendedor.SelectedValue = c.idVendedor.ToString();
                }
                catch
                {

                }
                if (c.tipo_cliente == "1")
                {
                    txtActividadNat.Text = c.actividadContribuyente;
                    txtApellidoM.Text = c.apellidoMaterno;
                    txtApellidoP.Text = c.apellidoPaterno;
                    //txtMovilNat.Text = c.celular;
                    //txtCorreoNat.Text = c.correo;
                    txtDireccionNat.Text = c.direccion;
                    try
                    {
                        ddlDiscapacidad.SelectedValue = c.discapacidad;
                    }
                    catch
                    {

                    }
                    txtFechaDeclaracionMunicipioNat.Text = c.fechaDeclaracionMun;
                    txtFechaDeclaracionSRINat.Text = c.fechaDeclaracionSRI;
                    txtFechaNac.SelectedDate = c.fechaNacimiento;
                    txtNombre1.Text = c.nombre1;
                    txtNombre2.Text = c.nombre2;
                    txtNombre.Text = c.nombreRazonSocial;
                    txtNIdentNat.Text = c.numeroIdentificacion;
                    try
                    {
                        ddlRegimenNat.SelectedValue = c.regimen.ToString();
                    }
                    catch
                    {

                    }
                    //txtTelfCNat.Text = c.telefonoConvencional;
                    try
                    {
                        cbxTIdentNat.SelectedValue = c.tipoIdentificacion;
                    }
                    catch
                    {

                    }
                }
                if (c.tipo_cliente == "2")
                {
                    //txtPersonaContactoSoc.Text = c.contactoEmpresa;
                    //txtDireccionSoc.Text = c.direccionOfi;
                    //txtEmailSoc.Text = c.emailOfi;
                    txtRazonSocialSoc.Text = c.nombreRazonSocial;
                    txtNumIdSoc.Text = c.numeroIdentificacion;
                    //txtCargoSoc.Text = c.profesion;
                    //txtTelefonoSoc.Text = c.telefonoOfi;
                    try
                    {
                        ddlTipoIdSoc.SelectedValue = c.tipoIdentificacion;
                    }
                    catch
                    {

                    }
                    try
                    {
                        ddlRegimenSoc.SelectedValue = c.regimen.ToString();
                    }
                    catch
                    {

                    }
                    lblFechaMunSoc.Text = c.fechaDeclaracionMun;
                    lblFechaDecSoc.Text = c.fechaDeclaracionSRI;
                    txtActividadSoc.Text = c.actividadContribuyente;
                    cargarContactos();
                }
                cargaFechaDeclaracionSRI();
                cargaFechaDeclaracionMunicipio();
                cargaFechaDecMunSoc();
                cargaFechaDecSRI();
                cargarUsuarios();
                NaturalSociedad();
                cargarPeriodicidadServ();
                CargarResumenCliente(idCli);

                //cargaractividades(IdCLi);
            }
            catch
            {

            }
        }
        protected void cbx_opcion_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
        protected void cbxTCliente_SelectedIndexChanged(object sender, EventArgs e)
        {
            NaturalSociedad();
        }
        void NaturalSociedad()
        {
            if (cbxTCliente.SelectedValue == "2")
            {
                Panel3.Visible = true;
                Panel4.Visible = false;
                cargarContactos();
                cargarCorreos("sociedad");
                cargarTelf("sociedad", "fijo");
                cargarTelf("sociedad", "movil");
            }
            if (cbxTCliente.SelectedValue == "1")
            {
                Panel3.Visible = false;
                Panel4.Visible = true;
                cargarCorreos("natural");
                cargarTelf("natural", "fijo");
                cargarTelf("natural", "movil");
            }
        }
        protected void ddlDiscapacidad_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlDiscapacidad.SelectedValue == "SI")
            {
                lblPorcDis.Visible = true;
                txtPorcDiscapacidad.Visible = true;
            }
            else
            {
                lblPorcDis.Visible = false;
                txtPorcDiscapacidad.Visible = false;
            }
        }

        protected void txtFechaNac_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e)
        {
            CalculaEdad();
        }
        void CalculaEdad()
        {
            Clases.sqlMetodos edad = new Clases.sqlMetodos();
            lblEdad.Text = edad.CalcularEdad(Convert.ToDateTime(txtFechaNac.SelectedDate), DateTime.Now).ToString();
            if (v.validaNumInt(lblEdad.Text) >= 65)
            {
                lblTerceraEdad.Text = "SI";
            }
            else
            {
                lblTerceraEdad.Text = "NO";
            }
        }

        protected void RadGrid2_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            lblIdClaves.Text = item["sec"].Text;
            if (e.CommandName == "Editar")
            {

                string password = HttpUtility.HtmlDecode(item["password"].Text);
                txtContrasena.Text = password == "\u00A0" ? "" : password;
                txtUsuario.Text = item["nombreusuario"].Text;
                string adicional = HttpUtility.HtmlDecode(item["adicional"].Text);
                txtAdicional.Text = adicional == "\u00A0" ? "" : adicional;
                string datosAdicionales = HttpUtility.HtmlDecode(item["datosadicionales"].Text);
                txtDatosAdicionales.Text = datosAdicionales == "\u00A0" ? "" : datosAdicionales;
                SeleccionarInstitucion(HttpUtility.HtmlDecode(item["institucion"].Text));
            }
            if (e.CommandName == "Eliminar")
            {
                if (FilaPorSec(TablaPendiente(PendClavesKey), v.validaNumInt(lblIdClaves.Text)) != null)
                {
                    QuitarPendiente(PendClavesKey, v.validaNumInt(lblIdClaves.Text));
                    LimpiarCamposClaves();
                    cargarUsuarios();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("delete from CLIENTEPASSWORD where sec = " + lblIdClaves.Text + "", null);
                    LimpiarCamposClaves();
                }
                catch
                {


                }
            }
            cargarUsuarios();
        }

        void cargarUsuarios()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable datos = new DataTable();
            datos.Columns.Add("sec", typeof(int));
            datos.Columns.Add("institucion", typeof(string));
            datos.Columns.Add("nombreusuario", typeof(string));
            datos.Columns.Add("adicional", typeof(string));
            datos.Columns.Add("datosadicionales", typeof(string));
            datos.Columns.Add("password", typeof(string));
            try
            {
                if (v.validaNumInt(lblIdCliente.Text) > 0)
                {
                    DataTable existentes = sql.EjecutarConsulta("select sec, Institucion as institucion, nombreusuario, adicional, DatosAdicionales as datosadicionales, Password as password from CLIENTEPASSWORD where idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                    foreach (DataRow row in existentes.Rows)
                    {
                        int sec = v.validaNumInt(row["sec"].ToString());
                        if (FilaPorSec(TablaPendiente(PendClavesKey), sec) == null)
                            datos.Rows.Add(sec, row["institucion"].ToString(), row["nombreusuario"].ToString(), row["adicional"].ToString(), row["datosadicionales"].ToString(), row["password"].ToString());
                    }
                }
            }
            catch
            {

            }
            foreach (DataRow row in TablaPendiente(PendClavesKey).Rows)
                datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["institucion"].ToString(), row["nombreusuario"].ToString(), row["adicional"].ToString(), row["datosadicionales"].ToString(), row["password"].ToString());
            RadGrid2.DataSource = datos;
            RadGrid2.DataBind();
        }

        protected void txtNIdentNat_TextChanged(object sender, EventArgs e)
        {
            Datos.validaciones va = new Datos.validaciones();
            if (txtNIdentNat.Text.Trim() != "")
            {
                int idCli = 0;
                idCli = va.validaExistenciCedula(txtNIdentNat.Text);
                if (idCli != 0 && idCli != v.validaNumInt(lblIdCliente.Text))
                {
                    Mensaje("Cliente existente, revise en edición");
                    txtNIdentNat.Focus();
                }
                else
                {
                    cargaFechaDeclaracionSRI();
                    cargaFechaDeclaracionMunicipio();
                    cargaFechaDecMunSoc();
                    cargaFechaDecSRI();
                }
            }

        }

        protected void txtNumIdSoc_TextChanged(object sender, EventArgs e)
        {
            Datos.validaciones va = new Datos.validaciones();
            if (txtNumIdSoc.Text.Trim() != "")
            {
                int idCli = 0;
                idCli = va.validaExistenciCedula(txtNumIdSoc.Text);
                if (idCli != 0 && idCli != v.validaNumInt(lblIdCliente.Text))
                {
                    Mensaje("Cliente existente, revise en edición");
                    txtNumIdSoc.Focus();
                }
                else
                {
                    cargaFechaDeclaracionSRI();
                    cargaFechaDeclaracionMunicipio();
                    cargaFechaDecMunSoc();
                    cargaFechaDecSRI();
                }
            }

        }


        Boolean grabaContacto()
        {
            AgregarContactoMemoria(false, false);
            return true;
        }
        void cargarContactos()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable contactos = new DataTable();
            contactos.Columns.Add("sec", typeof(int));
            contactos.Columns.Add("nombre", typeof(string));
            contactos.Columns.Add("cargo", typeof(string));
            contactos.Columns.Add("email", typeof(string));
            contactos.Columns.Add("telefono", typeof(string));
            contactos.Columns.Add("movil", typeof(string));
            contactos.Columns.Add("direccion", typeof(string));
            if (v.validaNumInt(lblIdCliente.Text) > 0)
            {
                try
                {
                    string consulta = "select sec, nombre, cargo, telefono, movil, email, estado,direccion from GTCONTACTOS where idCliente = " + lblIdCliente.Text + " and estado = 'true'";
                    DataTable dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                    for (int i = 0; i < dt.Rows.Count; i++)
                    {
                        int idContacto = v.validaNumInt(dt.Rows[i][0].ToString());
                        if (FilaPorSec(TablaPendiente(PendContactosKey), idContacto) != null)
                            continue;
                        string telefono = "";
                        string movil = "";
                        string email = "";
                        DataTable telf = sql.EjecutarConsulta("SELECT descripcion,tipo from gtTelefonosParam where idContacto = " + idContacto + " and area = 'sociedad' and estado = 'true'", null).Tables[0];
                        for (int j = 0; j < telf.Rows.Count; j++)
                        {
                            if (telf.Rows[j][1].ToString() == "fijo")
                                telefono = telefono == "" ? telf.Rows[j][0].ToString() : telefono + " / " + telf.Rows[j][0].ToString();
                            if (telf.Rows[j][1].ToString() == "movil")
                                movil = movil == "" ? telf.Rows[j][0].ToString() : movil + " / " + telf.Rows[j][0].ToString();
                        }
                        DataTable emailDt = sql.EjecutarConsulta("SELECT descripcion from gtemailParam where idContacto = " + idContacto + " and area = 'sociedad' and estado = 'true'", null).Tables[0];
                        for (int j = 0; j < emailDt.Rows.Count; j++)
                        {
                            email = email == "" ? emailDt.Rows[j][0].ToString() : email + " / " + emailDt.Rows[j][0].ToString();
                        }
                        contactos.Rows.Add(idContacto, dt.Rows[i][1].ToString(), dt.Rows[i][2].ToString(), email, telefono, movil, dt.Rows[i][7].ToString());
                    }
                }
                catch
                {
                }
            }

            foreach (DataRow row in TablaPendiente(PendContactosKey).Rows)
            {
                int sec = v.validaNumInt(row["sec"].ToString());
                string email = "";
                string telefono = "";
                string movil = "";
                foreach (DataRow correo in TablaPendiente(PendCorreosKey).Rows)
                {
                    if (correo["area"].ToString() == "sociedad" && v.validaNumInt(correo["idContacto"].ToString()) == sec)
                        email = email == "" ? correo["descripcion"].ToString() : email + " / " + correo["descripcion"].ToString();
                }
                foreach (DataRow tel in TablaPendiente(PendTelefonosKey).Rows)
                {
                    if (tel["area"].ToString() == "sociedad" && v.validaNumInt(tel["idContacto"].ToString()) == sec)
                    {
                        if (tel["tipo"].ToString() == "fijo")
                            telefono = telefono == "" ? tel["descripcion"].ToString() : telefono + " / " + tel["descripcion"].ToString();
                        if (tel["tipo"].ToString() == "movil")
                            movil = movil == "" ? tel["descripcion"].ToString() : movil + " / " + tel["descripcion"].ToString();
                    }
                }
                contactos.Rows.Add(sec, row["nombre"].ToString(), row["cargo"].ToString(), email, telefono, movil, row["direccion"].ToString());
            }
            RadGrid3.DataSource = contactos;
            RadGrid3.DataBind();
        }
     
        protected void RadGrid3_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            lblIdContacto.Text = item["sec"].Text;
            if (e.CommandName == "Editar")
            {

                txtCargoSoc.Text = Server.HtmlDecode(item["cargo"].Text);
                txtPersonaContactoSoc.Text = Server.HtmlDecode(item["nombre"].Text);
                //txtEmailSoc.Text = Server.HtmlDecode(item["email"].Text);
                //txtTelefonoSoc.Text = Server.HtmlDecode(item["telefono"].Text);
                //txtMovilSoc.Text = Server.HtmlDecode(item["movil"].Text);
                txtDireccionSoc.Text = Server.HtmlDecode(item["direccion"].Text);
            }
            if (e.CommandName == "Eliminar")
            {
                int idContacto = v.validaNumInt(lblIdContacto.Text);
                if (FilaPorSec(TablaPendiente(PendContactosKey), idContacto) != null)
                {
                    QuitarPendiente(PendContactosKey, idContacto);
                    cargarContactos();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTCONTACTOS SET estado = 'false' where sec = " + lblIdContacto.Text + "", null);
                }
                catch
                {
                }
            }
            cargarContactos();
            cargarCorreos("sociedad");
            cargarTelf("sociedad", "fijo");
            cargarTelf("sociedad", "movil");
        }

        protected void btnCorreo_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtCorreoNat.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese email del cliente')", true);
                return;
            }
            if (!EmailValido(txtCorreoNat.Text))
            {
                Mensaje("Ingrese un correo electrónico válido");
                return;
            }
            grabaCorreo();
        }
        void cargarCorreos(string area)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable datos = new DataTable();
            datos.Columns.Add("sec", typeof(int));
            datos.Columns.Add("descripcion", typeof(string));
            if (v.validaNumInt(lblIdCliente.Text) > 0 || v.validaNumInt(lblIdContacto.Text) > 0)
            {
                try
                {
                    string consulta = area == "natural"
                        ? "select sec, descripcion from GTEMAILPARAM where idCliente = " + lblIdCliente.Text + " and estado = 'true' and area = 'natural'"
                        : "select sec, descripcion from GTEMAILPARAM where idContacto = " + lblIdContacto.Text + " and estado = 'true' and area = 'sociedad'";
                    DataTable existentes = sql.EjecutarConsulta(consulta, null).Tables[0];
                    foreach (DataRow row in existentes.Rows)
                        datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["descripcion"].ToString());
                }
                catch
                {
                }
            }
            int idContacto = v.validaNumInt(lblIdContacto.Text);
            foreach (DataRow row in TablaPendiente(PendCorreosKey).Rows)
            {
                if (row["area"].ToString() == area && (area == "natural" || v.validaNumInt(row["idContacto"].ToString()) == idContacto))
                    datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["descripcion"].ToString());
            }
            if (area == "natural")
            {
                rdgCorreo.DataSource = datos;
                rdgCorreo.DataBind();
            }
            if (area == "sociedad")
            {
                rdgCorreo0.DataSource = datos;
                rdgCorreo0.DataBind();
            }
        }

        void CargarResumenCliente(int idCli)
        {
            try
            {
                lnkAccionVentaSuperior.NavigateUrl = "~/GestionTributaria/GTVENTAS.aspx?idCli=" + idCli;
                lnkAccionCotizacionSuperior.NavigateUrl = "~/GestionTributaria/GTVENTAS.aspx?idCli=" + idCli + "&modo=COTIZACION";
                lblIdCliente.Text = idCli.ToString();
            }
            catch
            {
            }
        }

        void grabaCorreo()
        {
            AgregarCorreoMemoria("natural", txtCorreoNat.Text, 0);
            txtCorreoNat.Text = "";
        }
        protected void rdgCorreo_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendCorreosKey, id);
                    cargarCorreos("natural");
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTEMAILPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarCorreos("natural");
        }

        protected void btnTelfFijo_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtTelfCNat.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese teléfono del cliente')", true);
                return;
            }
            grabaTelf();
        }
        void grabaTelf()
        {
            AgregarTelefonoMemoria("natural", "fijo", txtTelfCNat.Text, 0);
            txtTelfCNat.Text = "";
        }
        void cargarTelf(string area, string tipo)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable datos = new DataTable();
            datos.Columns.Add("sec", typeof(int));
            datos.Columns.Add("descripcion", typeof(string));
            if (v.validaNumInt(lblIdCliente.Text) > 0 || v.validaNumInt(lblIdContacto.Text) > 0)
            {
                try
                {
                    string consulta = area == "natural"
                        ? "select sec, descripcion from GTTELEFONOSPARAM where idCliente = " + lblIdCliente.Text + " and estado = 'true' and area = '" + area + "' and tipo = '" + tipo + "'"
                        : "select sec, descripcion from GTTELEFONOSPARAM where idContacto = " + lblIdContacto.Text + " and estado = 'true' and area = '" + area + "' and tipo = '" + tipo + "'";
                    DataTable existentes = sql.EjecutarConsulta(consulta, null).Tables[0];
                    foreach (DataRow row in existentes.Rows)
                        datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["descripcion"].ToString());
                }
                catch
                {
                }
            }
            int idContacto = v.validaNumInt(lblIdContacto.Text);
            foreach (DataRow row in TablaPendiente(PendTelefonosKey).Rows)
            {
                if (row["area"].ToString() == area && row["tipo"].ToString() == tipo && (area == "natural" || v.validaNumInt(row["idContacto"].ToString()) == idContacto))
                    datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["descripcion"].ToString());
            }
            if (tipo == "fijo" && area == "natural")
            {
                rdgTelfFijo.DataSource = datos;
                rdgTelfFijo.DataBind();
            }
            if (tipo == "movil" && area == "natural")
            {
                rdgTelfMovil.DataSource = datos;
                rdgTelfMovil.DataBind();
            }
            if (tipo == "fijo" && area == "sociedad")
            {
                rdgTelfFijo0.DataSource = datos;
                rdgTelfFijo0.DataBind();
            }
            if (tipo == "movil" && area == "sociedad")
            {
                rdgTelfMovil0.DataSource = datos;
                rdgTelfMovil0.DataBind();
            }
        }

        protected void rdgTelfFijo_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendTelefonosKey, id);
                    cargarTelf("natural", "fijo");
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTTELEFONOSPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarTelf("natural", "fijo");
        }

        protected void btnTelfMovil_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtMovilNat.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese teléfono móvil del cliente')", true);
                return;
            }
            if (!MovilValido(txtMovilNat.Text, "El teléfono móvil"))
                return;
            grabaTelfMovil();
        }
        void grabaTelfMovil()
        {
            AgregarTelefonoMemoria("natural", "movil", txtMovilNat.Text, 0);
            txtMovilNat.Text = "";
        }
        protected void rdgTelfMovil_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendTelefonosKey, id);
                    cargarTelf("natural", "movil");
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTTELEFONOSPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarTelf("natural", "movil");
        }

        protected void btnCorreo0_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtPersonaContactoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese nombre del contacto')", true);
                return;
            }
            if (txtEmailSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese email del contacto')", true);
                return;
            }
            if (!EmailValido(txtEmailSoc.Text))
            {
                Mensaje("Ingrese un correo electrónico válido");
                return;
            }
            grabaCorreoCon();
        }
        void grabaCorreoCon()
        {
            if (v.validaNumInt(lblIdContacto.Text) == 0)
            {
                if (grabaContacto() == false)
                    return;
            }
            AgregarCorreoMemoria("sociedad", txtEmailSoc.Text, v.validaNumInt(lblIdContacto.Text));
            txtEmailSoc.Text = "";
            cargarContactos();
        }
        protected void btnTelfFijo0_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtPersonaContactoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese nombre del contacto')", true);
                return;
            }
            if (txtTelefonoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese teléfono del contacto')", true);
                return;
            }
            grabaTelfCon();
        }
        void grabaTelfCon()
        {

            if (v.validaNumInt(lblIdContacto.Text) == 0)
            {
                if (grabaContacto() == false)
                    return;
            }
            AgregarTelefonoMemoria("sociedad", "fijo", txtTelefonoSoc.Text, v.validaNumInt(lblIdContacto.Text));
            txtTelefonoSoc.Text = "";
            cargarContactos();
        }
        protected void btnTelfMovil0_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtPersonaContactoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese nombre del contacto')", true);
                return;
            }
            if (txtMovilSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese teléfono móvil del contacto')", true);
                return;
            }
            if (!MovilValido(txtMovilSoc.Text, "El teléfono móvil del contacto"))
                return;
            grabaMovilCon();
        }
        void grabaMovilCon()
        {
            if (v.validaNumInt(lblIdContacto.Text) == 0)
            {
                if (grabaContacto() == false)
                    return;
            }
            AgregarTelefonoMemoria("sociedad", "movil", txtMovilSoc.Text, v.validaNumInt(lblIdContacto.Text));
            txtMovilSoc.Text = "";
            cargarContactos();
        }
        protected void rdgCorreo0_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendCorreosKey, id);
                    cargarCorreos("sociedad");
                    cargarContactos();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTEMAILPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarCorreos("sociedad");
            cargarContactos();
        }

        protected void rdgTelfFijo0_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendTelefonosKey, id);
                    cargarTelf("sociedad", "fijo");
                    cargarContactos();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTTELEFONOSPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarTelf("sociedad", "fijo");
            cargarContactos();
        }

        protected void rdgTelfMovil0_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int id = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Eliminar")
            {
                if (id < 0)
                {
                    QuitarPendiente(PendTelefonosKey, id);
                    cargarTelf("sociedad", "movil");
                    cargarContactos();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("UPDATE GTTELEFONOSPARAM SET estado = 'false' where sec = " + id + "", null);
                }
                catch
                {
                }
            }
            cargarTelf("sociedad", "movil");
            cargarContactos();
        }



        protected void btnAgregar0_Click(object sender, ImageClickEventArgs e)
        {
            if (txtPersonaContactoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese nombre del contacto')", true);
                return;
            }
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            AgregarContactoMemoria(true, true);
        }

        protected void ImageButton3_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (txtNomInst.Text.Trim() == "" && txtUsuario.Text.Trim() == "" && txtContrasena.Text.Trim() == "" && v.validaNumInt(lblIdClaves.Text) == 0)
                return;
            grabaClaves();
        }
        void grabaClaves()
        {
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            int sec = v.validaNumInt(lblIdClaves.Text);
            if (!InstitucionCredencialCompleta() || txtUsuario.Text.Trim() == "" || (txtContrasena.Text.Trim() == "" && sec <= 0))
            {
                string mensaje = ddlInstitucion.SelectedValue == ValorOtraInstitucion
                    ? "Seleccione el sistema de facturación y complete usuario y contraseña."
                    : "Es necesario llenar institución, usuario y contraseña.";
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + mensaje + "')", true);
                return;
            }
            Datos.CLIENTEPASSWORD clave = sec > 0
                ? db.CLIENTEPASSWORD.FirstOrDefault(a => a.sec == sec && a.idCliente == idCliente)
                : null;

            if (clave == null)
            {
                clave = new Datos.CLIENTEPASSWORD();
                db.CLIENTEPASSWORD.Add(clave);
            }

            string password = txtContrasena.Text.Trim();
            if (password == "" && sec > 0)
                password = clave.Password;

            clave.Institucion = InstitucionSeleccionada();
            clave.NombreUsuario = txtUsuario.Text.Trim();
            clave.adicional = ddlInstitucion.SelectedValue == ValorOtraInstitucion ? "" : txtAdicional.Text.Trim();
            clave.DatosAdicionales = ddlInstitucion.SelectedValue == ValorOtraInstitucion
                ? Clases.AccesosFacturacion.DatosAcceso(ddlSistemaFacturacion.SelectedValue, txtDatosAdicionales.Text)
                : txtDatosAdicionales.Text.Trim();
            clave.Password = password;
            clave.idCliente = idCliente;
            db.SaveChanges();

            try
            {
                int userId = v.validaNumInt(Convert.ToString(Session["userId"]));
                Cliente360ActividadService.Registrar(idCliente, userId, "Actualización de credenciales",
                    "Se actualizó la credencial de acceso de " + (clave.Institucion ?? "institución") + ".");
            }
            catch { }

            if (sec != 0)
                QuitarPendiente(PendClavesKey, sec);
            LimpiarCamposClaves();
            cargarUsuarios();
        }
        protected void ImageButton4_Click(object sender, ImageClickEventArgs e)
        {
            if (grabarClienteGeneral() == true)
            {
                CapturarCamposPendientesAntesGuardar();
                GuardarPendientesCliente();
                limpiar();
                CleanControl(this.Controls);
                ddlPeriodicidad.SelectedIndex = 0;
                ddlServicio.SelectedIndex = 0;
                cargaServicios();
            }
        }

        protected void btnGuardarSuperior_Click(object sender, EventArgs e)
        {
            ImageButton4_Click(sender, null);
        }

        protected void OcultarServiciosClienteEnComercial(object sender, EventArgs e)
        {
            ((System.Web.UI.Control)sender).Visible = !string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        protected void ddlCanal_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Ocultar siempre TIPO REFERIDO (duplicado de PARENTESCO DEL REFERIDO) y fechas manuales
            tipoRef.Visible = false;
            ddltipoRef.Visible = false;
            fecCad.Visible = false;
            txtFechaCaducidad.Visible = false;
            txtFechaReferido.Visible = false;
            lblReferidoFecIng.Visible = false;
            lblCaducidad.Visible = false;
            lblIngReferido.Visible = false;
            // Referidos independientes del canal: siempre disponible (opcional)
            pnlReferidoUnificado.Visible = true;
        }

        private void CargarReferidoActualUni(int codCliente, string referenciaLegacy)
        {
            var res = AspxMvc.Clases.ReferidosRelacionesService.ObtenerResumenReferenteDeCliente(codCliente);
            if (res.TieneReferente)
            {
                hfRefTipoUni.Value = res.TipoReferenteCodigo;
                hfRefIdUni.Value = Convert.ToString(res.ReferenteClienteId ?? res.ReferenteVendedorId ?? res.ReferenteExternoId ?? 0);
                hfRefNombreUni.Value = res.ReferenteNombre + (string.IsNullOrEmpty(res.ReferenteIdentificacion) ? "" : " (" + res.ReferenteIdentificacion + ")");
                if (ddlRefParentescoUni.Items.FindByValue(res.Parentesco ?? string.Empty) != null)
                    ddlRefParentescoUni.SelectedValue = res.Parentesco ?? string.Empty;

                txtReferidosResumenUni.Text = string.Format("{0} ({1}){2}", res.ReferenteNombre, res.TipoReferente,
                    string.IsNullOrEmpty(res.Parentesco) ? "" : " - " + res.Parentesco);
                lblRefVigenciaAutoUni.Text = res.FechaIngresoReferido.HasValue && res.FechaCaducidadReferido.HasValue
                    ? string.Format("Vigencia automática: {0:dd/MM/yyyy} a {1:dd/MM/yyyy} ({2})", res.FechaIngresoReferido, res.FechaCaducidadReferido, res.EstadoVigencia)
                    : string.Empty;
            }
            else
            {
                hfRefTipoUni.Value = string.Empty;
                hfRefIdUni.Value = string.Empty;
                hfRefNombreUni.Value = string.Empty;
                txtReferidosResumenUni.Text = (referenciaLegacy ?? string.Empty).Trim();
                lblRefVigenciaAutoUni.Text = res.FechaIngresoReferido.HasValue && res.FechaCaducidadReferido.HasValue
                    ? string.Format("Fechas heredadas: {0:dd/MM/yyyy} a {1:dd/MM/yyyy} ({2})", res.FechaIngresoReferido, res.FechaCaducidadReferido, res.EstadoVigencia)
                    : string.Empty;
            }
        }

        private void GuardarRelacionReferidoUni(int codClienteReferido, int usuarioId, out string mensaje)
        {
            mensaje = string.Empty;
            string selTipo = (hfRefTipoUni.Value ?? string.Empty).Trim().ToUpperInvariant();
            string tipoSvc = selTipo == "NUEVO_EXTERNO" ? AspxMvc.Clases.ReferidosRelacionesService.TipoExterno : selTipo;
            int? refeCli = null, refeVend = null, refeExt = null;
            int tmp;
            if (int.TryParse(hfRefIdUni.Value, out tmp) && tmp > 0)
            {
                if (selTipo == "CLIENTE") refeCli = tmp;
                else if (selTipo == "ASESOR") refeVend = tmp;
                else if (selTipo == "EXTERNO") refeExt = tmp;
            }

            bool ok = AspxMvc.Clases.ReferidosRelacionesService.GuardarReferenteParaCliente(
                codClienteReferido,
                tipoSvc,
                refeCli,
                refeVend,
                refeExt,
                txtRefExtNombreUni.Text,
                txtRefExtIdUni.Text,
                txtRefExtTelUni.Text,
                txtRefExtCorreoUni.Text,
                txtRefExtObsUni.Text,
                ddlRefParentescoUni.SelectedValue,
                usuarioId,
                out mensaje);

            if (ok)
            {
                txtRefExtNombreUni.Text = string.Empty;
                txtRefExtIdUni.Text = string.Empty;
                txtRefExtTelUni.Text = string.Empty;
                txtRefExtCorreoUni.Text = string.Empty;
                txtRefExtObsUni.Text = string.Empty;
                CargarReferidoActualUni(codClienteReferido, txtReferidoGT.Text);
            }
        }

        protected void txtFechaCaducidad_SelectedDateChanged(object sender, Telerik.Web.UI.Calendar.SelectedDateChangedEventArgs e)
        {
            if (txtFechaCaducidad.SelectedDate != null)
            {
                if (txtFechaCaducidad.SelectedDate < DateTime.Today)
                {
                    lblCaducidad.Text = "Caducado";
                }
                else
                {
                    lblCaducidad.Text = "";
                }
            }
        }

        //protected void ddlPeriodicidad_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    cargaServicios();
        //}
        void cargaServicios()//int idPeriodo
        {
            string cond = "";
            if (ddlServicio.SelectedValue == "1")
                cond = " where ivaPeriodicidadG like '%" + ddlPeriodicidad.SelectedValue + "%' and general = 'true'";
            if (ddlServicio.SelectedValue == "2")
                cond = " where ivaPeriodicidadP like '%" + ddlPeriodicidad.SelectedValue + "%' and periodico = 'true'";
            if (ddlServicio.SelectedValue == "3")
                cond = " where ivaPeriodicidadD like '%" + ddlPeriodicidad.SelectedValue + "%' and devolucion = 'true'";


            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();

                    DataTable servicios = sql.EjecutarConsulta("select * from gtServicios " + cond + "", null).Tables[0];
                    if (EsTipoContabilidad())
                        servicios = AplicarServiciosContabilidad(servicios);
                    cbxServicios.DataSource = servicios;// db.GTIVAPERIODICIDAD.Where(a => a.tipo.Contains("ivaPer")).ToList();
                    cbxServicios.DataTextField = "descripcion";
                    cbxServicios.DataValueField = "idServicio";
                    cbxServicios.DataBind();
                    cbxServicios.Items.Insert(0, new ListItem("Seleccione servicio", ""));
                }
                catch
                {

                }
            }

        }

        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaServicios();
        }

        protected void ImageButton5_Click(object sender, ImageClickEventArgs e)
        {
            if (v.validaNumInt(lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un cliente.')", true);
                return;
            }
            if (cbxServicios.SelectedValue == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un servicio.')", true);
                return;
            }
            if (!ComboSeleccionado(ddlPeriodicidad))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione periodicidad.')", true);
                return;
            }
            grabaPeriodicidad();
        }
        void grabaPeriodicidad()
        {
            AgregarServicioMemoria(true);
        }
        DataTable ObtenerPeriodicidadServData()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable datos = new DataTable();
            datos.Columns.Add("sec", typeof(int));
            datos.Columns.Add("periodicidad", typeof(string));
            datos.Columns.Add("ServicioTipo", typeof(string));
            datos.Columns.Add("Servicio", typeof(string));
            datos.Columns.Add("fechaInicioServicio", typeof(string));
            try
            {
                if (v.validaNumInt(lblIdCliente.Text) > 0)
                {
                    DataTable existentes = sql.EjecutarConsulta("select sec, (SELECT descripcion tipo FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio,CONVERT(VARCHAR, fechaInicioServicio, 103) as fechaInicioServicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'", null).Tables[0];
                    foreach (DataRow row in existentes.Rows)
                    {
                        int sec = v.validaNumInt(row["sec"].ToString());
                        if (FilaPorSec(TablaPendiente(PendServiciosKey), sec) == null)
                            datos.Rows.Add(sec, row["Periodicidad"].ToString(), row["ServicioTipo"].ToString(), row["Servicio"].ToString(), row["fechaInicioServicio"].ToString());
                    }
                }
            }
            catch
            {

            }
            foreach (DataRow row in TablaPendiente(PendServiciosKey).Rows)
                datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["periodicidad"].ToString(), row["ServicioTipo"].ToString(), row["Servicio"].ToString(), row["fechaInicioServicio"].ToString());
            return datos;
        }

        void cargarPeriodicidadServ(bool limpiarSelector = true)
        {
            DataTable datos = ObtenerPeriodicidadServData();
            RadGrid4.DataSource = datos;
            RadGrid4.DataBind();
            if (limpiarSelector)
                ddlPeriodicidad.SelectedIndex = 0;
        }

        protected void RadGrid4_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGrid4.DataSource = ObtenerPeriodicidadServData();
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicio.DataSource = db.GTSERVICIOTIPO.ToList();
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idTipoServicio";
                ddlServicio.DataBind();
                ddlServicio.Items.Insert(0, "Seleccione tipo servicio");
            }
        }

        protected void RadGrid4_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            int id = v.validaNumInt(item["sec"].Text);
            lblIdServ.Text = item["sec"].Text;
            sqlMetodos sql = new sqlMetodos();
            bool mantenerEdicion = false;
            DataRow pendiente = FilaPorSec(TablaPendiente(PendServiciosKey), id);
            if (pendiente != null)
            {
                if (e.CommandName == "Eliminar")
                {
                    QuitarPendiente(PendServiciosKey, id);
                    lblIdServ.Text = "";
                    cargarPeriodicidadServ();
                }
                if (e.CommandName == "Editar")
                {
                    mantenerEdicion = true;
                    try
                    {
                        ddlPeriodicidad.SelectedValue = pendiente["idPeriodicidad"].ToString();
                    }
                    catch
                    {
                    }
                    try
                    {
                        ddlServicio.SelectedValue = pendiente["idServicioTipo"].ToString();
                    }
                    catch
                    {
                    }
                    cargaServicios();
                    try
                    {
                        cbxServicios.SelectedValue = pendiente["idServicio"].ToString();
                    }
                    catch
                    {
                    }
                    DateTime fecha;
                    txtInicioServicio.SelectedDate = DateTime.TryParse(pendiente["fechaInicioServicio"].ToString(), out fecha) ? fecha : (DateTime?)null;
                    txtObs.Text = pendiente["observacion"].ToString();
                }
                if (!mantenerEdicion)
                    cargarPeriodicidadServ();
                return;
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (e.CommandName == "Eliminar")
                {
                    sql.EjecutarConsulta("update GTCLIENTEPERIODSERV set estado = 'false' where sec = " + id + "", null);
                    lblIdServ.Text = "";
                }
                if (e.CommandName == "Editar")
                {
                    var serv = db.GTCLIENTEPERIODSERV.Single(a => a.sec == id);
                    mantenerEdicion = true;
                    try
                    {
                        txtInicioServicio.SelectedDate = serv.fechaInicioServicio;
                    }
                    catch
                    {

                    }
                    try
                    {
                        ddlPeriodicidad.SelectedValue = serv.idPeriodicidad.ToString();
                    }
                    catch 
                    {

                       
                    }
                    try
                    {
                        ddlServicio.SelectedValue = serv.idServicioTipo.ToString();
                    }
                    catch
                    {
                    }
                    cargaServicios();
                    try
                    {
                        cbxServicios.SelectedValue = serv.idServicio.ToString();
                    }
                    catch
                    {
                    }
                }
                cargarPeriodicidadServ(!mantenerEdicion);
            }
        }
        protected void cbxEstado_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cbxEstado.SelectedValue == "I")
            {
                lblInactividad.Visible = true;
                ddlCausaInac.Visible = true;
            }
            else
            {
                lblInactividad.Visible = false;
                ddlCausaInac.Visible = false;
            }
        }
    }
}
public class contactoObj
{
    int sec;
    string nombre;
    string cargo;
    string telefono;
    string movil;
    string email;
    string direccion;
    public int Sec { get => sec; set => sec = value; }
    public string Nombre { get => nombre; set => nombre = value; }
    public string Cargo { get => cargo; set => cargo = value; }
    public string Telefono { get => telefono; set => telefono = value; }
    public string Movil { get => movil; set => movil = value; }
    public string Email { get => email; set => email = value; }
    public string Direccion { get => direccion; set => direccion = value; }
}
