using AspxMvc.Clases;
using System;
using System.Configuration;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using OpenXmlCell = DocumentFormat.OpenXml.Spreadsheet.Cell;
using OpenXmlCellValues = DocumentFormat.OpenXml.Spreadsheet.CellValues;
using OpenXmlRow = DocumentFormat.OpenXml.Spreadsheet.Row;
using OpenXmlSheet = DocumentFormat.OpenXml.Spreadsheet.Sheet;
using OpenXmlSharedStringItem = DocumentFormat.OpenXml.Spreadsheet.SharedStringItem;
using Telerik.Web.UI;
namespace AspxMvc
{
    public partial class Formulario_web1 : System.Web.UI.Page
    {
        private const string ValorOtraInstitucion = "__OTROS__";
        private const string SeparadorSistemaFacturacion = " | Sistema de facturacion: ";
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        private string urlContinuacionOportunidad;
        private static readonly bool OmitirValidacionesFormularioTemporalmente = true;
        private static readonly string[] OpcionesReferenciaRelacion = new string[]
        {
            "hija de", "hijo de", "sobrina de", "sobrino de", "padre de", "madre de",
            "hermana de", "hermano de", "tia de", "tio de", "prima de", "primo de",
            "abuela de", "abuelo de", "nieta de", "nieto de", "esposa de", "esposo de"
        };
        protected void Page_Load(object sender, EventArgs e)
        {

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

                    if (string.IsNullOrEmpty(Request.QueryString["nhcl"]))
                    {
                        txtFechaIngreso.SelectedDate = DateTime.Today;
                        if (cbxTCliente.Items.FindByValue("1") != null)
                        {
                            cbxTCliente.SelectedValue = "1";
                            cbxTCliente_SelectedIndexChanged(null, null);
                        }
                    }

                    CargarClienteDesdeOportunidad();
                    CargarDatosDesdePreanalisis();
                    CargarClienteDesdeCotizacionMc(idUser);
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
            if (!string.IsNullOrWhiteSpace(urlContinuacionOportunidad))
                return;

            if (!IsPostBack || hdnPasoCliente == null)
                return;

            string[] partes = (hdnPasoCliente.Value ?? string.Empty).Split('|');
            string seccion = partes.Length > 0 ? partes[0] : "sec-informacion-general";
            int paso = partes.Length > 1 ? v.validaNumInt(partes[1]) : 1;
            if (seccion != "sec-informacion-general" && seccion != "sec-credenciales" && seccion != "sec-servicios")
            {
                seccion = "sec-informacion-general";
                paso = 1;
            }

            ScriptManager.RegisterStartupScript(this, GetType(), "restaurarPasoCliente",
                "window.setTimeout(function(){ updateTabs('" + seccion + "'," + paso + ",true); },0);", true);
        }

