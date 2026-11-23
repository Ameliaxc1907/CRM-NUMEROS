using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using AspxMvc.Clases;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Controls
{
    public partial class FirmaElectronicaVentaPanel : UserControl
    {
        public event Action<string> VigenciaChanged;
        public event Action<string, string> SolicitanteChanged;

        private static readonly Dictionary<string, string[]> CantonesPorProvincia = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            { "PICHINCHA", new[] { "QUITO", "RUMIÑAHUI", "MEJIA", "CAYAMBE", "PEDRO MONCAYO", "SAN MIGUEL DE LOS BANCOS", "PEDRO VICENTE MALDONADO", "PUERTO QUITO" } },
            { "GUAYAS", new[] { "GUAYAQUIL", "SAMBORONDON", "DAULE", "DURAN", "MILAGRO", "SAMBORONDÓN", "SALITRE", "EL TRIUNFO", "NARANJAL", "PLAYAS" } },
            { "AZUAY", new[] { "CUENCA", "GUALACEO", "PAUTE", "SANTA ISABEL", "CHORDELEG", "GIRÓN", "SIGSIG" } },
            { "MANABI", new[] { "PORTOVIEJO", "MANTA", "CHONE", "MONTECRISTI", "JIPIJAPA", "SUCRE", "BAHIA DE CARAQUEZ", "PEDERNALES" } },
            { "TUNGURAHUA", new[] { "AMBATO", "BAÑOS", "PELILEO", "PILLARO", "CEVALLOS", "TISALEO" } },
            { "EL ORO", new[] { "MACHALA", "PASAJE", "SANTA ROSA", "HUAQUILLAS", "PIÑAS", "ARENILLAS" } },
            { "LOJA", new[] { "LOJA", "CATAMAYO", "CARIAMANGA", "MACARA", "CALVAS", "SARAGURO" } },
            { "IMBABURA", new[] { "IBARRA", "OTAVALO", "COTACACHI", "ANTONIO ANTE", "PIMAMPIRO" } },
            { "CHIMBORAZO", new[] { "RIOBAMBA", "GUANO", "ALAUSI", "CHAMBO", "COLTA" } },
            { "COTOPAXI", new[] { "LATACUNGA", "SALCEDO", "PUJILI", "LA MANA", "SAQUISILI" } },
            { "SANTO DOMINGO DE LOS TSACHILAS", new[] { "SANTO DOMINGO", "LA CONCORDIA" } },
            { "SANTA ELENA", new[] { "SANTA ELENA", "LA LIBERTAD", "SALINAS" } },
            { "LOS RIOS", new[] { "BABAHOYO", "QUEVEDO", "VENTANAS", "VINCES", "BABA", "MONTALVO" } },
            { "ESMERALDAS", new[] { "ESMERALDAS", "ATACAMES", "QUININDE", "SAN LORENZO", "MUISNE" } },
            { "CARCHI", new[] { "TULCAN", "MONTUFAR", "BOLIVAR", "ESPEJO", "MIRA" } },
            { "BOLIVAR", new[] { "GUARANDA", "CHILLANES", "CHIMBO", "SAN MIGUEL", "CALUMA" } },
            { "CAÑAR", new[] { "AZOGUES", "LA TRONCAL", "CAÑAR", "BIBLIAN" } },
            { "PASTAZA", new[] { "PUYO", "MERA", "SANTA CLARA", "ARAJUNO" } },
            { "MORONA SANTIAGO", new[] { "MACAS", "GUALAQUIZA", "SUCUA", "LIMON INDANZA" } },
            { "NAPO", new[] { "TENA", "ARCHIDONA", "QUIJOS", "EL CHACO" } },
            { "ORELLANA", new[] { "FRANCISCO DE ORELLANA", "COCA", "LA JOYA DE LOS SACHAS", "LORETO" } },
            { "SUCUMBIOS", new[] { "NUEVA LOJA", "LAGO AGRIO", "SHUSHUFINDI", "CASCALES" } },
            { "ZAMORA CHINCHIPE", new[] { "ZAMORA", "YANTZAZA", "EL PANGUI" } },
            { "GALAPAGOS", new[] { "SAN CRISTOBAL", "SANTA CRUZ", "ISABELA" } }
        };

        public FirmaElectronicaVentaPanel()
        {
            hfClienteId = new HiddenField { Value = "0" };
            hfVigencia = new HiddenField { Value = "9" };
            hfSolicitanteTipo = new HiddenField { Value = "NATURAL_CEDULA" };
            hfPasoActivo = new HiddenField { Value = "1" };
            hfCedulaFrontalBase64 = new HiddenField();
            hfCedulaFrontalNombre = new HiddenField();
            hfCedulaPosteriorBase64 = new HiddenField();
            hfCedulaPosteriorNombre = new HiddenField();
            hfSelfieCedulaBase64 = new HiddenField();
            hfSelfieCedulaNombre = new HiddenField();
            hfRucFileBase64 = new HiddenField();
            hfRucFileNombre = new HiddenField();
            hfArchivoAdicionalBase64 = new HiddenField();
            hfArchivoAdicionalNombre = new HiddenField();
            hfEfactPayloadJson = new HiddenField();
            txtNumeroIdentificacion = new TextBox();
            txtCodigoDactilar = new TextBox();
            txtRucSolicitante = new TextBox();
            txtNombres = new TextBox();
            txtApellidoP = new TextBox();
            txtApellidoM = new TextBox();
            txtFechaNacimiento = new TextBox();
            ddlSexo = new DropDownList();
            ddlNacionalidad = new DropDownList();
            txtCelular = new TextBox();
            txtTelefonoSecundario = new TextBox();
            txtCorreo = new TextBox();
            txtCorreoSecundario = new TextBox();
            ddlProvincia = new DropDownList();
            ddlCanton = new DropDownList();
            txtDireccion = new TextBox();
            ddlTipoDocumento = new DropDownList();
            txtEmpresaRuc = new TextBox();
            txtEmpresaRazonSocial = new TextBox();
            txtEmpresaDepartamento = new TextBox();
            txtEmpresaCargo = new TextBox();
            txtEmpresaMotivo = new TextBox();
            pnlInfoRepresentanteLegal = new Panel();
            ddlTipoDocRepresentante = new DropDownList();
            txtIdentificacionRepresentante = new TextBox();
            txtNombresRepresentante = new TextBox();
            txtApellidosRepresentante = new TextBox();
            hfVideoAceptacionBase64 = new HiddenField();
            hfVideoAceptacionNombre = new HiddenField();
            hfNombramientoBase64 = new HiddenField();
            hfNombramientoNombre = new HiddenField();
            hfConstitucionBase64 = new HiddenField();
            hfConstitucionNombre = new HiddenField();
            hfCedulaRepresentanteBase64 = new HiddenField();
            hfCedulaRepresentanteNombre = new HiddenField();
            hfAutorizacionBase64 = new HiddenField();
            hfAutorizacionNombre = new HiddenField();
            hfAceptacionNombramientoBase64 = new HiddenField();
            hfAceptacionNombramientoNombre = new HiddenField();
            cardDocRuc = new HtmlGenericControl("div");
            cardDocNombramiento = new HtmlGenericControl("div");
            cardDocConstitucion = new HtmlGenericControl("div");
            cardDocCedulaRepresentante = new HtmlGenericControl("div");
            cardDocAutorizacion = new HtmlGenericControl("div");
            cardDocAceptacionNombramiento = new HtmlGenericControl("div");
            cardDocVideoAceptacion = new HtmlGenericControl("div");
        }

        public int ClienteId
        {
            get
            {
                int id;
                return int.TryParse(hfClienteId.Value, out id) ? id : 0;
            }
            set
            {
                hfClienteId.Value = value.ToString(CultureInfo.InvariantCulture);
            }
        }

        public string VigenciaSeleccionada
        {
            get { return string.IsNullOrEmpty(hfVigencia.Value) ? "9" : hfVigencia.Value; }
            set { hfVigencia.Value = value; }
        }

        public string SolicitanteTipo
        {
            get { return string.IsNullOrEmpty(hfSolicitanteTipo.Value) ? "NATURAL_CEDULA" : hfSolicitanteTipo.Value; }
            set { hfSolicitanteTipo.Value = value; }
        }

        public string PasoActivo
        {
            get { return string.IsNullOrEmpty(hfPasoActivo.Value) ? "1" : hfPasoActivo.Value; }
            set { hfPasoActivo.Value = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarProvincias();
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            btnValidarPrepararEfact.Visible = EfactApiFabrica.IntegracionHabilitada;
            base.OnPreRender(e);
            ActualizarEstilosVigencia();
            ActualizarEstilosSolicitante();
            ValidarCamposObligatorios();
            if (hfPasoActivo.Value == "2")
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "restaurarPasoActivo", "if(typeof feCambiarPaso === 'function') feCambiarPaso(2);", true);
            }
        }

        private void CargarProvincias()
        {
            if (ddlProvincia.Items.Count > 0)
                return;

            ddlProvincia.Items.Clear();
            ddlModProvincia.Items.Clear();

            ddlProvincia.Items.Add(new ListItem("-- Seleccione provincia --", ""));
            ddlModProvincia.Items.Add(new ListItem("-- Seleccione provincia --", ""));

            foreach (string prov in CantonesPorProvincia.Keys.OrderBy(p => p))
            {
                ddlProvincia.Items.Add(new ListItem(prov, prov));
                ddlModProvincia.Items.Add(new ListItem(prov, prov));
            }

            if (ddlProvincia.Items.FindByValue("PICHINCHA") != null)
            {
                ddlProvincia.SelectedValue = "PICHINCHA";
                ddlModProvincia.SelectedValue = "PICHINCHA";
                CargarCantones("PICHINCHA");
            }
        }

        private void CargarCantones(string provincia)
        {
            ddlCanton.Items.Clear();
            ddlModCanton.Items.Clear();

            ddlCanton.Items.Add(new ListItem("-- Seleccione cantón --", ""));
            ddlModCanton.Items.Add(new ListItem("-- Seleccione cantón --", ""));

            if (!string.IsNullOrEmpty(provincia) && CantonesPorProvincia.ContainsKey(provincia))
            {
                foreach (string can in CantonesPorProvincia[provincia].OrderBy(c => c))
                {
                    ddlCanton.Items.Add(new ListItem(can, can));
                    ddlModCanton.Items.Add(new ListItem(can, can));
                }
            }

            if (ddlCanton.Items.FindByValue("QUITO") != null)
            {
                ddlCanton.SelectedValue = "QUITO";
                ddlModCanton.SelectedValue = "QUITO";
            }
            else if (ddlCanton.Items.Count > 1)
            {
                ddlCanton.SelectedIndex = 1;
                ddlModCanton.SelectedIndex = 1;
            }
        }

        protected void Provincia_Changed(object sender, EventArgs e)
        {
            CargarCantones(ddlProvincia.SelectedValue);
            ddlModProvincia.SelectedValue = ddlProvincia.SelectedValue;
            ValidarCamposObligatorios();
        }

        protected void TipoDocumento_Changed(object sender, EventArgs e)
        {
            if (SolicitanteChanged != null)
            {
                SolicitanteChanged(ddlTipoDocumento.SelectedValue, SolicitanteTipo == "REPRESENTANTE_LEGAL" ? "EMPRESA" : "NATURAL");
            }
            ValidarCamposObligatorios();
        }

        public void Inicializar(int idCliente, string duracionValor, string tipoDocValor, string tipoRequisitos)
        {
            CargarProvincias();
            ClienteId = idCliente;

            if (!string.IsNullOrEmpty(duracionValor))
                VigenciaSeleccionada = duracionValor;

            if (!string.IsNullOrEmpty(tipoRequisitos) && tipoRequisitos.Equals("EMPRESA", StringComparison.OrdinalIgnoreCase))
                SolicitanteTipo = "REPRESENTANTE_LEGAL";
            else if (!string.IsNullOrEmpty(tipoDocValor) && tipoDocValor.Equals("RUC", StringComparison.OrdinalIgnoreCase))
                SolicitanteTipo = "NATURAL_RUC";
            else
                SolicitanteTipo = "NATURAL_CEDULA";

            if (!string.IsNullOrEmpty(tipoDocValor) && ddlTipoDocumento.Items.FindByValue(tipoDocValor) != null)
                ddlTipoDocumento.SelectedValue = tipoDocValor;

            ActualizarEstilosVigencia();
            ActualizarEstilosSolicitante();
            CargarCliente(idCliente);
        }

        public void CargarCliente(int idCliente)
        {
            if (idCliente <= 0 && ClienteId > 0)
                idCliente = ClienteId;
            else
                ClienteId = idCliente;

            if (idCliente <= 0)
                return;

            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.CLIENTES c = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);
                    if (c == null)
                        return;

                    string idNum = (c.numeroIdentificacion ?? string.Empty).Trim();
                    string tipoCli = (c.tipo_cliente ?? string.Empty).Trim();

                    // Ajustar campos y documentos según el tipo de solicitante seleccionado actualmente
                    switch (SolicitanteTipo)
                    {
                        case "NATURAL_CEDULA":
                            if (ddlTipoDocumento.Items.FindByValue("CEDULA") != null)
                                ddlTipoDocumento.SelectedValue = "CEDULA";

                            // Cédula: 10 dígitos (si idNum tiene 13 dígitos como RUC natural, tomar los 10 primeros)
                            if (idNum.Length >= 10)
                                txtNumeroIdentificacion.Text = idNum.Substring(0, 10);
                            else
                                txtNumeroIdentificacion.Text = idNum;

                            txtRucSolicitante.Text = string.Empty;
                            divRucSolicitante.Visible = false;
                            divSpacerRow4.Visible = true;
                            pnlAvisoSinRuc.Visible = true;
                            pnlDatosEmpresa.Visible = false;
                            break;

                        case "NATURAL_RUC":
                            if (ddlTipoDocumento.Items.FindByValue("CEDULA") != null)
                                ddlTipoDocumento.SelectedValue = "CEDULA";

                            // RUC: 13 dígitos
                            if (idNum.Length == 10)
                                txtRucSolicitante.Text = idNum + "001";
                            else
                                txtRucSolicitante.Text = idNum;

                            if (idNum.Length >= 10)
                                txtNumeroIdentificacion.Text = idNum.Substring(0, 10);
                            else
                                txtNumeroIdentificacion.Text = idNum;

                            divRucSolicitante.Visible = true;
                            divSpacerRow4.Visible = false;
                            pnlAvisoSinRuc.Visible = false;
                            pnlDatosEmpresa.Visible = false;
                            break;

                        case "REPRESENTANTE_LEGAL":
                            if (ddlTipoDocumento.Items.FindByValue("CEDULA") != null)
                                ddlTipoDocumento.SelectedValue = "CEDULA";

                            if (ddlTipoDocRepresentante != null && ddlTipoDocRepresentante.Items.FindByValue("CEDULA") != null)
                                ddlTipoDocRepresentante.SelectedValue = "CEDULA";

                            if (tipoCli == "2")
                            {
                                // Cliente es Sociedad en CRM:
                                // Autocompletar datos empresariales con datos del CRM
                                txtEmpresaRuc.Text = idNum;
                                txtEmpresaRazonSocial.Text = (c.nombreRazonSocial ?? string.Empty).Trim();
                                txtEmpresaCargo.Text = string.IsNullOrEmpty(c.profesion) ? "Gerente General" : c.profesion.Trim();
                                txtEmpresaDepartamento.Text = "Gerencia";
                                txtEmpresaMotivo.Text = "Trámites tributarios y legales";

                                // Datos de identificación del representante
                                if (!string.IsNullOrEmpty(c.identificacionRep))
                                {
                                    txtIdentificacionRepresentante.Text = c.identificacionRep.Trim();
                                    txtNumeroIdentificacion.Text = c.identificacionRep.Trim();
                                }
                                else
                                {
                                    txtIdentificacionRepresentante.Text = string.Empty;
                                    txtNumeroIdentificacion.Text = string.Empty;
                                }
                            }
                            else
                            {
                                // Cliente es Persona Natural en CRM y selecciona Sociedad:
                                // El RUC de la empresa DEBE quedar vacío (NO usar identificación personal)
                                txtEmpresaRuc.Text = string.Empty;
                                if (string.IsNullOrEmpty(txtEmpresaRazonSocial.Text.Trim()))
                                    txtEmpresaRazonSocial.Text = string.Empty;
                                txtEmpresaCargo.Text = string.IsNullOrEmpty(c.profesion) ? "Gerente General" : c.profesion.Trim();
                                txtEmpresaDepartamento.Text = "Gerencia";
                                txtEmpresaMotivo.Text = "Trámites tributarios y legales";

                                // Mantener datos personales del cliente en la sección de información del representante
                                string cedulaPersonal = idNum.Length >= 10 ? idNum.Substring(0, 10) : idNum;
                                txtIdentificacionRepresentante.Text = cedulaPersonal;
                                txtNumeroIdentificacion.Text = cedulaPersonal;
                            }

                            divRucSolicitante.Visible = false;
                            pnlAvisoSinRuc.Visible = false;
                            pnlDatosEmpresa.Visible = true;
                            if (pnlInfoRepresentanteLegal != null)
                                pnlInfoRepresentanteLegal.Visible = true;
                            break;
                    }

                    // Nombres y apellidos
                    string pNombre = (c.nombre1 ?? string.Empty).Trim();
                    string sNombre = (c.nombre2 ?? string.Empty).Trim();
                    string pApellido = (c.apellidoPaterno ?? string.Empty).Trim();
                    string sApellido = (c.apellidoMaterno ?? string.Empty).Trim();

                    // Si es representante legal y tiene representante registrado en BD
                    if (SolicitanteTipo == "REPRESENTANTE_LEGAL" && !string.IsNullOrEmpty(c.representante))
                    {
                        string[] repPartes = c.representante.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (repPartes.Length >= 4)
                        {
                            pApellido = repPartes[0];
                            sApellido = repPartes[1];
                            pNombre = repPartes[2];
                            sNombre = string.Join(" ", repPartes.Skip(3));
                        }
                        else if (repPartes.Length == 3)
                        {
                            pApellido = repPartes[0];
                            sApellido = repPartes[1];
                            pNombre = repPartes[2];
                            sNombre = string.Empty;
                        }
                        else if (repPartes.Length == 2)
                        {
                            pNombre = repPartes[0];
                            pApellido = repPartes[1];
                            sNombre = string.Empty;
                            sApellido = string.Empty;
                        }
                        else if (repPartes.Length == 1)
                        {
                            pNombre = repPartes[0];
                            sNombre = string.Empty;
                            pApellido = string.Empty;
                            sApellido = string.Empty;
                        }
                    }
                    else if (string.IsNullOrEmpty(pNombre) && string.IsNullOrEmpty(pApellido))
                    {
                        string razon = (c.nombreRazonSocial ?? string.Empty).Trim();
                        string[] partes = razon.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (partes.Length >= 4)
                        {
                            pApellido = partes[0];
                            sApellido = partes[1];
                            pNombre = partes[2];
                            sNombre = string.Join(" ", partes.Skip(3));
                        }
                        else if (partes.Length == 3)
                        {
                            pApellido = partes[0];
                            sApellido = partes[1];
                            pNombre = partes[2];
                        }
                        else if (partes.Length == 2)
                        {
                            pApellido = partes[0];
                            pNombre = partes[1];
                        }
                        else if (partes.Length == 1)
                        {
                            pNombre = partes[0];
                        }
                    }

                    txtNombres.Text = (pNombre + " " + sNombre).Trim();
                    txtApellidoP.Text = pApellido;
                    txtApellidoM.Text = sApellido;

                    if (SolicitanteTipo == "REPRESENTANTE_LEGAL")
                    {
                        txtNombresRepresentante.Text = (pNombre + " " + sNombre).Trim();
                        txtApellidosRepresentante.Text = (pApellido + " " + sApellido).Trim();
                    }

                    // Fecha de nacimiento
                    if (c.fechaNacimiento.HasValue)
                        txtFechaNacimiento.Text = c.fechaNacimiento.Value.ToString("yyyy-MM-dd");
                    else
                        txtFechaNacimiento.Text = string.Empty;

                    // Sexo
                    string sexo = (c.sexo ?? string.Empty).Trim().ToUpperInvariant();
                    if (sexo.StartsWith("M") && ddlSexo.Items.FindByValue("M") != null)
                        ddlSexo.SelectedValue = "M";
                    else if (sexo.StartsWith("F") && ddlSexo.Items.FindByValue("F") != null)
                        ddlSexo.SelectedValue = "F";
                    else
                        ddlSexo.SelectedIndex = 0;

                    // Celular
                    string cel = (c.celular ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(cel))
                    {
                        Datos.GTTELEFONOSPARAM t = db.GTTELEFONOSPARAM
                            .Where(a => a.idCliente == idCliente && a.estado == true && a.tipo == "movil")
                            .OrderByDescending(a => a.sec)
                            .FirstOrDefault();
                        if (t != null)
                            cel = (t.descripcion ?? string.Empty).Trim();
                    }
                    txtCelular.Text = cel;

                    // Correo principal
                    string cor = (c.correo ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(cor))
                    {
                        Datos.GTEMAILPARAM em = db.GTEMAILPARAM
                            .Where(a => a.idCliente == idCliente && a.estado == true)
                            .OrderByDescending(a => a.sec)
                            .FirstOrDefault();
                        if (em != null)
                            cor = (em.descripcion ?? string.Empty).Trim();
                    }
                    txtCorreo.Text = cor;

                    // Teléfono secundario y correo secundario
                    txtTelefonoSecundario.Text = (c.telefonoConvencional ?? c.telefonoOfi ?? string.Empty).Trim();
                    txtCorreoSecundario.Text = (c.emailOfi ?? string.Empty).Trim();

                    // Dirección
                    txtDireccion.Text = (c.direccion ?? string.Empty).Trim();

                    // Intentar recuperar provincia y cantón guardados
                    RecuperarProvinciaCanton(c);

                    ActualizarEstilosVigencia();
                    ActualizarEstilosSolicitante();
                    ValidarCamposObligatorios();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error cargando cliente firma: " + ex);
            }
        }

        private void RecuperarProvinciaCanton(Datos.CLIENTES c)
        {
            string obs = c.observaciones ?? string.Empty;
            if (obs.Contains("[FIRMA:"))
            {
                int start = obs.IndexOf("[FIRMA:", StringComparison.Ordinal);
                int end = obs.IndexOf("]", start, StringComparison.Ordinal);
                if (end > start)
                {
                    string tag = obs.Substring(start + 7, end - (start + 7));
                    string[] pares = tag.Split('|');
                    foreach (string par in pares)
                    {
                        string[] kv = par.Split('=');
                        if (kv.Length == 2)
                        {
                            string k = kv[0].Trim().ToUpperInvariant();
                            string v = kv[1].Trim().ToUpperInvariant();
                            if (k == "PROVINCIA" && ddlProvincia.Items.FindByValue(v) != null)
                            {
                                ddlProvincia.SelectedValue = v;
                                ddlModProvincia.SelectedValue = v;
                                CargarCantones(v);
                            }
                            else if (k == "CANTON" && ddlCanton.Items.FindByValue(v) != null)
                            {
                                ddlCanton.SelectedValue = v;
                                ddlModCanton.SelectedValue = v;
                            }
                            else if (k == "CARGO" && !string.IsNullOrEmpty(v))
                            {
                                txtEmpresaCargo.Text = v;
                            }
                            else if (k == "DACTILAR" && !string.IsNullOrEmpty(v))
                            {
                                txtCodigoDactilar.Text = v;
                                txtModCodigoDactilar.Text = v;
                            }
                        }
                    }
                    return;
                }
            }

            // Fallback a Pichincha / Quito si no se detectó
            if (ddlProvincia.Items.FindByValue("PICHINCHA") != null)
            {
                ddlProvincia.SelectedValue = "PICHINCHA";
                ddlModProvincia.SelectedValue = "PICHINCHA";
                CargarCantones("PICHINCHA");
            }
        }

        protected void Vigencia_Click(object sender, EventArgs e)
        {
            LinkButton btn = sender as LinkButton;
            if (btn == null)
                return;

            VigenciaSeleccionada = btn.CommandArgument;
            ActualizarEstilosVigencia();

            if (VigenciaChanged != null)
            {
                VigenciaChanged(VigenciaSeleccionada);
            }
        }

        protected void TipoSolicitante_Click(object sender, EventArgs e)
        {
            LinkButton btn = sender as LinkButton;
            if (btn == null)
                return;

            SolicitanteTipo = btn.CommandArgument;
            ActualizarEstilosSolicitante();

            string reqTipo = (SolicitanteTipo == "REPRESENTANTE_LEGAL") ? "EMPRESA" : "NATURAL";
            string docCot = (SolicitanteTipo == "NATURAL_RUC") ? "RUC" : "CEDULA";

            if (ddlTipoDocumento.Items.FindByValue("CEDULA") != null)
                ddlTipoDocumento.SelectedValue = "CEDULA";

            // Recargar automáticamente los campos según el tipo de solicitante seleccionado
            if (ClienteId > 0)
            {
                CargarCliente(ClienteId);
            }

            if (SolicitanteChanged != null)
            {
                SolicitanteChanged(docCot, reqTipo);
            }

            ValidarCamposObligatorios();
        }

        private void ActualizarEstilosVigencia()
        {
            string vig = VigenciaSeleccionada;
            MarcarBotonVigencia(btnVig7Dias, vig == "9" || vig == "10");
            MarcarBotonVigencia(btnVig30Dias, vig == "12" || vig == "11");
            MarcarBotonVigencia(btnVig1Anio, vig == "21" || vig == "20");
            MarcarBotonVigencia(btnVig2Anios, vig == "31" || vig == "30");
            MarcarBotonVigencia(btnVig3Anios, vig == "40" || vig == "39");
            MarcarBotonVigencia(btnVig4Anios, vig == "49" || vig == "48");
            MarcarBotonVigencia(btnVig5Anios, vig == "57" || vig == "56");
        }

        private void MarcarBotonVigencia(LinkButton btn, bool activo)
        {
            if (btn == null) return;
            string css = "fe-vigencia-btn";
            if (activo) css += " fe-active";
            btn.CssClass = css;
        }

        private void ActualizarEstilosSolicitante()
        {
            string tipo = SolicitanteTipo;
            MarcarTabSolicitante(btnTabNaturalCedula, tipo == "NATURAL_CEDULA");
            MarcarTabSolicitante(btnTabNaturalRuc, tipo == "NATURAL_RUC");
            MarcarTabSolicitante(btnTabRepresentanteLegal, tipo == "REPRESENTANTE_LEGAL");

            pnlAvisoSinRuc.Visible = (tipo == "NATURAL_CEDULA");
            divRucSolicitante.Visible = (tipo == "NATURAL_RUC");
            divSpacerRow4.Visible = (tipo == "NATURAL_CEDULA");
            pnlDatosEmpresa.Visible = (tipo == "REPRESENTANTE_LEGAL");
            if (pnlInfoRepresentanteLegal != null)
                pnlInfoRepresentanteLegal.Visible = (tipo == "REPRESENTANTE_LEGAL");

            if (tipo == "REPRESENTANTE_LEGAL")
                lblTituloStep3.InnerText = "Información del representante";
            else
                lblTituloStep3.InnerText = "Completa la información del solicitante";

            bool esRep = (tipo == "REPRESENTANTE_LEGAL");
            bool esRuc = (tipo == "NATURAL_RUC");
            bool es3ra = EsTerceraEdad();

            if (cardDocRuc != null)
                cardDocRuc.Style["display"] = (esRep || esRuc) ? "flex" : "none";
            if (cardDocNombramiento != null)
                cardDocNombramiento.Style["display"] = esRep ? "flex" : "none";
            if (cardDocConstitucion != null)
                cardDocConstitucion.Style["display"] = esRep ? "flex" : "none";
            if (cardDocCedulaRepresentante != null)
                cardDocCedulaRepresentante.Style["display"] = esRep ? "flex" : "none";
            if (cardDocAutorizacion != null)
                cardDocAutorizacion.Style["display"] = esRep ? "flex" : "none";
            if (cardDocAceptacionNombramiento != null)
                cardDocAceptacionNombramiento.Style["display"] = esRep ? "flex" : "none";
            if (cardDocVideoAceptacion != null)
                cardDocVideoAceptacion.Style["display"] = (es3ra || !string.IsNullOrEmpty(hfVideoAceptacionBase64.Value)) ? "flex" : "none";
        }

        private void MarcarTabSolicitante(LinkButton btn, bool activo)
        {
            if (btn == null) return;
            string css = "fe-solicitante-card";
            if (activo) css += " fe-active";
            btn.CssClass = css;
        }

        public List<string> ObtenerCamposFaltantes()
        {
            List<string> faltantes = new List<string>();

            // Identificación
            string iden = txtNumeroIdentificacion.Text.Trim();
            if (string.IsNullOrEmpty(iden) || iden.Length < 10)
                faltantes.Add("Número de identificación");

            // Código dactilar (obligatorio para Cédula)
            if (ddlTipoDocumento.SelectedValue == "CEDULA" && string.IsNullOrEmpty(txtCodigoDactilar.Text.Trim()))
                faltantes.Add("Código dactilar");

            // RUC Solicitante si es Natural RUC
            if (SolicitanteTipo == "NATURAL_RUC")
            {
                string rucSol = txtRucSolicitante.Text.Trim();
                if (string.IsNullOrEmpty(rucSol) || rucSol.Length != 13)
                    faltantes.Add("RUC del solicitante (13 dígitos)");
            }

            // Nombres y apellidos
            if (string.IsNullOrEmpty(txtNombres.Text.Trim()))
                faltantes.Add("Nombres");
            if (string.IsNullOrEmpty(txtApellidoP.Text.Trim()))
                faltantes.Add("Primer apellido");

            // Fecha de nacimiento
            DateTime fn;
            if (string.IsNullOrEmpty(txtFechaNacimiento.Text.Trim()) || !DateTime.TryParse(txtFechaNacimiento.Text.Trim(), out fn))
                faltantes.Add("Fecha de nacimiento");

            // Sexo
            if (string.IsNullOrEmpty(ddlSexo.SelectedValue))
                faltantes.Add("Sexo");

            // Celular
            string cel = txtCelular.Text.Trim();
            if (string.IsNullOrEmpty(cel) || cel.Length < 9)
                faltantes.Add("Celular");

            // Correo principal
            string cor = txtCorreo.Text.Trim();
            if (string.IsNullOrEmpty(cor) || !cor.Contains("@") || !cor.Contains("."))
                faltantes.Add("Correo electrónico principal");

            // Ubicación
            if (string.IsNullOrEmpty(ddlProvincia.SelectedValue))
                faltantes.Add("Provincia");
            if (string.IsNullOrEmpty(ddlCanton.SelectedValue))
                faltantes.Add("Cantón");
            if (string.IsNullOrEmpty(txtDireccion.Text.Trim()) || txtDireccion.Text.Trim().Length < 5)
                faltantes.Add("Dirección domiciliaria");

            // Empresa si es Representante Legal
            if (SolicitanteTipo == "REPRESENTANTE_LEGAL")
            {
                if (string.IsNullOrEmpty(txtEmpresaRuc.Text.Trim()) || txtEmpresaRuc.Text.Trim().Length != 13)
                    faltantes.Add("RUC de la empresa");
                if (string.IsNullOrEmpty(txtEmpresaRazonSocial.Text.Trim()))
                    faltantes.Add("Razón social de la empresa");
                if (string.IsNullOrEmpty(txtEmpresaCargo.Text.Trim()))
                    faltantes.Add("Cargo del representante");
                if (string.IsNullOrEmpty(txtIdentificacionRepresentante.Text.Trim()))
                    faltantes.Add("Identificación del representante");
                if (string.IsNullOrEmpty(txtNombresRepresentante.Text.Trim()))
                    faltantes.Add("Nombres del representante");
                if (string.IsNullOrEmpty(txtApellidosRepresentante.Text.Trim()))
                    faltantes.Add("Apellidos del representante");
            }

            return faltantes;
        }

        public bool EsTerceraEdad()
        {
            string texto = (txtFechaNacimiento != null ? txtFechaNacimiento.Text : string.Empty).Trim();
            if (string.IsNullOrEmpty(texto)) return false;

            DateTime fn;
            string[] formatos = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "yyyy/MM/dd", "dd-MM-yyyy", "d-M-yyyy" };
            if (!DateTime.TryParseExact(texto, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out fn))
            {
                if (!DateTime.TryParse(texto, new CultureInfo("es-EC"), DateTimeStyles.None, out fn))
                {
                    if (!DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out fn))
                        return false;
                }
            }

            int edad = DateTime.Today.Year - fn.Year;
            if (fn.Date > DateTime.Today.AddYears(-edad)) edad--;
            return edad >= 65;
        }

        public bool ValidarCamposObligatorios()
        {
            ActualizarEstilosSolicitante();
            List<string> faltantes = ObtenerCamposFaltantes();

            pnlAvisoIncompleto.Visible = true;
            pnlAvisoCompleto.Visible = true;

            if (faltantes.Count > 0)
            {
                pnlAvisoIncompleto.Style["display"] = "flex";
                pnlAvisoCompleto.Style["display"] = "none";

                string badges = string.Join(" ", faltantes.Select(f => "<span class='fe-missing-badge'>" + f + "</span>"));
                litCamposFaltantesResumen.Text = "Campos obligatorios pendientes: " + badges;
                ScriptManager.RegisterStartupScript(this, this.GetType(), "feSyncLive", "if(window.feSetupAutoResaltado) window.feSetupAutoResaltado();", true);
                return false;
            }
            else
            {
                pnlAvisoIncompleto.Style["display"] = "none";
                pnlAvisoCompleto.Style["display"] = "flex";
                litCamposFaltantesResumen.Text = string.Empty;
                ScriptManager.RegisterStartupScript(this, this.GetType(), "feSyncLive", "if(window.feSetupAutoResaltado) window.feSetupAutoResaltado();", true);
                return true;
            }
        }

        protected void GuardarModal_Click(object sender, EventArgs e)
        {
            lblModalError.Visible = false;
            int idCli = ClienteId;
            if (idCli <= 0)
            {
                lblModalError.Text = "Por favor seleccione un cliente antes de guardar los datos.";
                lblModalError.Visible = true;
                return;
            }

            try
            {
                // Copiar valores ingresados en el modal a los controles principales si tenían valor
                if (!string.IsNullOrEmpty(txtModIdentificacion.Text.Trim()))
                    txtNumeroIdentificacion.Text = txtModIdentificacion.Text.Trim();
                if (!string.IsNullOrEmpty(txtModCodigoDactilar.Text.Trim()))
                    txtCodigoDactilar.Text = txtModCodigoDactilar.Text.Trim();
                if (!string.IsNullOrEmpty(txtModRucSol.Text.Trim()))
                    txtRucSolicitante.Text = txtModRucSol.Text.Trim();
                if (!string.IsNullOrEmpty(txtModNombres.Text.Trim()))
                    txtNombres.Text = txtModNombres.Text.Trim();
                if (!string.IsNullOrEmpty(txtModApellidoP.Text.Trim()))
                    txtApellidoP.Text = txtModApellidoP.Text.Trim();
                if (!string.IsNullOrEmpty(txtModFechaNac.Text.Trim()))
                    txtFechaNacimiento.Text = txtModFechaNac.Text.Trim();
                if (!string.IsNullOrEmpty(ddlModSexo.SelectedValue))
                    ddlSexo.SelectedValue = ddlModSexo.SelectedValue;
                if (!string.IsNullOrEmpty(txtModCelular.Text.Trim()))
                    txtCelular.Text = txtModCelular.Text.Trim();
                if (!string.IsNullOrEmpty(txtModCorreo.Text.Trim()))
                    txtCorreo.Text = txtModCorreo.Text.Trim();
                if (!string.IsNullOrEmpty(ddlModProvincia.SelectedValue))
                {
                    ddlProvincia.SelectedValue = ddlModProvincia.SelectedValue;
                    CargarCantones(ddlProvincia.SelectedValue);
                }
                if (!string.IsNullOrEmpty(ddlModCanton.SelectedValue))
                    ddlCanton.SelectedValue = ddlModCanton.SelectedValue;
                if (!string.IsNullOrEmpty(txtModDireccion.Text.Trim()))
                    txtDireccion.Text = txtModDireccion.Text.Trim();

                if (SolicitanteTipo == "REPRESENTANTE_LEGAL")
                {
                    if (!string.IsNullOrEmpty(txtModEmpRuc.Text.Trim()))
                        txtEmpresaRuc.Text = txtModEmpRuc.Text.Trim();
                    if (!string.IsNullOrEmpty(txtModEmpRazon.Text.Trim()))
                        txtEmpresaRazonSocial.Text = txtModEmpRazon.Text.Trim();
                    if (!string.IsNullOrEmpty(txtModEmpCargo.Text.Trim()))
                        txtEmpresaCargo.Text = txtModEmpCargo.Text.Trim();
                }

                // Guardar directamente en la base de datos CLIENTES
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    Datos.CLIENTES c = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCli);
                    if (c != null)
                    {
                        string nomFull = txtNombres.Text.Trim();
                        if (!string.IsNullOrEmpty(nomFull))
                        {
                            string[] partesNom = nomFull.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            c.nombre1 = partesNom[0].ToUpperInvariant();
                            c.nombre2 = partesNom.Length > 1 ? string.Join(" ", partesNom.Skip(1)).ToUpperInvariant() : string.Empty;
                        }
                        if (!string.IsNullOrEmpty(txtApellidoP.Text.Trim()))
                            c.apellidoPaterno = txtApellidoP.Text.Trim().ToUpperInvariant();
                        if (!string.IsNullOrEmpty(txtApellidoM.Text.Trim()))
                            c.apellidoMaterno = txtApellidoM.Text.Trim().ToUpperInvariant();

                        DateTime fn;
                        if (DateTime.TryParse(txtFechaNacimiento.Text.Trim(), out fn))
                            c.fechaNacimiento = fn;

                        if (!string.IsNullOrEmpty(ddlSexo.SelectedValue))
                            c.sexo = ddlSexo.SelectedValue;

                        if (!string.IsNullOrEmpty(txtCelular.Text.Trim()))
                            c.celular = txtCelular.Text.Trim();

                        if (!string.IsNullOrEmpty(txtCorreo.Text.Trim()))
                            c.correo = txtCorreo.Text.Trim().ToLowerInvariant();

                        if (!string.IsNullOrEmpty(txtDireccion.Text.Trim()))
                            c.direccion = txtDireccion.Text.Trim().ToUpperInvariant();

                        if (SolicitanteTipo == "REPRESENTANTE_LEGAL")
                        {
                            if (!string.IsNullOrEmpty(txtEmpresaCargo.Text.Trim()))
                                c.profesion = txtEmpresaCargo.Text.Trim().ToUpperInvariant();
                            if (!string.IsNullOrEmpty(txtNumeroIdentificacion.Text.Trim()))
                                c.identificacionRep = txtNumeroIdentificacion.Text.Trim();
                            if (!string.IsNullOrEmpty(txtNombres.Text.Trim()) || !string.IsNullOrEmpty(txtApellidoP.Text.Trim()))
                                c.representante = (txtNombres.Text.Trim() + " " + txtApellidoP.Text.Trim()).Trim().ToUpperInvariant();
                        }

                        // Preservar provincia, cantón y código dactilar estructurados en observaciones
                        string meta = string.Format("[FIRMA:Provincia={0}|Canton={1}|Cargo={2}|Dactilar={3}]",
                            ddlProvincia.SelectedValue,
                            ddlCanton.SelectedValue,
                            txtEmpresaCargo.Text.Trim(),
                            txtCodigoDactilar.Text.Trim());

                        string obs = c.observaciones ?? string.Empty;
                        if (obs.Contains("[FIRMA:"))
                        {
                            int start = obs.IndexOf("[FIRMA:", StringComparison.Ordinal);
                            int end = obs.IndexOf("]", start, StringComparison.Ordinal);
                            if (end > start)
                                obs = obs.Substring(0, start) + meta + obs.Substring(end + 1);
                            else
                                obs += " " + meta;
                        }
                        else
                        {
                            obs = (obs.Trim() + " " + meta).Trim();
                        }
                        c.observaciones = obs;

                        db.SaveChanges();
                    }
                }

                // Cerrar modal vía script
                ScriptManager.RegisterStartupScript(this, GetType(), "cerrarModalFirma", "feCerrarModalCompletar();", true);

                // Re-validar
                ValidarCamposObligatorios();
            }
            catch (Exception ex)
            {
                lblModalError.Text = "Error guardando los datos del cliente: " + ex.Message;
                lblModalError.Visible = true;
            }
        }

        #region Integracion Efact - Solicitud y Documentos

        private static string LimpiarBase64(string valor)
        {
            if (string.IsNullOrEmpty(valor)) return string.Empty;
            int coma = valor.IndexOf(',');
            if (coma >= 0)
            {
                valor = valor.Substring(coma + 1);
            }
            return new string(valor.Where(c => !char.IsWhiteSpace(c)).ToArray());
        }

        private static string ObtenerDescripcionVigencia(string valor)
        {
            switch (valor)
            {
                case "9": case "10": return "7 días";
                case "12": case "11": return "30 días";
                case "21": case "20": return "1 año";
                case "31": case "30": return "2 años";
                case "40": case "39": return "3 años";
                case "49": case "48": return "4 años";
                case "57": case "56": return "5 años";
                default: return string.IsNullOrEmpty(valor) ? "1 año" : valor;
            }
        }

        public bool ValidarDocumentosEfact(out List<string> faltantes)
        {
            faltantes = new List<string>();

            if (string.IsNullOrEmpty(hfCedulaFrontalBase64.Value))
                faltantes.Add("Documento de identificación frontal");

            if (string.IsNullOrEmpty(hfCedulaPosteriorBase64.Value))
                faltantes.Add("Documento de identificación posterior");

            if (string.IsNullOrEmpty(hfSelfieCedulaBase64.Value))
                faltantes.Add("Selfie sosteniendo su documento de identificación");

            // Si es persona de tercera edad (>= 65 años), exigir video de aceptación
            if (EsTerceraEdad())
            {
                if (string.IsNullOrEmpty(hfVideoAceptacionBase64.Value))
                    faltantes.Add("Video de aceptación (obligatorio para persona de tercera edad)");
            }

            if (SolicitanteTipo == "NATURAL_RUC")
            {
                if (string.IsNullOrEmpty(hfRucFileBase64.Value))
                    faltantes.Add("Copia de RUC (obligatoria para Persona Natural con RUC)");
            }
            else if (SolicitanteTipo == "REPRESENTANTE_LEGAL")
            {
                if (string.IsNullOrEmpty(hfRucFileBase64.Value))
                    faltantes.Add("Copia de RUC");

                if (string.IsNullOrEmpty(hfNombramientoBase64.Value))
                    faltantes.Add("Nombramiento del representante");

                if (string.IsNullOrEmpty(hfConstitucionBase64.Value))
                    faltantes.Add("Constitución de la compañía");

                if (string.IsNullOrEmpty(hfCedulaRepresentanteBase64.Value))
                    faltantes.Add("Documento de identificación del representante legal");

                if (string.IsNullOrEmpty(hfAutorizacionBase64.Value))
                    faltantes.Add("Autorización del representante");

                if (string.IsNullOrEmpty(hfAceptacionNombramientoBase64.Value))
                    faltantes.Add("Aceptación de nombramiento");
            }

            return faltantes.Count == 0;
        }

        internal EfactFirmaPreparacion PrepararSolicitudEfact()
        {
            JObject cuerpo = new JObject();

            // Configuración
            cuerpo["solFormatoFirma"] = "P12";
            cuerpo["solVigencia"] = ObtenerDescripcionVigencia(VigenciaSeleccionada);

            // Solicitante
            string tipoSol = SolicitanteTipo;
            cuerpo["solTipoPersona"] = (tipoSol == "REPRESENTANTE_LEGAL") ? "JURIDICA" : "NATURAL";
            cuerpo["solTipoIdentificacion"] = ddlTipoDocumento.SelectedValue;
            cuerpo["solIdentificacion"] = txtNumeroIdentificacion.Text.Trim();

            string dactilar = txtCodigoDactilar.Text.Trim();
            if (!string.IsNullOrEmpty(dactilar))
                cuerpo["solCodigoDactilar"] = dactilar;

            if (tipoSol == "REPRESENTANTE_LEGAL")
            {
                cuerpo["solTieneRuc"] = true;
                string rucEmp = txtEmpresaRuc.Text.Trim();
                if (!string.IsNullOrEmpty(rucEmp))
                    cuerpo["solNroRuc"] = rucEmp;
            }
            else if (tipoSol == "NATURAL_RUC")
            {
                cuerpo["solTieneRuc"] = true;
                string rucSol = txtRucSolicitante.Text.Trim();
                if (!string.IsNullOrEmpty(rucSol))
                    cuerpo["solNroRuc"] = rucSol;
            }
            else
            {
                cuerpo["solTieneRuc"] = false;
                cuerpo["solNroRuc"] = string.Empty;
            }

            cuerpo["solNombres"] = txtNombres.Text.Trim();
            cuerpo["solPrimerApellido"] = txtApellidoP.Text.Trim();
            string segAp = txtApellidoM.Text.Trim();
            if (!string.IsNullOrEmpty(segAp))
                cuerpo["solSegundoApellido"] = segAp;

            string fn = txtFechaNacimiento.Text.Trim();
            if (!string.IsNullOrEmpty(fn))
                cuerpo["solFechaNacimiento"] = fn;

            if (!string.IsNullOrEmpty(ddlSexo.SelectedValue))
                cuerpo["solSexo"] = ddlSexo.SelectedValue;

            if (!string.IsNullOrEmpty(ddlNacionalidad.SelectedValue))
                cuerpo["solNacionalidad"] = ddlNacionalidad.SelectedValue;

            cuerpo["solTelefono1"] = txtCelular.Text.Trim();
            string tel2 = txtTelefonoSecundario.Text.Trim();
            if (!string.IsNullOrEmpty(tel2))
                cuerpo["solTelefono2"] = tel2;

            cuerpo["solCorreo1"] = txtCorreo.Text.Trim();
            string cor2 = txtCorreoSecundario.Text.Trim();
            if (!string.IsNullOrEmpty(cor2))
                cuerpo["solCorreo2"] = cor2;

            cuerpo["solProvincia"] = ddlProvincia.SelectedValue;
            cuerpo["solCanton"] = ddlCanton.SelectedValue;
            cuerpo["solDireccion"] = txtDireccion.Text.Trim();

            // Empresa si es Representante Legal
            if (tipoSol == "REPRESENTANTE_LEGAL")
            {
                cuerpo["solCompanyName"] = txtEmpresaRazonSocial.Text.Trim();
                if (!string.IsNullOrEmpty(txtEmpresaDepartamento.Text.Trim()))
                    cuerpo["solDepartment"] = txtEmpresaDepartamento.Text.Trim();
                cuerpo["solPosition"] = txtEmpresaCargo.Text.Trim();
                if (!string.IsNullOrEmpty(txtEmpresaMotivo.Text.Trim()))
                    cuerpo["solReason"] = txtEmpresaMotivo.Text.Trim();

                if (ddlTipoDocRepresentante != null && !string.IsNullOrEmpty(ddlTipoDocRepresentante.SelectedValue))
                    cuerpo["solIdentificationTypeManager"] = ddlTipoDocRepresentante.SelectedValue;
                if (txtIdentificacionRepresentante != null && !string.IsNullOrEmpty(txtIdentificacionRepresentante.Text.Trim()))
                    cuerpo["solIdentificationManager"] = txtIdentificacionRepresentante.Text.Trim();
                if (txtNombresRepresentante != null && !string.IsNullOrEmpty(txtNombresRepresentante.Text.Trim()))
                    cuerpo["solNamesManager"] = txtNombresRepresentante.Text.Trim();
                if (txtApellidosRepresentante != null && !string.IsNullOrEmpty(txtApellidosRepresentante.Text.Trim()))
                    cuerpo["solLastNameManager"] = txtApellidosRepresentante.Text.Trim();
            }

            // Documentos Biométricos y Soporte
            if (!string.IsNullOrEmpty(hfCedulaFrontalBase64.Value))
                cuerpo["cedulaFrontalBase64"] = LimpiarBase64(hfCedulaFrontalBase64.Value);

            if (!string.IsNullOrEmpty(hfCedulaPosteriorBase64.Value))
                cuerpo["cedulaPosteriorBase64"] = LimpiarBase64(hfCedulaPosteriorBase64.Value);

            if (!string.IsNullOrEmpty(hfSelfieCedulaBase64.Value))
                cuerpo["selfieCedulaBase64"] = LimpiarBase64(hfSelfieCedulaBase64.Value);

            if (!string.IsNullOrEmpty(hfVideoAceptacionBase64.Value))
                cuerpo["videoAceptacionBase64"] = LimpiarBase64(hfVideoAceptacionBase64.Value);

            if (!string.IsNullOrEmpty(hfRucFileBase64.Value))
                cuerpo["rucFileBase64"] = LimpiarBase64(hfRucFileBase64.Value);

            if (!string.IsNullOrEmpty(hfNombramientoBase64.Value))
                cuerpo["nombramientoBase64"] = LimpiarBase64(hfNombramientoBase64.Value);

            if (!string.IsNullOrEmpty(hfConstitucionBase64.Value))
                cuerpo["constitucionBase64"] = LimpiarBase64(hfConstitucionBase64.Value);

            if (!string.IsNullOrEmpty(hfCedulaRepresentanteBase64.Value))
                cuerpo["cedulaRepresentanteBase64"] = LimpiarBase64(hfCedulaRepresentanteBase64.Value);

            if (!string.IsNullOrEmpty(hfAutorizacionBase64.Value))
                cuerpo["autorizacionBase64"] = LimpiarBase64(hfAutorizacionBase64.Value);

            if (!string.IsNullOrEmpty(hfAceptacionNombramientoBase64.Value))
                cuerpo["aceptacionNombramientoBase64"] = LimpiarBase64(hfAceptacionNombramientoBase64.Value);

            if (!string.IsNullOrEmpty(hfArchivoAdicionalBase64.Value))
                cuerpo["archivoAdicionalBase64"] = LimpiarBase64(hfArchivoAdicionalBase64.Value);

            EfactFirmaPreparacion prep = EfactFirmaService.PrepararSolicitud(cuerpo);
            if (prep != null && prep.Preparada && prep.Cuerpo != null)
            {
                hfEfactPayloadJson.Value = prep.Cuerpo.ToString(Newtonsoft.Json.Formatting.None);
            }
            return prep;
        }

        protected void ValidarPrepararEfact_Click(object sender, EventArgs e)
        {
            if (!EfactApiFabrica.IntegracionHabilitada) return;
            hfPasoActivo.Value = "2";
            pnlEfactDocsError.Visible = false;
            pnlEfactDocsExito.Visible = false;

            List<string> faltantes;
            bool docsOk = ValidarDocumentosEfact(out faltantes);

            if (!docsOk)
            {
                pnlEfactDocsError.Visible = true;
                litEfactDocsError.Text = string.Join(", ", faltantes);
                return;
            }

            try
            {
                EfactFirmaPreparacion prep = PrepararSolicitudEfact();
                if (prep != null && prep.Preparada)
                {
                    pnlEfactDocsExito.Visible = true;
                    litEfactDocsExito.Text = "Estructura de solicitud Efact preparada exitosamente. " + (prep.Mensaje ?? string.Empty);
                }
                else
                {
                    pnlEfactDocsError.Visible = true;
                    litEfactDocsError.Text = prep != null ? prep.Mensaje : "No fue posible estructurar la solicitud Efact.";
                }
            }
            catch (Exception ex)
            {
                pnlEfactDocsError.Visible = true;
                litEfactDocsError.Text = "Error al estructurar solicitud: " + ex.Message;
            }
        }

        public bool PrepararSolicitudEfact(out string mensaje)
        {
            var prep = PrepararSolicitudEfact();
            mensaje = prep != null ? prep.Mensaje : "No se pudo preparar la solicitud Efact.";
            return prep != null && prep.Preparada;
        }

        public string ObtenerPayloadEfactJson()
        {
            return hfEfactPayloadJson.Value;
        }

        #endregion
    }
}
