using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class AnalisisDocumentalRentaControl : UserControl
    {
        private int UsuarioId
        {
            get { return int.TryParse(Convert.ToString(Session["userId"]), out int id) ? id : 0; }
        }

        private string UsuarioNombre
        {
            get { return Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? ("Usuario #" + UsuarioId)); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page != null && Page.ClientScript != null)
                Page.ClientScript.GetPostBackEventReference(this, string.Empty);

            var sm = ScriptManager.GetCurrent(Page);
            if (sm != null)
            {
                if (btnCargarDeclaracionRenta != null) sm.RegisterPostBackControl(btnCargarDeclaracionRenta);
                if (btnSubirWordEditado != null) sm.RegisterPostBackControl(btnSubirWordEditado);
                if (btnSubirF107Pre != null) sm.RegisterPostBackControl(btnSubirF107Pre);
                if (btnSubirRdepCompPre != null) sm.RegisterPostBackControl(btnSubirRdepCompPre);
                if (btnGuardarDependenciaFlag != null) sm.RegisterPostBackControl(btnGuardarDependenciaFlag);
                if (btnAnalizarDepPre != null) sm.RegisterPostBackControl(btnAnalizarDepPre);
                if (btnConfirmarDepPre != null) sm.RegisterPostBackControl(btnConfirmarDepPre);
                if (btnCancelarPreviewDepPre != null) sm.RegisterPostBackControl(btnCancelarPreviewDepPre);
            }

            if (chkTieneDependenciaPre != null) chkTieneDependenciaPre.InputAttributes["class"] = "rfdIgnore dep-chk-input";
            if (chkReemplazarDepPre != null) chkReemplazarDepPre.InputAttributes["class"] = "rfdIgnore dep-chk-input";
        }

        public void Ocultar()
        {
            pnlContenedorRenta.Visible = false;
        }

        private int ServicioIdActual
        {
            get
            {
                return int.TryParse(hfServicioId.Value, out int sid) && OrdenesDevolucionesService.EsReclamoRentaId(sid)
                    ? sid
                    : OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
            }
        }

        private TipoContribuyenteRenta TipoContribuyenteActual
        {
            get
            {
                return ServicioIdActual == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                    ? TipoContribuyenteRenta.PersonaNatural
                    : TipoContribuyenteRenta.Sociedad;
            }
        }

        public void Cargar(
            string origenTipo,
            int origenId,
            int servicioId,
            string rucContribuyente,
            string razonSocial,
            List<int> periodos,
            bool soloLectura = false,
            string analistaNombre = null)
        {
            if (!OrdenesDevolucionesService.EsReclamoRentaId(servicioId) || origenId <= 0)
            {
                pnlContenedorRenta.Visible = false;
                return;
            }

            if (!IsPostBack && Page != null && !string.IsNullOrWhiteSpace(Request.QueryString["descargarDepId"]))
            {
                DescargarRespaldoDependencia(origenTipo, origenId, Request.QueryString["descargarDepId"].Trim());
                return;
            }

            pnlContenedorRenta.Visible = true;
            hfOrigenTipo.Value = origenTipo;
            hfOrigenId.Value = origenId.ToString(CultureInfo.InvariantCulture);
            hfServicioId.Value = servicioId.ToString(CultureInfo.InvariantCulture);
            hfRuc.Value = (rucContribuyente ?? string.Empty).Trim();
            hfRazonSocial.Value = (razonSocial ?? string.Empty).Trim();
            hfSoloLectura.Value = soloLectura ? "1" : "0";
            string analista = string.IsNullOrWhiteSpace(analistaNombre) ? UsuarioNombre : analistaNombre.Trim();
            hfAnalistaNombre.Value = analista;

            var listaPeriodos = (periodos ?? new List<int>()).Distinct().OrderBy(a => a).ToList();
            if (listaPeriodos.Count == 0)
                listaPeriodos.Add(DateTime.Today.Year);
            hfPeriodos.Value = string.Join(",", listaPeriodos);

            bool esNaturales = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId;
            lblServicio.Text = esNaturales
                ? "RECLAMO DE RENTA NATURALES"
                : "RECLAMO DE RENTA EMPRESAS";
            lblRazonSocial.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(razonSocial) ? "Contribuyente" : razonSocial);
            lblRuc.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(rucContribuyente) ? "N/D" : rucContribuyente);

            string docSoloDigitos = new string((rucContribuyente ?? string.Empty).Where(char.IsDigit).ToArray());
            bool esRucValido13 = docSoloDigitos.Length == 13 && docSoloDigitos.EndsWith("001", StringComparison.Ordinal);
            if (litTipoIdentificacion != null)
            {
                litTipoIdentificacion.Text = (esNaturales && !esRucValido13 && docSoloDigitos.Length == 10)
                    ? "CÉDULA"
                    : "RUC";
            }
            if (lblTituloCargaRenta != null)
            {
                lblTituloCargaRenta.Text = esNaturales
                    ? "Carga de Declaración de Impuesto a la Renta (Formulario 102 / 102A · PDF máx. 10 MB)"
                    : "Carga de Declaración de Impuesto a la Renta (Formulario 101 / 1021 · PDF máx. 10 MB)";
            }

            lblPeriodos.Text = Server.HtmlEncode(string.Join(", ", listaPeriodos));
            lblAnalista.Text = Server.HtmlEncode(analista);
            lblFechaAnalisis.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

            pnlCargaDocRenta.Visible = !soloLectura;
            btnGuardarAnalisisRenta.Visible = !soloLectura;
            if (pnlDependenciaRenta != null) pnlDependenciaRenta.Visible = esNaturales;
            if (pnlCargaDependenciaPre != null) pnlCargaDependenciaPre.Visible = !soloLectura;
            if (btnGuardarDependenciaFlag != null) btnGuardarDependenciaFlag.Visible = !soloLectura;
            if (btnSubirF107Pre != null) btnSubirF107Pre.Visible = !soloLectura;
            if (btnSubirRdepCompPre != null) btnSubirRdepCompPre.Visible = !soloLectura;
            if (fuDepPre != null) fuDepPre.Enabled = !soloLectura;
            if (chkTieneDependenciaPre != null) chkTieneDependenciaPre.Enabled = !soloLectura;
            if (litFeedbackDependenciaPre != null) litFeedbackDependenciaPre.Text = string.Empty;

            ddlAnioCargaRenta.Items.Clear();
            if (ddlAnioDepPre != null) ddlAnioDepPre.Items.Clear();
            foreach (int a in listaPeriodos)
            {
                string s = a.ToString(CultureInfo.InvariantCulture);
                ddlAnioCargaRenta.Items.Add(new ListItem(s, s));
                if (ddlAnioDepPre != null) ddlAnioDepPre.Items.Add(new ListItem(s, s));
            }

            lblMensajeRenta.Visible = false;
            RefrescarVista();
        }

        private void ValidarEdicionPermitidaBackend()
        {
            if (hfSoloLectura.Value == "1" || UsuarioId <= 0)
                throw new InvalidOperationException("Modo solo lectura: no tiene permisos para modificar este análisis.");

            if (!int.TryParse(hfOrigenId.Value, out int origenId) || origenId <= 0)
                throw new InvalidOperationException("No se identificó el origen del análisis.");

            string origenTipo = (hfOrigenTipo.Value ?? string.Empty).Trim().ToUpperInvariant();
            if (origenTipo == AnalisisDocumentalRentaService.OrigenOrden)
            {
                int perfil = OrdenesDevolucionesGestionService.Perfil(UsuarioId);
                if (!OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS"))
                    throw new InvalidOperationException("Solo el área de Análisis puede modificar el análisis documental.");

                using (var cn = new System.Data.SqlClient.SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                using (var cmd = new System.Data.SqlClient.SqlCommand(
                    "SELECT TOP (1) ISNULL(g.Etapa, '') FROM dbo.GTOrdenDevolucionGestion g WITH (NOLOCK) WHERE g.OrdenId = @oi", cn))
                {
                    cmd.Parameters.Add("@oi", System.Data.SqlDbType.Int).Value = origenId;
                    cn.Open();
                    string etapa = Convert.ToString(cmd.ExecuteScalar() ?? string.Empty).Trim().ToUpperInvariant();
                    if (!string.IsNullOrEmpty(etapa) && etapa != "EN_ANALISIS")
                        throw new InvalidOperationException("La orden ya no se encuentra en etapa de análisis para edición.");
                }
            }
            else if (origenTipo == AnalisisDocumentalRentaService.OrigenPreanalisis)
            {
                var srv = new PreanalisisIvaProspectoService(UsuarioId);
                if (!srv.EsAnalista)
                    throw new InvalidOperationException("Solo un analista asignado puede modificar el preanálisis.");
                var tabla = srv.ObtenerSolicitud(origenId);
                if (tabla == null || tabla.Rows.Count == 0 || Convert.ToString(tabla.Rows[0]["Estado"]) != "ASIGNADO")
                    throw new InvalidOperationException("El preanálisis ya no se encuentra en estado asignado para edición.");
            }
            else
            {
                throw new InvalidOperationException("Origen de análisis no válido.");
            }
        }

        protected void btnCargarDeclaracionRenta_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                if (fuDeclaracionRenta == null || !fuDeclaracionRenta.HasFile)
                    throw new InvalidOperationException("Seleccione el archivo PDF de la declaración de Impuesto a la Renta.");

                if (!int.TryParse(ddlAnioCargaRenta.SelectedValue, out int anioFiscal))
                    throw new InvalidOperationException("Seleccione el ejercicio fiscal correspondiente al documento.");

                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    fuDeclaracionRenta.PostedFile.InputStream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                string tessDir = Server.MapPath("~/App_Data/tessdata");
                var resultado = RentaDeclaracionPdfExtractorService.ProcesarPdf(
                    bytes,
                    fuDeclaracionRenta.FileName,
                    hfRuc.Value,
                    anioFiscal,
                    tessDir,
                    TipoContribuyenteActual);

                if (!resultado.EsValido)
                    throw new InvalidOperationException(string.Join(" ", resultado.Errores));

                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                int servicioId = int.Parse(hfServicioId.Value, CultureInfo.InvariantCulture);

                AnalisisDocumentalRentaService.GuardarDeclaracionYCasilleros(
                    hfOrigenTipo.Value,
                    origenId,
                    servicioId,
                    anioFiscal,
                    resultado,
                    UsuarioId,
                    UsuarioNombre,
                    true);

                string adv = resultado.Advertencias.Count > 0
                    ? " Advertencias: " + string.Join(" | ", resultado.Advertencias.Take(3))
                    : string.Empty;
                MostrarMensaje("Declaración " + anioFiscal + " procesada y guardada (" + resultado.OrigenLectura + ")." + adv, false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
                RefrescarVista();
            }
        }

        protected string UrlVerDocumento(object docId)
        {
            return ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                + Server.UrlEncode(hfOrigenTipo.Value ?? string.Empty)
                + "&id=" + Server.UrlEncode(hfOrigenId.Value ?? string.Empty)
                + "&verDoc=" + Server.UrlEncode(Convert.ToString(docId)));
        }

        protected void btnGuardarAnalisisRenta_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
                var catalogo = RentaCasilleroCatalogo.ObtenerCatalogoMatriz(TipoContribuyenteActual);
                var ajustes = new List<AjusteAnalistaInputDto>();

                foreach (var def in catalogo)
                {
                    if (!def.EsEditableAnalista) continue;
                    foreach (int anio in periodos)
                    {
                        if (!def.EsVigenteEn(anio)) continue;
                        string keyVal = "adr_val_" + anio + "_" + def.Casillero;
                        string keyObs = "adr_obs_" + anio + "_" + def.Casillero;
                        if (Request.Form[keyVal] == null && Request.Form[keyObs] == null) continue;

                        string rawVal = (Request.Form[keyVal] ?? string.Empty).Trim().Replace(",", "");
                        decimal? valAjustado = null;
                        if (!string.IsNullOrEmpty(rawVal))
                        {
                            if (!decimal.TryParse(rawVal, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsed))
                                throw new InvalidOperationException("Valor numérico inválido en casillero " + def.Casillero + " (" + anio + "): " + rawVal);
                            valAjustado = decimal.Round(parsed, 2);
                        }

                        ajustes.Add(new AjusteAnalistaInputDto
                        {
                            AnioFiscal = anio,
                            Casillero = def.Casillero,
                            ValorAjustado = valAjustado,
                            Observacion = Request.Form[keyObs] ?? string.Empty
                        });
                    }
                }

                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                AnalisisDocumentalRentaService.GuardarAjustesAnalista(
                    hfOrigenTipo.Value, origenId, ajustes, UsuarioId, UsuarioNombre);

                hfTabActiva.Value = "ANALISIS";
                MostrarMensaje("Análisis y ajustes guardados correctamente.", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                hfTabActiva.Value = "ANALISIS";
                MostrarMensaje(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnExportarPdfRenta_Click(object sender, EventArgs e)
        {
            try
            {
                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
                var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(hfOrigenTipo.Value, origenId, periodos);

                byte[] pdf = AnalisisDocumentalRentaPdfService.GenerarPdf(
                    matriz,
                    hfRuc.Value,
                    hfRazonSocial.Value,
                    lblServicio.Text,
                    UsuarioNombre);

                AnalisisDocumentalRentaService.RegistrarGeneracionPdf(hfOrigenTipo.Value, origenId, UsuarioId, UsuarioNombre);

                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.ContentType = "application/pdf";
                Response.AddHeader("Content-Disposition", "attachment; filename=Analisis_Renta_" + hfOrigenTipo.Value + "_" + origenId + ".pdf");
                Response.BinaryWrite(pdf);
                Response.Flush();
                HttpContext.Current.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                MostrarMensaje("No se pudo generar el PDF: " + ex.Message, true);
            }
        }

        protected void rptDocumentosRenta_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "VerPdf") return;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out int docId) || docId <= 0) return;

            byte[] pdf = AnalisisDocumentalRentaService.ObtenerContenidoPdfDocumento(docId, out string nombre);
            if (pdf == null || pdf.Length == 0)
            {
                MostrarMensaje("No se encontró el archivo PDF.", true);
                return;
            }

            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "inline; filename=\"" + (nombre ?? "declaracion.pdf").Replace("\"", "") + "\"");
            Response.BinaryWrite(pdf);
            Response.Flush();
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        protected void btnGenerarInformeWord_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
                var inf = RentaInformeDiagnosticoWordService.GenerarYGuardarBorrador(
                    hfOrigenTipo.Value,
                    origenId,
                    hfRuc.Value,
                    hfRazonSocial.Value,
                    periodos,
                    null,
                    UsuarioId,
                    UsuarioNombre,
                    ServicioIdActual);

                MostrarMensaje("Informe de Diagnóstico Word v" + inf.Version + " generado correctamente.", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnGuardarEdicionWord_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
                var inf = RentaInformeDiagnosticoWordService.GuardarEdicionYRegenerar(
                    hfOrigenTipo.Value,
                    origenId,
                    hfRuc.Value,
                    hfRazonSocial.Value,
                    periodos,
                    txtWordObservaciones.Text,
                    txtWordConclusiones.Text,
                    txtWordIva.Text,
                    null,
                    UsuarioId,
                    UsuarioNombre,
                    ServicioIdActual);

                MostrarMensaje("Cambios del Informe Word guardados (v" + inf.Version + " · " + inf.Estado + ").", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnSubirWordEditado_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                if (fuWordEditado == null || !fuWordEditado.HasFile)
                    throw new InvalidOperationException("Seleccione un archivo Word (.docx) para cargar.");
                if (!Path.GetExtension(fuWordEditado.FileName).Equals(".docx", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Formato inválido. Seleccione un archivo .docx.");

                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    fuWordEditado.PostedFile.InputStream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                var inf = RentaInformeDiagnosticoWordService.GuardarWordEditadoExterno(
                    hfOrigenTipo.Value, origenId, bytes, fuWordEditado.FileName, UsuarioId, UsuarioNombre);

                MostrarMensaje("Versión editada en Word cargada correctamente (v" + inf.Version + ").", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, true);
                RefrescarVista();
            }
        }

        private void RefrescarVista()
        {
            if (!int.TryParse(hfOrigenId.Value, out int origenId) || origenId <= 0) return;
            var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(hfOrigenTipo.Value, origenId, periodos, ServicioIdActual);

            if (!matriz.TablasDisponibles)
            {
                MostrarMensaje("Pendiente ejecutar el script db/20261201_002_renta_analisis_documental.sql en SQL Server.", true);
            }

            int cargados = matriz.DocumentosPorAnio.Count;
            int totales = matriz.Periodos.Count;
            lblEstadoCarga.Text = string.Format(CultureInfo.InvariantCulture, "Documentos: {0} / {1}", cargados, totales);
            lblEstadoCarga.CssClass = cargados >= totales && totales > 0 ? "adr-badge adr-badge-ok" : "adr-badge adr-badge-warn";

            rptDocumentosRenta.DataSource = matriz.DocumentosPorAnio.Values.OrderBy(d => d.AnioFiscal).ToList();
            rptDocumentosRenta.DataBind();

            bool esSri = hfTabActiva.Value != "ANALISIS";
            pnlTabDeclaracionSri.Visible = true;
            pnlTabAnalisisAjustes.Visible = true;
            pnlTabDeclaracionSri.CssClass = esSri ? string.Empty : "adr-tab-panel-hidden";
            pnlTabAnalisisAjustes.CssClass = !esSri ? string.Empty : "adr-tab-panel-hidden";

            if (hlExportarPdfRenta != null)
            {
                hlExportarPdfRenta.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                    + Server.UrlEncode(hfOrigenTipo.Value ?? string.Empty)
                    + "&id=" + origenId.ToString(CultureInfo.InvariantCulture)
                    + "&exportarPdf=1");
            }

            litTablaDeclaracionSri.Text = RenderizarTablaSri(matriz);
            litTablaAnalisisAjustes.Text = RenderizarTablaAnalisis(matriz, hfSoloLectura.Value == "1");
            if (ServicioIdActual == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                RefrescarDependenciaPre(origenId, matriz);
            litVersionesDocumentos.Text = RenderizarVersiones(hfOrigenTipo.Value, origenId);
            litHistorialAnalisis.Text = RenderizarHistorial(hfOrigenTipo.Value, origenId);
            RefrescarInformeWord(hfOrigenTipo.Value, origenId);
        }

        private void RefrescarInformeWord(string origenTipo, int origenId)
        {
            bool soloLectura = hfSoloLectura.Value == "1";
            if (btnGenerarInformeWord != null) btnGenerarInformeWord.Visible = !soloLectura;
            if (btnGuardarEdicionWord != null) btnGuardarEdicionWord.Visible = !soloLectura;
            if (btnSubirWordEditado != null) btnSubirWordEditado.Visible = !soloLectura;
            if (fuWordEditado != null) fuWordEditado.Visible = !soloLectura;

            var activo = RentaInformeDiagnosticoWordService.ObtenerInformeParaConsulta(origenTipo, origenId, soloLectura);
            if (lblSinInformeWord != null)
                lblSinInformeWord.Visible = soloLectura && activo == null;
            if (hlDescargarInformeWord != null)
            {
                hlDescargarInformeWord.Visible = activo != null;
                if (activo != null)
                {
                    long verTicks = (activo.FechaModificacion ?? activo.FechaGeneracion).Ticks;
                    hlDescargarInformeWord.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                        + Server.UrlEncode(origenTipo ?? string.Empty)
                        + "&id=" + origenId.ToString(CultureInfo.InvariantCulture)
                        + "&descargarWord=1&v=" + verTicks.ToString(CultureInfo.InvariantCulture));
                }
            }

            if (pnlEditorInformeWord != null)
            {
                pnlEditorInformeWord.Visible = activo != null;
                if (activo != null)
                {
                    lblEstadoInformeWord.Text = string.Format(CultureInfo.InvariantCulture,
                        "Versión {0} · {1} · {2} · {3:dd/MM/yyyy HH:mm}",
                        activo.Version, activo.Estado, activo.NombreArchivo,
                        activo.FechaModificacion ?? activo.FechaGeneracion);
                    lblEstadoInformeWord.CssClass = activo.Estado == RentaInformeDiagnosticoWordService.EstadoEnviadoComercial
                        ? "adr-badge adr-badge-ok" : "adr-badge adr-badge-info";

                    txtWordObservaciones.Text = activo.TextoObservaciones ?? string.Empty;
                    txtWordConclusiones.Text = activo.TextoConclusiones ?? string.Empty;
                    txtWordIva.Text = activo.TextoIva ?? string.Empty;
                    txtWordObservaciones.ReadOnly = soloLectura;
                    txtWordConclusiones.ReadOnly = soloLectura;
                    txtWordIva.ReadOnly = soloLectura;

                    var versiones = RentaInformeDiagnosticoWordService.ListarVersiones(origenTipo, origenId);
                    var sb = new StringBuilder();
                    sb.Append("<table class='adr-mini-table'><thead><tr><th>Ver.</th><th>Estado</th><th>Origen</th><th>Archivo</th><th>Fecha</th></tr></thead><tbody>");
                    foreach (var v in versiones)
                    {
                        sb.AppendFormat("<tr><td><strong>v{0}</strong></td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4:dd/MM/yyyy HH:mm}</td></tr>",
                            v.Version, Server.HtmlEncode(v.Estado), Server.HtmlEncode(v.OrigenArchivo),
                            Server.HtmlEncode(v.NombreArchivo), v.FechaModificacion ?? v.FechaGeneracion);
                    }
                    sb.Append("</tbody></table>");
                    litVersionesInformeWord.Text = sb.ToString();
                }
            }
        }

        private static string ObtenerClaseFilaExcel(string casillero, bool esCalculado)
        {
            if (casillero == "857" || casillero == "866") return "adr-row-gold";
            if (casillero == "861") return "adr-row-yellow";
            if (casillero == "870") return "adr-row-green";
            return esCalculado ? "adr-calc" : string.Empty;
        }

        private static string ObtenerEncabezadoSeccionExcel(string casillero)
        {
            if (casillero == "862") return "(-) CRÉDITO TRIBUTARIO GENERADO POR IMPUESTO A LA SALIDA DE DIVISAS";
            if (casillero == "401") return "INFORMACIÓN DECLARACIÓN MICROEMPRESAS";
            return null;
        }

        private string RenderizarTablaSri(MatrizAnalisisRentaDto matriz)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int totalCols = 2 + matriz.Periodos.Count;
            sb.Append("<table class='adr-sheet'><thead><tr>");
            sb.Append("<th>CONCEPTO</th><th class='adr-th-cas'>CASILLA</th>");
            foreach (int anio in matriz.Periodos)
                sb.AppendFormat(inv, "<th class='adr-th-num'>{0}</th>", anio);
            sb.Append("</tr></thead><tbody>");

            foreach (var f in matriz.Filas)
            {
                string secHdr = ObtenerEncabezadoSeccionExcel(f.Casillero);
                if (!string.IsNullOrEmpty(secHdr))
                    sb.AppendFormat("<tr class='adr-sec-hdr'><td colspan='{0}'>{1}</td></tr>", totalCols, Server.HtmlEncode(secHdr));

                bool tieneValorSri = f.PorAnio.Values.Any(c => c != null && ((c.ValorDeclarado.HasValue && c.ValorDeclarado.Value != 0m) || c.RequiereRevision));
                sb.AppendFormat("<tr data-casillero='{0}' data-has-value='{1}' class='{2}'>",
                    Server.HtmlEncode(f.Casillero), tieneValorSri ? "1" : "0", ObtenerClaseFilaExcel(f.Casillero, f.EsCalculado));
                sb.AppendFormat("<td>{0}</td><td class='adr-cas'>{1}</td>", Server.HtmlEncode(f.Descripcion), Server.HtmlEncode(f.Casillero));
                foreach (int anio in matriz.Periodos)
                {
                    f.PorAnio.TryGetValue(anio, out var c);
                    if (c == null || c.OrigenDato == "NO_APLICA_ANIO")
                    {
                        sb.Append("<td class='adr-num' style='color:#64748b;'>N/A</td>");
                    }
                    else if (c.RequiereRevision)
                    {
                        sb.Append("<td class='adr-num adr-rev'>Pendiente <span class='adr-tag-orig'>Rev. manual</span></td>");
                    }
                    else if (!c.ValorDeclarado.HasValue)
                    {
                        sb.Append("<td class='adr-num'>-</td>");
                    }
                    else
                    {
                        sb.AppendFormat(inv, "<td class='adr-num'>{0:N2}<span class='adr-tag-orig'>{1}</span></td>",
                            c.ValorDeclarado.Value, Server.HtmlEncode(c.OrigenDato));
                    }
                }
                sb.Append("</tr>");
            }

            sb.Append("<tr class='adr-row-grey'><td colspan='2'>VALOR QUE SE CONSIDERA COMO CRÉDITO TRIBUTARIO</td>");
            foreach (int anio in matriz.Periodos)
            {
                matriz.ResumenPorAnio.TryGetValue(anio, out var r);
                sb.AppendFormat(inv, "<td class='adr-num'>{0}</td>", r != null ? r.SaldoFavorDeclarado.ToString("N2", inv) : "-");
            }
            sb.Append("</tr>");

            sb.Append("</tbody></table>");
            return sb.ToString();
        }

        private string RenderizarTablaAnalisis(MatrizAnalisisRentaDto matriz, bool soloLectura)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            int totalCols = 2 + (matriz.Periodos.Count * 4);
            sb.Append("<table class='adr-sheet'><thead>");
            sb.Append("<tr><th rowspan='2'>CONCEPTO</th><th rowspan='2' class='adr-th-cas'>CASILLA</th>");
            foreach (int anio in matriz.Periodos)
                sb.AppendFormat(inv, "<th colspan='4' style='text-align:center;'>EJERCICIO {0}</th>", anio);
            sb.Append("</tr><tr>");
            foreach (int anio in matriz.Periodos)
                sb.Append("<th class='adr-th-sub adr-th-num'>SRI</th><th class='adr-th-sub adr-th-num'>Ajustado</th><th class='adr-th-sub adr-th-num'>Dif.</th><th class='adr-th-sub'>Obs. / Trazabilidad</th>");
            sb.Append("</tr></thead><tbody>");

            foreach (var f in matriz.Filas)
            {
                string secHdr = ObtenerEncabezadoSeccionExcel(f.Casillero);
                if (!string.IsNullOrEmpty(secHdr))
                    sb.AppendFormat("<tr class='adr-sec-hdr'><td colspan='{0}'>{1}</td></tr>", totalCols, Server.HtmlEncode(secHdr));

                bool tieneValorAnalisis = f.PorAnio.Values.Any(c => c != null && ((c.ValorDeclarado.HasValue && c.ValorDeclarado.Value != 0m) || (c.ValorAjustado.HasValue && c.ValorAjustado.Value != 0m) || c.RequiereRevision || !string.IsNullOrWhiteSpace(c.Observacion)));
                sb.AppendFormat("<tr data-casillero='{0}' data-has-value='{1}' class='{2}'>",
                    Server.HtmlEncode(f.Casillero), tieneValorAnalisis ? "1" : "0", ObtenerClaseFilaExcel(f.Casillero, f.EsCalculado));
                sb.AppendFormat("<td>{0}</td><td class='adr-cas'>{1}</td>", Server.HtmlEncode(f.Descripcion), Server.HtmlEncode(f.Casillero));

                foreach (int anio in matriz.Periodos)
                {
                    f.PorAnio.TryGetValue(anio, out var c);
                    if (c == null || c.OrigenDato == "NO_APLICA_ANIO")
                    {
                        sb.Append("<td class='adr-num'>-</td><td class='adr-num'>-</td><td class='adr-num'>-</td><td style='color:#64748b;'>N/A</td>");
                        continue;
                    }

                    string decTxt = c.ValorDeclarado.HasValue ? c.ValorDeclarado.Value.ToString("N2", inv) : (c.RequiereRevision ? "Pend." : "-");
                    string ajVal = c.ValorAjustado.HasValue ? c.ValorAjustado.Value.ToString("0.00", inv) : "";
                    string difTxt = c.Diferencia.HasValue ? c.Diferencia.Value.ToString("N2", inv) : "-";
                    string clsMod = c.FueModificado ? "adr-mod" : "";

                    sb.AppendFormat("<td class='adr-num'>{0}</td>", decTxt);
                    if (f.EsEditableAnalista && !soloLectura)
                    {
                        sb.AppendFormat("<td class='adr-num {0}'><input type='text' inputmode='decimal' class='adr-input-num' name='adr_val_{1}_{2}' value='{3}' /></td>",
                            clsMod, anio, Server.HtmlEncode(f.Casillero), Server.HtmlEncode(ajVal));
                    }
                    else
                    {
                        sb.AppendFormat("<td class='adr-num {0}'>{1}</td>", clsMod,
                            c.ValorAjustado.HasValue ? c.ValorAjustado.Value.ToString("N2", inv) : "-");
                    }

                    sb.AppendFormat("<td class='adr-num {0}'>{1}</td>", clsMod, difTxt);

                    if (f.EsEditableAnalista && !soloLectura)
                    {
                        string traza = string.IsNullOrWhiteSpace(c.UsuarioModificaNombre) ? string.Empty
                            : string.Format(inv, "<div style='font-size:10px;color:#475569;margin-top:2px;'>{0} · {1:dd/MM HH:mm}</div>",
                                Server.HtmlEncode(c.UsuarioModificaNombre), c.FechaModificacion);
                        sb.AppendFormat("<td><input type='text' class='adr-input-obs' maxlength='500' name='adr_obs_{0}_{1}' value='{2}' placeholder='Observación...' />{3}</td>",
                            anio, Server.HtmlEncode(f.Casillero), Server.HtmlEncode(c.Observacion ?? string.Empty), traza);
                    }
                    else
                    {
                        sb.AppendFormat("<td style='font-size:11px;'>{0}</td>", Server.HtmlEncode(c.Observacion ?? string.Empty));
                    }
                }
                sb.Append("</tr>");
            }

            sb.Append("<tr class='adr-row-grey'><td colspan='2'>VALOR QUE SE CONSIDERA COMO CRÉDITO TRIBUTARIO</td>");
            foreach (int anio in matriz.Periodos)
            {
                matriz.ResumenPorAnio.TryGetValue(anio, out var r);
                if (r == null)
                    sb.Append("<td colspan='4'>-</td>");
                else
                    sb.AppendFormat(inv, "<td class='adr-num'>{0:N2}</td><td class='adr-num'>{1:N2}</td><td class='adr-num'>{2:N2}</td><td style='font-size:11px;'>Ret: {3:N2} | Ant: {4:N2} | ISD: {5:N2}</td>",
                        r.SaldoFavorDeclarado, r.SaldoFavorCalculado, r.DiferenciaSaldoFavor,
                        r.RetencionesAjustado, r.CreditoAniosAntAjustado, r.CreditoIsdAjustado);
            }
            sb.Append("</tr>");

            sb.Append("</tbody></table>");
            return sb.ToString();
        }

        private string RenderizarVersiones(string origenTipo, int origenId)
        {
            var versiones = AnalisisDocumentalRentaService.ObtenerVersionesDocumentos(origenTipo, origenId);
            if (versiones.Count == 0)
                return "<div style='font-size:11.5px;color:#64748b;'>No se han registrado versiones de declaraciones.</div>";

            var sb = new StringBuilder();
            sb.Append("<table class='adr-mini-table'><thead><tr><th>Año</th><th>Archivo</th><th>Estado</th><th>Fecha</th></tr></thead><tbody>");
            foreach (var d in versiones)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td><td>{2}</td><td>{3:dd/MM/yyyy HH:mm}</td></tr>",
                    d.AnioFiscal,
                    Server.HtmlEncode(d.NombreArchivo),
                    d.EsActivo ? "ACTIVO (" + Server.HtmlEncode(d.TipoDeclaracion) + ")" : "REEMPLAZADO",
                    d.FechaCarga);
            }
            sb.Append("</tbody></table>");
            return sb.ToString();
        }

        private string RenderizarHistorial(string origenTipo, int origenId)
        {
            var historial = AnalisisDocumentalRentaService.ObtenerHistorialAnalisis(origenTipo, origenId);
            if (historial.Count == 0)
                return "<div style='font-size:11.5px;color:#64748b;'>Sin eventos de trazabilidad registrados.</div>";

            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("<table class='adr-mini-table'><thead><tr><th>Fecha</th><th>Usuario</th><th>Detalle</th></tr></thead><tbody>");
            foreach (var h in historial)
            {
                string det = (h.AnioFiscal.HasValue ? h.AnioFiscal.Value + " " : "")
                    + (!string.IsNullOrEmpty(h.Casillero) ? "Cas." + h.Casillero + " · " : "")
                    + h.Accion
                    + (h.ValorNuevo.HasValue ? " (" + h.ValorNuevo.Value.ToString("N2", inv) + ")" : "")
                    + (!string.IsNullOrEmpty(h.Observacion) ? " — " + h.Observacion : "");
                sb.AppendFormat("<tr><td style='white-space:nowrap;'>{0:dd/MM HH:mm}</td><td>{1}</td><td>{2}</td></tr>",
                    h.Fecha, Server.HtmlEncode(h.UsuarioNombre), Server.HtmlEncode(det));
            }
            sb.Append("</tbody></table>");
            return sb.ToString();
        }

        private void MostrarMensaje(string texto, bool esError)
        {
            lblMensajeRenta.Visible = true;
            lblMensajeRenta.CssClass = esError ? "adr-msg-err" : "adr-msg-ok";
            lblMensajeRenta.Text = Server.HtmlEncode(texto);
        }

        private string RaizAplicacionPre
        {
            get { return Server != null ? Server.MapPath("~") : AppDomain.CurrentDomain.BaseDirectory; }
        }

        private string RutaTessDataPre
        {
            get { return Server != null ? Server.MapPath("~/tessdata") : null; }
        }

        protected void ddlAnioDepPre_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (litFeedbackDependenciaPre != null) litFeedbackDependenciaPre.Text = string.Empty;
            RefrescarVista();
        }

        private void MostrarFeedbackDependencia(string texto, bool esError)
        {
            if (litFeedbackDependenciaPre != null)
            {
                litFeedbackDependenciaPre.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "<div class='dep-feedback {0}'>{1}</div>",
                    esError ? "dep-feedback-err" : "dep-feedback-ok",
                    Server.HtmlEncode(texto));
            }
            MostrarMensaje(texto, esError);
        }

        protected void btnGuardarDependenciaFlag_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                int anio = int.Parse(ddlAnioDepPre.SelectedValue, CultureInfo.InvariantCulture);
                bool tiene = chkTieneDependenciaPre != null && chkTieneDependenciaPre.Checked;

                RentaFormulario107Service.GuardarIndicadorDependencia(
                    hfOrigenTipo.Value, origenId, anio, tiene, RaizAplicacionPre);

                MostrarFeedbackDependencia(tiene
                    ? "Marcado con relación de dependencia para el ejercicio " + anio + "."
                    : "Marcado sin relación de dependencia para el ejercicio " + anio + ".", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarFeedbackDependencia(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnSubirF107Pre_Click(object sender, EventArgs e)
        {
            ProcesarCargaDependencia(RentaFormulario107Service.TipoFormulario107);
        }

        protected void btnSubirRdepCompPre_Click(object sender, EventArgs e)
        {
            ProcesarCargaDependencia(RentaFormulario107Service.TipoRdepComplementario);
        }

        private static decimal? ParseDecimalOpcionalPre(string raw)
        {
            string s = (raw ?? string.Empty).Trim().Replace("$", string.Empty).Replace(" ", string.Empty).Replace(",", ".");
            if (string.IsNullOrEmpty(s)) return null;
            if (!decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal val))
                throw new InvalidOperationException("Valor numérico inválido en los datos de relación de dependencia: " + raw);
            return decimal.Round(val, 2);
        }

        protected void btnAnalizarDepPre_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                if (fuDepPre == null || !fuDepPre.HasFile)
                    throw new InvalidOperationException("Seleccione o arrastre un archivo PDF antes de analizar.");

                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                int anio = int.Parse(ddlAnioDepPre.SelectedValue, CultureInfo.InvariantCulture);

                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    fuDepPre.PostedFile.InputStream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                var analisis = RentaFormulario107Service.AnalizarDocumentoPrevio(
                    bytes, fuDepPre.FileName, hfRuc.Value, anio, RutaTessDataPre);
                if (!analisis.EsValido)
                    throw new InvalidOperationException(string.Join(" ", analisis.Errores));

                if (!string.IsNullOrWhiteSpace(hfPreviewTokenDepPre.Value))
                    RentaFormulario107Service.EliminarBorradorPreview(hfOrigenTipo.Value, origenId, hfPreviewTokenDepPre.Value, RaizAplicacionPre);

                string token = RentaFormulario107Service.GuardarBorradorPreview(
                    hfOrigenTipo.Value, origenId, fuDepPre.FileName, bytes, RaizAplicacionPre);
                hfPreviewTokenDepPre.Value = token;
                hfPreviewAnioDepPre.Value = anio.ToString(CultureInfo.InvariantCulture);

                if (ddlTipoPreviewDepPre != null)
                {
                    ddlTipoPreviewDepPre.SelectedValue = analisis.TipoDetectado == RentaFormulario107Service.TipoRdepComplementario
                        ? RentaFormulario107Service.TipoRdepComplementario
                        : RentaFormulario107Service.TipoFormulario107;
                }

                txtRucEmpleadorPre.Text = analisis.RucEmpleador ?? string.Empty;
                txtNombreEmpleadorPre.Text = analisis.NombreEmpleador ?? string.Empty;
                txtIngresosDepPre.Text = analisis.IngresosGravados.HasValue ? analisis.IngresosGravados.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtIessDepPre.Text = analisis.AportePersonalIess.HasValue ? analisis.AportePersonalIess.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtImpuestoCausadoDepPre.Text = analisis.ImpuestoCausado.HasValue ? analisis.ImpuestoCausado.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtRetencionesF107Pre.Text = analisis.RetencionesEfectuadas.HasValue ? analisis.RetencionesEfectuadas.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                if (chkReemplazarDepPre != null) chkReemplazarDepPre.Checked = false;

                string badgeCls = analisis.TipoDetectado == RentaFormulario107Service.TipoNoIdentificado ? "dep-badge-warn" : "dep-badge-ok";
                string advHtml = analisis.Advertencias.Count > 0
                    ? "<div style='font-size:11.5px;color:#92400e;margin-top:4px;'>" + Server.HtmlEncode(string.Join(" ", analisis.Advertencias)) + "</div>"
                    : string.Empty;
                litPreviewEstadoDeteccionPre.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "<div style='margin-top:4px;'><span class='dep-badge {0}'>{1}</span> <span style='font-size:11.5px;color:#475569;'>Archivo: {2} · Ejercicio: {3}</span></div>{4}",
                    badgeCls,
                    Server.HtmlEncode(analisis.MensajeDeteccion),
                    Server.HtmlEncode(fuDepPre.FileName),
                    anio,
                    advHtml);

                pnlPreviewDepPre.Visible = true;
                MostrarFeedbackDependencia("Documento analizado. Revise los datos extraídos y pulse 'Confirmar y guardar'.", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarFeedbackDependencia(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnConfirmarDepPre_Click(object sender, EventArgs e)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                int anio = int.TryParse(hfPreviewAnioDepPre.Value, out int aPrev) && aPrev > 0
                    ? aPrev
                    : int.Parse(ddlAnioDepPre.SelectedValue, CultureInfo.InvariantCulture);

                var borrador = RentaFormulario107Service.ObtenerBorradorPreview(
                    hfOrigenTipo.Value, origenId, hfPreviewTokenDepPre.Value, RaizAplicacionPre);
                if (borrador == null || borrador.Bytes == null || borrador.Bytes.Length == 0)
                    throw new InvalidOperationException("La vista previa expiró o fue cancelada. Seleccione el archivo PDF nuevamente.");

                string tipoSel = ddlTipoPreviewDepPre != null ? ddlTipoPreviewDepPre.SelectedValue : RentaFormulario107Service.TipoFormulario107;
                var guardado = RentaFormulario107Service.GuardarDocumentoDependencia(
                    hfOrigenTipo.Value,
                    origenId,
                    anio,
                    tipoSel,
                    borrador.NombreArchivo,
                    borrador.Bytes,
                    hfRuc.Value,
                    txtRucEmpleadorPre.Text,
                    txtNombreEmpleadorPre.Text,
                    ParseDecimalOpcionalPre(txtRetencionesF107Pre.Text),
                    chkReemplazarDepPre != null && chkReemplazarDepPre.Checked,
                    UsuarioId,
                    UsuarioNombre,
                    RaizAplicacionPre,
                    RutaTessDataPre,
                    ParseDecimalOpcionalPre(txtIngresosDepPre.Text),
                    ParseDecimalOpcionalPre(txtIessDepPre.Text),
                    ParseDecimalOpcionalPre(txtImpuestoCausadoDepPre.Text));

                RentaFormulario107Service.EliminarBorradorPreview(hfOrigenTipo.Value, origenId, hfPreviewTokenDepPre.Value, RaizAplicacionPre);
                hfPreviewTokenDepPre.Value = string.Empty;
                hfPreviewAnioDepPre.Value = string.Empty;
                pnlPreviewDepPre.Visible = false;
                txtRucEmpleadorPre.Text = string.Empty;
                txtNombreEmpleadorPre.Text = string.Empty;
                txtIngresosDepPre.Text = string.Empty;
                txtIessDepPre.Text = string.Empty;
                txtImpuestoCausadoDepPre.Text = string.Empty;
                txtRetencionesF107Pre.Text = string.Empty;
                if (chkReemplazarDepPre != null) chkReemplazarDepPre.Checked = false;

                string labelTipo = tipoSel == RentaFormulario107Service.TipoRdepComplementario ? "RDEP complementario" : "Formulario 107";
                MostrarFeedbackDependencia(labelTipo + " (" + anio + ") guardado correctamente. Empleador: "
                    + (string.IsNullOrWhiteSpace(guardado.NombreEmpleador) ? guardado.RucEmpleador : guardado.NombreEmpleador) + ".", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarFeedbackDependencia(ex.Message, true);
                RefrescarVista();
            }
        }

        protected void btnCancelarPreviewDepPre_Click(object sender, EventArgs e)
        {
            if (int.TryParse(hfOrigenId.Value, out int origenId) && origenId > 0 && !string.IsNullOrWhiteSpace(hfPreviewTokenDepPre.Value))
                RentaFormulario107Service.EliminarBorradorPreview(hfOrigenTipo.Value, origenId, hfPreviewTokenDepPre.Value, RaizAplicacionPre);
            hfPreviewTokenDepPre.Value = string.Empty;
            hfPreviewAnioDepPre.Value = string.Empty;
            if (pnlPreviewDepPre != null) pnlPreviewDepPre.Visible = false;
            RefrescarVista();
        }

        private void ProcesarCargaDependencia(string tipoRespaldo)
        {
            try
            {
                ValidarEdicionPermitidaBackend();
                if (fuDepPre == null || !fuDepPre.HasFile)
                    throw new InvalidOperationException("Seleccione el archivo PDF correspondiente antes de cargar.");

                int origenId = int.Parse(hfOrigenId.Value, CultureInfo.InvariantCulture);
                int anio = int.Parse(ddlAnioDepPre.SelectedValue, CultureInfo.InvariantCulture);

                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    fuDepPre.PostedFile.InputStream.CopyTo(ms);
                    bytes = ms.ToArray();
                }

                decimal? retManual = null;
                string rawRet = (txtRetencionesF107Pre != null ? txtRetencionesF107Pre.Text : string.Empty).Trim().Replace(",", ".");
                if (!string.IsNullOrEmpty(rawRet))
                {
                    if (!decimal.TryParse(rawRet, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal retParsed))
                        throw new InvalidOperationException("Valor de retención IR inválido en relación de dependencia.");
                    retManual = retParsed;
                }

                var guardado = RentaFormulario107Service.GuardarDocumentoDependencia(
                    hfOrigenTipo.Value,
                    origenId,
                    anio,
                    tipoRespaldo,
                    fuDepPre.FileName,
                    bytes,
                    hfRuc.Value,
                    txtRucEmpleadorPre != null ? txtRucEmpleadorPre.Text : null,
                    txtNombreEmpleadorPre != null ? txtNombreEmpleadorPre.Text : null,
                    retManual,
                    chkReemplazarDepPre != null && chkReemplazarDepPre.Checked,
                    UsuarioId,
                    UsuarioNombre,
                    RaizAplicacionPre,
                    RutaTessDataPre);

                if (txtRucEmpleadorPre != null) txtRucEmpleadorPre.Text = string.Empty;
                if (txtNombreEmpleadorPre != null) txtNombreEmpleadorPre.Text = string.Empty;
                if (txtRetencionesF107Pre != null) txtRetencionesF107Pre.Text = string.Empty;
                if (chkReemplazarDepPre != null) chkReemplazarDepPre.Checked = false;

                string labelTipo = tipoRespaldo == RentaFormulario107Service.TipoRdepComplementario
                    ? "RDEP complementario"
                    : "Formulario 107";
                MostrarFeedbackDependencia(labelTipo + " (" + anio + ") cargado correctamente. Empleador: "
                    + (string.IsNullOrWhiteSpace(guardado.NombreEmpleador) ? guardado.RucEmpleador : guardado.NombreEmpleador) + ".", false);
                RefrescarVista();
            }
            catch (Exception ex)
            {
                MostrarFeedbackDependencia(ex.Message, true);
                RefrescarVista();
            }
        }

        private void DescargarRespaldoDependencia(string origenTipo, int origenId, string itemId)
        {
            var archivo = RentaFormulario107Service.ObtenerArchivoDocumento(origenTipo, origenId, itemId, RaizAplicacionPre);
            if (archivo == null)
            {
                Response.StatusCode = 404;
                Response.Write("Respaldo de relación de dependencia no encontrado.");
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            Response.Clear();
            Response.ContentType = "application/pdf";
            Response.AddHeader("Content-Disposition", "inline; filename=\"" + (archivo.NombreArchivo ?? "respaldo_dependencia.pdf") + "\"");
            Response.BinaryWrite(archivo.Bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        private void RefrescarDependenciaPre(int origenId, MatrizAnalisisRentaDto matriz)
        {
            if (pnlDependenciaRenta == null || litTablaDependenciaPre == null) return;
            if (ServicioIdActual != OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
            {
                pnlDependenciaRenta.Visible = false;
                return;
            }

            pnlDependenciaRenta.Visible = true;
            var store = RentaFormulario107Service.CargarStore(hfOrigenTipo.Value, origenId, RaizAplicacionPre);
            bool flagSeleccionado = false;
            if (chkTieneDependenciaPre != null && ddlAnioDepPre != null && int.TryParse(ddlAnioDepPre.SelectedValue, out int anioSel))
            {
                if (store.TieneDependenciaPorAnio != null && store.TieneDependenciaPorAnio.TryGetValue(anioSel, out bool v))
                    flagSeleccionado = v;
                chkTieneDependenciaPre.Checked = flagSeleccionado;
            }
            if (pnlCargaDependenciaPre != null)
            {
                bool soloLectura = hfSoloLectura.Value == "1";
                bool hayPreview = pnlPreviewDepPre != null && pnlPreviewDepPre.Visible;
                pnlCargaDependenciaPre.Visible = !soloLectura && (flagSeleccionado || hayPreview);
            }

            var fila846 = matriz != null && matriz.Filas != null
                ? matriz.Filas.FirstOrDefault(f => string.Equals(f.Casillero, "846", StringComparison.OrdinalIgnoreCase))
                : null;

            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();

            var periodos = (matriz != null && matriz.Periodos != null && matriz.Periodos.Count > 0)
                ? matriz.Periodos
                : ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);

            foreach (int anio in periodos)
            {
                decimal ret846 = 0m;
                if (fila846 != null && fila846.PorAnio != null && fila846.PorAnio.TryGetValue(anio, out var celda846) && celda846 != null)
                    ret846 = celda846.ValorAjustado ?? celda846.ValorDeclarado ?? 0m;

                var conc = RentaFormulario107Service.ObtenerConciliacionEjercicio(
                    hfOrigenTipo.Value, origenId, anio, ret846, RaizAplicacionPre);

                string badgeSituacion = conc.TieneRelacionDependencia
                    ? "<span class='dep-badge dep-badge-info'>Con relación de dependencia</span>"
                    : "<span class='dep-badge dep-badge-muted'>Sin relación de dependencia</span>";

                string badgeConc;
                switch (conc.EstadoConciliacion)
                {
                    case "COINCIDENTE":
                        badgeConc = "<span class='dep-badge dep-badge-ok'>Coincidente</span>";
                        break;
                    case "DIFERENCIA_DETECTADA":
                        badgeConc = "<span class='dep-badge dep-badge-err'>Diferencia detectada</span>";
                        break;
                    case "PENDIENTE_REVISION":
                        badgeConc = "<span class='dep-badge dep-badge-warn'>Pendiente de revisión</span>";
                        break;
                    default:
                        badgeConc = "<span class='dep-badge dep-badge-muted'>Sin información suficiente</span>";
                        break;
                }

                string estadoRdep = conc.CantidadRdepComplementarios > 0
                    ? conc.CantidadRdepComplementarios + " adjunto(s) (opcional)"
                    : "No adjunto (opcional)";

                sb.Append("<div class='dep-year-card'>");
                sb.Append("<div class='dep-year-top'>");
                sb.AppendFormat(inv, "<div style='display:flex;align-items:center;gap:8px;flex-wrap:wrap;'><span class='dep-year-title'>Ejercicio {0}</span> {1} {2}</div>",
                    anio, badgeSituacion, badgeConc);
                sb.Append("<div class='dep-metrics'>");
                sb.AppendFormat(inv, "<span class='dep-metric-item'>F107: <strong>{0}</strong></span>", conc.CantidadFormularios107);
                sb.AppendFormat(inv, "<span class='dep-metric-item'>RDEP: <strong>{0}</strong></span>", Server.HtmlEncode(estadoRdep));
                sb.AppendFormat(inv, "<span class='dep-metric-item'>Total F107: <strong>$ {0:N2}</strong></span>", conc.TotalRetenciones107);
                sb.AppendFormat(inv, "<span class='dep-metric-item'>Casillero 846: <strong>$ {0:N2}</strong></span>", conc.RetencionesDeclaradas846);
                sb.Append("</div></div>");

                if (conc.EstadoConciliacion == "DIFERENCIA_DETECTADA")
                {
                    sb.AppendFormat(inv,
                        "<div class='dep-alert-line'><strong>Advertencia de conciliación:</strong> Total Formularios 107: USD {0:N2} · Casillero 846: USD {1:N2} · Diferencia: USD {2:N2}. Revise sin modificar automáticamente la declaración ni duplicar retenciones.</div>",
                        conc.TotalRetenciones107, conc.RetencionesDeclaradas846, Math.Abs(conc.Diferencia846));
                }
                else if (conc.Alertas != null && conc.Alertas.Count > 0)
                {
                    sb.AppendFormat("<div class='dep-alert-line'>{0}</div>",
                        Server.HtmlEncode(string.Join(" | ", conc.Alertas)));
                }

                var itemsAnio = store.Documentos.Where(d => d.EsActivo && d.AnioFiscal == anio).OrderBy(d => d.TipoRespaldo).ThenBy(d => d.FechaCargaUtc).ToList();
                if (itemsAnio.Count > 0)
                {
                    sb.Append("<div class='dep-doc-grid'>");
                    foreach (var d in itemsAnio)
                    {
                        bool esRdep = d.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario;
                        string tipoTxt = esRdep ? "RDEP Complementario (Opcional)" : "Formulario 107";
                        string urlDesc = ResolveUrl("~/GestionTributaria/AnalisisDocumentalRenta.aspx?origen="
                            + Server.UrlEncode(hfOrigenTipo.Value ?? string.Empty)
                            + "&id=" + Server.UrlEncode(hfOrigenId.Value ?? string.Empty)
                            + "&descargarDepId=" + Server.UrlEncode(d.Id ?? string.Empty));
                        string emp = string.IsNullOrWhiteSpace(d.NombreEmpleador)
                            ? (string.IsNullOrWhiteSpace(d.RucEmpleador) ? "Sin empleador identificado" : d.RucEmpleador)
                            : (d.NombreEmpleador + (!string.IsNullOrWhiteSpace(d.RucEmpleador) ? " (" + d.RucEmpleador + ")" : string.Empty));
                        string estCls = d.EstadoRevision == "VALIDADO" ? "dep-badge-ok" : (d.EstadoRevision == "OBSERVADO" ? "dep-badge-err" : "dep-badge-warn");

                        sb.Append("<div class='dep-doc-card'>");
                        sb.Append("<div class='dep-doc-card-top'>");
                        sb.AppendFormat("<div><div style='font-size:11px;font-weight:700;color:#0284c7;text-transform:uppercase;'>{0} · {1}</div><div class='dep-doc-emp'>{2}</div></div>",
                            Server.HtmlEncode(tipoTxt), anio, Server.HtmlEncode(emp));
                        sb.AppendFormat("<span class='dep-badge {0}'>{1}</span>", estCls, Server.HtmlEncode(d.EstadoRevision ?? "CARGADO"));
                        sb.Append("</div>");
                        sb.AppendFormat("<div class='dep-doc-meta'>Archivo: <strong>{0}</strong> · {1:dd/MM/yyyy HH:mm}</div>",
                            Server.HtmlEncode(d.NombreArchivo ?? "documento.pdf"), d.FechaCargaUtc.ToLocalTime());
                        sb.AppendFormat(inv,
                            "<div class='dep-doc-nums'><span>Retenido: <strong>$ {0:N2}</strong></span><span>Ingresos: $ {1:N2}</span><span>IESS: $ {2:N2}</span><span>IR Causado: $ {3:N2}</span></div>",
                            d.RetencionesEfectuadas ?? 0m, d.IngresosGravados ?? 0m, d.AportePersonalIess ?? 0m, d.ImpuestoCausado ?? 0m);
                        sb.AppendFormat("<div class='dep-doc-actions'><span>v{0}</span><a class='dep-doc-link' href='{1}' target='_blank'>Ver / Descargar PDF</a></div>",
                            d.Version, urlDesc);
                        sb.Append("</div>");
                    }
                    sb.Append("</div>");
                }
                sb.Append("</div>");
            }

            litTablaDependenciaPre.Text = sb.ToString();
        }
    }
}
