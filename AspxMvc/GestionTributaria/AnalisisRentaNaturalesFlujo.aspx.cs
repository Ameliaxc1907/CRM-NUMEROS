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
    public partial class AnalisisRentaNaturalesFlujo : Page
    {
        private int UsuarioId { get { return int.TryParse(Convert.ToString(Session["userId"]), out int id) ? id : 0; } }
        private string UsuarioNombre { get { return Convert.ToString(Session["userName"] ?? Session["nombreUsuario"] ?? ("Usuario #" + UsuarioId)); } }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID + ":" + UsuarioId;
            base.OnInit(e);
            if (Page != null && Page.Form != null) Page.Form.Enctype = "multipart/form-data";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioId <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            var sm = ScriptManager.GetCurrent(Page);
            if (sm != null)
            {
                if (btnCargarF102 != null) sm.RegisterPostBackControl(btnCargarF102);
                if (btnSubirDocLegal != null) sm.RegisterPostBackControl(btnSubirDocLegal);
                if (btnSubirDocTrib != null) sm.RegisterPostBackControl(btnSubirDocTrib);
                if (btnSubirDep != null) sm.RegisterPostBackControl(btnSubirDep);
                if (btnGuardarDepFlag != null) sm.RegisterPostBackControl(btnGuardarDepFlag);
                if (btnActualizarEstadoDep != null) sm.RegisterPostBackControl(btnActualizarEstadoDep);
                if (btnAnalizarDepAnalisis != null) sm.RegisterPostBackControl(btnAnalizarDepAnalisis);
                if (btnConfirmarDepAnalisis != null) sm.RegisterPostBackControl(btnConfirmarDepAnalisis);
                if (btnCancelarPreviewDepAnalisis != null) sm.RegisterPostBackControl(btnCancelarPreviewDepAnalisis);
                if (btnSubirEscritoFirmado != null) sm.RegisterPostBackControl(btnSubirEscritoFirmado);
                if (btnDescargarZip != null) sm.RegisterPostBackControl(btnDescargarZip);
            }

            if (chkReemplazarF102 != null) chkReemplazarF102.InputAttributes["class"] = "rfdIgnore rnf-chk-input";
            if (chkTieneDep != null) chkTieneDep.InputAttributes["class"] = "rfdIgnore dep-chk-input";
            if (chkReemplazarDep != null) chkReemplazarDep.InputAttributes["class"] = "rfdIgnore dep-chk-input";
            if (rbObligadoSi != null) rbObligadoSi.InputAttributes["class"] = "rfdIgnore rnf-radio-input";
            if (rbObligadoNo != null) rbObligadoNo.InputAttributes["class"] = "rfdIgnore rnf-radio-input";

            if (!IsPostBack)
            {
                if (!int.TryParse(Request.QueryString["venta"] ?? Request.QueryString["ventaId"], out int ventaId) || ventaId <= 0)
                {
                    MostrarMensaje("No se especificó una venta válida para el análisis de Renta Personas Naturales.", true);
                    pnlContenido.Visible = false;
                    return;
                }
                hfVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
                CargarInicial(ventaId);
            }
        }

        private void CargarInicial(int ventaId)
        {
            try
            {
                var ctx = RentaNaturalesFlujoService.CargarContextoOrden(ventaId, UsuarioId);
                hfOrdenId.Value = ctx.OrdenId.ToString(CultureInfo.InvariantCulture);
                string raiz = Server.MapPath("~/");

                if (string.Equals(Request.QueryString["descargarWord"], "1", StringComparison.Ordinal))
                {
                    var inf = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
                    if (inf == null || inf.Contenido == null) throw new InvalidOperationException("Genere primero el Informe de Diagnóstico Word.");
                    EnviarArchivoBytes(inf.Contenido, "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                        inf.NombreArchivo ?? ("Informe Diagnostico Renta " + ctx.Ruc + ".docx"));
                    return;
                }

                string descDepId = Request.QueryString["descargarDepId"];
                if (!string.IsNullOrWhiteSpace(descDepId))
                {
                    var archDep = RentaFormulario107Service.ObtenerArchivoDocumento(
                        AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, descDepId.Trim(), raiz);
                    if (archDep == null) throw new InvalidOperationException("Respaldo de relación de dependencia no encontrado.");
                    EnviarArchivoBytes(archDep.Bytes, "application/pdf", archDep.NombreArchivo ?? "respaldo_dependencia.pdf");
                    return;
                }

                if (Request.QueryString["descargarRetenciones"] == "orden")
                {
                    if (RentaRetencionesRevisionService.ConsultaEnCurso(ctx.ClienteId))
                        throw new InvalidOperationException("Espere a que termine la consulta al SRI antes de generar el Excel.");

                    var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
                    var retenciones = ctx.Periodos.Distinct()
                        .Select(anio => RentaRetencionesRevisionService.ObtenerEstadoEjercicio(
                            ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, docs, raiz))
                        .Where(estado => estado.CantidadComprobantes > 0)
                        .ToDictionary(estado => estado.AnioFiscal, estado => estado.LineasExcel);
                    if (retenciones.Count == 0)
                        throw new InvalidOperationException("No hay retenciones cargadas para generar el Excel.");

                    var matrizRet = AnalisisDocumentalRentaService.ObtenerMatriz(
                        AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
                    var f845 = matrizRet.Filas.FirstOrDefault(f => f.Casillero == "845");
                    var f846 = matrizRet.Filas.FirstOrDefault(f => f.Casillero == "846");
                    var declaraciones = retenciones.Keys.ToDictionary(anio => anio, anio =>
                    {
                        decimal v45 = (f845 != null && f845.PorAnio.TryGetValue(anio, out var c45) && c45.ValorDeclarado.HasValue) ? c45.ValorDeclarado.Value : 0m;
                        decimal v46 = (f846 != null && f846.PorAnio.TryGetValue(anio, out var c46) && c46.ValorDeclarado.HasValue) ? c46.ValorDeclarado.Value : 0m;
                        return (v45 + v46) > 0m ? (decimal?)(v45 + v46) : null;
                    });

                    byte[] bytes = RentaDocumentosGeneracionService.GenerarDetalleRetencionesOrdenExcelBytes(
                        ctx.RazonSocial, ctx.Ruc, retenciones, declaraciones, raiz);
                    EnviarArchivoBytes(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        "Detalle Comprobantes Retencion Orden " + ctx.OrdenId.ToString(CultureInfo.InvariantCulture) + ".xlsx");
                    return;
                }

                string descDocIdStr = Request.QueryString["descargarDocId"];
                if (!string.IsNullOrEmpty(descDocIdStr) && int.TryParse(descDocIdStr, out int descDocId) && descDocId > 0)
                {
                    var docExp = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                        .FirstOrDefault(d => d.Id == descDocId && !string.IsNullOrEmpty(d.RutaArchivo));
                    if (docExp == null) throw new InvalidOperationException("El documento solicitado no existe en el expediente.");
                    string fisicaExp = Cliente360DocumentosService.ResolverRuta(docExp.RutaArchivo, raiz);
                    if (!File.Exists(fisicaExp)) throw new InvalidOperationException("No se encontró el archivo físico del documento.");
                    TransmitirArchivo(fisicaExp, docExp.NombreArchivo ?? "documento");
                    return;
                }

                if (string.Equals(Request.QueryString["descargarGen"], "RET", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(Request.QueryString["anio"], out int anioRetDesc) && anioRetDesc > 0)
                {
                    var docRet = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                        .FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anioRetDesc && !string.IsNullOrEmpty(d.RutaArchivo));
                    if (docRet == null) throw new InvalidOperationException("No existe Excel de retenciones generado para el ejercicio " + anioRetDesc + ".");
                    string fisicaRet = Cliente360DocumentosService.ResolverRuta(docRet.RutaArchivo, raiz);
                    if (!File.Exists(fisicaRet)) throw new InvalidOperationException("No se encontró el archivo físico de retenciones.");
                    TransmitirArchivo(fisicaRet, docRet.NombreArchivo ?? ("Retenciones_" + anioRetDesc + ".xlsx"));
                    return;
                }

                string tabParam = Request.QueryString["tab"];
                if (tabParam == "1" || tabParam == "4" || tabParam == "21" || tabParam == "5" || tabParam == "9")
                    hfTabActiva.Value = tabParam;

                litContribuyente.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(ctx.RazonSocial) ? "N/D" : ctx.RazonSocial);
                litRuc.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(ctx.Ruc) ? "N/D" : ctx.Ruc);
                litOrdenProceso.Text = Server.HtmlEncode(string.Format(CultureInfo.InvariantCulture, "Venta #{0} · Orden #{1} · {2}", ctx.VentaId, ctx.OrdenId, string.IsNullOrEmpty(ctx.Proceso) ? "S/N" : ctx.Proceso));
                litEjercicios.Text = Server.HtmlEncode(ctx.Periodos.Count > 0 ? string.Join(", ", ctx.Periodos) : "Sin definir");
                litAnalista.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(ctx.AnalistaNombre) ? UsuarioNombre : ctx.AnalistaNombre);
                litEstadoServicio.Text = Server.HtmlEncode(ctx.Etapa + " · RECLAMO DE RENTA NATURALES (69)");
                hlVerHistorial.NavigateUrl = ResolveUrl("~/GestionTributaria/HistorialDevueltas.aspx?venta=" + ctx.VentaId);

                PoblarCombosYClasificacion(ctx, true);
                RefrescarVista(ctx);
            }
            catch (Exception ex)
            {
                pnlContenido.Visible = false;
                MostrarMensaje(ex.Message, true);
            }
        }

        private ContextoOrdenRentaFlujoDto ObtenerContextoActual()
        {
            int ventaId = int.TryParse(hfVentaId.Value, out int v) ? v : 0;
            return RentaNaturalesFlujoService.CargarContextoOrden(ventaId, UsuarioId);
        }

        private void PoblarCombosYClasificacion(ContextoOrdenRentaFlujoDto ctx, bool cargarInputsClasificacion)
        {
            string raiz = Server.MapPath("~/");
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
            var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz, matriz);

            if (cargarInputsClasificacion)
            {
                if (rbObligadoSi != null && rbObligadoNo != null)
                {
                    rbObligadoSi.Checked = clasif.ObligadoContabilidad;
                    rbObligadoNo.Checked = !clasif.ObligadoContabilidad;
                }
                ddlObligadoContabilidad.SelectedValue = clasif.ObligadoContabilidad ? "SI" : "NO";
                if (ddlRegimenTributario.Items.FindByValue(clasif.RegimenTributario) != null)
                    ddlRegimenTributario.SelectedValue = clasif.RegimenTributario;
                if (ddlMotivoReclamo.Items.FindByValue(clasif.MotivoReclamo) != null)
                    ddlMotivoReclamo.SelectedValue = clasif.MotivoReclamo;
                txtActividadEconomica.Text = clasif.ActividadEconomica ?? string.Empty;
                txtCapitalPropio.Text = clasif.CapitalPropio.HasValue ? clasif.CapitalPropio.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtIngresosBrutos.Text = clasif.IngresosBrutosAnuales.HasValue ? clasif.IngresosBrutosAnuales.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtCostosGastos.Text = clasif.CostosGastosAnuales.HasValue ? clasif.CostosGastosAnuales.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
            }

            if (lblResultadoClasificacion != null)
            {
                lblResultadoClasificacion.Text = clasif.ObligadoContabilidad
                    ? "Obligado a llevar contabilidad"
                    : "No obligado a llevar contabilidad";
                lblResultadoClasificacion.CssClass = clasif.ObligadoContabilidad ? "rnf-badge b-warn" : "rnf-badge b-ok";
            }

            litCondicionContable.Text = clasif.ObligadoContabilidad
                ? "<span class='rnf-badge b-warn'>Obligado a llevar contabilidad (F102)</span>"
                : "<span class='rnf-badge b-info'>No obligado a llevar contabilidad (F102A)</span>";
            bool mostrarAdv = !string.IsNullOrWhiteSpace(clasif.MotivoSugerenciaRLRTI)
                && clasif.MotivoSugerenciaRLRTI.StartsWith("Advertencia", StringComparison.OrdinalIgnoreCase);
            if (pnlAdvertenciaRlrti != null) pnlAdvertenciaRlrti.Visible = mostrarAdv;
            litSugerenciaRlrti.Text = Server.HtmlEncode(clasif.MotivoSugerenciaRLRTI);

            ddlAnioF102.Items.Clear();
            ddlAnioAjuste.Items.Clear();
            ddlAnioRet.Items.Clear();
            ddlAnioDocTrib.Items.Clear();
            ddlAnioDep.Items.Clear();
            ddlAnioEscrito.Items.Clear();
            ddlAnioDocTrib.Items.Add(new ListItem("General / Transversal", "0"));
            foreach (int a in ctx.Periodos)
            {
                string s = a.ToString(CultureInfo.InvariantCulture);
                ddlAnioF102.Items.Add(new ListItem(s, s));
                ddlAnioAjuste.Items.Add(new ListItem(s, s));
                ddlAnioRet.Items.Add(new ListItem(s, s));
                ddlAnioDocTrib.Items.Add(new ListItem(s, s));
                ddlAnioDep.Items.Add(new ListItem(s, s));
                ddlAnioEscrito.Items.Add(new ListItem(s, s));
            }

            ddlCasilleroAjuste.Items.Clear();
            foreach (var f in matriz.Filas.Where(x => x.EsEditableAnalista))
                ddlCasilleroAjuste.Items.Add(new ListItem(f.Casillero + " - " + f.Descripcion, f.Casillero));

            string selLegal = ddlTipoDocLegal.SelectedValue;
            ddlTipoDocLegal.Items.Clear();
            foreach (var d in RentaNaturalesFlujoService.ObtenerCatalogoLegalAdmin(clasif.ObligadoContabilidad))
                ddlTipoDocLegal.Items.Add(new ListItem(d.Nombre + (d.EsObligatorio(clasif.ObligadoContabilidad) ? " *" : ""), d.Codigo));
            if (!string.IsNullOrEmpty(selLegal) && ddlTipoDocLegal.Items.FindByValue(selLegal) != null)
                ddlTipoDocLegal.SelectedValue = selLegal;

            string selTrib = ddlTipoDocTrib.SelectedValue;
            ddlTipoDocTrib.Items.Clear();
            foreach (var d in RentaNaturalesFlujoService.ObtenerCatalogoTributario(clasif.ObligadoContabilidad))
                ddlTipoDocTrib.Items.Add(new ListItem(d.Nombre + (d.EsObligatorio(clasif.ObligadoContabilidad) ? " *" : ""), d.Codigo));
            if (!string.IsNullOrEmpty(selTrib) && ddlTipoDocTrib.Items.FindByValue(selTrib) != null)
                ddlTipoDocTrib.SelectedValue = selTrib;

            var datosExp = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
            if (string.IsNullOrWhiteSpace(txtCedulaEscrito.Text))
                txtCedulaEscrito.Text = !string.IsNullOrWhiteSpace(datosExp.CedulaRepresentante)
                    ? datosExp.CedulaRepresentante
                    : (ctx.Ruc != null && ctx.Ruc.Length >= 10 ? ctx.Ruc.Substring(0, 10) : ctx.Ruc);
            if (string.IsNullOrWhiteSpace(txtCorreoEscrito.Text)) txtCorreoEscrito.Text = datosExp.Correo;
            if (string.IsNullOrWhiteSpace(txtDomicilioEscrito.Text))
                txtDomicilioEscrito.Text = string.IsNullOrWhiteSpace(datosExp.Direccion) ? datosExp.Ciudad : datosExp.Direccion;
            txtActividadEconomica.ToolTip = txtActividadEconomica.Text ?? string.Empty;
        }

        private bool EsReenvioRapido(string accion, int ordenId, int segundos = 3)
        {
            if (Session == null) return false;
            string key = "RnfCooldown_" + ordenId.ToString(CultureInfo.InvariantCulture) + "_" + accion;
            DateTime ahora = DateTime.UtcNow;
            if (Session[key] is DateTime previo && (ahora - previo).TotalSeconds < segundos)
                return true;
            Session[key] = ahora;
            return false;
        }

        private void RefrescarVista(ContextoOrdenRentaFlujoDto ctx)
        {
            string raiz = Server.MapPath("~/");
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
            var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz, matriz);
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var validaciones = RentaNaturalesFlujoService.CalcularValidacionesYResumen(matriz, docs, clasif, ctx.OrdenId, raiz);

            // Resumen pasos superiores
            int decCargadas = ctx.Periodos.Count(p => matriz.DocumentosPorAnio.ContainsKey(p));
            var legalOblig = RentaNaturalesFlujoService.ObtenerCatalogoLegalAdmin(clasif.ObligadoContabilidad)
                .Where(d => d.EsObligatorio(clasif.ObligadoContabilidad)).ToList();
            int legalOk = legalOblig.Count(d => docs.Any(x => x.CodigoTipo == d.Codigo && (x.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado || x.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica)));
            decimal totalRec = validaciones.Sum(v => v.ValorPotencialReclamable);

            litResumenPasos.Text =
                "<div class='rnf-step-pill " + (decCargadas == ctx.Periodos.Count && ctx.Periodos.Count > 0 ? "ok" : "warn") + "'><strong>1. Declaraciones F102/102A:</strong> " + decCargadas + "/" + ctx.Periodos.Count + "</div>"
                + "<div class='rnf-step-pill " + (legalOk == legalOblig.Count ? "ok" : "warn") + "'><strong>2. Documentación Legal:</strong> " + legalOk + "/" + legalOblig.Count + " obligatorios</div>"
                + "<div class='rnf-step-pill " + (totalRec > 0m ? "ok" : "warn") + "'><strong>3. Saldo Reclamable:</strong> $ " + totalRec.ToString("N2", CultureInfo.InvariantCulture) + "</div>"
                + "<div class='rnf-step-pill'><strong>Condición:</strong> " + (clasif.ObligadoContabilidad ? "Obligado (F102)" : "No Obligado (F102A)") + "</div>";

            if (litOrientacionAsesor != null)
            {
                var hints = new List<string>();
                if (decCargadas < ctx.Periodos.Count)
                    hints.Add("Faltan " + (ctx.Periodos.Count - decCargadas) + " declaración(es) F102/102A por cargar en Pestaña 1.");
                if (legalOk < legalOblig.Count)
                    hints.Add("Existen " + (legalOblig.Count - legalOk) + " documento(s) legal(es) obligatorio(s) pendiente(s) de validación en Pestaña 2.");
                var depStoreHint = RentaFormulario107Service.CargarStore(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, raiz);
                int f107Pend = depStoreHint.Documentos.Count(x => x.EsActivo && x.TipoRespaldo == RentaFormulario107Service.TipoFormulario107 && x.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado);
                if (f107Pend > 0)
                    hints.Add("Hay " + f107Pend + " Formulario(s) 107 pendiente(s) de validación en Pestaña 3.");
                var escritoDisp = docs.FirstOrDefault(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA" && DocumentoExisteFisico(d, raiz));
                if (escritoDisp != null)
                    hints.Add("La solicitud Word ya está disponible para descarga en Pestaña 4.");

                litOrientacionAsesor.Text = hints.Count > 0
                    ? "<span><strong>Orientación del expediente:</strong> " + Server.HtmlEncode(string.Join(" · ", hints)) + "</span>"
                    : "<span><strong>Orientación del expediente:</strong> Documentación y declaraciones principales completas; verifique integridad MD5/ZIP para cierre.</span>";
            }

            // Matriz casilleros
            litMatrizNaturales.Text = RenderizarMatrizHtml(matriz);

            var inf = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
            hlDescargarInformeWord.Visible = inf != null && inf.Contenido != null && inf.Contenido.Length > 0;
            if (hlDescargarInformeWord.Visible)
                hlDescargarInformeWord.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarWord=1");

            // Certificado Word
            var certDoc = docs.FirstOrDefault(d => d.CodigoTipo == "CERTIFICADO_DOC" && !string.IsNullOrEmpty(d.RutaArchivo));
            hlDescargarCertificado.Visible = certDoc != null;
            if (certDoc != null)
                hlDescargarCertificado.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + certDoc.Id);

            // Checklists
            litTablaDocsLegal.Text = RenderizarTablaDocs(ctx.VentaId, ctx.Periodos, docs,
                RentaNaturalesFlujoService.ObtenerCatalogoLegalAdmin(clasif.ObligadoContabilidad), clasif.ObligadoContabilidad);
            litTablaDocsTrib.Text = RenderizarTablaDocs(ctx.VentaId, ctx.Periodos, docs,
                RentaNaturalesFlujoService.ObtenerCatalogoTributario(clasif.ObligadoContabilidad), clasif.ObligadoContabilidad);

            // Retenciones (Pestaña 2.1 nivel Empresas)
            ViewState["RetencionesOrden"] = ctx.OrdenId;
            ViewState["RetencionesCliente"] = ctx.ClienteId;
            RentaRetencionesRevisionService.IntentarRecuperarTrabajosPendientesEnSegundoPlano(ctx.OrdenId, ctx.ServicioId, ctx.ClienteId, ctx.Ruc, raiz);
            bool consultaEnCurso = MostrarEstadoConsultaRetenciones(ctx.OrdenId, ctx.ClienteId);
            CargarTab21Retenciones(ctx, docs, raiz, consultaEnCurso);

            // Resumen tributario
            litResumenTributario.Text = RenderizarResumenTributarioHtml(validaciones);
            RefrescarDependenciaAnalisis(ctx, matriz, raiz);

            // Control integridad y documentos generados en Pestaña 4 (verificación física real)
            RefrescarDocumentosCierre(ctx, docs, raiz);
            var ctrl = RentaNaturalesDocumentosService.ObtenerControlIntegridad(ctx, clasif, raiz);
            litControlIntegridad.Text = RenderizarIntegridadHtml(ctx.VentaId, ctrl);

            if (string.IsNullOrWhiteSpace(txtValorReclamadoEscrito.Text) && totalRec > 0m)
                txtValorReclamadoEscrito.Text = totalRec.ToString("0.00", CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(txtValorFinalCierre.Text) && totalRec > 0m)
                txtValorFinalCierre.Text = totalRec.ToString("0.00", CultureInfo.InvariantCulture);

            ActualizarTabsActivas();
        }

        private void ActualizarTabsActivas()
        {
            string tab = hfTabActiva.Value;
            pnlHoja1.Visible = tab == "1";
            pnlHoja4.Visible = tab == "4";
            pnlHoja21.Visible = tab == "21";
            pnlHoja5.Visible = tab == "5";
            pnlHoja9.Visible = tab == "9";

            btnTab1.CssClass = "rnf-tab-btn" + (tab == "1" ? " active" : "");
            btnTab4.CssClass = "rnf-tab-btn" + (tab == "4" ? " active" : "");
            btnTab21.CssClass = "rnf-tab-btn" + (tab == "21" ? " active" : "");
            btnTab5.CssClass = "rnf-tab-btn" + (tab == "5" ? " active" : "");
            btnTab9.CssClass = "rnf-tab-btn" + (tab == "9" ? " active" : "");
        }

        protected void CambiarTab_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            if (btn != null && !string.IsNullOrEmpty(btn.CommandArgument))
                hfTabActiva.Value = btn.CommandArgument;
            RefrescarVista(ObtenerContextoActual());
        }

        protected void btnGuardarClasificacion_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                string raiz = Server.MapPath("~/");
                var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
                var dto = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz, matriz);

                if (rbObligadoSi != null && rbObligadoNo != null && !rbObligadoSi.Checked && !rbObligadoNo.Checked)
                    throw new InvalidOperationException("Seleccione si el contribuyente está obligado o no a llevar contabilidad.");

                bool nuevoObligado = rbObligadoSi != null ? rbObligadoSi.Checked : (ddlObligadoContabilidad.SelectedValue == "SI");

                if (dto.ConfirmadoPorAnalista && dto.ObligadoContabilidad == nuevoObligado)
                {
                    MostrarMensaje("La clasificación contable ya se encuentra guardada sin cambios.", false);
                    return;
                }

                dto.ObligadoContabilidad = nuevoObligado;
                ddlObligadoContabilidad.SelectedValue = nuevoObligado ? "SI" : "NO";

                RentaNaturalesFlujoService.GuardarClasificacion(dto, UsuarioId, UsuarioNombre, raiz);
                PoblarCombosYClasificacion(ctx, false);
                RefrescarVista(ctx);
                MostrarMensaje(nuevoObligado
                    ? "Clasificación guardada: Obligado a llevar contabilidad (Formulario 102)."
                    : "Clasificación guardada: No obligado a llevar contabilidad (Formulario 102A).", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnCargarF102_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                if (!int.TryParse(ddlAnioF102.SelectedValue, out int anio) || anio <= 0)
                    throw new InvalidOperationException("Seleccione el ejercicio fiscal de la declaración.");
                if (!fuDeclaracionF102.HasFile)
                    throw new InvalidOperationException("Adjunte el archivo PDF de la declaración F102 o F102A.");

                var ext = RentaDeclaracionPdfExtractorService.ProcesarPdf(
                    fuDeclaracionF102.FileBytes, fuDeclaracionF102.FileName, ctx.Ruc, anio,
                    Server.MapPath("~/App_Data/tessdata"), TipoContribuyenteRenta.PersonaNatural);

                if (!ext.EsValido)
                    throw new InvalidOperationException(string.Join(" ", ext.Errores));

                AnalisisDocumentalRentaService.GuardarDeclaracionYCasilleros(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.ServicioId,
                    anio, ext, UsuarioId, UsuarioNombre, chkReemplazarF102.Checked);

                PoblarCombosYClasificacion(ctx, false);
                RefrescarVista(ctx);
                string adv = ext.Advertencias.Count > 0 ? " Observaciones: " + string.Join(" ", ext.Advertencias) : "";
                MostrarMensaje("Declaración " + anio + " (" + ext.TipoFormulario + ") cargada correctamente." + adv, false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGuardarAjuste_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                if (!int.TryParse(ddlAnioAjuste.SelectedValue, out int anio) || anio <= 0)
                    throw new InvalidOperationException("Seleccione un ejercicio fiscal válido.");
                string cas = ddlCasilleroAjuste.SelectedValue;
                decimal? val = ParseDecimalNullable(txtValorAjuste.Text);
                AnalisisDocumentalRentaService.GuardarAjustesAnalista(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId,
                    new[] { new AjusteAnalistaInputDto { AnioFiscal = anio, Casillero = cas, ValorAjustado = val, Observacion = txtObsAjuste.Text } },
                    UsuarioId, UsuarioNombre);

                RefrescarVista(ctx);
                MostrarMensaje("Ajuste guardado en el casillero " + cas + " (" + anio + ").", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGenerarInformeWord_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                RentaInformeDiagnosticoWordService.GenerarYGuardarBorrador(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Ruc, ctx.RazonSocial,
                    ctx.Periodos, null, UsuarioId, UsuarioNombre, ctx.ServicioId);
                RefrescarVista(ctx);
                MostrarMensaje("Informe de Diagnóstico Word generado para Persona Natural.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGenerarCertificado_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                RentaNaturalesDocumentosService.GenerarYGuardarCertificadoWord(ctx, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                RefrescarVista(ctx);
                MostrarMensaje("Certificado de documentación Word generado correctamente.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirDocLegal_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                byte[] bytes = fuDocLegal.HasFile ? fuDocLegal.FileBytes : null;
                string nom = fuDocLegal.HasFile ? fuDocLegal.FileName : null;
                RentaNaturalesFlujoService.GuardarDocumentoNatural(
                    ctx.OrdenId, ctx.VentaId, 0, ddlTipoDocLegal.SelectedValue, nom, bytes,
                    ddlEstadoDocLegal.SelectedValue, txtObsDocLegal.Text, txtObsDocLegal.Text, null,
                    UsuarioId, UsuarioNombre, Server.MapPath("~/"), RentaEmpresasFlujoService.AmbitoLegalAdmin);
                RefrescarVista(ctx);
                MostrarMensaje("Documento legal actualizado correctamente.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnConsultarSriRet_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = ObtenerContextoActual();
                RentaRetencionesRevisionService.IniciarConsultaSri(ctx, Server.MapPath("~/"));
                RefrescarVista(ctx);
                MostrarMensaje("Consulta de retenciones SRI iniciada. Se actualizará automáticamente al finalizar.", false);
            }
            catch (Exception ex)
            {
                if (btnConsultarSriRet != null)
                {
                    btnConsultarSriRet.Enabled = true;
                    btnConsultarSriRet.Text = "Consultar retenciones del SRI";
                }
                MostrarMensaje(ex.Message, true);
            }
        }

        protected void btnImportarRetXmlZip21_Click(object sender, EventArgs e)
        {
            ProcesarImportacionRetenciones21(fuRetXmlZip21, "Seleccione uno o más archivos .xml o .zip.");
        }

        protected void btnImportarRetListado21_Click(object sender, EventArgs e)
        {
            ProcesarImportacionRetenciones21(fuRetListado21, "Seleccione un archivo Excel (.xlsx/.xls), CSV o TXT.");
        }

        private void ProcesarImportacionRetenciones21(FileUpload fu, string msgSinArchivo)
        {
            hfTabActiva.Value = "21";
            try
            {
                if (fu == null || !fu.HasFiles)
                    throw new InvalidOperationException(msgSinArchivo);

                var ctx = ObtenerContextoActual();
                var inputs = new List<ArchivoImportacionRetencionInput>();
                foreach (var posted in fu.PostedFiles)
                {
                    if (posted == null || posted.ContentLength <= 0) continue;
                    using (var ms = new MemoryStream())
                    {
                        posted.InputStream.CopyTo(ms);
                        inputs.Add(new ArchivoImportacionRetencionInput { NombreArchivo = posted.FileName, Contenido = ms.ToArray() });
                    }
                }

                var r = RentaRetencionesImportacionService.ImportarParaNaturales(ctx, inputs, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                if (litResumenImportacionRet21 != null)
                {
                    string bg = r.Rechazados > 0 && r.Incorporados == 0 ? "#fef2f2;border-color:#fecaca;color:#991b1b;" : "#f0f9ff;border-color:#bae6fd;color:#0c4a6e;";
                    var sb = new StringBuilder();
                    sb.Append("<div style='margin-top:10px;padding:10px 12px;border:1px solid;border-radius:8px;font-size:12px;background:").Append(bg).Append("'>");
                    sb.AppendFormat(CultureInfo.InvariantCulture,
                        "<strong>Resumen de importación:</strong> Incorporados: <strong>{0}</strong> · Duplicados omitidos: <strong>{1}</strong> · IVA omitido: <strong>{2}</strong> · ISD omitido: <strong>{3}</strong> · Ambiguos (revisión): <strong>{4}</strong> · Rechazados: <strong>{5}</strong> · Pendientes de revisión: <strong>{6}</strong>",
                        r.Incorporados, r.DuplicadosOmitidos, r.DetallesIvaOmitidos, r.DetallesIsdOmitidos, r.DetallesAmbiguosOmitidos, r.Rechazados, r.PendientesRevision);
                    if (r.Detalles.Count > 0)
                    {
                        sb.Append("<ul style='margin:6px 0 0 18px;color:#0369a1;'>");
                        foreach (var det in r.Detalles.Take(10))
                            sb.Append("<li>").Append(Server.HtmlEncode(det)).Append("</li>");
                        sb.Append("</ul>");
                    }
                    if (r.MensajesError.Count > 0)
                    {
                        sb.Append("<ul style='margin:6px 0 0 18px;'>");
                        foreach (var err in r.MensajesError.Take(10))
                            sb.Append("<li>").Append(Server.HtmlEncode(err)).Append("</li>");
                        sb.Append("</ul>");
                    }
                    sb.Append("</div>");
                    litResumenImportacionRet21.Text = sb.ToString();
                }

                MostrarMensaje(string.Format(CultureInfo.InvariantCulture,
                    "Importación finalizada: {0} incorporado(s), {1} duplicado(s) omitido(s), {2} rechazado(s), {3} pendiente(s) de revisión.",
                    r.Incorporados, r.DuplicadosOmitidos, r.Rechazados, r.PendientesRevision),
                    r.Incorporados == 0 && r.Rechazados > 0);
                RefrescarVista(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private bool MostrarEstadoConsultaRetenciones(int ordenId, int clienteId)
        {
            bool enCurso = RentaRetencionesRevisionService.ConsultaEnCurso(clienteId);
            if (litEstadoConsultaRetenciones != null)
            {
                litEstadoConsultaRetenciones.Text = RentaRetencionesRevisionService.EstadoConsultaSri(ordenId);
                if (enCurso && string.IsNullOrEmpty(litEstadoConsultaRetenciones.Text))
                    litEstadoConsultaRetenciones.Text = "Hay una consulta de retenciones en curso para este cliente.";
            }
            if (tmrConsultaRetenciones != null)
                tmrConsultaRetenciones.Enabled = enCurso;
            return enCurso;
        }

        protected void tmrConsultaRetenciones_Tick(object sender, EventArgs e)
        {
            if (UsuarioId <= 0 || !(ViewState["RetencionesOrden"] is int ordenId)
                || !(ViewState["RetencionesCliente"] is int clienteId))
                return;

            if (MostrarEstadoConsultaRetenciones(ordenId, clienteId))
                return;

            string url = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta="
                + int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture) + "&tab=21");
            ScriptManager.RegisterStartupScript(upEstadoConsultaRetenciones, GetType(), "ActualizarRetencionesSRI",
                "window.location.replace(" + HttpUtility.JavaScriptStringEncode(url, true) + ");", true);
        }

        private void CargarTab21Retenciones(ContextoOrdenRentaFlujoDto ctx, List<DocContableRentaDto> docs, string raiz, bool consultaEnCurso)
        {
            if (btnConsultarSriRet != null)
            {
                btnConsultarSriRet.Text = consultaEnCurso ? "Consultando SRI..." : "Consultar retenciones del SRI";
                btnConsultarSriRet.Enabled = !consultaEnCurso && ctx.Periodos.Count > 0;
            }

            var inv = CultureInfo.InvariantCulture;
            string docLimpio = new string((ctx.Ruc ?? string.Empty).Where(char.IsDigit).ToArray());
            string idLabel = (docLimpio.Length == 10) ? "CÉDULA" : "RUC";

            var estados = ctx.Periodos.Select(anio =>
            {
                var st = RentaRetencionesRevisionService.ObtenerEstadoEjercicio(
                    ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, docs, raiz, ctx.ServicioId);

                string alertasHtml = string.Empty;
                if (st.RequiereActualizacion)
                {
                    alertasHtml += "<div style='margin-bottom:10px;padding:8px 10px;background:#fef2f2;border:1px solid #fecaca;border-radius:8px;color:#991b1b;font-size:12px;'>"
                        + "<strong>Actualización requerida:</strong> Las retenciones cambiaron desde la última confirmación. Revise y confirme nuevamente.</div>";
                }
                if (st.InconsistenciasCount > 0)
                {
                    alertasHtml += "<div style='margin-bottom:10px;padding:8px 10px;background:#fffbeb;border:1px solid #fde68a;border-radius:8px;color:#92400e;font-size:12px;'>"
                        + "<strong>Inconsistencias detectadas (" + st.InconsistenciasCount + "):</strong><ul style='margin:4px 0 0 18px;'>"
                        + string.Join("", st.Inconsistencias.Take(10).Select(x => "<li>" + Server.HtmlEncode(x) + "</li>"))
                        + "</ul></div>";
                }

                var sbTbl = new StringBuilder();
                sbTbl.Append("<table class='h4-table tbl-ret-21'><thead><tr>"
                    + "<th style='width:120px;'>Comprobante</th>"
                    + "<th style='min-width:190px;'>N.° de autorización</th>"
                    + "<th style='width:95px;'>Fecha de emisión</th>"
                    + "<th style='width:115px;'>RUC del agente</th>"
                    + "<th class='ref-num' style='width:125px;'>Base imponible</th>"
                    + "<th class='ref-num' style='width:100px;'>% de retención</th>"
                    + "<th class='ref-num' style='width:120px;'>Valor retenido</th>"
                    + "<th style='width:115px;'>Procedencia</th>"
                    + "<th style='width:125px;'>Revisión</th>"
                    + "</tr></thead><tbody>");

                if (st.Comprobantes.Count == 0)
                {
                    sbTbl.Append("<tr><td colspan='9' style='text-align:center;color:#64748b;padding:12px;'>No hay comprobantes de retención de Renta disponibles para el ejercicio " + anio + ".</td></tr>");
                }
                else
                {
                    foreach (var f in st.Comprobantes)
                    {
                        string rowCls = f.TieneInconsistencia ? " class='ret-data-row h4-row-obs'" : " class='ret-data-row'";
                        string badge = f.TieneInconsistencia
                            ? "<span class='ref-badge ref-badge-err'>" + Server.HtmlEncode(f.ObservacionValidacion) + "</span>"
                            : "<span class='ref-badge ref-badge-ok'>OK</span>";
                        string procLabel = RentaRetencionesImportacionService.EtiquetaProcedencia(f.Origen);
                        bool esImp = (f.Origen ?? string.Empty).IndexOf("IMPORTADO", StringComparison.OrdinalIgnoreCase) >= 0;
                        string procBadge = "<span class='ref-badge " + (esImp ? "h4-badge-load" : "ref-badge-ok") + "'>" + Server.HtmlEncode(procLabel) + "</span>";
                        sbTbl.AppendFormat(inv,
                            "<tr{0}><td>{1}</td><td style='font-family:monospace;font-size:11px;'>{2}</td><td>{3}</td><td>{4}</td><td class='ref-num'>{5:N2}</td><td class='ref-num'>{6:N2}%</td><td class='ref-num'><strong>{7:N2}</strong></td><td>{8}</td><td>{9}</td></tr>",
                            rowCls,
                            Server.HtmlEncode(string.IsNullOrWhiteSpace(f.NumeroComprobante) ? "—" : f.NumeroComprobante),
                            Server.HtmlEncode(string.IsNullOrWhiteSpace(f.NumeroAutorizacion) ? "—" : f.NumeroAutorizacion),
                            f.FechaEmision == DateTime.MinValue ? "—" : f.FechaEmision.ToString("dd/MM/yyyy", inv),
                            Server.HtmlEncode(string.IsNullOrWhiteSpace(f.RucAgente) ? "—" : f.RucAgente),
                            f.BaseImponible,
                            f.PorcentajeRetencion,
                            f.ValorRetenido,
                            procBadge,
                            badge);
                    }
                    sbTbl.AppendFormat(inv,
                        "<tr style='background:#f1f5f9;font-weight:700;border-top:2px solid #94a3b8;'><td colspan='4'>TOTAL GENERAL EJERCICIO {0} ({1} comprobantes)</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>—</td><td class='ref-num'>{3:N2}</td><td colspan='2'></td></tr>",
                        anio, st.CantidadComprobantes, st.TotalBaseImponible, st.TotalRetenciones);
                }
                sbTbl.Append("</tbody></table>");

                string confInfo;
                if (consultaEnCurso)
                    confInfo = "Espere a que termine la consulta al SRI.";
                else if (st.CantidadComprobantes == 0)
                    confInfo = "Consulte el SRI para cargar las retenciones de este ejercicio.";
                else if (st.ConfirmacionVigente && st.Confirmacion != null)
                    confInfo = string.Format(inv,
                        "<strong style='color:#166534;'>Confirmado por {0}</strong> el {1} · {2} comprobantes · Total IR: $ {3:N2}",
                        Server.HtmlEncode(st.Confirmacion.UsuarioNombre),
                        st.Confirmacion.FechaConfirmacionUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", inv),
                        st.Confirmacion.CantidadComprobantes,
                        st.Confirmacion.TotalRetenciones);
                else
                    confInfo = st.RequiereActualizacion
                        ? "<span style='color:#991b1b;'><strong>Confirmación invalidada.</strong> Confirme nuevamente.</span>"
                        : (st.InconsistenciasCount > 0
                            ? "Revise las inconsistencias indicadas encima de la tabla. Puede confirmar el ejercicio."
                            : "Confirme las retenciones revisadas de este ejercicio.");

                return new
                {
                    AnioFiscal = anio,
                    RazonSocial = ctx.RazonSocial,
                    IdentificacionLabel = idLabel,
                    Ruc = ctx.Ruc,
                    CantidadComprobantes = st.CantidadComprobantes,
                    TotalBaseTexto = st.TotalBaseImponible.ToString("N2", inv),
                    TotalRetencionesTexto = st.TotalRetenciones.ToString("N2", inv),
                    EstadoVisual = st.EstadoVisual,
                    BadgeCss = st.BadgeCss,
                    AlertasHtml = alertasHtml,
                    TablaComprobantesHtml = sbTbl.ToString(),
                    ConfirmacionInfoHtml = confInfo,
                    PuedeConfirmar = !consultaEnCurso && st.PuedeConfirmar,
                    TieneArchivo = st.DocumentoExcel != null,
                    NombreArchivo = st.DocumentoExcel != null ? st.DocumentoExcel.NombreArchivo : string.Empty,
                    UrlDescarga = st.DocumentoExcel != null
                        ? ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=RET&anio=" + anio + "&v=" + st.DocumentoExcel.Version)
                        : "#"
                };
            }).ToList();

            if (hlDescargarExcelRetOrden != null)
            {
                hlDescargarExcelRetOrden.Visible = estados.Any(x => x.CantidadComprobantes > 0);
                hlDescargarExcelRetOrden.Enabled = !consultaEnCurso && hlDescargarExcelRetOrden.Visible;
                hlDescargarExcelRetOrden.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta="
                    + ctx.VentaId.ToString(inv) + "&tab=21&descargarRetenciones=orden");
            }
            if (btnLimpiarRetenciones21 != null)
                btnLimpiarRetenciones21.Enabled = !consultaEnCurso && estados.Any(x => x.CantidadComprobantes > 0);
            if (rptRetencionesTab21 != null)
            {
                rptRetencionesTab21.DataSource = estados;
                rptRetencionesTab21.DataBind();
            }
        }

        protected void btnLimpiarRetenciones21_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = ObtenerContextoActual();
                var res = RentaRetencionesRevisionService.LimpiarRetencionesOrden(ctx, Server.MapPath("~/"));
                if (litResumenImportacionRet21 != null) litResumenImportacionRet21.Text = string.Empty;

                string detalle = string.Format(CultureInfo.InvariantCulture,
                    "Retenciones limpiadas correctamente ({0} registro(s) SRI/CRM y {1} archivo(s) importado(s) retirado(s) de la orden). Puede volver a consultar el SRI o importar archivos.",
                    res.XmlSriEliminados, res.ArchivosImportadosEliminados);
                MostrarMensaje(detalle, false);
                RefrescarVista(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void rptRetencionesTab21_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = ObtenerContextoActual();
                int anio = int.Parse(Convert.ToString(e.CommandArgument), CultureInfo.InvariantCulture);
                if (!ctx.Periodos.Contains(anio))
                    throw new InvalidOperationException("El ejercicio seleccionado no pertenece a la orden.");
                string raiz = Server.MapPath("~/");

                if (e.CommandName == "CONFIRMAR")
                {
                    if (RentaRetencionesRevisionService.ConsultaEnCurso(ctx.ClienteId))
                        throw new InvalidOperationException("Espere a que termine la consulta al SRI y actualice la vista.");
                    var conf = RentaRetencionesRevisionService.ConfirmarRetencionesEjercicio(ctx, anio, UsuarioId, UsuarioNombre, raiz);
                    RentaNaturalesFlujoService.GuardarDocumentoNatural(
                        ctx.OrdenId, ctx.VentaId, anio, "COMPROBANTES_RETENCION",
                        null, null, RentaEmpresasFlujoService.EstadoValidado,
                        "Retenciones confirmadas por " + UsuarioNombre, null, conf.TotalRetenciones,
                        UsuarioId, UsuarioNombre, raiz, RentaEmpresasFlujoService.AmbitoContableTributario);
                    MostrarMensaje("Retenciones del ejercicio " + anio + " confirmadas (" + conf.CantidadComprobantes + " comprobantes · $ " + conf.TotalRetenciones.ToString("N2", CultureInfo.InvariantCulture) + ").", false);
                }
                else if (e.CommandName == "SUBIR_EDITADO")
                {
                    var fu = e.Item.FindControl("fuRetEditado21") as FileUpload;
                    if (fu == null || !fu.HasFile)
                        throw new InvalidOperationException("Seleccione el archivo Excel (.xlsx/.xlsm) editado del ejercicio " + anio + ".");
                    byte[] bytes;
                    using (var ms = new MemoryStream()) { fu.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                    RentaDocumentosGeneracionService.CargarVersionEditadaDocumentoGenerado(
                        ctx, anio, "COMPROBANTES_RETENCION", fu.FileName, bytes, UsuarioId, UsuarioNombre, raiz);
                    MostrarMensaje("Versión editada del Detalle de Retenciones " + anio + " cargada para revisión.", false);
                }
                RefrescarVista(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnConfirmarRet_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                if (!int.TryParse(ddlAnioRet.SelectedValue, out int anio) || anio <= 0)
                    throw new InvalidOperationException("Seleccione un ejercicio fiscal.");
                string raiz = Server.MapPath("~/");
                var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
                var estado = RentaRetencionesRevisionService.ObtenerEstadoEjercicio(
                    ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, docs, raiz);
                if (estado.CantidadComprobantes == 0)
                    throw new InvalidOperationException("No existen comprobantes de retención cargados para el año " + anio + ".");

                RentaRetencionesRevisionService.ConfirmarRetencionesEjercicio(
                    ctx, anio, UsuarioId, UsuarioNombre, raiz);
                RentaNaturalesFlujoService.GuardarDocumentoNatural(
                    ctx.OrdenId, ctx.VentaId, anio, "COMPROBANTES_RETENCION",
                    "Detalle Comprobantes Retencion " + anio + ".xlsx",
                    RentaDocumentosGeneracionService.GenerarDetalleRetencionesOrdenExcelBytes(
                        ctx.RazonSocial, ctx.Ruc,
                        new Dictionary<int, List<ComprobanteRetencionRentaDto>> { { anio, estado.LineasExcel } },
                        new Dictionary<int, decimal?>(), raiz),
                    RentaEmpresasFlujoService.EstadoValidado, null, "Confirmado desde revisión de retenciones.",
                    estado.TotalRetenciones, UsuarioId, UsuarioNombre, raiz, RentaEmpresasFlujoService.AmbitoContableTributario);

                RefrescarVista(ctx);
                MostrarMensaje("Retenciones del ejercicio " + anio + " confirmadas y Excel generado.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirDocTrib_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                int anio = int.TryParse(ddlAnioDocTrib.SelectedValue, out int a) ? a : 0;
                byte[] bytes = fuDocTrib.HasFile ? fuDocTrib.FileBytes : null;
                string nom = fuDocTrib.HasFile ? fuDocTrib.FileName : null;
                decimal? monto = ParseDecimalNullable(txtMontoDocTrib.Text);
                RentaNaturalesFlujoService.GuardarDocumentoNatural(
                    ctx.OrdenId, ctx.VentaId, anio, ddlTipoDocTrib.SelectedValue, nom, bytes,
                    ddlEstadoDocTrib.SelectedValue, txtObsDocTrib.Text, txtObsDocTrib.Text, monto,
                    UsuarioId, UsuarioNombre, Server.MapPath("~/"), RentaEmpresasFlujoService.AmbitoContableTributario);
                RefrescarVista(ctx);
                MostrarMensaje("Respaldo tributario guardado correctamente.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void ddlAnioDep_SelectedIndexChanged(object sender, EventArgs e)
        {
            hfTabActiva.Value = "5";
            RefrescarVista(ObtenerContextoActual());
        }

        protected void btnGuardarDepFlag_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                int anio = int.TryParse(ddlAnioDep.SelectedValue, out int a) ? a : 0;
                if (anio <= 0) throw new InvalidOperationException("Seleccione un ejercicio fiscal válido.");
                bool tiene = chkTieneDep != null && chkTieneDep.Checked;
                RentaFormulario107Service.GuardarIndicadorDependencia(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, anio, tiene, Server.MapPath("~/"));
                RefrescarVista(ctx);
                MostrarMensaje(tiene
                    ? "Ejercicio " + anio + " marcado con relación de dependencia."
                    : "Ejercicio " + anio + " marcado sin relación de dependencia.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirDep_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                if (!fuDepArchivo.HasFile)
                    throw new InvalidOperationException("Adjunte el archivo PDF del Formulario 107 o respaldo RDEP.");
                int anio = int.TryParse(ddlAnioDep.SelectedValue, out int a) ? a : 0;
                if (anio <= 0) throw new InvalidOperationException("Seleccione un ejercicio fiscal válido.");

                decimal? retManual = ParseDecimalNullable(txtRetDep.Text);
                var guardado = RentaFormulario107Service.GuardarDocumentoDependencia(
                    AnalisisDocumentalRentaService.OrigenOrden,
                    ctx.OrdenId,
                    anio,
                    ddlTipoDep.SelectedValue,
                    fuDepArchivo.FileName,
                    fuDepArchivo.FileBytes,
                    ctx.Ruc,
                    txtRucEmpleadorDep.Text,
                    txtNombreEmpleadorDep.Text,
                    retManual,
                    chkReemplazarDep.Checked,
                    UsuarioId,
                    UsuarioNombre,
                    Server.MapPath("~/"),
                    Server.MapPath("~/App_Data/tessdata"));

                txtRucEmpleadorDep.Text = string.Empty;
                txtNombreEmpleadorDep.Text = string.Empty;
                txtRetDep.Text = string.Empty;
                chkReemplazarDep.Checked = false;
                RefrescarVista(ctx);
                MostrarMensaje("Respaldo de relación de dependencia cargado (" + guardado.AnioFiscal + " · "
                    + (string.IsNullOrWhiteSpace(guardado.NombreEmpleador) ? guardado.RucEmpleador : guardado.NombreEmpleador) + ").", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnActualizarEstadoDep_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                string itemId = ddlItemDepRevision.SelectedValue;
                if (string.IsNullOrWhiteSpace(itemId))
                    throw new InvalidOperationException("No existe ningún documento de relación de dependencia seleccionado.");

                decimal? retEdit = ParseDecimalNullable(txtRetEditDep.Text);
                RentaFormulario107Service.ActualizarRevisionDocumento(
                    AnalisisDocumentalRentaService.OrigenOrden,
                    ctx.OrdenId,
                    itemId,
                    ddlEstadoDepRevision.SelectedValue,
                    txtObsDepRevision.Text,
                    retEdit,
                    UsuarioId,
                    UsuarioNombre,
                    Server.MapPath("~/"));

                txtRetEditDep.Text = string.Empty;
                txtObsDepRevision.Text = string.Empty;
                RefrescarVista(ctx);
                MostrarMensaje("Estado de respaldo de relación de dependencia actualizado.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnAnalizarDepAnalisis_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                hfTabActiva.Value = "5";
                if (!fuDepArchivo.HasFile)
                    throw new InvalidOperationException("Seleccione o arrastre un archivo PDF antes de analizar.");
                int anio = int.TryParse(ddlAnioDep.SelectedValue, out int a) ? a : 0;
                if (anio <= 0) throw new InvalidOperationException("Seleccione un ejercicio fiscal válido.");

                string raiz = Server.MapPath("~/");
                var analisis = RentaFormulario107Service.AnalizarDocumentoPrevio(
                    fuDepArchivo.FileBytes, fuDepArchivo.FileName, ctx.Ruc, anio, Server.MapPath("~/App_Data/tessdata"));
                if (!analisis.EsValido)
                    throw new InvalidOperationException(string.Join(" ", analisis.Errores));

                if (!string.IsNullOrWhiteSpace(hfPreviewTokenDepAnalisis.Value))
                    RentaFormulario107Service.EliminarBorradorPreview(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, hfPreviewTokenDepAnalisis.Value, raiz);

                hfPreviewTokenDepAnalisis.Value = RentaFormulario107Service.GuardarBorradorPreview(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, fuDepArchivo.FileName, fuDepArchivo.FileBytes, raiz);
                hfPreviewAnioDepAnalisis.Value = anio.ToString(CultureInfo.InvariantCulture);

                ddlTipoDep.SelectedValue = analisis.TipoDetectado == RentaFormulario107Service.TipoRdepComplementario
                    ? RentaFormulario107Service.TipoRdepComplementario
                    : RentaFormulario107Service.TipoFormulario107;
                txtRucEmpleadorDep.Text = analisis.RucEmpleador ?? string.Empty;
                txtNombreEmpleadorDep.Text = analisis.NombreEmpleador ?? string.Empty;
                txtIngresosDepAnalisis.Text = analisis.IngresosGravados.HasValue ? analisis.IngresosGravados.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtIessDepAnalisis.Text = analisis.AportePersonalIess.HasValue ? analisis.AportePersonalIess.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtImpuestoCausadoDepAnalisis.Text = analisis.ImpuestoCausado.HasValue ? analisis.ImpuestoCausado.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                txtRetDep.Text = analisis.RetencionesEfectuadas.HasValue ? analisis.RetencionesEfectuadas.Value.ToString("0.00", CultureInfo.InvariantCulture) : string.Empty;
                chkReemplazarDep.Checked = false;

                string badgeCls = analisis.TipoDetectado == RentaFormulario107Service.TipoNoIdentificado ? "dep-badge-warn" : "dep-badge-ok";
                string advHtml = analisis.Advertencias.Count > 0
                    ? "<div style='font-size:11.5px;color:#92400e;margin-top:4px;'>" + Server.HtmlEncode(string.Join(" ", analisis.Advertencias)) + "</div>"
                    : string.Empty;
                litPreviewEstadoDeteccionAnalisis.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "<div style='margin-top:4px;'><span class='dep-badge {0}'>{1}</span> <span style='font-size:11.5px;color:#475569;'>Archivo: {2} · Ejercicio: {3}</span></div>{4}",
                    badgeCls,
                    Server.HtmlEncode(analisis.MensajeDeteccion),
                    Server.HtmlEncode(fuDepArchivo.FileName),
                    anio,
                    advHtml);

                pnlPreviewDepAnalisis.Visible = true;
                RefrescarVista(ctx);
                MostrarMensaje("Documento analizado. Revise los datos extraídos y pulse 'Confirmar y guardar'.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnConfirmarDepAnalisis_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                hfTabActiva.Value = "5";
                string raiz = Server.MapPath("~/");
                int anio = int.TryParse(hfPreviewAnioDepAnalisis.Value, out int aPrev) && aPrev > 0
                    ? aPrev
                    : (int.TryParse(ddlAnioDep.SelectedValue, out int aSel) ? aSel : 0);
                if (anio <= 0) throw new InvalidOperationException("Ejercicio fiscal no válido.");

                var borrador = RentaFormulario107Service.ObtenerBorradorPreview(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, hfPreviewTokenDepAnalisis.Value, raiz);
                if (borrador == null || borrador.Bytes == null || borrador.Bytes.Length == 0)
                    throw new InvalidOperationException("La vista previa expiró o fue cancelada. Seleccione el PDF nuevamente.");

                var guardado = RentaFormulario107Service.GuardarDocumentoDependencia(
                    AnalisisDocumentalRentaService.OrigenOrden,
                    ctx.OrdenId,
                    anio,
                    ddlTipoDep.SelectedValue,
                    borrador.NombreArchivo,
                    borrador.Bytes,
                    ctx.Ruc,
                    txtRucEmpleadorDep.Text,
                    txtNombreEmpleadorDep.Text,
                    ParseDecimalNullable(txtRetDep.Text),
                    chkReemplazarDep.Checked,
                    UsuarioId,
                    UsuarioNombre,
                    raiz,
                    Server.MapPath("~/App_Data/tessdata"),
                    ParseDecimalNullable(txtIngresosDepAnalisis.Text),
                    ParseDecimalNullable(txtIessDepAnalisis.Text),
                    ParseDecimalNullable(txtImpuestoCausadoDepAnalisis.Text));

                RentaFormulario107Service.EliminarBorradorPreview(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, hfPreviewTokenDepAnalisis.Value, raiz);
                hfPreviewTokenDepAnalisis.Value = string.Empty;
                hfPreviewAnioDepAnalisis.Value = string.Empty;
                pnlPreviewDepAnalisis.Visible = false;
                txtRucEmpleadorDep.Text = string.Empty;
                txtNombreEmpleadorDep.Text = string.Empty;
                txtIngresosDepAnalisis.Text = string.Empty;
                txtIessDepAnalisis.Text = string.Empty;
                txtImpuestoCausadoDepAnalisis.Text = string.Empty;
                txtRetDep.Text = string.Empty;
                chkReemplazarDep.Checked = false;

                RefrescarVista(ctx);
                MostrarMensaje("Respaldo guardado (" + guardado.AnioFiscal + " · "
                    + (string.IsNullOrWhiteSpace(guardado.NombreEmpleador) ? guardado.RucEmpleador : guardado.NombreEmpleador) + ").", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnCancelarPreviewDepAnalisis_Click(object sender, EventArgs e)
        {
            var ctx = ObtenerContextoActual();
            hfTabActiva.Value = "5";
            if (!string.IsNullOrWhiteSpace(hfPreviewTokenDepAnalisis.Value))
                RentaFormulario107Service.EliminarBorradorPreview(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, hfPreviewTokenDepAnalisis.Value, Server.MapPath("~/"));
            hfPreviewTokenDepAnalisis.Value = string.Empty;
            hfPreviewAnioDepAnalisis.Value = string.Empty;
            pnlPreviewDepAnalisis.Visible = false;
            RefrescarVista(ctx);
        }

        private void RefrescarDependenciaAnalisis(ContextoOrdenRentaFlujoDto ctx, MatrizAnalisisRentaDto matriz, string raiz)
        {
            var store = RentaFormulario107Service.CargarStore(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, raiz);

            string selItem = ddlItemDepRevision.SelectedValue;
            ddlItemDepRevision.Items.Clear();
            var activos = store.Documentos.Where(d => d.EsActivo).OrderBy(d => d.AnioFiscal).ThenBy(d => d.TipoRespaldo).ThenBy(d => d.FechaCargaUtc).ToList();
            foreach (var d in activos)
            {
                string tipo = d.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario ? "RDEP" : "F107";
                string emp = string.IsNullOrWhiteSpace(d.NombreEmpleador)
                    ? (string.IsNullOrWhiteSpace(d.RucEmpleador) ? "Sin empleador" : d.RucEmpleador)
                    : d.NombreEmpleador;
                ddlItemDepRevision.Items.Add(new ListItem(
                    string.Format(CultureInfo.InvariantCulture, "{0} | {1} | {2} ($ {3:N2}) [{4}]", d.AnioFiscal, tipo, emp, d.RetencionesEfectuadas ?? 0m, d.EstadoRevision),
                    d.Id));
            }
            if (!string.IsNullOrEmpty(selItem) && ddlItemDepRevision.Items.FindByValue(selItem) != null)
                ddlItemDepRevision.SelectedValue = selItem;

            bool flagSel = false;
            if (ddlAnioDep != null && int.TryParse(ddlAnioDep.SelectedValue, out int anioSel))
            {
                if (store.TieneDependenciaPorAnio != null && store.TieneDependenciaPorAnio.TryGetValue(anioSel, out bool v))
                    flagSel = v;
                chkTieneDep.Checked = flagSel;
            }
            if (pnlCargaDepAnalisis != null)
            {
                bool hayPreview = pnlPreviewDepAnalisis != null && pnlPreviewDepAnalisis.Visible;
                pnlCargaDepAnalisis.Visible = flagSel || hayPreview;
            }

            var fila846 = matriz != null && matriz.Filas != null
                ? matriz.Filas.FirstOrDefault(f => f.Casillero == "846")
                : null;
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();

            foreach (int anio in ctx.Periodos)
            {
                decimal ret846 = 0m;
                if (fila846 != null && fila846.PorAnio != null && fila846.PorAnio.TryGetValue(anio, out var c846) && c846 != null)
                    ret846 = c846.ValorAjustado ?? c846.ValorDeclarado ?? 0m;

                var conc = RentaFormulario107Service.ObtenerConciliacionEjercicio(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, anio, ret846, raiz);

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

                var itemsAnio = activos.Where(d => d.AnioFiscal == anio).ToList();
                if (itemsAnio.Count > 0)
                {
                    sb.Append("<div class='dep-doc-grid'>");
                    foreach (var d in itemsAnio)
                    {
                        bool esRdep = d.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario;
                        string tipoTxt = esRdep ? "RDEP Complementario (Opcional)" : "Formulario 107";
                        string emp = string.IsNullOrWhiteSpace(d.NombreEmpleador)
                            ? (string.IsNullOrWhiteSpace(d.RucEmpleador) ? "Sin empleador identificado" : d.RucEmpleador)
                            : (d.NombreEmpleador + (!string.IsNullOrWhiteSpace(d.RucEmpleador) ? " (" + d.RucEmpleador + ")" : string.Empty));
                        string urlDesc = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarDepId=" + Server.UrlEncode(d.Id));
                        string estCls = d.EstadoRevision == "VALIDADO" ? "dep-badge-ok" : (d.EstadoRevision == "OBSERVADO" ? "dep-badge-err" : "dep-badge-warn");

                        sb.Append("<div class='dep-doc-card'>");
                        sb.Append("<div class='dep-doc-card-top'>");
                        sb.AppendFormat("<div><div style='font-size:11px;font-weight:700;color:#0284c7;text-transform:uppercase;'>{0} · {1}</div><div class='dep-doc-emp'>{2}</div></div>",
                            Server.HtmlEncode(tipoTxt), anio, Server.HtmlEncode(emp));
                        sb.AppendFormat("<span class='dep-badge {0}'>{1}</span>", estCls, Server.HtmlEncode(d.EstadoRevision ?? "CARGADO"));
                        sb.Append("</div>");
                        sb.AppendFormat("<div class='dep-doc-meta'>Archivo: <strong>{0}</strong> · {1:dd/MM/yyyy HH:mm} · Origen: {2}</div>",
                            Server.HtmlEncode(d.NombreArchivo ?? "documento.pdf"), d.FechaCargaUtc.ToLocalTime(), Server.HtmlEncode(d.OrigenTipo ?? "ORDEN"));
                        if (!string.IsNullOrWhiteSpace(d.ObservacionesAnalista))
                            sb.AppendFormat("<div class='dep-doc-meta'>Obs.: {0}</div>", Server.HtmlEncode(d.ObservacionesAnalista));
                        sb.AppendFormat(inv,
                            "<div class='dep-doc-nums'><span>Retenido: <strong>$ {0:N2}</strong></span><span>Ingresos: $ {1:N2}</span><span>IESS: $ {2:N2}</span><span>IR Causado: $ {3:N2}</span></div>",
                            d.RetencionesEfectuadas ?? 0m, d.IngresosGravados ?? 0m, d.AportePersonalIess ?? 0m, d.ImpuestoCausado ?? 0m);
                        sb.AppendFormat("<div class='dep-doc-actions'><span>v{0}</span><a href='{1}' target='_blank' style='color:#0284c7;font-weight:700;text-decoration:none;'>Ver / Descargar PDF</a></div>",
                            d.Version, urlDesc);
                        sb.Append("</div>");
                    }
                    sb.Append("</div>");
                }
                sb.Append("</div>");
            }
            litTablaDepAnalisis.Text = sb.ToString();
        }

        private void RefrescarDocumentosCierre(ContextoOrdenRentaFlujoDto ctx, List<DocContableRentaDto> docs, string raiz)
        {
            int anioEsc = int.TryParse(ddlAnioEscrito.SelectedValue, out int a) ? a : 0;
            var dEsc = docs.FirstOrDefault(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA" && d.AnioFiscal == anioEsc)
                ?? docs.FirstOrDefault(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA");
            bool escOk = DocumentoExisteFisico(dEsc, raiz);
            if (lblEstadoSolicitud != null)
            {
                lblEstadoSolicitud.Text = escOk ? ("v" + dEsc.Version + " · " + dEsc.EstadoRevision) : (dEsc != null ? "Archivo faltante" : "Pendiente");
                lblEstadoSolicitud.CssClass = escOk ? "ref-badge ref-badge-ok" : (dEsc != null ? "ref-badge ref-badge-err" : "ref-badge ref-badge-warn");
            }
            if (hlDescargarSolicitud != null)
            {
                hlDescargarSolicitud.Visible = escOk;
                if (escOk)
                    hlDescargarSolicitud.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dEsc.Id + "&v=" + dEsc.Version);
            }

            var dCarta = docs.FirstOrDefault(d => d.CodigoTipo == "CARTA_CD_SRI");
            bool cartaOk = DocumentoExisteFisico(dCarta, raiz);
            if (lblEstadoCartaCd != null)
            {
                lblEstadoCartaCd.Text = cartaOk ? ("Carta CD: v" + dCarta.Version + " · " + dCarta.EstadoRevision) : "Carta CD: Pendiente";
                lblEstadoCartaCd.CssClass = cartaOk ? (dCarta.EstadoRevision == "OBSERVADO" ? "ref-badge ref-badge-err" : "ref-badge ref-badge-ok") : "ref-badge ref-badge-warn";
            }
            if (hlDescargarCartaCd != null)
            {
                hlDescargarCartaCd.Visible = cartaOk;
                if (cartaOk)
                    hlDescargarCartaCd.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dCarta.Id + "&v=" + dCarta.Version);
            }

            var dExcel = docs.FirstOrDefault(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");
            bool excelOk = DocumentoExisteFisico(dExcel, raiz);
            if (lblEstadoListadoMd5 != null)
            {
                lblEstadoListadoMd5.Text = excelOk ? ("Listado MD5: v" + dExcel.Version + " · " + dExcel.EstadoRevision) : "Listado MD5: Pendiente";
                lblEstadoListadoMd5.CssClass = excelOk ? (dExcel.EstadoRevision == "OBSERVADO" ? "ref-badge ref-badge-err" : "ref-badge ref-badge-ok") : "ref-badge ref-badge-warn";
            }
            if (hlDescargarListadoMd5 != null)
            {
                hlDescargarListadoMd5.Visible = excelOk;
                if (excelOk)
                    hlDescargarListadoMd5.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dExcel.Id + "&v=" + dExcel.Version);
            }
        }

        private static bool DocumentoExisteFisico(DocContableRentaDto doc, string raiz)
        {
            if (doc == null || string.IsNullOrWhiteSpace(doc.RutaArchivo)) return false;
            string fisica = Cliente360DocumentosService.ResolverRuta(doc.RutaArchivo, raiz);
            return !string.IsNullOrWhiteSpace(fisica) && File.Exists(fisica) && new FileInfo(fisica).Length > 0;
        }

        protected void btnGenerarSolicitud_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = ObtenerContextoActual();
                if (EsReenvioRapido("SolicitudWord", ctx.OrdenId))
                {
                    RefrescarVista(ctx);
                    MostrarMensaje("La solicitud Word ya fue procesada hace un instante (protección contra doble clic).", false);
                    return;
                }
                string raiz = Server.MapPath("~/");
                var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz);
                int anio = int.TryParse(ddlAnioEscrito.SelectedValue, out int a) ? a : 0;
                decimal valor = ParseDecimalNullable(txtValorReclamadoEscrito.Text) ?? 0m;
                int docId = RentaNaturalesDocumentosService.GenerarYGuardarSolicitudDevolucion(
                    ctx, clasif, anio, valor, txtCedulaEscrito.Text, txtCorreoEscrito.Text, txtDomicilioEscrito.Text,
                    UsuarioId, UsuarioNombre, raiz);

                var docGuardado = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                    .FirstOrDefault(d => d.Id == docId);
                if (!DocumentoExisteFisico(docGuardado, raiz))
                    throw new InvalidOperationException("La solicitud Word no pudo verificarse como archivo descargable en el expediente.");

                RefrescarVista(ctx);
                MostrarMensaje("Solicitud de devolución Word generada, almacenada y lista para descargar (v" + docGuardado.Version + " · " + docGuardado.NombreArchivo + ").", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirEscritoFirmado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = ObtenerContextoActual();
                if (fuEscritoFirmado == null || !fuEscritoFirmado.HasFile)
                    throw new InvalidOperationException("Seleccione el archivo PDF o Word del escrito firmado.");
                int anio = int.TryParse(ddlAnioEscrito.SelectedValue, out int a) ? a : 0;
                if (anio <= 0) throw new InvalidOperationException("Seleccione un ejercicio fiscal válido.");

                byte[] bytes;
                using (var ms = new MemoryStream()) { fuEscritoFirmado.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                RentaNaturalesFlujoService.GuardarDocumentoNatural(
                    ctx.OrdenId, ctx.VentaId, anio, "ESCRITO_INICIAL_FIRMADO",
                    fuEscritoFirmado.FileName, bytes, RentaEmpresasFlujoService.EstadoValidado,
                    null, "Escrito inicial firmado cargado para ingreso SRI.", null,
                    UsuarioId, UsuarioNombre, Server.MapPath("~/"), RentaEmpresasFlujoService.AmbitoExpedienteFinal);
                RefrescarVista(ctx);
                MostrarMensaje("Escrito inicial firmado guardado correctamente.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGenerarCartaMd5_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = ObtenerContextoActual();
                if (EsReenvioRapido("CartaMd5", ctx.OrdenId))
                {
                    RefrescarVista(ctx);
                    MostrarMensaje("La generación de Carta CD y Listado MD5 ya fue procesada hace un instante (protección contra doble clic).", false);
                    return;
                }
                string raiz = Server.MapPath("~/");
                var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz);
                RentaNaturalesDocumentosService.GenerarCartaCdYListadoMd5(ctx, clasif, txtCedulaEscrito.Text, UsuarioId, UsuarioNombre, raiz);

                var docsAct = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
                var dCarta = docsAct.FirstOrDefault(d => d.CodigoTipo == "CARTA_CD_SRI");
                var dExcel = docsAct.FirstOrDefault(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");
                if (!DocumentoExisteFisico(dCarta, raiz) || !DocumentoExisteFisico(dExcel, raiz))
                    throw new InvalidOperationException("No se pudo verificar la existencia física de la Carta CD o del Listado MD5.");

                RefrescarVista(ctx);
                MostrarMensaje("Carta CD y Listado MD5 generados, verificados y listos para descargar.", false);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnDescargarZip_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                string raiz = Server.MapPath("~/");
                var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz);
                byte[] zipBytes = RentaNaturalesDocumentosService.PrepararPaqueteDefinitivoZip(ctx, clasif, raiz);
                EnviarArchivoBytes(zipBytes, "application/zip", "Expediente SRI " + ctx.Ruc + " Orden " + ctx.OrdenId + ".zip");
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnCerrarYAvanzar_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                string raiz = Server.MapPath("~/");
                var clasif = RentaNaturalesFlujoService.ObtenerClasificacion(ctx.OrdenId, raiz);
                decimal valFinal = ParseDecimalNullable(txtValorFinalCierre.Text) ?? 0m;
                RentaNaturalesFlujoService.CerrarYFinalizarAnalisis(
                    ctx, clasif, valFinal, txtObservacionCierre.Text, UsuarioId, UsuarioNombre, raiz);
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnDevolverComercial_Click(object sender, EventArgs e)
        {
            try
            {
                var ctx = ObtenerContextoActual();
                OrdenesDevolucionesGestionService.DevolverRentaNaturalesAComercial(ctx.VentaId, txtObservacionCierre.Text, UsuarioId);
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private string RenderizarMatrizHtml(MatrizAnalisisRentaDto matriz)
        {
            if (matriz.Periodos.Count == 0)
                return "<p style='color:#64748b;'>No hay ejercicios fiscales configurados.</p>";

            var sb = new StringBuilder();
            sb.Append("<div class='h4-table-wrap'><table class='h4-table'><thead><tr><th>Casillero</th><th>Descripción</th>");
            foreach (int a in matriz.Periodos)
                sb.AppendFormat("<th class='ref-num'>{0} Declarado</th><th class='ref-num'>{0} Ajustado</th>", a);
            sb.Append("</tr></thead><tbody>");

            foreach (var f in matriz.Filas)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td>",
                    Server.HtmlEncode(f.Casillero), Server.HtmlEncode(f.Descripcion));
                foreach (int a in matriz.Periodos)
                {
                    f.PorAnio.TryGetValue(a, out var c);
                    string decTxt = c != null && c.ValorDeclarado.HasValue ? c.ValorDeclarado.Value.ToString("N2", CultureInfo.InvariantCulture) : "—";
                    string ajTxt = c != null && c.ValorAjustado.HasValue ? c.ValorAjustado.Value.ToString("N2", CultureInfo.InvariantCulture) : decTxt;
                    sb.AppendFormat("<td class='ref-num'>{0}</td><td class='ref-num'><strong>{1}</strong></td>", decTxt, ajTxt);
                }
                sb.Append("</tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string RenderizarTablaDocs(int ventaId, List<int> periodos, List<DocContableRentaDto> docs, IReadOnlyList<TipoDocNaturalRentaDef> defs, bool obligado)
        {
            var sb = new StringBuilder();
            sb.Append("<div class='h4-table-wrap'><table class='h4-table'><thead><tr><th>Documento</th><th>Ejercicio</th><th>Req.</th><th>Estado</th><th>Archivo</th></tr></thead><tbody>");
            foreach (var def in defs)
            {
                var anios = def.PorEjercicio ? periodos : new List<int> { 0 };
                foreach (int a in anios)
                {
                    var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a);
                    string est = d != null ? d.EstadoRevision : "PENDIENTE";
                    string badge = est == "VALIDADO" ? "b-ok" : (est == "OBSERVADO" ? "b-err" : (est == "NO_APLICA" ? "b-info" : "b-warn"));
                    string link = (d != null && !string.IsNullOrEmpty(d.RutaArchivo))
                        ? "<a href='AnalisisRentaNaturalesFlujo.aspx?venta=" + ventaId + "&descargarDocId=" + d.Id + "'>" + Server.HtmlEncode(d.NombreArchivo) + "</a>"
                        : "—";
                    sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td><span class='rnf-badge {3}'>{4}</span></td><td>{5}</td></tr>",
                        Server.HtmlEncode(def.Nombre),
                        a > 0 ? a.ToString(CultureInfo.InvariantCulture) : "General",
                        def.EsObligatorio(obligado) ? "Obligatorio" : "Opcional",
                        badge, Server.HtmlEncode(est), link);
                }
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string RenderizarRetencionesHtml(List<EstadoRetencionesEjercicioDto> estados)
        {
            var sb = new StringBuilder();
            sb.Append("<div class='h4-table-wrap'><table class='h4-table'><thead><tr><th>Ejercicio</th><th class='ref-num'>Comprobantes</th><th class='ref-num'>Base Imponible</th><th class='ref-num'>Valor Retenido</th><th>Estado</th></tr></thead><tbody>");
            foreach (var e in estados)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>{1}</td><td class='ref-num'>$ {2:N2}</td><td class='ref-num'>$ {3:N2}</td><td>{4}</td></tr>",
                    e.AnioFiscal, e.CantidadComprobantes, e.TotalBaseImponible, e.TotalRetenciones, Server.HtmlEncode(e.EstadoVisual));
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string RenderizarResumenTributarioHtml(List<ValidacionNaturalPeriodoDto> vals)
        {
            var sb = new StringBuilder();
            sb.Append("<div class='h4-table-wrap'><table class='h4-table'><thead><tr><th>Ejercicio</th><th class='ref-num'>IR Causado Neto</th><th class='ref-num'>Ret. 845/846</th><th class='ref-num'>Sustentado</th><th class='ref-num'>Saldo Reclamable</th><th>Clasificación</th><th>Alertas</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                string badge = v.ValorPotencialReclamable > 0m ? "b-ok" : "b-warn";
                string alertas = v.Alertas.Count > 0 ? Server.HtmlEncode(string.Join(" | ", v.Alertas)) : "Sin observaciones";
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>$ {1:N2}</td><td class='ref-num'>$ {2:N2}</td><td class='ref-num'>$ {3:N2}</td><td class='ref-num'><strong>$ {4:N2}</strong></td><td><span class='rnf-badge {5}'>{6}</span></td><td style='font-size:11.5px;'>{7}</td></tr>",
                    v.AnioFiscal, v.ImpuestoCausadoNeto, v.RetencionesDeclaradas, v.TotalCreditosSustentados,
                    v.ValorPotencialReclamable, badge, Server.HtmlEncode(v.TipoSaldoResultado), alertas);
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private string RenderizarIntegridadHtml(int ventaId, ControlIntegridadResumenDto ctrl)
        {
            var sb = new StringBuilder();
            sb.AppendFormat("<p style='font-size:12.5px; margin:6px 0;'><strong>Obligatorios:</strong> {0}/{1} · <strong>Con hash MD5:</strong> {2} · <strong>Observados:</strong> {3} · <strong>Integridad:</strong> {4}</p>",
                ctrl.ObligatoriosCompletos, ctrl.ObligatoriosTotal, ctrl.ConHashCalculado, ctrl.Observados, Server.HtmlEncode(ctrl.MensajeConsistencia));
            sb.Append("<div class='h4-table-wrap'><table class='h4-table'><thead><tr><th>Documento</th><th>Ejercicio</th><th>Archivo SRI</th><th>MD5</th><th>Estado</th><th>Descarga</th></tr></thead><tbody>");
            foreach (var it in ctrl.Items)
            {
                string link = "—";
                if (it.DocumentoContableId > 0 && !string.IsNullOrEmpty(it.RutaArchivo))
                {
                    link = "<a href='" + ResolveUrl("~/GestionTributaria/AnalisisRentaNaturalesFlujo.aspx?venta=" + ventaId + "&descargarDocId=" + it.DocumentoContableId) + "' target='_blank' style='color:#0284c7;font-weight:700;'>Descargar</a>";
                }
                else if (!string.IsNullOrEmpty(it.Md5Calculado))
                {
                    link = "<span style='color:#166534;font-size:11px;font-weight:600;'>En paquete ZIP</span>";
                }
                sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td style='font-family:monospace;font-size:11px;'>{3}</td><td>{4}</td><td>{5}</td></tr>",
                    Server.HtmlEncode(it.NombreDocumento),
                    it.AnioFiscal > 0 ? it.AnioFiscal.ToString(CultureInfo.InvariantCulture) : "General",
                    Server.HtmlEncode(it.NombreArchivoSri ?? "—"),
                    Server.HtmlEncode(it.Md5Calculado ?? "—"),
                    Server.HtmlEncode(it.EstadoIntegridad),
                    link);
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private static decimal? ParseDecimalNullable(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim().Replace("$", "").Replace(" ", "");
            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal d))
                return decimal.Round(d, 2);
            if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.GetCultureInfo("es-EC"), out d))
                return decimal.Round(d, 2);
            return null;
        }

        private void MostrarMensaje(string msg, bool esError)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = "rnf-alert " + (esError ? "rnf-alert-err" : "rnf-alert-ok");
            litMensaje.Text = Server.HtmlEncode(msg);

            string icon = esError ? "error" : "success";
            string title = esError ? "Validación" : "Proceso actualizado";
            string safe = HttpUtility.JavaScriptStringEncode(msg);
            ScriptManager.RegisterStartupScript(this, GetType(), "rnfSwal",
                "if(window.Swal){Swal.fire({icon:'" + icon + "',title:'" + title + "',text:'" + safe + "'});}", true);
        }

        private void EnviarArchivoBytes(byte[] bytes, string contentType, string fileName)
        {
            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.ContentType = contentType;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (fileName ?? "archivo").Replace("\"", "") + "\"");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }

        private void TransmitirArchivo(string fisica, string fileName)
        {
            string ext = (Path.GetExtension(fileName) ?? "").ToLowerInvariant();
            string ct = ext == ".pdf" ? "application/pdf"
                : (ext == ".docx" ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                : (ext == ".xlsx" ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "application/octet-stream"));
            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.ContentType = ct;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (fileName ?? "archivo").Replace("\"", "") + "\"");
            Response.TransmitFile(fisica);
            Response.Flush();
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
