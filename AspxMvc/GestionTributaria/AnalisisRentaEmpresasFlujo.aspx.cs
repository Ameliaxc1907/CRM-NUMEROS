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
    public partial class AnalisisRentaEmpresasFlujo : Page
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
                if (btnCargarF101 != null) sm.RegisterPostBackControl(btnCargarF101);
                if (btnSubirDocContable != null) sm.RegisterPostBackControl(btnSubirDocContable);
                if (btnSubirDocTab3 != null) sm.RegisterPostBackControl(btnSubirDocTab3);
                if (btnSubirEscritoFirmado != null) sm.RegisterPostBackControl(btnSubirEscritoFirmado);
                if (btnPrepararPaqueteSri != null) sm.RegisterPostBackControl(btnPrepararPaqueteSri);
                if (btnValidarRecibirCertFirmado != null) sm.RegisterPostBackControl(btnValidarRecibirCertFirmado);
            }

            if (!IsPostBack)
            {
                if (!int.TryParse(Request.QueryString["venta"] ?? Request.QueryString["ventaId"], out int ventaId) || ventaId <= 0)
                {
                    MostrarMensaje("No se especificó una venta válida para el análisis de Renta Empresas.", true);
                    pnlContenido.Visible = false;
                    return;
                }
                hfVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
                if (Request.QueryString["tab"] == "21")
                    hfTabActiva.Value = "21";
                CargarInicial(ventaId);
            }
        }

        private void CargarInicial(int ventaId)
        {
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(ventaId, UsuarioId);
                hfOrdenId.Value = ctx.OrdenId.ToString(CultureInfo.InvariantCulture);

                if (string.Equals(Request.QueryString["descargarWord"], "1", StringComparison.Ordinal))
                {
                    var inf = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
                    if (inf == null || inf.Contenido == null) throw new InvalidOperationException("Genere primero el Informe de Diagnóstico Word.");
                    Response.Clear(); Response.ClearHeaders(); Response.ClearContent();
                    Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (inf.NombreArchivo ?? "Informe_Diagnostico.docx").Replace("\"", "") + "\"");
                    Response.BinaryWrite(inf.Contenido); Response.Flush(); Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                if (Request.QueryString["descargarRetenciones"] == "orden")
                {
                    string raiz = Server.MapPath("~/");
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

                    var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                        AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
                    var fila857 = matriz.Filas.FirstOrDefault(f => f.Casillero == "857");
                    var declaraciones = retenciones.Keys.ToDictionary(anio => anio, anio =>
                        fila857 != null && fila857.PorAnio.TryGetValue(anio, out var celda) ? celda.ValorDeclarado : null);

                    byte[] bytes = RentaDocumentosGeneracionService.GenerarDetalleRetencionesOrdenExcelBytes(
                        ctx.RazonSocial, ctx.Ruc, retenciones, declaraciones, raiz);
                    Response.Clear(); Response.ClearHeaders(); Response.ClearContent();
                    Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                    Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                    Response.AddHeader("Content-Disposition", "attachment; filename=\"Detalle_Retenciones_Renta_Orden_" + ctx.OrdenId.ToString(CultureInfo.InvariantCulture) + ".xlsx\"");
                    Response.BinaryWrite(bytes);
                    Response.Flush();
                    Response.SuppressContent = true;
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                string descGen = Request.QueryString["descargarGen"];
                if (!string.IsNullOrEmpty(descGen))
                {
                    int anioGen = int.TryParse(Request.QueryString["anio"], out int ag) ? ag : 0;
                    string codGen = descGen == "CERT"
                        ? "CERTIFICADO_DOC"
                        : (descGen == "CERT_FIRMADO"
                            ? CertificadoFirmadoRentaService.CodigoTipoFirmado
                            : (descGen == "RET" ? "COMPROBANTES_RETENCION" : string.Empty));
                    if (!string.IsNullOrEmpty(codGen))
                    {
                        var docGen = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                            .FirstOrDefault(d => d.CodigoTipo == codGen && d.AnioFiscal == anioGen && !string.IsNullOrEmpty(d.RutaArchivo));
                        if (docGen == null) throw new InvalidOperationException("El documento solicitado aún no ha sido generado.");
                        string fisica = Cliente360DocumentosService.ResolverRuta(docGen.RutaArchivo, Server.MapPath("~/"));
                        if (!File.Exists(fisica)) throw new InvalidOperationException("No se encontró el archivo físico del documento.");
                        string ext = (Path.GetExtension(docGen.NombreArchivo) ?? "").ToLowerInvariant();
                        Response.Clear(); Response.ClearHeaders(); Response.ClearContent();
                        Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                        Response.ContentType = ext == ".docx"
                            ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                            : (ext == ".pdf" ? "application/pdf" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
                        Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (docGen.NombreArchivo ?? "documento").Replace("\"", "") + "\"");
                        Response.TransmitFile(fisica); Response.Flush(); Context.ApplicationInstance.CompleteRequest();
                        return;
                    }
                }

                string descDocIdStr = Request.QueryString["descargarDocId"];
                if (!string.IsNullOrEmpty(descDocIdStr) && int.TryParse(descDocIdStr, out int descDocId) && descDocId > 0)
                {
                    var docExp = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                        .FirstOrDefault(d => d.Id == descDocId && !string.IsNullOrEmpty(d.RutaArchivo));
                    if (docExp == null) throw new InvalidOperationException("El documento solicitado no existe en el expediente.");
                    string fisicaExp = Cliente360DocumentosService.ResolverRuta(docExp.RutaArchivo, Server.MapPath("~/"));
                    if (!File.Exists(fisicaExp)) throw new InvalidOperationException("No se encontró el archivo físico del documento.");
                    string extExp = (Path.GetExtension(docExp.NombreArchivo) ?? "").ToLowerInvariant();
                    Response.Clear(); Response.ClearHeaders(); Response.ClearContent();
                    Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                    Response.ContentType = extExp == ".pdf" ? "application/pdf"
                        : (extExp == ".docx" ? "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
                        : (extExp == ".xls" ? "application/vnd.ms-excel"
                        : (extExp == ".png" ? "image/png"
                        : (extExp == ".jpg" || extExp == ".jpeg" ? "image/jpeg" : "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"))));
                    Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (docExp.NombreArchivo ?? "documento").Replace("\"", "") + "\"");
                    Response.TransmitFile(fisicaExp); Response.Flush(); Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                litContribuyente.Text = string.IsNullOrWhiteSpace(ctx.RazonSocial) ? "N/D" : ctx.RazonSocial;
                litRuc.Text = string.IsNullOrWhiteSpace(ctx.Ruc) ? "N/D" : ctx.Ruc;
                litOrdenProceso.Text = string.Format(CultureInfo.InvariantCulture, "Venta #{0} · Orden #{1} · {2}", ctx.VentaId, ctx.OrdenId, string.IsNullOrEmpty(ctx.Proceso) ? "S/N" : ctx.Proceso);
                litEjercicios.Text = ctx.Periodos.Count > 0 ? string.Join(", ", ctx.Periodos) : "Sin definir";
                litAnalista.Text = string.IsNullOrWhiteSpace(ctx.AnalistaNombre) ? UsuarioNombre : ctx.AnalistaNombre;
                litEstadoServicio.Text = ctx.Etapa + " · RECLAMO DE RENTA EMPRESAS (68)";
                hlVerHistorial.NavigateUrl = ResolveUrl("~/GestionTributaria/HistorialDevueltas.aspx?venta=" + ctx.VentaId);

                PoblarCombos(ctx);
                RefrescarHojas(ctx);
            }
            catch (Exception ex)
            {
                pnlContenido.Visible = false;
                MostrarMensaje(ex.Message, true);
            }
        }

        private void PoblarCombos(ContextoOrdenRentaFlujoDto ctx)
        {
            ddlAnioF101.Items.Clear();
            ddlAnioDocContable.Items.Clear();
            ddlAnioDocTab3.Items.Clear();
            ddlRevAnioDoc.Items.Clear();
            ddlAnioEscrito.Items.Clear();
            ddlAnioDocContable.Items.Add(new ListItem("General / Transversal", "0"));
            ddlRevAnioDoc.Items.Add(new ListItem("General / Transversal", "0"));
            ddlAnioDocTab3.Items.Add(new ListItem("General / Transversal", "0"));
            foreach (int a in ctx.Periodos)
            {
                string s = a.ToString(CultureInfo.InvariantCulture);
                ddlAnioF101.Items.Add(new ListItem(s, s));
                ddlAnioDocTab3.Items.Add(new ListItem(s, s));
                ddlAnioEscrito.Items.Add(new ListItem(s, s));
            }
            var datosExp = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
            if (string.IsNullOrWhiteSpace(txtCedulaRepEscrito.Text)) txtCedulaRepEscrito.Text = datosExp.CedulaRepresentante;
            if (string.IsNullOrWhiteSpace(txtCorreoEscrito.Text)) txtCorreoEscrito.Text = datosExp.Correo;
            if (string.IsNullOrWhiteSpace(txtDomicilioNotifEscrito.Text)) txtDomicilioNotifEscrito.Text = string.IsNullOrWhiteSpace(datosExp.Direccion) ? datosExp.Ciudad : datosExp.Direccion;

            ddlTipoDocContable.Items.Clear();
            ddlRevTipoDoc.Items.Clear();
            foreach (var d in RentaEmpresasFlujoService.CatalogoLegalAdministrativo)
            {
                string lbl = "[" + d.Categoria + "] " + d.Nombre;
                ddlRevTipoDoc.Items.Add(new ListItem(lbl, d.Codigo));
                if (d.Codigo != "CERTIFICADO_DOC" && d.Codigo != "CERTIFICADO_DOC_FIRMADO")
                    ddlTipoDocContable.Items.Add(new ListItem(lbl, d.Codigo));
            }

            ddlTipoDocTab3.Items.Clear();
            foreach (var d in RentaEmpresasFlujoService.CatalogoContableTributario)
            {
                string lbl = "[" + d.Categoria + "] " + d.Nombre;
                ddlTipoDocTab3.Items.Add(new ListItem(lbl, d.Codigo));
            }
        }

        private void RefrescarHojas(ContextoOrdenRentaFlujoDto ctx)
        {
            var inv = CultureInfo.InvariantCulture;
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, 68);
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var regs = RentaEmpresasFlujoService.ListarRegistrosContables(ctx.OrdenId);
            var vals = RentaEmpresasFlujoService.CalcularValidacionesYResumen(matriz, docs, regs);
            var cierre = RentaEmpresasFlujoService.ObtenerCierre(ctx.OrdenId);

            if (!RentaEmpresasFlujoService.TablasExisten())
                MostrarMensaje("Pendiente ejecutar el script db/20261202_001_renta_empresas_flujo_contable.sql en SQL Server.", true);

            int f101Cargadas = matriz.DocumentosPorAnio.Count;
            int docsRequeridos = RentaEmpresasFlujoService.CatalogoDocumentos
                .Where(c => c.Categoria == "PRINCIPAL")
                .Sum(c => c.PorEjercicio ? ctx.Periodos.Count : 1);
            int docsValidados = docs.Count(d =>
                d.Categoria == "PRINCIPAL" &&
                (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado || d.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica));
            int obsPendientes = docs.Count(d => d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) + vals.Sum(v => v.Alertas.Count);

            litIndicadoresAvance.Text = string.Format(inv,
                "<div class='ref-step-pill {0}'><strong>Declaraciones:</strong> {1} / {2}</div>" +
                "<div class='ref-step-pill {3}'><strong>Documentos:</strong> {4} / {5}</div>" +
                "<div class='ref-step-pill {6}'><strong>Observaciones:</strong> {7}</div>" +
                "<div class='ref-step-pill {8}'><strong>Estado:</strong> {9}</div>",
                f101Cargadas >= ctx.Periodos.Count ? "ok" : "warn", f101Cargadas, ctx.Periodos.Count,
                docsValidados >= docsRequeridos && docsRequeridos > 0 ? "ok" : "warn", docsValidados, docsRequeridos,
                obsPendientes == 0 ? "ok" : "warn", obsPendientes == 0 ? "Sin pendientes" : obsPendientes + " pendientes",
                cierre.EsCerrado ? "ok" : "", cierre.EsCerrado ? "CERRADO" : "EN PROCESO");

            litEstadoDeclaraciones.Text = RenderEstadoDeclaraciones(matriz, ctx.Periodos);
            litTablaHoja1.Text = RenderMatrizOriginal(matriz);
            litTablaHoja2.Text = RenderDiferencias(vals);
            litTablaHoja3.Text = string.Empty;
            var analisisPorDoc = RentaDocumentosInteligenciaService.ListarAnalisisActivosPorOrden(ctx.OrdenId);
            litKpisHoja4.Text = RenderKpisHoja4(docs, ctx.Periodos, analisisPorDoc);
            litTablaDocsContables.Text = RenderDocsContables(docs, ctx.Periodos, ctx.OrdenId, ctx.VentaId, matriz, analisisPorDoc);
            litMatrizConciliacionDocs.Text = RenderMatrizConciliacion(RentaDocumentosInteligenciaService.ConstruirMatrizConciliacion(matriz, docs, regs, analisisPorDoc));
            litFuentesDocumentalesTab3.Text = RenderFuentesDocumentalesTab3(ctx, matriz, docs, analisisPorDoc);
            litCalculosOrganizadosTab3.Text = RenderCalculosOrganizadosTab3(ctx, matriz, docs, regs, analisisPorDoc, vals);
            litRegistrosContables.Text = RenderRegistros(regs);
            litTablaHoja5.Text = RenderResumenConsolidado(vals);
            litTablaHoja6.Text = RenderComparativa(vals);
            litTablaHoja7.Text = RenderCalculoReal(vals);
            litTablaHoja8.Text = RenderRecalculadaEditable(matriz);

            decimal totalCred = vals.Sum(v => v.TotalCreditosSustentados);
            decimal totalRecResumen = vals.Sum(v => v.ValorRecuperableRecomendado);
            litResumenEjecutivo.Text = RenderResumenEjecutivo(ctx, totalCred, obsPendientes, totalRecResumen, cierre);

            RefrescarDocumentosGenerados(ctx, docs);
            RefrescarRetencionesTab21(ctx, docs);
            RefrescarExpedienteDefinitivoTab4(ctx, docs);

            decimal totalRec = vals.Sum(v => v.ValorRecuperableRecomendado);
            if (string.IsNullOrWhiteSpace(txtValorFinalCierre.Text) && totalRec > 0m)
                txtValorFinalCierre.Text = totalRec.ToString("0.00", inv);

            ActualizarVisibilidadTabs();
        }

        private void ActualizarVisibilidadTabs()
        {
            string t = hfTabActiva.Value;
            bool esDecl = t == "1";
            bool esDocs = t == "4";
            bool esRet = t == "21";
            bool esCierre = t == "9";
            bool esAnalisis = !esDecl && !esDocs && !esRet && !esCierre;

            pnlHoja1.Visible = esDecl;
            pnlHoja4.Visible = esDocs;
            pnlHoja21.Visible = esRet;
            pnlHoja2.Visible = esAnalisis;
            pnlHoja3.Visible = false;
            pnlHoja5.Visible = esAnalisis;
            pnlHoja6.Visible = esAnalisis;
            pnlHoja7.Visible = esAnalisis;
            pnlHoja8.Visible = esAnalisis;
            pnlHoja9.Visible = esCierre;

            btnTab1.CssClass = esDecl ? "ref-tab-btn active" : "ref-tab-btn";
            btnTab4.CssClass = esDocs ? "ref-tab-btn active" : "ref-tab-btn";
            btnTab21.CssClass = esRet ? "ref-tab-btn active" : "ref-tab-btn";
            btnTab5.CssClass = esAnalisis ? "ref-tab-btn active" : "ref-tab-btn";
            btnTab9.CssClass = esCierre ? "ref-tab-btn active" : "ref-tab-btn";
        }

        protected void CambiarTab_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = ((Button)sender).CommandArgument;
            if (int.TryParse(hfVentaId.Value, out int vId) && vId > 0)
                RefrescarHojas(RentaEmpresasFlujoService.CargarContextoOrden(vId, UsuarioId));
        }

        protected void btnCargarF101_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "1";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fuF101 == null || !fuF101.HasFile) throw new InvalidOperationException("Seleccione un PDF de Formulario 101.");
                int anio = int.Parse(ddlAnioF101.SelectedValue, CultureInfo.InvariantCulture);
                byte[] bytes;
                using (var ms = new MemoryStream()) { fuF101.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                var extRes = RentaDeclaracionPdfExtractorService.ProcesarPdf(bytes, fuF101.FileName, ctx.Ruc, anio, Server.MapPath("~/App_Data/tessdata"), TipoContribuyenteRenta.Sociedad);
                if (!extRes.EsValido) throw new InvalidOperationException(string.Join(" ", extRes.Errores));

                AnalisisDocumentalRentaService.GuardarDeclaracionYCasilleros(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, 68, anio, extRes, UsuarioId, UsuarioNombre, true);

                MostrarMensaje("Declaración F101 " + anio + " procesada (" + extRes.OrigenLectura + ").", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirDocContable_Click(object sender, EventArgs e)
        {
            SubirDocumentoContableCompartido("4", RentaEmpresasFlujoService.AmbitoLegalAdmin, ddlTipoDocContable, ddlAnioDocContable, fuDocContable, txtMontoDocContable, txtObsDocContable);
        }

        protected void btnSubirDocTab3_Click(object sender, EventArgs e)
        {
            SubirDocumentoContableCompartido("5", RentaEmpresasFlujoService.AmbitoContableTributario, ddlTipoDocTab3, ddlAnioDocTab3, fuDocTab3, txtMontoDocTab3, txtObsDocTab3);
        }

        private void SubirDocumentoContableCompartido(string tabActiva, string ambitoEsperado, DropDownList ddlTipo, DropDownList ddlAnio, FileUpload fu, TextBox txtMonto, TextBox txtObs)
        {
            hfTabActiva.Value = tabActiva;
            try
            {
                RentaEmpresasFlujoService.ExigirAmbitoDocumento(ddlTipo.SelectedValue, ambitoEsperado);
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fu == null || !fu.HasFile) throw new InvalidOperationException("Seleccione un archivo contable.");
                int anio = int.Parse(ddlAnio.SelectedValue, CultureInfo.InvariantCulture);
                decimal? monto = RentaEmpresasFlujoService.RequiereMontoSustentado(ddlTipo.SelectedValue)
                    && decimal.TryParse((txtMonto.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal mVal)
                    ? (decimal?)decimal.Round(mVal, 2)
                    : null;
                byte[] bytes;
                using (var ms = new MemoryStream()) { fu.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                RentaEmpresasFlujoService.GuardarDocumentoContable(
                    ctx.OrdenId, ctx.VentaId, anio, ddlTipo.SelectedValue, fu.FileName,
                    bytes, monto, txtObs.Text, UsuarioId, UsuarioNombre, Server.MapPath("~/"));

                txtObs.Text = string.Empty;
                txtMonto.Text = string.Empty;
                MostrarMensaje("Documento cargado y procesado en el expediente único (visible en Pestaña 2 y Pestaña 3).", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnActualizarEstadoDoc_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                int anio = int.Parse(ddlRevAnioDoc.SelectedValue, CultureInfo.InvariantCulture);
                decimal? monto = RentaEmpresasFlujoService.RequiereMontoSustentado(ddlRevTipoDoc.SelectedValue)
                    && decimal.TryParse((txtRevMonto.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal mVal)
                    ? (decimal?)decimal.Round(mVal, 2)
                    : null;

                RentaEmpresasFlujoService.ActualizarRevisionDocumento(
                    ctx.OrdenId, ctx.VentaId, anio, ddlRevTipoDoc.SelectedValue, ddlRevEstado.SelectedValue,
                    txtRevJustificacion.Text, txtRevJustificacion.Text, monto, UsuarioId, UsuarioNombre);

                MostrarMensaje("Estado de revisión documental actualizado.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private void RefrescarDocumentosGenerados(ContextoOrdenRentaFlujoDto ctx, List<DocContableRentaDto> docs)
        {
            var datosCert = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(ctx.ClienteId);
            string badgeDatos = datosCert.TieneDatosCompletos
                ? "<span class='ref-badge ref-badge-ok'>Datos completos en ficha del cliente</span>"
                : "<span class='ref-badge ref-badge-err'>Datos incompletos en ficha del cliente</span>";
            string avisoFaltantes = datosCert.TieneDatosCompletos
                ? string.Empty
                : "<div style='margin-top:6px;padding:7px 9px;border-radius:6px;background:#fef2f2;border:1px solid #fecaca;color:#991b1b;font-size:11.5px;'>"
                  + "<strong>Falta completar en Clientes / Cliente 360:</strong> "
                  + Server.HtmlEncode(string.Join(", ", datosCert.DatosFaltantes)) + ".</div>";
            litResumenDatosCertificado.Text = string.Format(CultureInfo.InvariantCulture,
                "<div style='background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;font-size:12px;color:#1e293b;'>"
                + "<div style='display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px;margin-bottom:6px;'>"
                + "<strong>{0}</strong>{1}</div>"
                + "<div><strong>RUC:</strong> {2} &nbsp;·&nbsp; <strong>Ciudad:</strong> {3}</div>"
                + "<div><strong>{4}:</strong> {5}</div>"
                + "{6}</div>",
                Server.HtmlEncode(string.IsNullOrWhiteSpace(datosCert.RazonSocial) ? ctx.RazonSocial : datosCert.RazonSocial),
                badgeDatos,
                Server.HtmlEncode(string.IsNullOrWhiteSpace(datosCert.Ruc) ? ctx.Ruc : datosCert.Ruc),
                string.IsNullOrWhiteSpace(datosCert.Ciudad) ? "<span style='color:#b91c1c;'>Pendiente en dirección</span>" : Server.HtmlEncode(datosCert.Ciudad),
                Server.HtmlEncode(string.IsNullOrWhiteSpace(datosCert.CargoRepresentante) ? "Representante Legal" : datosCert.CargoRepresentante),
                string.IsNullOrWhiteSpace(datosCert.NombreRepresentante) ? "<span style='color:#b91c1c;'>Pendiente en ficha del cliente</span>" : Server.HtmlEncode(datosCert.NombreRepresentante),
                avisoFaltantes);

            var cert = docs.FirstOrDefault(d => d.CodigoTipo == "CERTIFICADO_DOC" && d.AnioFiscal == 0 && !string.IsNullOrEmpty(d.RutaArchivo));
            lblEstadoCertificado.Text = ObtenerTextoEstadoGenerado(cert);
            lblEstadoCertificado.CssClass = "ref-badge " + ObtenerBadgeCssGenerado(cert);
            hlDescargarCertificado.Visible = cert != null;
            if (cert != null)
                hlDescargarCertificado.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=CERT&v=" + cert.Version);

            RefrescarEstadoCertificadoFirmado(ctx);
        }

        private static string ObtenerTextoEstadoGenerado(DocContableRentaDto d)
        {
            if (d == null || string.IsNullOrEmpty(d.RutaArchivo)) return "Pendiente de generación";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado) return "Validado";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) return "Observado";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoEnRevision) return d.Version > 1 ? "Editado (v" + d.Version + ")" : "En revisión";
            return d.Version > 1 ? "Editado (v" + d.Version + ")" : "Generado";
        }

        private static string ObtenerBadgeCssGenerado(DocContableRentaDto d)
        {
            if (d == null || string.IsNullOrEmpty(d.RutaArchivo)) return "ref-badge-warn";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado) return "ref-badge-ok";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) return "ref-badge-err";
            return "h4-badge-load";
        }

        protected void btnGenerarCertificado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                var datos = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(ctx.ClienteId);
                RentaDocumentosGeneracionService.GenerarYGuardarCertificadoWord(ctx, datos, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje("Certificado de documentación Word generado y guardado en el expediente (Cliente 360).", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnValidarRecibirCertFirmado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fuCertFirmado == null || !fuCertFirmado.HasFile)
                    throw new InvalidOperationException("Seleccione el certificado firmado en formato PDF.");
                byte[] bytes;
                using (var ms = new MemoryStream()) { fuCertFirmado.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                var datosCliente = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(ctx.ClienteId);
                var audit = CertificadoFirmadoRentaService.RecibirYValidarCertificadoFirmado(
                    ctx, datosCliente, fuCertFirmado.FileName, bytes, UsuarioId, UsuarioNombre, Server.MapPath("~/"));

                bool esError = audit.EstadoClasificacion == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaInvalida
                    || audit.EstadoClasificacion == PdfFirmaElectronicaValidator.EstadoObservado;
                string msg = !string.IsNullOrWhiteSpace(audit.MotivoInvalidez)
                    ? "Resultado (" + audit.EstadoClasificacion + "): " + audit.MotivoInvalidez
                    : "Certificado recibido. Clasificación: " + audit.EstadoClasificacion + ".";
                MostrarMensaje(msg, esError);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnValidarManualCertFirmado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                CertificadoFirmadoRentaService.RegistrarRevisionManual(
                    ctx.OrdenId, ctx.VentaId, true, txtObsCertFirmado.Text, UsuarioId, UsuarioNombre);
                txtObsCertFirmado.Text = string.Empty;
                MostrarMensaje("Certificado firmado validado manualmente por el analista.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private void RefrescarEstadoCertificadoFirmado(ContextoOrdenRentaFlujoDto ctx)
        {
            var audit = CertificadoFirmadoRentaService.ObtenerUltimoEstado(ctx.OrdenId);
            string est = audit != null ? audit.EstadoClasificacion : PdfFirmaElectronicaValidator.EstadoPendienteRecepcion;
            lblEstadoCertFirmado.Text = est;
            if (est == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaValida || est == PdfFirmaElectronicaValidator.EstadoValidadoManualmente)
                lblEstadoCertFirmado.CssClass = "ref-badge ref-badge-ok";
            else if (est == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaInvalida || est == PdfFirmaElectronicaValidator.EstadoObservado)
                lblEstadoCertFirmado.CssClass = "ref-badge ref-badge-err";
            else if (est == PdfFirmaElectronicaValidator.EstadoFirmaManuscritaPendiente || est == PdfFirmaElectronicaValidator.EstadoRecibidoPendienteValidacion)
                lblEstadoCertFirmado.CssClass = "ref-badge h4-badge-load";
            else
                lblEstadoCertFirmado.CssClass = "ref-badge ref-badge-warn";

            bool tieneArchivo = audit != null && audit.Id > 0 && !string.IsNullOrEmpty(audit.RutaArchivo);
            pnlRevisionCertFirmado.Visible = tieneArchivo;
            hlDescargarCertFirmado.Visible = tieneArchivo;
            if (tieneArchivo)
                hlDescargarCertFirmado.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=CERT_FIRMADO&v=" + audit.Id);

            if (!tieneArchivo)
            {
                litDetalleCertFirmado.Text = string.Empty;
                return;
            }

            string fechaFirmaTxt = audit.FechaFirma.HasValue ? audit.FechaFirma.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "N/D";
            string motivoHtml = !string.IsNullOrWhiteSpace(audit.MotivoInvalidez)
                ? "<div style='color:#991b1b;background:#fef2f2;border:1px solid #fecaca;border-radius:6px;padding:6px 8px;margin-top:4px;'><strong>Detalle:</strong> " + Server.HtmlEncode(audit.MotivoInvalidez) + "</div>"
                : string.Empty;
            string revHtml = !string.IsNullOrWhiteSpace(audit.ObservacionRevision)
                ? "<div style='color:#0c4a6e;margin-top:4px;'><strong>Revisión analista:</strong> " + Server.HtmlEncode(audit.ObservacionRevision) + " (" + Server.HtmlEncode(audit.UsuarioRevisionNombre) + ")</div>"
                : string.Empty;

            litDetalleCertFirmado.Text = string.Format(CultureInfo.InvariantCulture,
                "<div style='background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;padding:8px 10px;font-size:11.5px;line-height:1.45;'>"
                + "<div><strong>Archivo:</strong> {0} &nbsp;·&nbsp; <strong>SHA-256:</strong> <code>{1}</code></div>"
                + "<div><strong>Firmas:</strong> {2} &nbsp;·&nbsp; <strong>Integridad:</strong> {3} &nbsp;·&nbsp; <strong>Confianza:</strong> {4} &nbsp;·&nbsp; <strong>Vigencia:</strong> {5} &nbsp;·&nbsp; <strong>Revocación:</strong> {6}</div>"
                + "<div><strong>Firmante:</strong> {7} &nbsp;·&nbsp; <strong>Emisor:</strong> {8} &nbsp;·&nbsp; <strong>Fecha firma:</strong> {9} &nbsp;·&nbsp; <strong>Coincide Rep. Legal:</strong> {10}</div>"
                + "{11}{12}</div>",
                Server.HtmlEncode(audit.NombreArchivo),
                Server.HtmlEncode(audit.HashSha256 != null && audit.HashSha256.Length >= 16 ? audit.HashSha256.Substring(0, 16) + "..." : audit.HashSha256),
                audit.CantidadFirmas,
                audit.IntegridadValida ? "OK" : "NO",
                audit.CadenaConfianzaValida ? "OK" : "NO",
                audit.VigenciaEnFirmaValida ? "OK" : "NO",
                Server.HtmlEncode(audit.EstadoRevocacion),
                Server.HtmlEncode(string.IsNullOrWhiteSpace(audit.FirmanteNombre) ? "N/D" : audit.FirmanteNombre),
                Server.HtmlEncode(string.IsNullOrWhiteSpace(audit.EntidadCertificadora) ? "N/D" : audit.EntidadCertificadora),
                Server.HtmlEncode(fechaFirmaTxt),
                audit.CoincideIdentidadCliente ? "Sí" : "No",
                motivoHtml,
                revHtml);
        }

        private void RefrescarRetencionesTab21(ContextoOrdenRentaFlujoDto ctx, List<DocContableRentaDto> docs)
        {
            string raiz = Server.MapPath("~/");
            var inv = CultureInfo.InvariantCulture;
            ViewState["RetencionesOrden"] = ctx.OrdenId;
            ViewState["RetencionesCliente"] = ctx.ClienteId;
            RentaRetencionesRevisionService.IntentarRecuperarTrabajosPendientesEnSegundoPlano(ctx.OrdenId, ctx.ServicioId, ctx.ClienteId, ctx.Ruc, raiz);
            bool consultaEnCurso = MostrarEstadoConsultaRetenciones(ctx.OrdenId, ctx.ClienteId);
            btnConsultarRetencionesSri.Text = consultaEnCurso ? "Consultando SRI…" : "Consultar retenciones del SRI";
            btnConsultarRetencionesSri.Enabled = !consultaEnCurso && ctx.Periodos.Count > 0;
            var items = ctx.Periodos.Select(anio =>
            {
                var st = RentaRetencionesRevisionService.ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anio, docs, raiz, ctx.ServicioId);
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
                        ? ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=RET&anio=" + anio + "&v=" + st.DocumentoExcel.Version)
                        : "#"
                };
            }).ToList();

            if (hlGenerarExcelRet21 != null)
            {
                hlGenerarExcelRet21.Enabled = !consultaEnCurso && items.Any(item => item.CantidadComprobantes > 0);
                hlGenerarExcelRet21.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta="
                    + ctx.VentaId.ToString(inv) + "&tab=21&descargarRetenciones=orden");
            }
            if (btnLimpiarRetenciones21 != null)
                btnLimpiarRetenciones21.Enabled = !consultaEnCurso && items.Any(item => item.CantidadComprobantes > 0);

            rptRetencionesTab21.DataSource = items;
            rptRetencionesTab21.DataBind();
        }

        protected void btnConsultarRetencionesSri_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                RentaRetencionesRevisionService.IniciarConsultaSri(ctx, Server.MapPath("~/"));
                RefrescarHojas(ctx);
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, true); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Inicio de consulta de retenciones SRI: {0}.", ex.GetType().Name);
                MostrarMensaje("No fue posible iniciar o actualizar la consulta de retenciones.", true);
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

                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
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

                var r = RentaRetencionesImportacionService.ImportarParaEmpresas(ctx, inputs, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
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
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnLimpiarRetenciones21_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                var res = RentaRetencionesRevisionService.LimpiarRetencionesOrden(ctx, Server.MapPath("~/"));
                if (litResumenImportacionRet21 != null) litResumenImportacionRet21.Text = string.Empty;

                string detalle = string.Format(CultureInfo.InvariantCulture,
                    "Retenciones limpiadas correctamente ({0} registro(s) SRI/CRM y {1} archivo(s) importado(s) retirado(s) de la orden). Puede volver a consultar el SRI o importar archivos.",
                    res.XmlSriEliminados, res.ArchivosImportadosEliminados);
                MostrarMensaje(detalle, false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private bool MostrarEstadoConsultaRetenciones(int ordenId, int clienteId)
        {
            bool enCurso = RentaRetencionesRevisionService.ConsultaEnCurso(clienteId);
            litEstadoConsultaRetenciones.Text = RentaRetencionesRevisionService.EstadoConsultaSri(ordenId);
            if (enCurso && string.IsNullOrEmpty(litEstadoConsultaRetenciones.Text))
                litEstadoConsultaRetenciones.Text = "Hay una consulta de retenciones en curso para este cliente.";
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

            string url = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta="
                + int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture) + "&tab=21");
            ScriptManager.RegisterStartupScript(upEstadoConsultaRetenciones, GetType(), "ActualizarRetencionesSRI",
                "window.location.replace(" + HttpUtility.JavaScriptStringEncode(url, true) + ");", true);
        }

        protected void rptRetencionesTab21_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            hfTabActiva.Value = "21";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                int anio = int.Parse(Convert.ToString(e.CommandArgument), CultureInfo.InvariantCulture);
                if (!ctx.Periodos.Contains(anio))
                    throw new InvalidOperationException("El ejercicio seleccionado no pertenece a la orden.");
                string raiz = Server.MapPath("~/");

                if (e.CommandName == "CONFIRMAR")
                {
                    if (RentaRetencionesRevisionService.ConsultaEnCurso(ctx.ClienteId))
                        throw new InvalidOperationException("Espere a que termine la consulta al SRI y actualice la vista.");
                    var conf = RentaRetencionesRevisionService.ConfirmarRetencionesEjercicio(ctx, anio, UsuarioId, UsuarioNombre, raiz);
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
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }


        protected void btnGuardarAjustesHoja8_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "8";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                var catalogo = RentaCasilleroCatalogo.ObtenerCatalogoSociedadesMatriz();
                var ajustes = new List<AjusteAnalistaInputDto>();

                foreach (var def in catalogo)
                {
                    if (!def.EsEditableAnalista) continue;
                    foreach (int anio in ctx.Periodos)
                    {
                        string kVal = "ref_val_" + anio + "_" + def.Casillero;
                        string kObs = "ref_obs_" + anio + "_" + def.Casillero;
                        if (Request.Form[kVal] == null && Request.Form[kObs] == null) continue;
                        string raw = (Request.Form[kVal] ?? "").Trim().Replace(",", "");
                        decimal? valAj = string.IsNullOrEmpty(raw) ? (decimal?)null : decimal.Parse(raw, CultureInfo.InvariantCulture);
                        ajustes.Add(new AjusteAnalistaInputDto { AnioFiscal = anio, Casillero = def.Casillero, ValorAjustado = valAj, Observacion = Request.Form[kObs] ?? "" });
                    }
                }
                AnalisisDocumentalRentaService.GuardarAjustesAnalista(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ajustes, UsuarioId, UsuarioNombre);
                MostrarMensaje("Ajustes recalculados guardados con trazabilidad.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGenerarEscritoInicial_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                var cli = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
                if (!string.IsNullOrWhiteSpace(txtCedulaRepEscrito.Text)) cli.CedulaRepresentante = txtCedulaRepEscrito.Text.Trim();
                if (!string.IsNullOrWhiteSpace(txtCorreoEscrito.Text)) cli.Correo = txtCorreoEscrito.Text.Trim();
                int anio = int.Parse(ddlAnioEscrito.SelectedValue, CultureInfo.InvariantCulture);
                decimal valFin = decimal.TryParse((txtValorFinalCierre.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) ? v : 0m;
                RentaExpedienteDefinitivoService.GenerarYGuardarEscritoInicial(
                    ctx, cli, anio, ddlTipoPagoEscrito.SelectedValue, valFin, txtDomicilioNotifEscrito.Text, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje("Escrito inicial " + anio + " generado y guardado en el expediente (pendiente de revisión jurídica/firma).", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirEscritoFirmado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fuEscritoFirmado == null || !fuEscritoFirmado.HasFile)
                    throw new InvalidOperationException("Seleccione el escrito inicial firmado (.pdf o .docx).");
                int anio = int.Parse(ddlAnioEscrito.SelectedValue, CultureInfo.InvariantCulture);
                byte[] bytes;
                using (var ms = new MemoryStream()) { fuEscritoFirmado.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                RentaEmpresasFlujoService.GuardarDocumentoContable(
                    ctx.OrdenId, ctx.VentaId, anio, "ESCRITO_INICIAL_FIRMADO", fuEscritoFirmado.FileName,
                    bytes, null, "Escrito inicial firmado cargado para ingreso SRI.", UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje("Escrito inicial firmado guardado y hash recalculado.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnGenerarCartaCd_Click(object sender, EventArgs e)
        {
            GenerarCartaYExcelMd5("Carta CD y Listado MD5 generados con hashes reales del expediente.");
        }

        protected void btnGenerarListadoMd5_Click(object sender, EventArgs e)
        {
            GenerarCartaYExcelMd5("Listado MD5 Excel sincronizado con Carta CD.");
        }

        private void GenerarCartaYExcelMd5(string msgExito)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                var cli = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
                if (!string.IsNullOrWhiteSpace(txtCedulaRepEscrito.Text)) cli.CedulaRepresentante = txtCedulaRepEscrito.Text.Trim();
                RentaExpedienteDefinitivoService.GenerarCartaCdYListadoMd5(
                    ctx, cli, ddlCanalPresentacionCd.SelectedValue, txtNumReqSriCd.Text,
                    txtMarcaMedioCd.Text, txtTipoMedioCd.Text, txtSerieMedioCd.Text,
                    UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje(msgExito, false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnPrepararPaqueteSri_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                byte[] zipBytes = RentaExpedienteDefinitivoService.PrepararPaqueteDefinitivoZip(ctx, Server.MapPath("~/"));
                string nombreZip = string.Format(CultureInfo.InvariantCulture, "Paquete_SRI_{0}_Orden{1}.zip", ctx.Ruc, ctx.OrdenId);
                Response.Clear(); Response.ClearHeaders(); Response.ClearContent();
                Response.Cache.SetCacheability(HttpCacheability.NoCache); Response.Cache.SetNoStore();
                Response.ContentType = "application/zip";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreZip + "\"");
                Response.BinaryWrite(zipBytes); Response.Flush(); Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private void RefrescarExpedienteDefinitivoTab4(ContextoOrdenRentaFlujoDto ctx, List<DocContableRentaDto> docs)
        {
            int anioEsc = int.TryParse(ddlAnioEscrito.SelectedValue, out int ae) ? ae : (ctx.Periodos.FirstOrDefault());
            var dEsc = docs.FirstOrDefault(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA" && d.AnioFiscal == anioEsc)
                ?? docs.FirstOrDefault(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA");
            lblEstadoEscritoInicial.Text = dEsc != null ? "v" + dEsc.Version + " · " + dEsc.EstadoRevision : "Pendiente";
            lblEstadoEscritoInicial.CssClass = dEsc != null ? "ref-badge h4-badge-load" : "ref-badge ref-badge-warn";
            hlDescargarEscritoInicial.Visible = dEsc != null && !string.IsNullOrEmpty(dEsc.RutaArchivo);
            if (hlDescargarEscritoInicial.Visible)
                hlDescargarEscritoInicial.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dEsc.Id);

            var dCarta = docs.FirstOrDefault(d => d.CodigoTipo == "CARTA_CD_SRI");
            lblEstadoCartaCd.Text = dCarta != null ? "v" + dCarta.Version + " · " + dCarta.EstadoRevision : "Pendiente";
            lblEstadoCartaCd.CssClass = dCarta != null ? (dCarta.EstadoRevision == "OBSERVADO" ? "ref-badge ref-badge-err" : "ref-badge ref-badge-ok") : "ref-badge ref-badge-warn";
            hlDescargarCartaCd.Visible = dCarta != null && !string.IsNullOrEmpty(dCarta.RutaArchivo);
            if (hlDescargarCartaCd.Visible)
                hlDescargarCartaCd.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dCarta.Id);

            var dExcel = docs.FirstOrDefault(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");
            lblEstadoListadoMd5.Text = dExcel != null ? "v" + dExcel.Version + " · " + dExcel.EstadoRevision : "Pendiente";
            lblEstadoListadoMd5.CssClass = dExcel != null ? (dExcel.EstadoRevision == "OBSERVADO" ? "ref-badge ref-badge-err" : "ref-badge ref-badge-ok") : "ref-badge ref-badge-warn";
            hlDescargarListadoMd5.Visible = dExcel != null && !string.IsNullOrEmpty(dExcel.RutaArchivo);
            if (hlDescargarListadoMd5.Visible)
                hlDescargarListadoMd5.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + dExcel.Id);

            var ctrl = RentaExpedienteDefinitivoService.ObtenerControlIntegridad(ctx, Server.MapPath("~/"));
            litKpisIntegridadTab4.Text = string.Format(CultureInfo.InvariantCulture,
                "<div class='h4-kpis' style='margin-bottom:10px;'>"
                + "<div class='h4-kpi {0}'><span>Obligatorios:</span><strong>{1}/{2}</strong></div>"
                + "<div class='h4-kpi h4-kpi-pend'><span>Pendientes:</span><strong>{3}</strong></div>"
                + "<div class='h4-kpi h4-kpi-ok'><span>Validados:</span><strong>{4}</strong></div>"
                + "<div class='h4-kpi h4-kpi-obs'><span>Observados:</span><strong>{5}</strong></div>"
                + "<div class='h4-kpi h4-kpi-load'><span>Con MD5:</span><strong>{6}</strong></div>"
                + "<div class='h4-kpi {7}'><span>Mod. post-MD5:</span><strong>{8}</strong></div>"
                + "</div>",
                ctrl.FaltantesObligatorios.Count == 0 ? "h4-kpi-ok" : "h4-kpi-obs", ctrl.ObligatoriosCompletos, ctrl.ObligatoriosTotal,
                ctrl.Pendientes, ctrl.Validados, ctrl.Observados, ctrl.ConHashCalculado,
                ctrl.ModificadosPostHash == 0 ? "h4-kpi-ok" : "h4-kpi-obs", ctrl.ModificadosPostHash);

            var sb = new StringBuilder("<table class='h4-table'><thead><tr><th>Documento</th><th>Tipo</th><th>Año</th><th>Recepción</th><th>Validación</th><th>Archivo definitivo SRI</th><th class='ref-num'>Tamaño</th><th>Fecha</th><th>MD5</th><th>Integridad</th></tr></thead><tbody>");
            foreach (var it in ctrl.Items)
            {
                string clsInt = it.EstadoIntegridad == "VALIDADO" ? "ref-badge-ok"
                    : (it.EstadoIntegridad == "MODIFICADO DESPUÉS DEL HASH" || it.EstadoIntegridad == "OBSERVADO" || it.EstadoIntegridad == "RECHAZADO") ? "ref-badge-err"
                    : (it.EstadoIntegridad == "PENDIENTE" ? "ref-badge-warn" : "h4-badge-load");
                sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td><td><code>{5}</code></td><td class='ref-num'>{6}</td><td>{7}</td><td><code>{8}</code></td><td><span class='ref-badge {9}'>{10}</span></td></tr>",
                    Server.HtmlEncode(it.NombreDocumento),
                    Server.HtmlEncode(it.TipoDocumental),
                    it.AnioFiscal > 0 ? it.AnioFiscal.ToString(CultureInfo.InvariantCulture) : "General",
                    Server.HtmlEncode(it.EstadoRecepcion),
                    Server.HtmlEncode(it.EstadoValidacion),
                    Server.HtmlEncode(string.IsNullOrEmpty(it.NombreArchivoSri) ? "—" : it.NombreArchivoSri),
                    it.TamanoBytes > 0 ? (it.TamanoBytes / 1024.0).ToString("N1", CultureInfo.InvariantCulture) + " KB" : "—",
                    it.FechaCarga.HasValue ? it.FechaCarga.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "—",
                    Server.HtmlEncode(string.IsNullOrEmpty(it.Md5Calculado) ? "—" : it.Md5Calculado),
                    clsInt,
                    Server.HtmlEncode(it.EstadoIntegridad));
            }
            sb.Append("</tbody></table>");
            litTablaIntegridadTab4.Text = sb.ToString();

            litEstadoPaqueteFinal.Text = string.Format(CultureInfo.InvariantCulture,
                "<span class='ref-badge {0}'>{1}</span>",
                ctrl.ListoParaPaqueteFinal ? "ref-badge-ok" : "ref-badge-warn",
                Server.HtmlEncode(ctrl.MensajeConsistencia));
        }

        protected void btnDevolverComercial_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                string obs = (txtObsCierre.Text ?? "").Trim();
                if (string.IsNullOrEmpty(obs)) throw new InvalidOperationException("Ingrese el motivo de devolución a Comercial por falta de documentos.");

                OrdenesDevolucionesGestionService.DevolverRentaEmpresasAComercial(ctx.VentaId, obs, UsuarioId);
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnCerrarYAvanzar_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (!decimal.TryParse((txtValorFinalCierre.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal valFin))
                    throw new InvalidOperationException("Ingrese un valor recuperable válido.");

                RentaEmpresasFlujoService.CerrarYFinalizarAnalisis(ctx, valFin, txtObsCierre.Text, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                Response.Redirect("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ctx.VentaId, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        private string RenderEstadoDeclaraciones(MatrizAnalisisRentaDto m, List<int> periodos)
        {
            var sb = new StringBuilder("<div class='ref-decl-chips'>");
            foreach (int a in periodos)
            {
                m.DocumentosPorAnio.TryGetValue(a, out var doc);
                bool ok = doc != null;
                string info = ok
                    ? Server.HtmlEncode(doc.NombreArchivo) + " · <span class='ref-badge ref-badge-ok'>" + Server.HtmlEncode(doc.OrigenLectura) + "</span>"
                    : "<span class='ref-badge ref-badge-warn'>Pendiente de lectura</span>";
                sb.AppendFormat("<div class='ref-decl-chip'><strong>Ejercicio {0}:</strong> {1}</div>", a, info);
            }
            return sb.Append("</div>").ToString();
        }

        private string RenderResumenEjecutivo(ContextoOrdenRentaFlujoDto ctx, decimal creditoIdentificado, int diferenciasPendientes, decimal valorRecuperable, CierreRentaEmpresasDto cierre)
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Format(inv,
                "<div class='ref-exec-grid'>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Razón Social</div><div class='ref-exec-val'>{0}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>RUC</div><div class='ref-exec-val'>{1}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Ejercicios Analizados</div><div class='ref-exec-val'>{2}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Crédito Tributario Sustentado</div><div class='ref-exec-val'>$ {3:N2}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Diferencias / Obs. Pendientes</div><div class='ref-exec-val'>{4}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Valor Recuperable Estimado</div><div class='ref-exec-val'>$ {5:N2}</div></div>"
                + "<div class='ref-exec-item'><div class='ref-exec-lbl'>Estado del Análisis</div><div class='ref-exec-val'>{6}</div></div>"
                + "</div>",
                Server.HtmlEncode(ctx.RazonSocial),
                Server.HtmlEncode(ctx.Ruc),
                Server.HtmlEncode(string.Join(", ", ctx.Periodos)),
                creditoIdentificado,
                diferenciasPendientes,
                valorRecuperable,
                cierre.EsCerrado ? "CERRADO" : "EN PROCESO");
        }

        private string RenderMatrizOriginal(MatrizAnalisisRentaDto m)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Casillero</th><th>Concepto</th>");
            foreach (int a in m.Periodos) sb.AppendFormat("<th class='ref-num'>{0}</th>", a);
            sb.Append("</tr></thead><tbody>");
            foreach (var f in m.Filas)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td>", Server.HtmlEncode(f.Casillero), Server.HtmlEncode(f.Descripcion));
                foreach (int a in m.Periodos)
                {
                    f.PorAnio.TryGetValue(a, out var c);
                    sb.AppendFormat("<td class='ref-num'>{0}</td>", (c != null && c.ValorDeclarado.HasValue) ? c.ValorDeclarado.Value.ToString("N2", CultureInfo.InvariantCulture) : "-");
                }
                sb.Append("</tr>");
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderDiferencias(List<ValidacionContablePeriodoDto> vals)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Ejercicio</th><th class='ref-num'>Dif. Retenciones</th><th class='ref-num'>Dif. Créd. Ant.</th><th class='ref-num'>Dif. Saldo Favor</th><th>Alertas Detectadas</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td>{4}</td></tr>",
                    v.AnioFiscal, v.DiferenciaRetenciones, v.DiferenciaCreditoAnt, v.DiferenciaSaldoFavor,
                    v.Alertas.Count == 0 ? "<span class='ref-badge ref-badge-ok'>Sin alertas</span>" : string.Join("<br/>", v.Alertas.Select(Server.HtmlEncode)));
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderAnalisisAutomatico(MatrizAnalisisRentaDto m, List<ValidacionContablePeriodoDto> vals)
        {
            return RenderDiferencias(vals);
        }

        private static string RenderKpisHoja4(List<DocContableRentaDto> docs, List<int> periodos, Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc)
        {
            int cargados = 0, leidos = 0, validados = 0, observados = 0, pendientes = 0;
            foreach (var def in RentaEmpresasFlujoService.CatalogoLegalAdministrativo)
            {
                var anios = def.PorEjercicio ? periodos : new List<int> { 0 };
                foreach (int a in anios)
                {
                    var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a);
                    string est = d != null ? d.EstadoRevision : RentaEmpresasFlujoService.EstadoPendiente;
                    if (est == RentaEmpresasFlujoService.EstadoValidado) validados++;
                    else if (est == RentaEmpresasFlujoService.EstadoObservado) observados++;
                    else if (est == RentaEmpresasFlujoService.EstadoPendiente) pendientes++;
                    else if (est == RentaEmpresasFlujoService.EstadoCargado || est == RentaEmpresasFlujoService.EstadoEnRevision) cargados++;

                    if (d != null && analisisPorDoc != null && analisisPorDoc.TryGetValue(d.Id, out var ana) &&
                        (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaOk || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaAdvertencias))
                        leidos++;
                }
            }
            return string.Format(CultureInfo.InvariantCulture,
                "<div class='h4-kpis'>"
                + "<div class='h4-kpi h4-kpi-load'><span>Cargados / Rev.:</span><strong>{0}</strong></div>"
                + "<div class='h4-kpi h4-kpi-load'><span>Leídos:</span><strong>{1}</strong></div>"
                + "<div class='h4-kpi h4-kpi-ok'><span>Validados:</span><strong>{2}</strong></div>"
                + "<div class='h4-kpi h4-kpi-obs'><span>Observados:</span><strong>{3}</strong></div>"
                + "<div class='h4-kpi h4-kpi-pend'><span>Pendientes:</span><strong>{4}</strong></div>"
                + "</div>", cargados, leidos, validados, observados, pendientes);
        }

        private string RenderDocsContables(List<DocContableRentaDto> docs, List<int> periodos, int ordenId, int ventaId, MatrizAnalisisRentaDto matriz, Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc)
        {
            var certFirmadoAudit = CertificadoFirmadoRentaService.ObtenerUltimoEstado(ordenId);
            var sb = new StringBuilder("<table class='h4-table'><thead><tr><th style='width:105px;'>Requisito</th><th style='min-width:210px;'>Documento</th><th style='width:75px;'>Ejercicio</th><th style='width:120px;'>Estado</th><th style='width:130px;'>Lectura</th><th style='width:140px;'>Validación</th><th style='min-width:155px;'>Archivo</th><th class='ref-num' style='width:115px;'>Monto</th><th style='min-width:150px;'>Revisión / Resp.</th><th style='width:140px;'>Acciones</th></tr></thead><tbody>");

            var grupos = new[]
            {
                new { Titulo = "A. Documentación legal y administrativa del expediente", Cls = "h4-group-row", Codigos = RentaEmpresasFlujoService.CatalogoLegalAdministrativo.Select(x => x.Codigo).ToArray(), IncluirF101 = false }
            };

            foreach (var grp in grupos)
            {
                sb.AppendFormat("<tr class='{0}'><td colspan='10'>{1}</td></tr>", grp.Cls, grp.Titulo);
                if (grp.IncluirF101 && matriz != null)
                {
                    foreach (int a in periodos)
                    {
                        bool tieneF101 = matriz.DocumentosPorAnio.TryGetValue(a, out var docF101) && docF101 != null;
                        string estF = tieneF101 ? "LEÍDO" : "NO RECIBIDO";
                        string clsF = tieneF101 ? "ref-badge-ok" : "ref-badge-warn";
                        sb.AppendFormat("<tr><td><span class='h4-cat-pill'>OBLIGATORIO</span></td><td class='h4-doc-title'>Declaración F101 / F1021 (SRI)</td><td>{0}</td><td><span class='ref-badge {1}'>{2}</span></td><td><span class='ref-badge {1}'>{3}</span></td><td><span class='ref-badge {1}'>{4}</span></td><td>{5}</td><td class='ref-num'>—</td><td>{6}</td><td><span style='color:#64748b;font-size:11px;'>Pestaña 1</span></td></tr>",
                            a, clsF, tieneF101 ? "CARGADO" : "PENDIENTE", estF, tieneF101 ? "Leído SRI" : "Pendiente",
                            tieneF101 ? Server.HtmlEncode(docF101.NombreArchivo) : "<span style='color:#94a3b8;'>—</span>",
                            tieneF101 ? docF101.FechaCarga.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "—");
                    }
                }

                foreach (string cod in grp.Codigos)
                {
                    var def = RentaEmpresasFlujoService.CatalogoDocumentos.FirstOrDefault(x => x.Codigo == cod);
                    if (def == null) continue;
                    var anios = def.PorEjercicio ? periodos : new List<int> { 0 };
                    foreach (int a in anios)
                    {
                        var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a);
                        string est = d != null ? d.EstadoRevision : RentaEmpresasFlujoService.EstadoPendiente;
                        string clsBadge = est == "VALIDADO" ? "ref-badge-ok"
                            : est == "NO_APLICA" ? "h4-badge-na"
                            : est == "OBSERVADO" ? "ref-badge-err"
                            : est == "CARGADO" ? "h4-badge-load"
                            : est == "EN_REVISION" ? "h4-badge-rev"
                            : "ref-badge-warn";
                        string estLabel = est == "EN_REVISION" ? "EN REVISIÓN" : (est == "NO_APLICA" ? "NO APLICA" : (est == "PENDIENTE" ? "NO RECIBIDO" : est));
                        if (def.Codigo == CertificadoFirmadoRentaService.CodigoTipoFirmado && d != null &&
                            certFirmadoAudit != null && certFirmadoAudit.Id > 0 &&
                            certFirmadoAudit.EstadoClasificacion != PdfFirmaElectronicaValidator.EstadoPendienteRecepcion)
                        {
                            string estClasif = certFirmadoAudit.EstadoClasificacion;
                            estLabel = estClasif;
                            clsBadge = (estClasif == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaValida || estClasif == PdfFirmaElectronicaValidator.EstadoValidadoManualmente)
                                ? "ref-badge-ok"
                                : (estClasif == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaInvalida || estClasif == PdfFirmaElectronicaValidator.EstadoObservado)
                                    ? "ref-badge-err"
                                    : estClasif == PdfFirmaElectronicaValidator.EstadoFirmaManuscritaPendiente
                                        ? "h4-badge-rev"
                                        : "ref-badge-warn";
                        }

                        AnalisisDocInteligenteDto ana = d != null && analisisPorDoc != null && analisisPorDoc.TryGetValue(d.Id, out var aDto) ? aDto : null;
                        string lecTxt = d == null ? "No recibido" : (ana != null ? ana.EstadoLectura : "Sin análisis");
                        string lecCls = d == null ? "ref-badge-warn"
                            : (ana != null && ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaOk ? "ref-badge-ok"
                            : (ana != null && (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaVacio || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaCorrupto || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaNoLegible) ? "ref-badge-err" : "h4-badge-load"));

                        bool tieneResolucionAnalista = d != null && (
                            d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado ||
                            d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado ||
                            d.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica ||
                            estLabel == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaValida ||
                            estLabel == PdfFirmaElectronicaValidator.EstadoValidadoManualmente ||
                            estLabel == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaInvalida ||
                            estLabel == PdfFirmaElectronicaValidator.EstadoObservado);
                        string valTxt = d == null ? "Pendiente de validación" : (tieneResolucionAnalista ? estLabel : (ana != null ? ana.EstadoValidacion : estLabel));
                        string valCls = d == null ? "ref-badge-warn"
                            : (tieneResolucionAnalista
                                ? clsBadge
                                : (ana != null && ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValOk ? "ref-badge-ok"
                                : (ana != null && (ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroContribuyente || ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroEjercicio || ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValSinDatos) ? "ref-badge-err" : "h4-badge-rev")));

                        string rowCls = est == "OBSERVADO" ? " class='h4-row-obs'" : (est == "PENDIENTE" ? " class='h4-row-pend'" : "");
                        string catCls = def.ObligatorioPorDefecto ? "h4-cat-pill" : "h4-cat-pill h4-cat-comp";
                        string reqTxt = def.ObligatorioPorDefecto ? "OBLIGATORIO" : "CONDICIONAL";
                        string revText = d != null ? (d.JustificacionNoAplica + " " + d.ObservacionesAnalista).Trim() : "";
                        string respFecha = d != null && d.FechaRevision.HasValue
                            ? d.FechaRevision.Value.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + " · " + (string.IsNullOrEmpty(d.UsuarioRevisaNombre) ? d.UsuarioCargaNombre : d.UsuarioRevisaNombre)
                            : (d != null ? d.UsuarioCargaNombre : "");

                        string acciones = "<span style='color:#94a3b8;'>—</span>";
                        if (d != null)
                        {
                            string urlDesc = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ventaId + "&descargarDocId=" + d.Id);
                            string detJson = ConstruirDetalleJsonDoc(def, a, d, ana, estLabel, lecTxt, valTxt, revText, urlDesc, true);
                            acciones = "<div style='display:flex;gap:4px;flex-wrap:wrap;'>"
                                + "<button type='button' class='ref-btn' style='padding:3px 7px;font-size:11px;' data-det='" + Server.HtmlEncode(detJson) + "' onclick='abrirDetalleDocRenta(this)'>Ver detalle</button>"
                                + (!string.IsNullOrEmpty(d.RutaArchivo) ? "<a class='ref-btn' style='padding:3px 7px;font-size:11px;' target='_blank' href='" + urlDesc + "'>Descargar</a>" : "")
                                + "</div>";
                        }

                        sb.AppendFormat("<tr{0}><td><span class='{1}'>{2}</span></td><td class='h4-doc-title'>{3}</td><td>{4}</td><td><span class='ref-badge {5}'>{6}</span></td><td><span class='ref-badge {7}'>{8}</span></td><td><span class='ref-badge {9}'>{10}</span></td><td>{11}</td><td class='ref-num'>{12}</td><td>{13}</td><td>{14}</td></tr>",
                            rowCls, catCls, reqTxt, Server.HtmlEncode(def.Nombre), a == 0 ? "General" : a.ToString(CultureInfo.InvariantCulture),
                            clsBadge, estLabel,
                            lecCls, Server.HtmlEncode(lecTxt),
                            valCls, Server.HtmlEncode(valTxt),
                            d != null && !string.IsNullOrEmpty(d.NombreArchivo) ? Server.HtmlEncode(d.NombreArchivo) + " <span style='color:#64748b;font-size:11px;'>(v" + d.Version + ")</span>" : "<span style='color:#94a3b8;'>—</span>",
                            d != null && d.MontoSustentado.HasValue ? "$ " + d.MontoSustentado.Value.ToString("N2", CultureInfo.InvariantCulture) : "<span style='color:#94a3b8;'>—</span>",
                            string.IsNullOrEmpty(revText) && string.IsNullOrEmpty(respFecha) ? "<span style='color:#94a3b8;'>—</span>" : Server.HtmlEncode((revText + " " + respFecha).Trim()),
                            acciones);
                    }
                }
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private static string ConstruirDetalleJsonDoc(
            TipoDocContableRentaDef def,
            int anio,
            DocContableRentaDto d,
            AnalisisDocInteligenteDto ana,
            string estRevisionLabel,
            string lecTxt,
            string valTxt,
            string revText,
            string urlDescarga,
            bool puedeRevisar)
        {
            string balTxt = ana != null && (ana.TotalActivos.HasValue || ana.Ingresos.HasValue)
                ? string.Format(CultureInfo.InvariantCulture, "Activos: {0} | Pasivos: {1} | Patrimonio: {2} | Ingresos: {3} | Utilidad: {4}",
                    ana.TotalActivos.HasValue ? ana.TotalActivos.Value.ToString("N2") : "—",
                    ana.TotalPasivos.HasValue ? ana.TotalPasivos.Value.ToString("N2") : "—",
                    ana.TotalPatrimonio.HasValue ? ana.TotalPatrimonio.Value.ToString("N2") : "—",
                    ana.Ingresos.HasValue ? ana.Ingresos.Value.ToString("N2") : "—",
                    ana.Utilidad.HasValue ? ana.Utilidad.Value.ToString("N2") : "—")
                : string.Empty;

            string lecHumana = "Sin lectura automática";
            if (ana != null)
            {
                if (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaOk) lecHumana = "Lectura correcta";
                else if (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaAdvertencias) lecHumana = "Lectura parcial";
                else if (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaRevisionHumana) lecHumana = "Requiere revisión humana";
                else if (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaNoLegible
                    || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaVacio
                    || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaCorrupto)
                    lecHumana = "No se pudo leer";
                else lecHumana = ana.EstadoLectura;
            }

            bool sinDatos = ana == null || (string.IsNullOrWhiteSpace(ana.RazonSocialDetectada)
                && string.IsNullOrWhiteSpace(ana.RucDetectado)
                && !ana.EjercicioDetectado.HasValue
                && string.IsNullOrWhiteSpace(ana.CuentaContable)
                && !d.MontoSustentado.HasValue
                && string.IsNullOrEmpty(balTxt));
            string sinDatosMsg = sinDatos
                ? "No se pudo extraer información estructurada automáticamente (por ejemplo, PDF escaneado sin OCR o documento sin tabla contable). La lectura automática no determina la validez documental; requiere verificación visual."
                : string.Empty;

            string integridad = ana == null
                ? (!string.IsNullOrEmpty(d.RutaArchivo) ? "Archivo recibido en expediente" : "Archivo no disponible")
                : (ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaCorrupto || ana.EstadoLectura == DocumentoLecturaUniversalService.LecturaVacio
                    ? "Archivo vacío o dañado (" + ana.EstadoLectura + ")"
                    : "Archivo íntegro y legible en formato " + (string.IsNullOrEmpty(ana.FormatoReal) ? "adjunto" : ana.FormatoReal));

            string corrCliente = ana == null ? "Pendiente de verificación visual"
                : (ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroContribuyente ? "No coincide con el RUC/Razón social del cliente"
                : (!string.IsNullOrWhiteSpace(ana.RucDetectado) || !string.IsNullOrWhiteSpace(ana.RazonSocialDetectada) ? "Coincide con el contribuyente" : "Sin datos de contribuyente extraídos (verificar manualmente)"));

            string corrTipo = ana == null ? "Según selección del analista (" + def.Nombre + ")"
                : (!string.IsNullOrWhiteSpace(ana.TipoDetectado) && string.Equals(ana.TipoDetectado, def.Codigo, StringComparison.OrdinalIgnoreCase)
                    ? "Coincide con el tipo documental esperado"
                    : (!string.IsNullOrWhiteSpace(ana.TipoDetectado) ? "Tipo detectado: " + ana.TipoDetectado + " (esperado: " + def.Codigo + ")" : "Tipo no identificado automáticamente (verificar manualmente)"));

            string corrEjercicio = anio == 0 ? "General / Transversal"
                : (ana != null && ana.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroEjercicio ? "No coincide con el ejercicio " + anio
                : (ana != null && ana.EjercicioDetectado.HasValue ? (ana.EjercicioDetectado.Value == anio ? "Coincide con ejercicio " + anio : "Detectado " + ana.EjercicioDetectado.Value + " (esperado " + anio + ")") : "Ejercicio no detectado automáticamente (verificar manualmente)"));

            string queCorregir = "Sin correcciones pendientes.";
            if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado)
                queCorregir = !string.IsNullOrWhiteSpace(revText) ? "Corregir observación del analista: " + revText : "Documento observado; cargar una versión corregida.";
            else if (ana != null && ana.Alertas != null && ana.Alertas.Count > 0 && d.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado)
                queCorregir = "Revisar alertas de lectura o validar manualmente el respaldo.";

            bool reqMonto = RentaEmpresasFlujoService.RequiereMontoSustentado(def.Codigo);
            return Newtonsoft.Json.JsonConvert.SerializeObject(new
            {
                titulo = def.Nombre + (anio > 0 ? " (" + anio + ")" : ""),
                codigoTipo = def.Codigo,
                anioFiscal = anio,
                archivo = d.NombreArchivo,
                version = d.Version,
                tipoNombre = def.Nombre,
                ejercicioTexto = anio > 0 ? anio.ToString(CultureInfo.InvariantCulture) : "General / Transversal",
                fechaCarga = d.FechaCarga.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                responsableCarga = string.IsNullOrEmpty(d.UsuarioCargaNombre) ? "—" : d.UsuarioCargaNombre,
                lecturaHumana = lecHumana,
                lecturaCodigo = lecTxt,
                sinDatosMsg = sinDatosMsg,
                razon = ana != null ? ana.RazonSocialDetectada : "",
                ruc = ana != null ? ana.RucDetectado : "",
                cuenta = ana != null ? ana.CuentaContable : "",
                ejercicioDet = ana != null && ana.EjercicioDetectado.HasValue ? ana.EjercicioDetectado.Value.ToString(CultureInfo.InvariantCulture) : "",
                reqMonto = reqMonto,
                monto = reqMonto && d.MontoSustentado.HasValue ? "$ " + d.MontoSustentado.Value.ToString("N2", CultureInfo.InvariantCulture) : "",
                balances = balTxt,
                integridad = integridad,
                corrCliente = corrCliente,
                corrTipo = corrTipo,
                corrEjercicio = corrEjercicio,
                resultadoAnalista = estRevisionLabel,
                estadoValidacionTabla = valTxt,
                alertas = ana != null ? ana.Alertas : new List<string>(),
                errores = ana != null ? ana.ErroresLectura : string.Empty,
                obs = string.IsNullOrWhiteSpace(revText) ? "Sin observaciones registradas." : revText,
                queCorregir = queCorregir,
                urlDescarga = !string.IsNullOrEmpty(d.RutaArchivo) ? urlDescarga : string.Empty,
                puedeRevisar = puedeRevisar
            });
        }

        private string RenderFuentesDocumentalesTab3(
            ContextoOrdenRentaFlujoDto ctx,
            MatrizAnalisisRentaDto matriz,
            List<DocContableRentaDto> docs,
            Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc)
        {
            var sb = new StringBuilder("<table class='h4-table'><thead><tr><th style='width:75px;'>Ejercicio</th><th style='min-width:210px;'>Documento</th><th style='width:125px;'>Lectura</th><th style='width:135px;'>Validación</th><th style='min-width:170px;'>Valores extraídos</th><th style='width:120px;'>Procesamiento</th><th style='width:140px;'>Accesos</th></tr></thead><tbody>");
            var periodosConGeneral = new List<int>(ctx.Periodos);
            periodosConGeneral.Add(0);

            foreach (int anio in periodosConGeneral)
            {
                if (anio > 0)
                {
                    var f101 = (matriz != null && matriz.DocumentosPorAnio.TryGetValue(anio, out var f0)) ? f0 : null;
                    bool tieneF101 = f101 != null;
                    sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>Declaración F101 / F1021</td><td><span class='ref-badge {1}'>{2}</span></td><td><span class='ref-badge {1}'>{3}</span></td><td>Ret. 857: $ {4}</td><td>{5}</td><td><span style='color:#64748b;font-size:11px;'>Pestaña 1</span></td></tr>",
                        anio,
                        tieneF101 ? "ref-badge-ok" : "ref-badge-warn",
                        tieneF101 ? "LEIDO_CORRECTAMENTE" : "NO RECIBIDO",
                        tieneF101 ? "Leído SRI" : "Pendiente",
                        matriz != null && matriz.ResumenPorAnio.TryGetValue(anio, out var rAnio) ? rAnio.RetencionesDeclarado.ToString("N2", CultureInfo.InvariantCulture) : "0.00",
                        tieneF101 ? f101.FechaCarga.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "—");
                }

                foreach (var def in RentaEmpresasFlujoService.CatalogoContableTributario)
                {
                    if (def.PorEjercicio && anio == 0) continue;
                    if (!def.PorEjercicio && anio != 0) continue;
                    var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == anio);

                    AnalisisDocInteligenteDto ana = d != null && analisisPorDoc != null && analisisPorDoc.TryGetValue(d.Id, out var aDto) ? aDto : null;
                    string lec = d == null ? "No recibido" : (ana != null ? ana.EstadoLectura : "Sin lectura");
                    bool tieneRes = d != null && (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado || d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado || d.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica);
                    string val = d == null ? "Pendiente de validación" : (tieneRes ? d.EstadoRevision : (ana != null ? ana.EstadoValidacion : d.EstadoRevision));
                    string clsL = d == null ? "ref-badge-warn" : (lec == DocumentoLecturaUniversalService.LecturaOk ? "ref-badge-ok" : "h4-badge-load");
                    string clsV = d == null ? "ref-badge-warn" : (val == "VALIDADO" || val == RentaDocumentosInteligenciaService.ValOk ? "ref-badge-ok" : (val == "OBSERVADO" || val.StartsWith("NO_") ? "ref-badge-err" : "h4-badge-rev"));
                    string valExtraidos = d == null ? "Falta cargar en expediente"
                        : (d.MontoSustentado.HasValue ? "$ " + d.MontoSustentado.Value.ToString("N2", CultureInfo.InvariantCulture) + (ana != null && ana.TotalRegistros > 0 ? " (" + ana.TotalRegistros + " reg.)" : "") : (ana != null && ana.TotalRegistros > 0 ? ana.TotalRegistros + " reg." : "—"));
                    string fechaProc = d != null ? d.FechaCarga.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "—";
                    string acc = "<span style='color:#94a3b8;'>Falta cargar arriba</span>";
                    if (d != null)
                    {
                        string urlDesc = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarDocId=" + d.Id);
                        string detJson = ConstruirDetalleJsonDoc(def, anio, d, ana, d.EstadoRevision, lec, val, d.ObservacionesAnalista, urlDesc, false);
                        acc = "<div style='display:flex;gap:4px;flex-wrap:wrap;'>"
                            + "<a class='ref-btn' style='padding:3px 7px;font-size:11px;' target='_blank' href='" + urlDesc + "'>Original</a>"
                            + "<button type='button' class='ref-btn' style='padding:3px 7px;font-size:11px;' data-det='" + Server.HtmlEncode(detJson) + "' onclick='abrirDetalleDocRenta(this)'>Lectura</button>"
                            + "</div>";
                    }

                    sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td><td><span class='ref-badge {2}'>{3}</span></td><td><span class='ref-badge {4}'>{5}</span></td><td>{6}</td><td>{7}</td><td>{8}</td></tr>",
                        anio == 0 ? "General" : anio.ToString(CultureInfo.InvariantCulture),
                        Server.HtmlEncode(def.Nombre),
                        clsL, Server.HtmlEncode(lec),
                        clsV, Server.HtmlEncode(val),
                        Server.HtmlEncode(valExtraidos),
                        fechaProc, acc);
                }
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderCalculosOrganizadosTab3(
            ContextoOrdenRentaFlujoDto ctx,
            MatrizAnalisisRentaDto matriz,
            List<DocContableRentaDto> docs,
            List<RegistroContableRentaDto> regs,
            Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc,
            List<ValidacionContablePeriodoDto> vals)
        {
            var sb = new StringBuilder();
            var concil = RentaDocumentosInteligenciaService.ConstruirMatrizConciliacion(matriz, docs, regs, analisisPorDoc);

            // A. Conciliación de retenciones IR
            string raizTab3 = Server.MapPath("~/");
            sb.Append("<div class='ref-sec-head'><span>A. Conciliación de retenciones IR</span></div><div class='ref-table-wrap'><table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>Ret. Declaradas (857)</th><th class='ref-num'>Ret. Extraídas (2.1)</th><th class='ref-num'>Ret. Mayor IR</th><th class='ref-num'>Ret. Comprobantes</th><th class='ref-num'>Ret. Sustentadas (Val.)</th><th class='ref-num'>Diferencia Mayor vs Comp.</th><th>Estado 2.1 / Alerta</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                var st21 = RentaRetencionesRevisionService.ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, v.AnioFiscal, docs, raizTab3, ctx.ServicioId);
                var cRow = concil.FirstOrDefault(c => c.AnioFiscal == v.AnioFiscal && c.Comparacion.Contains("Mayor IR vs. Detalle"));
                decimal diffMC = Math.Abs(v.RetencionesMayor - v.RetencionesComprobantes);
                string alerta = cRow != null && !string.IsNullOrEmpty(cRow.ComprobantesAfectados)
                    ? cRow.ComprobantesAfectados
                    : (v.RetencionesMayor == 0m || v.RetencionesComprobantes == 0m ? "Falta Mayor IR o Detalle de Comprobantes para conciliar." : (diffMC <= 0.01m ? "Conciliado" : "Revisar diferencia"));
                string tag21 = st21.ConfirmacionVigente ? "Confirmado 2.1" : (st21.RequiereActualizacion ? "Requiere actualización 2.1" : "Sin confirmar 2.1");
                sb.AppendFormat("<tr><td>{0}</td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td class='ref-num'>{4:N2}</td><td class='ref-num'>{5:N2}</td><td class='ref-num'>{6:N2}</td><td>{7} · {8}</td></tr>",
                    v.AnioFiscal, v.RetencionesDeclaradas, st21.TotalRetenciones, v.RetencionesMayor, v.RetencionesComprobantes, v.RetencionesSustentadas, diffMC, Server.HtmlEncode(tag21), Server.HtmlEncode(alerta));
            }
            sb.Append("</tbody></table></div>");

            // B. Crédito tributario de años anteriores
            sb.Append("<div class='ref-sec-head'><span>B. Crédito tributario de años anteriores</span></div><div class='ref-table-wrap'><table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>Declarado (861)</th><th class='ref-num'>Mayor Crédito Ant.</th><th class='ref-num'>Diferencia</th><th>Respaldo documental</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                var dCred = docs.FirstOrDefault(d => d.CodigoTipo == "MAYOR_CREDITO_ANT" && d.AnioFiscal == v.AnioFiscal);
                sb.AppendFormat("<tr><td>{0}</td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td>{4}</td></tr>",
                    v.AnioFiscal, v.CreditoAniosAntDeclarado, v.CreditoAniosAntSustentado, v.DiferenciaCreditoAnt,
                    dCred == null ? "Falta cargar Mayor de Crédito Tributario" : Server.HtmlEncode(dCred.NombreArchivo + " (" + dCred.EstadoRevision + ")"));
            }
            sb.Append("</tbody></table></div>");

            // C. Análisis de estados financieros
            sb.Append("<div class='ref-sec-head'><span>C. Análisis de estados financieros</span></div><div class='ref-table-wrap'><table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>Activos</th><th class='ref-num'>Pasivos</th><th class='ref-num'>Patrimonio</th><th class='ref-num'>Ingresos</th><th class='ref-num'>Costos</th><th class='ref-num'>Gastos</th><th class='ref-num'>Resultado</th><th>Observación</th></tr></thead><tbody>");
            foreach (int a in ctx.Periodos)
            {
                var dBal = docs.FirstOrDefault(d => d.CodigoTipo == "ESTADO_SITUACION" && d.AnioFiscal == a);
                var dRes = docs.FirstOrDefault(d => d.CodigoTipo == "ESTADO_RESULTADOS" && d.AnioFiscal == a);
                AnalisisDocInteligenteDto ab = dBal != null && analisisPorDoc != null && analisisPorDoc.TryGetValue(dBal.Id, out var b0) ? b0 : null;
                AnalisisDocInteligenteDto ar = dRes != null && analisisPorDoc != null && analisisPorDoc.TryGetValue(dRes.Id, out var r0) ? r0 : null;
                string obsEf = (dBal == null ? "Falta Balance General. " : "") + (dRes == null ? "Falta Estado de Resultados." : "");
                sb.AppendFormat("<tr><td>{0}</td><td class='ref-num'>{1}</td><td class='ref-num'>{2}</td><td class='ref-num'>{3}</td><td class='ref-num'>{4}</td><td class='ref-num'>{5}</td><td class='ref-num'>{6}</td><td class='ref-num'>{7}</td><td>{8}</td></tr>",
                    a,
                    ab?.TotalActivos?.ToString("N2") ?? "—", ab?.TotalPasivos?.ToString("N2") ?? "—", ab?.TotalPatrimonio?.ToString("N2") ?? "—",
                    ar?.Ingresos?.ToString("N2") ?? "—", ar?.Costos?.ToString("N2") ?? "—", ar?.Gastos?.ToString("N2") ?? "—", ar?.Utilidad?.ToString("N2") ?? "—",
                    string.IsNullOrWhiteSpace(obsEf) ? "Completo" : Server.HtmlEncode(obsEf.Trim()));
            }
            sb.Append("</tbody></table></div>");

            // D. Conciliación de compensaciones e ISD
            sb.Append("<div class='ref-sec-head'><span>D. Conciliación de compensaciones e ISD</span></div><div class='ref-table-wrap'><table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>ISD Declarado</th><th class='ref-num'>ISD Sustentado</th><th class='ref-num'>Compensaciones Sustentadas</th><th class='ref-num'>Diferencia ISD</th><th>Respaldo</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                var dAs = docs.FirstOrDefault(d => d.CodigoTipo == "ASIENTO_COMPENSACION" && d.AnioFiscal == v.AnioFiscal);
                var dIsd = docs.FirstOrDefault(d => d.CodigoTipo == "MAYOR_ISD" && d.AnioFiscal == v.AnioFiscal);
                sb.AppendFormat("<tr><td>{0}</td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td class='ref-num'>{4:N2}</td><td>{5}</td></tr>",
                    v.AnioFiscal, v.CreditoIsdDeclarado, v.CreditoIsdSustentado, v.CompensacionesSustentadas, Math.Abs(v.CreditoIsdDeclarado - v.CreditoIsdSustentado),
                    Server.HtmlEncode((dAs != null ? "Asientos: " + dAs.EstadoRevision + " " : "") + (dIsd != null ? "ISD: " + dIsd.EstadoRevision : "Sin soporte ISD")));
            }
            sb.Append("</tbody></table></div>");

            return sb.ToString();
        }

        private string RenderMatrizConciliacion(List<FilaConciliacionDocDto> filas)
        {
            if (filas == null || filas.Count == 0)
                return "<div style='padding:10px;font-size:12px;color:#64748b;'>Cargue declaraciones y documentos contables para visualizar la matriz de conciliación.</div>";

            var sb = new StringBuilder("<table class='h4-table'><thead><tr><th style='width:70px;'>Año</th><th style='min-width:200px;'>Comparación</th><th class='ref-num' style='width:110px;'>Valor 1</th><th class='ref-num' style='width:110px;'>Valor 2</th><th class='ref-num' style='width:105px;'>Diferencia</th><th style='width:120px;'>Estado</th><th style='min-width:220px;'>Explicación / Comprobantes afectados</th><th style='min-width:170px;'>Acción recomendada</th></tr></thead><tbody>");
            foreach (var f in filas)
            {
                string cls = f.Estado == "CONCILIADO" ? "ref-badge-ok" : (f.Estado == "CON_DIFERENCIA" ? "ref-badge-err" : "ref-badge-warn");
                string exp = f.PosibleExplicacion + (string.IsNullOrEmpty(f.ComprobantesAfectados) ? "" : " [" + f.ComprobantesAfectados + "]");
                sb.AppendFormat("<tr><td>{0}</td><td><strong>{1}</strong><div style='font-size:11px;color:#64748b;'>{2}</div></td><td class='ref-num'>{3}</td><td class='ref-num'>{4}</td><td class='ref-num'>{5}</td><td><span class='ref-badge {6}'>{7}</span></td><td>{8}</td><td>{9}</td></tr>",
                    f.AnioFiscal,
                    Server.HtmlEncode(f.Comparacion),
                    Server.HtmlEncode(f.DocumentosInvolucrados),
                    f.ValorDoc1.HasValue ? "$ " + f.ValorDoc1.Value.ToString("N2", CultureInfo.InvariantCulture) : "—",
                    f.ValorDoc2.HasValue ? "$ " + f.ValorDoc2.Value.ToString("N2", CultureInfo.InvariantCulture) : "—",
                    f.ValorDoc1.HasValue && f.ValorDoc2.HasValue ? "$ " + f.DiferenciaAbsoluta.ToString("N2", CultureInfo.InvariantCulture) + (f.PorcentajeDiferencia.HasValue ? " (" + f.PorcentajeDiferencia.Value.ToString("N2", CultureInfo.InvariantCulture) + "%)" : "") : "—",
                    cls,
                    Server.HtmlEncode(f.Estado),
                    Server.HtmlEncode(exp),
                    Server.HtmlEncode(f.AccionRecomendada));
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderRegistros(List<RegistroContableRentaDto> regs)
        {
            if (regs.Count == 0) return "<div style='padding:10px;font-size:12px;color:#64748b;'>No se han extraído registros contables de Excel todavía.</div>";
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Año</th><th>Tipo</th><th>Cuenta</th><th>Comprobante / Ref.</th><th>Descripción</th><th class='ref-num'>Débito</th><th class='ref-num'>Crédito</th><th class='ref-num'>Saldo</th></tr></thead><tbody>");
            foreach (var r in regs.Take(200))
            {
                sb.AppendFormat("<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td><td>{4}</td><td class='ref-num'>{5:N2}</td><td class='ref-num'>{6:N2}</td><td class='ref-num'>{7:N2}</td></tr>",
                    r.AnioFiscal, Server.HtmlEncode(r.CodigoTipo), Server.HtmlEncode(r.CuentaCodigo), Server.HtmlEncode(r.NumeroComprobante),
                    Server.HtmlEncode(r.Descripcion), r.Debito, r.Credito, r.Saldo);
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderResumenConsolidado(List<ValidacionContablePeriodoDto> vals)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>Imp. Causado</th><th class='ref-num'>Ret. Sust.</th><th class='ref-num'>Créd. Ant. Sust.</th><th class='ref-num'>ISD Sust.</th><th class='ref-num'>Compensaciones</th><th class='ref-num'>Total Créditos</th><th class='ref-num'>Saldo Favor Verif.</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td class='ref-num'>{4:N2}</td><td class='ref-num'>{5:N2}</td><td class='ref-num'>{6:N2}</td><td class='ref-num'><strong>{7:N2}</strong></td></tr>",
                    v.AnioFiscal, v.ImpuestoCausado, v.RetencionesSustentadas, v.CreditoAniosAntSustentado, v.CreditoIsdSustentado, v.CompensacionesSustentadas, v.TotalCreditosSustentados, v.SaldoFavorVerificado);
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderComparativa(List<ValidacionContablePeriodoDto> vals)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Año</th><th class='ref-num'>Ret. Declaradas</th><th class='ref-num'>Ret. Mayor</th><th class='ref-num'>Ret. Comprobantes</th><th class='ref-num'>Ret. Sustentadas</th><th class='ref-num'>Saldo Decl.</th><th class='ref-num'>Saldo Verificado</th></tr></thead><tbody>");
            foreach (var v in vals)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>{1:N2}</td><td class='ref-num'>{2:N2}</td><td class='ref-num'>{3:N2}</td><td class='ref-num'>{4:N2}</td><td class='ref-num'>{5:N2}</td><td class='ref-num'><strong>{6:N2}</strong></td></tr>",
                    v.AnioFiscal, v.RetencionesDeclaradas, v.RetencionesMayor, v.RetencionesComprobantes, v.RetencionesSustentadas, v.SaldoFavorDeclarado, v.SaldoFavorVerificado);
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderCalculoReal(List<ValidacionContablePeriodoDto> vals)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Ejercicio</th><th class='ref-num'>Saldo Favor Declarado</th><th class='ref-num'>Saldo Favor Sustentado</th><th class='ref-num'>Valor Recuperable Recomendado</th></tr></thead><tbody>");
            foreach (var v in vals)
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td class='ref-num'>$ {1:N2}</td><td class='ref-num'>$ {2:N2}</td><td class='ref-num'><strong>$ {3:N2}</strong></td></tr>", v.AnioFiscal, v.SaldoFavorDeclarado, v.SaldoFavorVerificado, v.ValorRecuperableRecomendado);
            sb.AppendFormat("<tr style='background:#f0fdf4;'><td><strong>TOTAL</strong></td><td class='ref-num'>$ {0:N2}</td><td class='ref-num'>$ {1:N2}</td><td class='ref-num'><strong>$ {2:N2}</strong></td></tr>",
                vals.Sum(x => x.SaldoFavorDeclarado), vals.Sum(x => x.SaldoFavorVerificado), vals.Sum(x => x.ValorRecuperableRecomendado));
            return sb.Append("</tbody></table>").ToString();
        }

        private string RenderRecalculadaEditable(MatrizAnalisisRentaDto m)
        {
            var sb = new StringBuilder("<table class='ref-table'><thead><tr><th>Casillero</th><th>Concepto</th>");
            foreach (int a in m.Periodos) sb.AppendFormat("<th class='ref-num'>SRI {0}</th><th class='ref-num'>Ajustado {0}</th><th>Observación {0}</th>", a);
            sb.Append("</tr></thead><tbody>");
            foreach (var f in m.Filas)
            {
                sb.AppendFormat("<tr><td><strong>{0}</strong></td><td>{1}</td>", Server.HtmlEncode(f.Casillero), Server.HtmlEncode(f.Descripcion));
                foreach (int a in m.Periodos)
                {
                    f.PorAnio.TryGetValue(a, out var c);
                    string sri = (c != null && c.ValorDeclarado.HasValue) ? c.ValorDeclarado.Value.ToString("N2", CultureInfo.InvariantCulture) : "-";
                    string aj = (c != null && c.ValorAjustado.HasValue) ? c.ValorAjustado.Value.ToString("0.00", CultureInfo.InvariantCulture) : "";
                    string obs = c != null ? (c.Observacion ?? "") : "";
                    sb.AppendFormat("<td class='ref-num'>{0}</td><td>", sri);
                    if (f.EsEditableAnalista)
                        sb.AppendFormat("<input type='text' class='ref-input' style='width:95px;text-align:right;' name='ref_val_{0}_{1}' value='{2}' />", a, f.Casillero, aj);
                    else
                        sb.Append(aj);
                    sb.AppendFormat("</td><td><input type='text' class='ref-input' style='width:160px;' name='ref_obs_{0}_{1}' value='{2}' /></td>", a, f.Casillero, Server.HtmlEncode(obs));
                }
                sb.Append("</tr>");
            }
            return sb.Append("</tbody></table>").ToString();
        }

        private void MostrarMensaje(string msg, bool error)
        {
            pnlError.Visible = error;
            pnlOk.Visible = !error;
            if (error) litError.Text = msg;
            else litOk.Text = msg;
        }
    }
}