        protected override void OnPreRenderComplete(EventArgs e)
        {
            base.OnPreRenderComplete(e);
            if (!string.IsNullOrWhiteSpace(urlContinuacionOportunidad))
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "continuarOportunidad",
                    "window.location.replace(" + HttpUtility.JavaScriptStringEncode(urlContinuacionOportunidad, true) + ");", true);
            }
        }

        private int OportunidadOrigenId
        {
            get { return v.validaNumInt(Request.QueryString["oportunidadId"]); }
        }

        private string DestinoOportunidad
        {
            get
            {
                string destino = (Request.QueryString["destino"] ?? string.Empty).Trim().ToUpperInvariant();
                return destino == "VENTA" || destino == "DEVOLUCIONES" || destino == "COTIZACION" ? destino : string.Empty;
            }
        }

        private int CotizacionOrigenOportunidadId
        {
            get { return v.validaNumInt(Request.QueryString["cotizacionId"]); }
        }

        private const string OportunidadDisponibleParaCliente = @"
            AND (o.Etapa='GANADA' OR (o.Etapa='COTIZACION' AND EXISTS (
                SELECT 1 FROM dbo.GTCLIENTESSERVICIOS q
                WHERE q.sec=@cotizacion AND q.OportunidadId=o.Id AND q.idCliente=o.ClienteId
                  AND q.estado='COTIZACION' AND ISNULL(q.estadoEliminado,'NO')<>'SI'
            )))";

        private int PreanalisisOrigenId
        {
            get { return v.validaNumInt(Request.QueryString["preanalisisId"]); }
        }

        private bool EsClienteDesdeOportunidad()
        {
            return OportunidadOrigenId > 0;
        }

        private void CargarClienteDesdeOportunidad()
        {
            int oportunidadId = OportunidadOrigenId;
            if (oportunidadId <= 0)
                return;

            string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            DataTable datos = new DataTable();
            using (SqlConnection conexion = new SqlConnection(cadena))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT o.ClienteId,o.ResponsableUsuarioId,o.OrigenContacto,o.Etapa,
                       p.NombreCompleto,p.Correo,p.Telefono
                FROM ComercialOportunidad o
                INNER JOIN ComercialClientePotencial p ON p.Id=o.ClientePotencialId
                 WHERE o.Id=@id AND o.Estado='ACTIVA'" + OportunidadDisponibleParaCliente, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                comando.Parameters.AddWithValue("@id", oportunidadId);
                comando.Parameters.AddWithValue("@cotizacion", DestinoOportunidad == "VENTA" ? CotizacionOrigenOportunidadId : 0);
                adaptador.Fill(datos);
            }

            if (datos.Rows.Count == 0)
            {
                Mensaje("La oportunidad no está disponible para continuar.");
                return;
            }

            if (DestinoOportunidad == "VENTA" || DestinoOportunidad == "DEVOLUCIONES")
                btnGuardarSuperior.Text = "Guardar y continuar a la venta";
            else if (DestinoOportunidad == "COTIZACION")
                btnGuardarSuperior.Text = "Guardar y continuar a la cotización";

            DataRow fila = datos.Rows[0];
            int clienteId = fila["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["ClienteId"]);
            if (clienteId > 0)
            {
                lblIdCliente.Text = clienteId.ToString();
                cargaCliente(clienteId);
            }

            string nombre = Convert.ToString(fila["NombreCompleto"]).Trim();
            string correo = Convert.ToString(fila["Correo"]).Trim();
            string telefono = Convert.ToString(fila["Telefono"]).Trim();
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
                txtNombre.Text = nombre;
            if (string.IsNullOrWhiteSpace(txtRazonSocialSoc.Text))
                txtRazonSocialSoc.Text = nombre;
            if (string.IsNullOrWhiteSpace(txtCorreoNat.Text))
                txtCorreoNat.Text = correo;
            if (string.IsNullOrWhiteSpace(txtMovilNat.Text))
                txtMovilNat.Text = telefono;
            if (string.IsNullOrWhiteSpace(txtEmailSoc.Text))
                txtEmailSoc.Text = correo;
            if (string.IsNullOrWhiteSpace(txtMovilSoc.Text))
                txtMovilSoc.Text = telefono;
            if (string.IsNullOrWhiteSpace(txtNombresContactoSoc.Text))
                txtNombresContactoSoc.Text = nombre;
            if (string.IsNullOrWhiteSpace(txtNombre1.Text) && string.IsNullOrWhiteSpace(txtApellidoP.Text))
                PrecargarNombreNatural(nombre, true);

            string responsable = Convert.ToString(fila["ResponsableUsuarioId"]);
            if (cbxVendedor.Items.FindByValue(responsable) != null)
                cbxVendedor.SelectedValue = responsable;

            string origen = Convert.ToString(fila["OrigenContacto"]);
            ListItem canal = ddlCanal.Items.Cast<ListItem>().FirstOrDefault(a =>
                string.Equals(a.Text.Trim(), origen, StringComparison.OrdinalIgnoreCase));
            if (canal != null)
                ddlCanal.SelectedValue = canal.Value;
        }

        private void CargarDatosDesdePreanalisis()
        {
            int preanalisisId = PreanalisisOrigenId;
            if (preanalisisId <= 0)
                return;

            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            if (usuarioId <= 0)
                return;

            var servicioPre = new GestionTributaria.PreanalisisIvaProspectoService(usuarioId);
            var datos = servicioPre.ObtenerDatosContinuacion(preanalisisId);
            if (datos == null)
                return;

            string tipoCliente = string.Equals(datos.TipoProspecto, "EMPRESA", StringComparison.OrdinalIgnoreCase) ? "2" : "1";
            if (cbxTCliente.Items.FindByValue(tipoCliente) != null && cbxTCliente.SelectedValue != tipoCliente)
            {
                cbxTCliente.SelectedValue = tipoCliente;
                cbxTCliente_SelectedIndexChanged(null, null);
            }

            if (OportunidadOrigenId <= 0)
                btnGuardarSuperior.Text = "Guardar y continuar a la venta";

            if (!string.IsNullOrWhiteSpace(datos.Nombre))
            {
                if (string.IsNullOrWhiteSpace(txtNombre.Text))
                    txtNombre.Text = datos.Nombre;
                if (string.IsNullOrWhiteSpace(txtRazonSocialSoc.Text))
                    txtRazonSocialSoc.Text = datos.Nombre;
                if (string.IsNullOrWhiteSpace(txtNombresContactoSoc.Text))
                    txtNombresContactoSoc.Text = datos.Nombre;
                if (string.IsNullOrWhiteSpace(txtNombre1.Text) && string.IsNullOrWhiteSpace(txtApellidoP.Text))
                    PrecargarNombreNatural(datos.Nombre, datos.EsClientePotencial);
            }
            if (!string.IsNullOrWhiteSpace(datos.Correo))
            {
                if (string.IsNullOrWhiteSpace(txtCorreoNat.Text))
                    txtCorreoNat.Text = datos.Correo;
                if (string.IsNullOrWhiteSpace(txtEmailSoc.Text))
                    txtEmailSoc.Text = datos.Correo;
            }
            if (!string.IsNullOrWhiteSpace(datos.Telefono))
            {
                if (string.IsNullOrWhiteSpace(txtMovilNat.Text))
                    txtMovilNat.Text = datos.Telefono;
                if (string.IsNullOrWhiteSpace(txtMovilSoc.Text))
                    txtMovilSoc.Text = datos.Telefono;
            }
            if (!string.IsNullOrWhiteSpace(datos.Ruc))
            {
                string codigoTipoId = datos.Ruc.Length == 13 ? "04" : "05";
                if (tipoCliente == "2")
                {
                    if (string.IsNullOrWhiteSpace(txtNumIdSoc.Text))
                        txtNumIdSoc.Text = datos.Ruc;
                    if (ddlTipoIdSoc.Items.FindByValue("04") != null)
                        ddlTipoIdSoc.SelectedValue = "04";
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(txtNIdentNat.Text))
                        txtNIdentNat.Text = datos.Ruc;
                    if (cbxTIdentNat.Items.FindByValue(codigoTipoId) != null)
                        cbxTIdentNat.SelectedValue = codigoTipoId;
                }
            }

            string usuarioSri;
            string claveSri;
            if (servicioPre.ObtenerAccesoSriParaConversion(preanalisisId, out usuarioSri, out claveSri))
            {
                string instSri = GestionTributaria.OrdenesDevolucionesService.InstitucionSri;
                DataTable dtClaves = TablaPendiente(PendClavesKey);
                DataRow filaSri = dtClaves.Rows.Cast<DataRow>().FirstOrDefault(r =>
                    string.Equals(Convert.ToString(r["institucion"]).Trim(), instSri, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(Convert.ToString(r["institucion"]).Trim(), "SRI", StringComparison.OrdinalIgnoreCase));
                int secSri;
                if (filaSri == null)
                {
                    secSri = NuevoSecPendiente(dtClaves);
                    filaSri = dtClaves.NewRow();
                    filaSri["sec"] = secSri;
                    filaSri["institucion"] = instSri;
                    filaSri["nombreusuario"] = usuarioSri;
                    filaSri["adicional"] = string.Empty;
                    filaSri["datosadicionales"] = string.Empty;
                    filaSri["password"] = claveSri;
                    dtClaves.Rows.Add(filaSri);
                    cargarUsuarios();
                }
                else
                {
                    secSri = v.validaNumInt(Convert.ToString(filaSri["sec"]));
                }

                lblIdClaves.Text = secSri.ToString();
                SeleccionarInstitucion(instSri);
                if (string.IsNullOrWhiteSpace(txtUsuario.Text))
                    txtUsuario.Text = usuarioSri;
                if (string.IsNullOrWhiteSpace(txtContrasena.Text) && !string.IsNullOrEmpty(claveSri))
                {
                    txtContrasena.TextMode = TextBoxMode.Password;
                    txtContrasena.Attributes["value"] = claveSri;
                    txtContrasena.Text = claveSri;
                }
            }

            string refValor = datos.Valor.HasValue ? "USD " + datos.Valor.Value.ToString("N2") : "-";
            string refPeriodo = (datos.PeriodoInicial.HasValue && datos.PeriodoFinal.HasValue)
                ? datos.PeriodoInicial.Value.ToString("MM/yyyy") + " a " + datos.PeriodoFinal.Value.ToString("MM/yyyy")
                : "-";
            Mensaje("Datos precargados desde Preanálisis de IVA favorable (Valor ref.: " + refValor + " | Período: " + refPeriodo + "). Complete únicamente los campos obligatorios faltantes.");
        }

        private void PrecargarNombreNatural(string nombreCompleto, bool ordenNombreApellido = false)
        {
            string[] partes = (nombreCompleto ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length == 0)
                return;
            if (partes.Length == 1)
            {
                txtNombre1.Text = partes[0];
                return;
            }

            if (ordenNombreApellido)
            {
                txtNombre1.Text = partes[0];
                if (partes.Length == 2)
                {
                    txtApellidoP.Text = partes[1];
                    return;
                }
                if (partes.Length == 3)
                {
                    txtApellidoP.Text = partes[1];
                    txtApellidoM.Text = partes[2];
                    return;
                }

                txtNombre2.Text = partes[1];
                txtApellidoP.Text = partes[2];
                txtApellidoM.Text = string.Join(" ", partes.Skip(3));
                return;
            }

            txtApellidoP.Text = partes[0];
            if (partes.Length == 2)
            {
                txtNombre1.Text = partes[1];
                return;
            }

            txtApellidoM.Text = partes[1];
            txtNombre1.Text = partes[2];
            if (partes.Length > 3)
                txtNombre2.Text = string.Join(" ", partes.Skip(3));
        }


        void ConfiguraAutoAgregado()
        {
            ConfiguraAutoAgregado(txtCorreoNat, btnCorreo, txtCorreoNat);
            ConfiguraAutoAgregado(txtTelfCNat, btnTelfFijo, txtTelfCNat);
            ConfiguraAutoAgregado(txtMovilNat, btnTelfMovil, txtMovilNat);
            ConfiguraAutoAgregado(txtEmailSoc, btnCorreo0, txtNombresContactoSoc, txtEmailSoc);
            ConfiguraAutoAgregado(txtTelefonoSoc, btnTelfFijo0, txtNombresContactoSoc, txtTelefonoSoc);
            ConfiguraAutoAgregado(txtMovilSoc, btnTelfMovil0, txtNombresContactoSoc, txtMovilSoc);
            ConfiguraAutoAgregadoSoloEnter(txtUsuario, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtAdicional, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtDatosAdicionales, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtContrasena, ImageButton3, ddlInstitucion, txtUsuario, txtContrasena);
            ConfiguraAutoAgregadoSoloEnter(txtObs, ImageButton5, ddlPeriodicidad, cbxServicios, txtInicioServicio);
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

            row["nombre"] = (txtNombresContactoSoc.Text.Trim() + " " + txtApellidosContactoSoc.Text.Trim()).Trim();
            row["cargo"] = ddlCargoSoc.SelectedValue.Trim();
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

            if (limpiarCampos)
            {
                cargarContactos();
                lblIdContacto.Text = "";
                txtNombresContactoSoc.Text = "";
                txtApellidosContactoSoc.Text = "";
                ddlCargoSoc.SelectedIndex    = ddlCargoSoc.Items.Count > 0 ? 0 : -1;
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
            if (!InstitucionCredencialCompleta() || UsuarioCredencialActual() == "" || (txtContrasena.Text.Trim() == "" && sec <= 0))
                return;
            if (RegistroEfactSeleccionado() && txtContrasena.Text.Length > 50)
            {
                Mensaje("La contraseña de Efact no puede superar los 50 caracteres.");
                return;
            }
            DataTable dt = TablaPendiente(PendClavesKey);
            DataRow row = sec != 0 ? FilaPorSec(dt, sec) : null;
            if (row == null)
            {
                row = dt.NewRow();
                row["sec"] = sec != 0 ? sec : NuevoSecPendiente(dt);
                dt.Rows.Add(row);
            }

            row["institucion"] = InstitucionSeleccionada();
            row["nombreusuario"] = UsuarioCredencialActual();
            row["adicional"] = ddlInstitucion.SelectedValue == ValorOtraInstitucion ? "" : txtAdicional.Text.Trim();
            row["datosadicionales"] = ddlInstitucion.SelectedValue == ValorOtraInstitucion
                ? Clases.AccesosFacturacion.DatosAcceso(ddlSistemaFacturacion.SelectedValue, txtDatosAdicionales.Text)
                : txtDatosAdicionales.Text.Trim();
            row["password"] = RegistroEfactSeleccionado() ? txtContrasena.Text : txtContrasena.Text.Trim();
            cargarUsuarios();
            SeleccionarInstitucion("");
            txtUsuario.Text = "";
            txtAdicional.Text = "";
            txtDatosAdicionales.Text = "";
            txtContrasena.TextMode = TextBoxMode.SingleLine;
            txtContrasena.Attributes.Remove("value");
            txtContrasena.Text = "";
            lblIdClaves.Text = "";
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
            int idServicio = v.validaNumInt(cbxServicios.SelectedValue);
            int idPeriodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
            int idServicioTipo = ddlServicio.Visible ? v.validaNumInt(ddlServicio.SelectedValue) : 0;
            if (ServicioPeriodicidadDuplicado(sec, idServicio))
            {
                if (mostrarMensaje)
                    Mensaje("Ese servicio ya fue ingresado para el cliente.");
                return false;
            }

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
            row["idPeriodicidad"] = idPeriodicidad;
            row["idServicioTipo"] = idServicioTipo;
            row["idServicio"] = idServicio;
            row["observacion"] = txtObs.Text.Trim();

            cargarPeriodicidadServ();
            lblIdServ.Text = "";
            txtInicioServicio.SelectedDate = null;
            txtObs.Text = "";
            ddlPeriodicidad.SelectedIndex = 0;
            ddlServicio.SelectedIndex = 0;
            cargaServicios();
            return true;
        }

        bool ServicioPeriodicidadDuplicado(int secActual, int idServicio)
        {
            foreach (DataRow row in TablaPendiente(PendServiciosKey).Rows)
            {
                int sec = v.validaNumInt(row["sec"].ToString());
                if (sec == secActual)
                    continue;
                if (v.validaNumInt(row["idServicio"].ToString()) == idServicio)
                    return true;
            }

            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (idCliente <= 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.GTCLIENTEPERIODSERV.Any(a =>
                    a.idCliente == idCliente
                    && a.estado == true
                    && a.sec != secActual
                    && a.idServicio == idServicio);
            }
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
            if (InstitucionSeleccionada() != "" && UsuarioCredencialActual() != "" && txtContrasena.Text.Trim() != "")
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
            if ((txtNombresContactoSoc.Text.Trim() + " " + txtApellidosContactoSoc.Text.Trim()).Trim() != "")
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
        bool EsPasaporte(ListControl tipoIdentificacion)
        {
            string valor = ((tipoIdentificacion.SelectedValue ?? "") + " " + (tipoIdentificacion.SelectedItem == null ? "" : tipoIdentificacion.SelectedItem.Text)).ToUpper();
            return valor.Contains("PASAPORTE") || valor.Contains("06");
        }

        bool IdentificacionValida(ListControl tipoIdentificacion, string numero, out string mensaje)
        {
            numero = (numero ?? "").Trim();
            if (!ComboSeleccionado(tipoIdentificacion))
            {
                mensaje = "Seleccione Tipo Identificacin";
                return false;
            }
            
            if (EsPasaporte(tipoIdentificacion))
            {
                if (!numero.All(char.IsLetterOrDigit))
                {
                    mensaje = "El pasaporte debe contener solo nmeros y letras";
                    return false;
                }
            }
            else
            {
                if (!SoloNumeros(numero))
                {
                    mensaje = "El nmero de identificacin debe contener solo nmeros";
                    return false;
                }
                if (EsCedula(tipoIdentificacion) && numero.Length != 10)
                {
                    mensaje = "La cdula debe tener 10 nmeros";
                    return false;
                }
                if (EsRuc(tipoIdentificacion) && (numero.Length != 13 || !numero.EndsWith("001")))
                {
                    mensaje = "El RUC debe tener 13 nmeros y terminar en 001";
                    return false;
                }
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

        string NombreNaturalActual()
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
            return nombre.Trim();
        }

        bool AsegurarClienteParaDetalle()
        {
            NormalizarCamposNombreCliente();
            if (v.validaNumInt(lblIdCliente.Text) > 0)
                return true;

            try
            {
                string tipoCliente = ComboSeleccionado(cbxTCliente) ? cbxTCliente.SelectedValue : (Panel3.Visible ? "2" : "1");
                string numeroIdentificacion = tipoCliente == "2" ? txtNumIdSoc.Text.Trim() : txtNIdentNat.Text.Trim();

                if (numeroIdentificacion != "" && ClienteExistentePorIdentificacion(numeroIdentificacion, 0) != 0)
                {
                    Mensaje("Cliente existente, revise en edición");
                    return false;
                }

                Datos.CLIENTES c = new Datos.CLIENTES();
                c.tipo_cliente = tipoCliente;
                c.estado = string.IsNullOrWhiteSpace(cbxEstado.SelectedValue) ? "A" : cbxEstado.SelectedValue;
                c.fechaIngreso = txtFechaIngreso.SelectedDate;
                c.canal = ComboSeleccionado(ddlCanal) ? ddlCanal.SelectedValue : null;
                c.grupo = string.IsNullOrWhiteSpace(txtNuevoGrupo.Text) ? txtGrupo.SelectedValue : txtNuevoGrupo.Text.Trim();
                c.origen = ComboSeleccionado(cbxOrigen) ? (int?)v.validaNumInt(cbxOrigen.SelectedValue) : null;
                c.idEjecutivoCuenta = ComboSeleccionado(ddlEjecutivoCuenta) ? (int?)v.validaNumInt(ddlEjecutivoCuenta.SelectedValue) : null;
                if (ComboSeleccionado(cbxVendedor))
                {
                    c.idVendedor = v.validaNumInt(cbxVendedor.SelectedValue);
                    c.vendedor = cbxVendedor.SelectedItem.Text;
                }
                c.observaciones = txtObservacion.Text.Trim();

                if (tipoCliente == "2")
                {
                    c.nombreRazonSocial = string.IsNullOrWhiteSpace(txtRazonSocialSoc.Text) ? "CLIENTE SIN NOMBRE" : txtRazonSocialSoc.Text.Trim();
                    c.numeroIdentificacion = txtNumIdSoc.Text.Trim();
                    c.tipoIdentificacion = ComboSeleccionado(ddlTipoIdSoc) ? ddlTipoIdSoc.SelectedValue : null;
                    c.regimen = ComboSeleccionado(ddlRegimenSoc) ? (int?)v.validaNumInt(ddlRegimenSoc.SelectedValue) : null;
                    c.actividadContribuyente = txtActividadSoc.Text.Trim();
                    c.fechaDeclaracionMun = lblFechaMunSoc.Text;
                    c.fechaDeclaracionSRI = lblFechaDecSoc.Text;
                }
                else
                {
                    string nombre = NombreNaturalActual();
                    c.nombreRazonSocial = string.IsNullOrWhiteSpace(nombre) ? "CLIENTE SIN NOMBRE" : nombre;
                    c.numeroIdentificacion = txtNIdentNat.Text.Trim();
                    c.tipoIdentificacion = ComboSeleccionado(cbxTIdentNat) ? cbxTIdentNat.SelectedValue : null;
                    c.apellidoPaterno = txtApellidoP.Text.Trim();
                    c.apellidoMaterno = txtApellidoM.Text.Trim();
                    c.nombre1 = txtNombre1.Text.Trim();
                    c.nombre2 = txtNombre2.Text.Trim();
                    c.personaNatural = "S";
                    c.discapacidad = ddlDiscapacidad.SelectedValue;
                    c.prDiscapacidad = v.validaNum(txtPorcDiscapacidad.Text);
                    c.fechaNacimiento = txtFechaNac.SelectedDate;
                    c.direccion = txtDireccionNat.Text.Trim();
                    c.regimen = ComboSeleccionado(ddlRegimenNat) ? (int?)v.validaNumInt(ddlRegimenNat.SelectedValue) : null;
                    c.actividadContribuyente = txtActividadNat.Text.Trim();
                    c.fechaDeclaracionMun = txtFechaDeclaracionMunicipioNat.Text;
                    c.fechaDeclaracionSRI = txtFechaDeclaracionSRINat.Text;
                }

                db.CLIENTES.Add(c);
                db.SaveChanges();
                lblIdCliente.Text = c.codCliente.ToString();
                return true;
            }
            catch
            {
                Mensaje("No se pudo crear el cliente base para guardar este dato");
                return false;
            }
        }
        void cargaOrdenes()
        {
            Clases.sqlMetodos sql = new sqlMetodos();
            string consulta = "SELECT GTORDENES.sec,VENDEDOR.nombre AS ASESOR, GTPUNTOVENTAPARAM.descripcion AS AGENCIA, GTORDENES.apellidoPaterno, GTORDENES.apellidoMaterno,  GTORDENES.Nombre1, GTORDENES.Nombre2, GTORDENES.fecha,"
                         + " GTSERVICIOS.descripcion AS Servicio, GTORDENES.periodos, GTORDENES.valor, GTORDENES.estado, GTORDENES.obs, GTORDENES.fechaObs, GTORDENES.horaObs, GTORDENES.Obs2, GTORDENES.cargadoSRI,"
                         + " GTORDENES.fechaCarga, GTORDENES.pagoRealizado, Usuario.usu_nombre"
                         + " FROM GTORDENES INNER JOIN"
                         + " GTPUNTOVENTAPARAM ON GTORDENES.idAgencia = GTPUNTOVENTAPARAM.idPuntoVenta  LEFT OUTER JOIN"
                         + " VENDEDOR ON GTORDENES.idAsesor = VENDEDOR.sec INNER JOIN"
                         + " GTSERVICIOS ON GTORDENES.idServicio = GTSERVICIOS.idServicio LEFT OUTER JOIN"
                         + " Usuario ON GTORDENES.idAsignado = Usuario.usu_secuencial where GTORDENES.idCliente IS NULL";
            rdgOrdenes.DataSource = sql.EjecutarConsulta(consulta, null);
            rdgOrdenes.DataBind();

        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicio.DataSource = db.GTSERVICIOTIPO.ToList();
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idTipoServicio";
                ddlServicio.DataBind();
                ddlServicio.Items.Insert(0, "Seleccione tipo de periodicidad");
            }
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
            if (string.IsNullOrEmpty(Request.QueryString["nhcl"]))
                SeleccionarEjecutivoPorDefecto();
            else
                SeleccionarEjecutivoConMenosClientes();
        }

        void SeleccionarEjecutivoPorDefecto()
        {
            try
            {
                sqlMetodos sql = new sqlMetodos();
                DataTable dt = sql.EjecutarConsulta(
                    "SELECT TOP 1 usu_secuencial FROM Usuario WHERE usu_estado = 'A' AND UPPER(LTRIM(RTRIM(usu_nombre))) = 'CARLOS SALAZAR' ORDER BY usu_secuencial",
                    null).Tables[0];
                if (dt.Rows.Count > 0)
                {
                    string idEjecutivo = dt.Rows[0][0].ToString();
                    if (ddlEjecutivoCuenta.Items.FindByValue(idEjecutivo) != null)
                    {
                        ddlEjecutivoCuenta.SelectedValue = idEjecutivo;
                        return;
                    }
                }
            }
            catch
            {
            }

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
            string idUser = Session["userId"].ToString();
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

            ddlPeriodicidad.DataSource = p;
            ddlPeriodicidad.DataTextField = "descripcion";
            ddlPeriodicidad.DataValueField = "idPeriodicidad";
            ddlPeriodicidad.DataBind();
            ddlPeriodicidad.Items.Insert(0, "Seleccione Periodicidad");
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
            var canales = db.GTCANAL.Where(a => a.estado == true).ToList();
            var matriz = canales.FirstOrDefault(a => (a.descripcion ?? string.Empty).Trim().Equals("MATRIZ", StringComparison.OrdinalIgnoreCase));
            ddlCanal.Items.Clear();
            if (matriz != null)
            {
                // Regla aprobada: para nuevos clientes el unico canal disponible es MATRIZ
                ddlCanal.Items.Add(new ListItem(matriz.descripcion, matriz.idCanal.ToString()));
                ddlCanal.SelectedIndex = 0;
            }
            else
            {
                // Respaldo temporal hasta ejecutar db/20261229_001_gtcanal_matriz.sql
                ddlCanal.DataTextField = "descripcion";
                ddlCanal.DataValueField = "idCanal";
                ddlCanal.DataSource = canales;
                ddlCanal.DataBind();
                ddlCanal.Items.Insert(0, "Seleccione Canal");
            }
            pnlReferidoUnificado.Visible = true;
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

            ListItem opcion = ddlInstitucion.Items.Cast<ListItem>().FirstOrDefault(a =>
                a.Value != "" && a.Value != ValorOtraInstitucion &&
                string.Equals(NormalizarInstitucion(a.Value), nombreInstitucion, StringComparison.OrdinalIgnoreCase));

            ddlSistemaFacturacion.SelectedIndex = 0;
            if (opcion != null || valor == "")
            {
                ddlInstitucion.SelectedValue = opcion == null ? "" : opcion.Value;
                txtNomInst.Text = opcion == null ? "" : opcion.Value;
                return;
            }

            if (sistemaFacturacion == "" && EsSistemaFacturacion(nombreInstitucion))
            {
                sistemaFacturacion = nombreInstitucion;
                nombreInstitucion = "FACTURADOR";
            }

            ddlInstitucion.SelectedValue = ValorOtraInstitucion;
            txtNomInst.Text = "FACTURADOR";
            ListItem sistema = ddlSistemaFacturacion.Items.Cast<ListItem>().FirstOrDefault(a =>
                string.Equals(a.Value, sistemaFacturacion, StringComparison.OrdinalIgnoreCase));
            if (sistema != null)
                ddlSistemaFacturacion.SelectedValue = sistema.Value;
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
            string sistemaFacturacion = NormalizarInstitucion(ddlSistemaFacturacion.SelectedValue);
            return sistemaFacturacion == ""
                ? nombreInstitucion
                : nombreInstitucion + SeparadorSistemaFacturacion + sistemaFacturacion;
        }

        bool InstitucionCredencialCompleta()
        {
            if (ddlInstitucion.SelectedValue == ValorOtraInstitucion)
                return ddlSistemaFacturacion.SelectedValue != "";
            return ddlInstitucion.SelectedValue != "";
        }

        internal static bool EsRegistroEfact(string institucion, string sistema)
        {
            return institucion == ValorOtraInstitucion && string.Equals(sistema, "Efact", StringComparison.OrdinalIgnoreCase);
        }

        protected void OcultarServiciosClienteEnComercial(object sender, EventArgs e)
        {
            ((System.Web.UI.Control)sender).Visible = !string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
        }

        protected void MostrarGuardadoComercial(object sender, EventArgs e)
        {
            ((System.Web.UI.Control)sender).Visible = string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase);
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

        bool ValidaGenerales()
        {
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
            if (txtGrupo.SelectedValue == "" && string.IsNullOrWhiteSpace(txtNuevoGrupo.Text))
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
            int idExistente = ClienteExistentePorIdentificacion(txtNIdentNat.Text, idActual);
            if (idExistente != 0)
            {
                ManejarClienteExistente(idExistente);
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
            int idExistente = ClienteExistentePorIdentificacion(txtNumIdSoc.Text, idActual);
            if (idExistente != 0)
            {
                ManejarClienteExistente(idExistente);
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
            if (txtMovilSoc.Text.Trim() != "" && (txtNombresContactoSoc.Text.Trim() + " " + txtApellidosContactoSoc.Text.Trim()).Trim() == "")
            {
                Mensaje("Ingrese nombre del contacto");
                return false;
            }
            if (txtMovilSoc.Text.Trim() != "" && !MovilValido(txtMovilSoc.Text, "El teléfono móvil del contacto"))
                return false;
            return true;
        }

        private void ManejarClienteExistente(int idExistente)
        {
            if (PreanalisisOrigenId > 0)
            {
                var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idExistente);
                string nombreExistente = cli == null ? string.Empty : (cli.nombreRazonSocial ?? string.Empty).Trim();
                Mensaje("Se detectó el cliente existente (#" + idExistente
                    + (string.IsNullOrEmpty(nombreExistente) ? "" : " - " + nombreExistente)
                    + "). Se continuará directamente a la venta sin duplicar registros.");
                if (OportunidadOrigenId > 0)
                {
                    VincularOportunidadYContinuar(idExistente);
                    return;
                }
                string modo = string.IsNullOrWhiteSpace(DestinoOportunidad) ? "VENTA" : DestinoOportunidad;
                urlContinuacionOportunidad = ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=" + HttpUtility.UrlEncode(modo)
                    + "&idCli=" + idExistente + "&preanalisisId=" + PreanalisisOrigenId);
                return;
            }
            if (OportunidadOrigenId > 0)
            {
                var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idExistente);
                string nombreExistente = cli == null ? string.Empty : (cli.nombreRazonSocial ?? string.Empty).Trim();
                Mensaje("Ya existe un cliente registrado con esa identificación (#" + idExistente
                    + (string.IsNullOrEmpty(nombreExistente) ? "" : " - " + nombreExistente)
                    + "). Se abrirá el registro existente para evitar duplicados.");
                string url = ResolveUrl("~/Mantenimientos/Clientes.aspx?nhcl=" + idExistente + "&oportunidadId=" + OportunidadOrigenId);
                if (!string.IsNullOrWhiteSpace(DestinoOportunidad)) url += "&destino=" + HttpUtility.UrlEncode(DestinoOportunidad);
                if (CotizacionOrigenOportunidadId > 0) url += "&cotizacionId=" + CotizacionOrigenOportunidadId;
                urlContinuacionOportunidad = url;
                return;
            }
            Mensaje("Cliente existente, revise en edición");
        }

        bool ValidaClavesPendientes()
        {
            bool sinDatosCredencial = UsuarioCredencialActual() == ""
                && txtContrasena.Text.Trim() == ""
                && txtAdicional.Text.Trim() == ""
                && txtDatosAdicionales.Text.Trim() == "";
            if (sinDatosCredencial)
                return true;
            if (!InstitucionCredencialCompleta() || UsuarioCredencialActual() == "" || txtContrasena.Text.Trim() == "")
            {
                Mensaje(RegistroEfactSeleccionado() ? "Complete el correo del usuario y la contraseña obligatoria de Efact."
                    : ddlInstitucion.SelectedValue == ValorOtraInstitucion
                    ? "Seleccione el sistema de facturación y complete usuario y contraseña"
                    : "Es necesario llenar institución, usuario y contraseña");
                return false;
            }
            return true;
        }

        bool ValidaServicioPendiente()
        {
            bool tieneDato = ddlPeriodicidad.SelectedIndex != 0 || (ddlServicio.Visible && ddlServicio.SelectedIndex != 0) || cbxServicios.SelectedValue != "" || txtInicioServicio.SelectedDate != null;
            if (!tieneDato)
                return true;
            if (ddlPeriodicidad.SelectedIndex == 0)
            {
                Mensaje("Seleccione periodicidad");
                return false;
            }
            if (ddlServicio.Visible && ddlServicio.SelectedIndex == 0)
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

        Boolean grabarClienteGeneral(bool mostrarConfirmacion = true)
        {
            NormalizarCamposNombreCliente();
            if (!ValidaIdentificacionParaGuardar())
                return false;
            Datos.validaciones va = new Datos.validaciones();
            bool requiereDatosCompletos = !OmitirValidacionesFormularioTemporalmente || EsClienteDesdeOportunidad();
            if (requiereDatosCompletos)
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
                if (requiereDatosCompletos && !ValidaPersonaNatural())
                    return false;
            }
            if (cbxTCliente.SelectedValue == "2")
            {
                txtNombre.Text = txtRazonSocialSoc.Text;
                if (requiereDatosCompletos && !ValidaSociedad())
                    return false;
            }
            if (requiereDatosCompletos && !ValidaClavesPendientes())
                return false;
            if (GrabaCliente() == 1)
            {
                if (mostrarConfirmacion)
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Registro Actualizado Con exito');", true);
                return true;
            }

            string detalleError = Convert.ToString(ViewState["UltimoErrorGrabaCliente"]);
            string mensajeError = string.IsNullOrWhiteSpace(detalleError)
                ? "Error al registrar cliente"
                : detalleError;
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox",
                "Swal.fire({icon:'error',title:'No se pudo registrar el cliente',text:" + HttpUtility.JavaScriptStringEncode(mensajeError, true) + "});", true);
            return false;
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
                // Cliente nuevo: NULL. Cliente existente: conservar tarifa historica almacenada.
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
            ViewState["UltimoErrorGrabaCliente"] = null;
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
                    graba = true;
                }
                c.canal = ddlCanal.SelectedValue;
                if (ddlCanal.SelectedValue == "2")
                {
                    c.tipoReferido = ddltipoRef.SelectedValue;
                }
                // No sobrescribir fechaIngresoReferido / fechaCaducidadReferido manualmente;
                // se calculan automaticamente en ReferidosRelacionesService al guardar una relacion nueva.
                c.referencia = ObtenerReferenciaCliente();
                txtReferidoGT.Text = c.referencia;

                c.causaInactividad = v.validaNumInt(ddlCausaInac.SelectedValue);
                c.Contabilidad = v.validaNumInt(ddlContabilidad.SelectedValue);
                c.DevolucionIva1 = v.validaNumInt(ddlDevolucion1.SelectedValue);
                c.DevolucionIva2 = v.validaNumInt(ddlDevolucion2.SelectedValue);
                c.estado = cbxEstado.SelectedValue;
                c.origen = v.validaNumInt(cbxOrigen.SelectedValue);

                c.fechaDevIva1 = txtFechaDevIva1.SelectedDate;
                c.fechaDevIva2 = txtFechaDevIva2.SelectedDate;
                c.fechaIngreso = txtFechaIngreso.SelectedDate;
                c.fechaNomina = txtFechaNomina.SelectedDate;
                c.fechaReporte = txtFechaIngEgr.SelectedDate;
                c.grupo = string.IsNullOrWhiteSpace(txtNuevoGrupo.Text) ? txtGrupo.SelectedValue : txtNuevoGrupo.Text.Trim();
                c.nomina = v.validaNumInt(ddlNomina.SelectedValue);
                c.observaciones = txtObservacion.Text.Trim();

                c.reporteIngresosEgresos = v.validaNumInt(ddlIngEgr.SelectedValue);
                decimal? tConta, tIva1, tIva2, tNom, tRep;
                string errTar;
                if (!TryParseTarifaOpcional(txtTarifaConta.Text, c.tarifaConta, graba, "Gestión contable", out tConta, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaDevIva1.Text, c.tarifaDevIva1, graba, "IVA mensual", out tIva1, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaDevIva2.Text, c.tarifaDevIva2, graba, "IVA semestral", out tIva2, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaNomina.Text, c.tarifaNomina, graba, "Nómina", out tNom, out errTar)
                    || !TryParseTarifaOpcional(txtTarifaIngEgr.Text, c.tarifaReporte, graba, "Reporte de ingresos y egresos", out tRep, out errTar))
                {
                    ViewState["UltimoErrorGrabaCliente"] = errTar;
                    MostrarErrorTarifaSwal(errTar);
                    return -1;
                }
                c.tarifaConta = tConta;
                c.tarifaDevIva1 = tIva1;
                c.tarifaDevIva2 = tIva2;
                c.tarifaNomina = tNom;
                c.tarifaReporte = tRep;
                c.tipo_cliente = cbxTCliente.SelectedValue;
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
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
                    //c.contactoEmpresa = (txtNombresContactoSoc.Text.Trim() + " " + txtApellidosContactoSoc.Text.Trim()).Trim();
                    //c.direccionOfi = txtDireccionSoc.Text;
                    //c.emailOfi = txtEmailSoc.Text.Trim();
                    c.nombreRazonSocial = txtNombre.Text;
                    c.numeroIdentificacion = txtNumIdSoc.Text;
                    //c.profesion = ddlCargoSoc.SelectedValue;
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
                if (v.validaNumInt(lblIdOrden.Text) > 0)
                {
                    sqlMetodos sql = new sqlMetodos();
                    sql.EjecutarComando("update GTORDENES SET idCliente = " + lblIdCliente.Text + " WHERE SEC = " + lblIdOrden.Text + "", null);
                }
                //grabaActividades(c.codCliente);
                return 1;
            }
            catch (System.Data.Entity.Validation.DbEntityValidationException ex)
            {
                System.Diagnostics.Trace.TraceError("Error de validación en GrabaCliente: {0}", ex);
                var errores = ex.EntityValidationErrors
                    .SelectMany(ve => ve.ValidationErrors)
                    .Select(e => e.PropertyName + ": " + e.ErrorMessage)
                    .ToList();
                ViewState["UltimoErrorGrabaCliente"] = errores.Count > 0
                    ? "Validación de campos: " + string.Join(" | ", errores)
                    : "Error de validación al guardar el cliente.";
                return -1;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al persistir cliente en GrabaCliente: {0}", ex);
                Exception raiz = ex.GetBaseException();
                ViewState["UltimoErrorGrabaCliente"] = raiz is SqlException
                    ? "Error de base de datos al guardar el cliente. Verifique que los datos ingresados sean válidos y no estén duplicados."
                    : "No se pudo guardar el cliente: " + raiz.Message;
                return -1;
            }
        }

        private void CargarClienteDesdeCotizacionMc(int idUser)
        {
            int cotIdParam;
            if (!int.TryParse(Request.QueryString["desdeCotizacionMc"], out cotIdParam) || cotIdParam == 0)
                return;

            int tipoUsuario = Session["tipouser"] != null ? Convert.ToInt32(Session["tipouser"]) : 0;
            var detalleMc = new CotizadorManejoContableService()
                .ObtenerDetalleGuardadoPorRepositorio(cotIdParam, null, tipoUsuario);
            if (detalleMc == null || detalleMc.Solicitud == null)
                return;

            var sol = detalleMc.Solicitud;
            string ruc = (sol.Ruc ?? string.Empty).Trim();
            string nombre = (sol.NombreCliente ?? string.Empty).Trim();

            if (!string.IsNullOrEmpty(ruc))
            {
                int idExistente = ClienteExistentePorIdentificacion(ruc, 0);
                if (idExistente > 0)
                {
                    new CotizadorManejoContableRepository().VincularClienteACotizacion(
                        detalleMc.IdCotizacionMc,
                        idExistente,
                        idUser,
                        Convert.ToString(Session["userName"]));
                    string urlRepo = ResolveUrl("~/GestionTributaria/RepositorioCotizaciones.aspx");
                    ScriptManager.RegisterStartupScript(this, GetType(), "clienteYaExistiaCot",
                        "Swal.fire({icon:'info',title:'Cliente ya registrado',text:'El RUC ya existe en Clientes. Se vinculó la cotización original al cliente registrado.'}).then(function(){window.location.href='" + urlRepo + "';});",
                        true);
                    return;
                }
            }

            ViewState["CotizacionMcPendienteId"] = detalleMc.IdCotizacionMc;
            btnGuardarSuperior.Text = "Guardar y volver a cotizaciones";

            bool esSociedad = DeterminarEsSociedadMc(ruc, nombre);
            if (cbxTCliente.Items.FindByValue(esSociedad ? "2" : "1") != null)
            {
                cbxTCliente.SelectedValue = esSociedad ? "2" : "1";
                cbxTCliente_SelectedIndexChanged(null, null);
            }

            txtNombre.Text = nombre;
            if (esSociedad)
            {
                txtRazonSocialSoc.Text = nombre;
                txtNumIdSoc.Text = ruc;
                SeleccionarTipoIdentificacionEnListaMc(ddlTipoIdSoc, ruc);
            }
            else
            {
                txtNIdentNat.Text = ruc;
                SeleccionarTipoIdentificacionEnListaMc(cbxTIdentNat, ruc);
                if (string.IsNullOrWhiteSpace(txtNombre1.Text) && string.IsNullOrWhiteSpace(txtApellidoP.Text))
                    PrecargarNombreNatural(nombre, true);
            }

            SeleccionarInstitucion("Servicio de Rentas Internas (SRI)");
            if (Regex.IsMatch(ruc, @"^(?:\d{10}|\d{13})$"))
                txtUsuario.Text = ruc;
            txtContrasena.Text = string.Empty;
        }

        private static bool DeterminarEsSociedadMc(string ruc, string nombre)
        {
            if (ruc.Length == 13 && (ruc[2] == '6' || ruc[2] == '9'))
                return true;
            string up = (nombre ?? string.Empty).ToUpperInvariant();
            return up.Contains("S.A") || up.Contains("CIA") || up.Contains("LTDA") || up.Contains("S.A.S") || up.Contains("SOCIEDAD");
        }

        private static void SeleccionarTipoIdentificacionEnListaMc(DropDownList ddl, string ident)
        {
            if (ddl == null || string.IsNullOrWhiteSpace(ident)) return;
            string clave = ident.Length >= 13 ? "RUC" : (ident.Length == 10 ? "CED" : string.Empty);
            if (string.IsNullOrEmpty(clave)) return;
            foreach (ListItem item in ddl.Items)
            {
                string txt = (item.Text ?? string.Empty).ToUpperInvariant();
                if (txt.Contains(clave) || (clave == "CED" && txt.Contains("CÉD")))
                {
                    ddl.ClearSelection();
                    item.Selected = true;
                    return;
                }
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
            lblIdOrden.Text = "";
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
            RadGrid4.DataSource = new string[] { };
            RadGrid4.DataBind();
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


            txtFechaNac.SelectedDate = null;
            txtNombreC.Entries.Clear();
            txtReferenciaNombreNat.Text = "";
            txtReferenciaNombreSoc.Text = "";
            txtReferidoGT.Text = "";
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
        void cargaCliente(int idCli)
        {
            try
            {
                lblIdCliente.Text = idCli.ToString();
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                try
                {
                    ddlCanal.SelectedValue = c.canal;
                }
                catch
                {

                }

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

                txtFechaCaducidad.SelectedDate = c.fechaCaducidadReferido;
                txtFechaReferido.SelectedDate = c.fechaIngresoReferido;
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
                    //txtNombresContactoSoc.Text = c.contactoEmpresa;
                    //txtDireccionSoc.Text = c.direccionOfi;
                    //txtEmailSoc.Text = c.emailOfi;
                    txtRazonSocialSoc.Text = c.nombreRazonSocial;
                    txtNumIdSoc.Text = c.numeroIdentificacion;
                    //ddlCargoSoc.SelectedValue = c.profesion;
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
            lblTipoCliente.Text = cbxTCliente.SelectedItem.Text;
            Panel1.Visible = true;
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

                txtContrasena.Text = item["password"].Text;
                txtUsuario.Text = item["nombreusuario"].Text;
                string adicional = HttpUtility.HtmlDecode(item["adicional"].Text);
                txtAdicional.Text = adicional == "\u00A0" ? "" : adicional;
                string datosAdicionales = HttpUtility.HtmlDecode(item["datosadicionales"].Text);
                txtDatosAdicionales.Text = datosAdicionales == "\u00A0" ? "" : datosAdicionales;
                SeleccionarInstitucion(HttpUtility.HtmlDecode(item["institucion"].Text));
            }
            if (e.CommandName == "Eliminar")
            {
                if (v.validaNumInt(lblIdClaves.Text) < 0)
                {
                    QuitarPendiente(PendClavesKey, v.validaNumInt(lblIdClaves.Text));
                    cargarUsuarios();
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                try
                {
                    sql.EjecutarComando("delete from CLIENTEPASSWORD where sec = " + lblIdClaves.Text + "", null);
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
                        datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["institucion"].ToString(), row["nombreusuario"].ToString(), row["adicional"].ToString(), row["datosadicionales"].ToString(), row["password"].ToString());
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
                idCli = va.validaExistenciaIdentificacion(txtNIdentNat.Text);
                if (idCli != 0 && idCli != v.validaNumInt(lblIdCliente.Text))
                {
                    cargaCliente(idCli);
                    Mensaje("Cliente existente cargado automáticamente por identificación");
                }
                else
                {
                    if (txtNIdentNat.Text.Length == 13)
                    {
                        Clases.DatosPersonaSri d = new DatosPersonaSri();
                        Clases.CConsultaSri r = new Clases.CConsultaSri();
                        d = r.GetRucSri(txtNIdentNat.Text);
                        
                        if (d != null && !string.IsNullOrEmpty(d.razonSocial))
                        {
                            string[] nombre;
                            try
                            {
                                nombre = d.razonSocial.Split(' ');
                                lblNombre.Text = d.razonSocial + " - nombre extraido del SRI, por favor revíselo y digítelo de ser necesario en los campos requeridos";
                                if (nombre.Length == 4)
                                {
                                    txtApellidoP.Text = nombre[0];
                                    txtApellidoM.Text = nombre[1];
                                    txtNombre1.Text = nombre[2];
                                    txtNombre2.Text = nombre[3];

                                }
                                if (nombre.Length == 3)
                                {
                                    txtApellidoP.Text = nombre[0];
                                    txtApellidoM.Text = nombre[1];
                                    txtNombre1.Text = nombre[2];
                                }
                                if (nombre.Length == 2)
                                {
                                    txtApellidoP.Text = nombre[0];
                                    txtNombre1.Text = nombre[1];
                                }
                                if (nombre.Length == 1)
                                {
                                    txtApellidoP.Text = nombre[0];
                                }
                            }
                            catch { }
                        }
                    }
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
                idCli = va.validaExistenciaRuc(txtNumIdSoc.Text);
                if (idCli != 0 && idCli != v.validaNumInt(lblIdCliente.Text))
                {
                    cargaCliente(idCli);
                    Mensaje("Cliente existente cargado automáticamente por identificación");
                }
                else
                {
                    if (txtNumIdSoc.Text.Length == 13)
                    {
                        Clases.DatosPersonaSri d = new DatosPersonaSri();
                        Clases.CConsultaSri r = new Clases.CConsultaSri();
                        d = r.GetRucSri(txtNumIdSoc.Text);
                        
                        if (d != null && !string.IsNullOrEmpty(d.razonSocial))
                        {
                            txtRazonSocialSoc.Text = d.razonSocial;
                        }
                    }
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

                ddlCargoSoc.SelectedValue = Server.HtmlDecode(item["cargo"].Text);
                string fullName = Server.HtmlDecode(item["nombre"].Text);
                if (fullName.Contains(" "))
                {
                    txtNombresContactoSoc.Text = fullName.Substring(0, fullName.LastIndexOf(" "));
                    txtApellidosContactoSoc.Text = fullName.Substring(fullName.LastIndexOf(" ") + 1);
                }
                else
                {
                    txtNombresContactoSoc.Text = fullName;
                    txtApellidosContactoSoc.Text = "";
                }
                //txtEmailSoc.Text = Server.HtmlDecode(item["email"].Text);
                //txtTelefonoSoc.Text = Server.HtmlDecode(item["telefono"].Text);
                //txtMovilSoc.Text = Server.HtmlDecode(item["movil"].Text);
                txtDireccionSoc.Text = Server.HtmlDecode(item["direccion"].Text);
            }
            if (e.CommandName == "Eliminar")
            {
                int idContacto = v.validaNumInt(lblIdContacto.Text);
                if (idContacto < 0)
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
        void grabaCorreo()
        {
            AgregarCorreoMemoria("natural", txtCorreoNat.Text, 0);
            txtCorreoNat.Text = "";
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
            if (txtMovilNat.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese teléfono móvil del cliente')", true);
                return;
            }
            if (!MovilValido(txtMovilNat.Text, "El teléfono móvil"))
                return;
            grabaMovil();
        }
        void grabaMovil()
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
            if (txtNombresContactoSoc.Text == "")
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
        }
        protected void btnTelfFijo0_Click(object sender, ImageClickEventArgs e)
        {
            if (txtNombresContactoSoc.Text == "")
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
        }
        protected void btnTelfMovil0_Click(object sender, ImageClickEventArgs e)
        {
            if (txtNombresContactoSoc.Text == "")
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
            grabarMovilCon();
        }
        void grabarMovilCon()
        {
            if (v.validaNumInt(lblIdContacto.Text) == 0)
            {
                if (grabaContacto() == false)
                    return;
            }
            AgregarTelefonoMemoria("sociedad", "movil", txtMovilSoc.Text, v.validaNumInt(lblIdContacto.Text));
            txtMovilSoc.Text = "";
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
        }



        protected void btnAgregar0_Click(object sender, EventArgs e)
        {
            if (txtNombresContactoSoc.Text == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Ingrese nombre del contacto')", true);
                return;
            }
            AgregarContactoMemoria(true, true);
        }

        protected void ImageButton3_Click(object sender, ImageClickEventArgs e)
        {
            if (!InstitucionCredencialCompleta() || UsuarioCredencialActual() == "" || txtContrasena.Text.Trim() == "")
            {
                string mensaje = RegistroEfactSeleccionado() ? "Complete el correo del usuario y la contraseña obligatoria de Efact."
                    : ddlInstitucion.SelectedValue == ValorOtraInstitucion
                    ? "Seleccione el sistema de facturación y complete usuario y contraseña."
                    : "Es necesario llenar institución, usuario y contraseña.";
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + mensaje + "')", true);
                return;
            }
            AgregarClaveMemoria();
        }
        void grabaClaves()
        {
            AgregarClaveMemoria();
        }
        protected void ImageButton4_Click(object sender, ImageClickEventArgs e)
        {
            RegistrarPasoEfact("FORMULARIO_GUARDAR_RECIBIDO", detalle: RegistroEfactSeleccionado() ? "Efact seleccionado." : "Se revisarán las credenciales agregadas o guardadas.");
            RegisterAsyncTask(new PageAsyncTask(async () =>
            {
                RegistrarPasoEfact("TAREA_ASINCRONA_INICIO");
                Newtonsoft.Json.Linq.JObject solicitud;
                try { solicitud = CapturarSolicitudEfact(); }
                catch (InvalidOperationException ex) { RegistrarPasoEfact("VALIDACION_ERROR", detalle: ex.Message); Mensaje(ex.Message + " Referencia Efact: " + ReferenciaEfact); return; }
                catch (Exception ex)
                {
                    RegistrarPasoEfact("CAPTURA_EXCEPCION", detalle: ex.GetBaseException().GetType().FullName + ": " + ex.GetBaseException().Message);
                    Mensaje("No se pudo preparar el registro Efact. Revise el log. Referencia: " + ReferenciaEfact);
                    return;
                }
                RegistrarPasoEfact(solicitud == null ? "SIN_SOLICITUD_EFACT" : "JSON_PREPARADO", solicitud);
                if (Clases.EfactApiFabrica.IntegracionHabilitada && solicitud == null && Session[RegistroEfactKey + ".Json"] != null)
                {
                    MostrarErrorRegistroEfact("El registro en Efact está pendiente. Utilice Reintentar registro en Efact.");
                    return;
                }
                if (grabarClienteGeneral(solicitud == null) == true)
                {
                    CapturarCamposPendientesAntesGuardar();
                    GuardarPendientesCliente();
                    int idClienteCreado = v.validaNumInt(lblIdCliente.Text);
                    RegistrarPasoEfact("CLIENTE_CRM_GUARDADO", solicitud);
                    if (idClienteCreado > 0)
                    {
                        if (solicitud != null && !await EnviarRegistroEfactAsync(idClienteCreado, solicitud)) return;
                        CompletarGuardadoCliente(idClienteCreado);
                        return;
                    }

                    limpiar();
                    CleanControl(this.Controls);
                    Panel1.Visible = false;
                    ddlPeriodicidad.SelectedIndex = 0;
                    ddlServicio.SelectedIndex = 0;
                    cargaServicios();
                }
            }));
        }

        private void VincularOportunidadYContinuar(int clienteId)
        {
            int oportunidadId = OportunidadOrigenId;
            string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            using (SqlConnection conexion = new SqlConnection(cadena))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    int clienteActual;
                    using (SqlCommand consultar = new SqlCommand(@"
                         SELECT ISNULL(o.ClienteId,0)
                         FROM ComercialOportunidad o WITH (UPDLOCK,ROWLOCK)
                         WHERE o.Id=@id AND o.Estado='ACTIVA'" + OportunidadDisponibleParaCliente, conexion, transaccion))
                    {
                        consultar.Parameters.AddWithValue("@id", oportunidadId);
                        consultar.Parameters.AddWithValue("@cotizacion", DestinoOportunidad == "VENTA" ? CotizacionOrigenOportunidadId : 0);
                        using (SqlDataReader lector = consultar.ExecuteReader())
                        {
                            if (!lector.Read())
                                throw new InvalidOperationException("La oportunidad ya no está disponible.");
                            clienteActual = lector.GetInt32(0);
                        }
                    }

                    if (clienteActual > 0 && clienteActual != clienteId)
                        throw new InvalidOperationException("La oportunidad ya fue vinculada con otro cliente.");

                    using (SqlCommand actualizar = new SqlCommand(@"
                        UPDATE ComercialOportunidad
                           SET ClienteId=@cliente,FechaActualizacion=GETDATE()
                         WHERE Id=@id", conexion, transaccion))
                    {
                        actualizar.Parameters.AddWithValue("@cliente", clienteId);
                        actualizar.Parameters.AddWithValue("@id", oportunidadId);
                        actualizar.ExecuteNonQuery();
                    }
                    GestionTributaria.PreanalisisIvaProspectoService.TrasladarAccesoSriAlCliente(
                        conexion, transaccion, oportunidadId, clienteId, v.validaNumInt(Convert.ToString(Session["userId"])));
                    transaccion.Commit();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    Mensaje("El cliente se guardó, pero no fue posible continuar: " + ex.Message);
                    return;
                }
            }

            try
            {
                NotificacionesAutomaticasService.NotificarNuevoClienteGanado(
                    clienteId, oportunidadId, v.validaNumInt(Convert.ToString(Session["userId"])));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("No fue posible notificar el nuevo cliente ganado de la oportunidad {0}: {1}", oportunidadId, ex);
                Mensaje("El cliente se guardó, pero no fue posible enviar la notificación automática.");
            }

            string destino = DestinoOportunidad;
            urlContinuacionOportunidad = string.IsNullOrWhiteSpace(destino)
                ? ResolveUrl("~/GestionTributaria/Oportunidades.aspx?vista=crear&id=" + oportunidadId)
                : ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=" + HttpUtility.UrlEncode(destino)
                    + "&idCli=" + clienteId + "&oportunidadId=" + oportunidadId
                    + (CotizacionOrigenOportunidadId > 0 ? "&cotizacionId=" + CotizacionOrigenOportunidadId : string.Empty)
                    + (PreanalisisOrigenId > 0 ? "&preanalisisId=" + PreanalisisOrigenId : string.Empty));
        }

        protected void ImageButton5_Click(object sender, ImageClickEventArgs e)
        {
            if (cbxServicios.SelectedValue == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione un servicio.')", true);
                return;
            }
            if (ddlPeriodicidad.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione periodicidad.')", true);
                return;
            }
            AgregarServicioMemoria(true);
        }
        void grabaPeriodicidad()
        {
            AgregarServicioMemoria(true);

        }

        protected void btnGuardarSuperior_Click(object sender, EventArgs e)
        {
            ImageButton4_Click(sender, null);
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
                    DataTable existentes = sql.EjecutarConsulta("select sec, (SELECT descripcion tipo FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio, CONVERT(VARCHAR, fechaInicioServicio, 103) as fechaInicioServicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'", null).Tables[0];
                    foreach (DataRow row in existentes.Rows)
                        datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["Periodicidad"].ToString(), row["ServicioTipo"].ToString(), row["Servicio"].ToString(), row["fechaInicioServicio"].ToString());
                }
            }
            catch
            {

            }
            foreach (DataRow row in TablaPendiente(PendServiciosKey).Rows)
                datos.Rows.Add(v.validaNumInt(row["sec"].ToString()), row["periodicidad"].ToString(), row["ServicioTipo"].ToString(), row["Servicio"].ToString(), row["fechaInicioServicio"].ToString());
            return datos;
        }

        void cargarPeriodicidadServ()
        {
            DataTable datos = ObtenerPeriodicidadServData();
            RadGrid4.DataSource = datos;
            RadGrid4.DataBind();

        }

        protected void RadGrid4_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGrid4.DataSource = ObtenerPeriodicidadServData();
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
                var res = AspxMvc.Clases.ReferidosRelacionesService.ObtenerResumenReferenteDeCliente(codClienteReferido);
                if (res.TieneReferente)
                {
                    hfRefTipoUni.Value = res.TipoReferenteCodigo;
                    hfRefIdUni.Value = Convert.ToString(res.ReferenteClienteId ?? res.ReferenteVendedorId ?? res.ReferenteExternoId ?? 0);
                    hfRefNombreUni.Value = res.ReferenteNombre + (string.IsNullOrEmpty(res.ReferenteIdentificacion) ? "" : " (" + res.ReferenteIdentificacion + ")");
                    txtReferidosResumenUni.Text = string.Format("{0} ({1}){2}", res.ReferenteNombre, res.TipoReferente,
                        string.IsNullOrEmpty(res.Parentesco) ? "" : " - " + res.Parentesco);
                    lblRefVigenciaAutoUni.Text = res.FechaIngresoReferido.HasValue && res.FechaCaducidadReferido.HasValue
                        ? string.Format("Vigencia automática: {0:dd/MM/yyyy} a {1:dd/MM/yyyy} ({2})", res.FechaIngresoReferido, res.FechaCaducidadReferido, res.EstadoVigencia)
                        : string.Empty;
                }
                else
                {
                    txtReferidosResumenUni.Text = string.Empty;
                    lblRefVigenciaAutoUni.Text = string.Empty;
                }
            }
            else
            {
                ViewState["UltimoErrorGrabaCliente"] = mensaje;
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

        //protected void ddlPeriodicidad_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //    cargaServicios();
        //}

        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaServicios();
        }

        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        protected void txtMovilNat_TextChanged(object sender, EventArgs e)
        {

        }

        protected void RadGrid4_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            int id = v.validaNumInt(item["sec"].Text);
            lblIdServ.Text = item["sec"].Text;
            sqlMetodos sql = new sqlMetodos();
            if (id < 0)
            {
                if (e.CommandName == "Eliminar")
                {
                    QuitarPendiente(PendServiciosKey, id);
                    lblIdServ.Text = "";
                    cargarPeriodicidadServ();
                }
                return;
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (e.CommandName == "Eliminar")
                {
                    sql.EjecutarConsulta("update GTCLIENTEPERIODSERV set estado = 'false' where sec = " + id + "", null);
                }
                if (e.CommandName == "Editar")
                {
                    var serv = db.GTCLIENTEPERIODSERV.Single(a => a.sec == id);
                    try
                    {
                        txtInicioServicio.SelectedDate = serv.fechaInicioServicio;
                    }
                    catch
                    {

                    }
                    ddlPeriodicidad.SelectedValue = serv.idPeriodicidad.ToString();
                    cbxServicios.SelectedValue = serv.idServicio.ToString();
                }
                cargarPeriodicidadServ();
            }
        }

        protected void LinkButton1_Click(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            cargaOrdenes();
        }

        protected void rdgOrdenes_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = (GridDataItem)e.Item;
            int id = v.validaNumInt(item["sec"].Text);
            lblIdOrden.Text = item["sec"].Text;
            cbxTCliente.SelectedValue = "1";
            Panel1.Visible = true;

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
                txtApellidoP.Text = item["apellidoPaterno"].Text;
                txtApellidoM.Text = item["apellidoMaterno"].Text;
                txtNombre1.Text = item["Nombre1"].Text;
                txtNombre2.Text = item["Nombre2"].Text;
                Panel3.Visible = false;
                Panel4.Visible = true;
                cargarCorreos("natural");
                cargarTelf("natural", "fijo");
                cargarTelf("natural", "movil");
            }
        }

        protected void ImageButton1_Click(object sender, EventArgs e)
        {
            Panel1.Visible = true;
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
        void cargaEjecutivoTrabajo()
        {

        }
    }
}
