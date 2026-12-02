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
                if (btnSubirCertEditado != null) sm.RegisterPostBackControl(btnSubirCertEditado);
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

                string descGen = Request.QueryString["descargarGen"];
                if (!string.IsNullOrEmpty(descGen))
                {
                    int anioGen = int.TryParse(Request.QueryString["anio"], out int ag) ? ag : 0;
                    string codGen = descGen == "CERT" ? "CERTIFICADO_DOC" : (descGen == "RET" ? "COMPROBANTES_RETENCION" : string.Empty);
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

                var datosCert = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(ctx.ClienteId);
                if (txtCertCiudad != null && string.IsNullOrWhiteSpace(txtCertCiudad.Text)) txtCertCiudad.Text = datosCert.Ciudad;
                if (txtCertCargoRep != null && string.IsNullOrWhiteSpace(txtCertCargoRep.Text)) txtCertCargoRep.Text = datosCert.CargoRepresentante;
                if (txtCertRepLegal != null && string.IsNullOrWhiteSpace(txtCertRepLegal.Text)) txtCertRepLegal.Text = datosCert.NombreRepresentante;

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
            ddlRevAnioDoc.Items.Clear();
            ddlAnioDocContable.Items.Add(new ListItem("General / Transversal", "0"));
            ddlRevAnioDoc.Items.Add(new ListItem("General / Transversal", "0"));
            foreach (int a in ctx.Periodos)
            {
                string s = a.ToString(CultureInfo.InvariantCulture);
                ddlAnioF101.Items.Add(new ListItem(s, s));
                ddlAnioDocContable.Items.Add(new ListItem(s, s));
                ddlRevAnioDoc.Items.Add(new ListItem(s, s));
            }

            ddlTipoDocContable.Items.Clear();
            ddlRevTipoDoc.Items.Clear();
            foreach (var d in RentaEmpresasFlujoService.CatalogoDocumentos)
            {
                string lbl = "[" + d.Categoria + "] " + d.Nombre;
                ddlTipoDocContable.Items.Add(new ListItem(lbl, d.Codigo));
                ddlRevTipoDoc.Items.Add(new ListItem(lbl, d.Codigo));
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
            litKpisHoja4.Text = RenderKpisHoja4(docs, ctx.Periodos);
            litTablaDocsContables.Text = RenderDocsContables(docs, ctx.Periodos);
            litRegistrosContables.Text = RenderRegistros(regs);
            litTablaHoja5.Text = RenderResumenConsolidado(vals);
            litTablaHoja6.Text = RenderComparativa(vals);
            litTablaHoja7.Text = RenderCalculoReal(vals);
            litTablaHoja8.Text = RenderRecalculadaEditable(matriz);

            decimal totalCred = vals.Sum(v => v.TotalCreditosSustentados);
            decimal totalRecResumen = vals.Sum(v => v.ValorRecuperableRecomendado);
            litResumenEjecutivo.Text = RenderResumenEjecutivo(ctx, totalCred, obsPendientes, totalRecResumen, cierre);

            var infWord = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
            hlDescargarWordFlujo.Visible = infWord != null;
            if (infWord != null)
            {
                hlDescargarWordFlujo.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarWord=1&v=" + infWord.Version);
                lblEstadoWordFlujo.Text = "v" + infWord.Version + " · " + infWord.Estado;
            }
            else
            {
                lblEstadoWordFlujo.Text = "Pendiente de generar";
            }

            RefrescarDocumentosGenerados(ctx, docs);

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
            bool esCierre = t == "9";
            bool esAnalisis = !esDecl && !esDocs && !esCierre;

            pnlHoja1.Visible = esDecl;
            pnlHoja4.Visible = esDocs;
            pnlHoja2.Visible = esAnalisis;
            pnlHoja3.Visible = false;
            pnlHoja5.Visible = esAnalisis;
            pnlHoja6.Visible = esAnalisis;
            pnlHoja7.Visible = esAnalisis;
            pnlHoja8.Visible = esAnalisis;
            pnlHoja9.Visible = esCierre;

            btnTab1.CssClass = esDecl ? "ref-tab-btn active" : "ref-tab-btn";
            btnTab4.CssClass = esDocs ? "ref-tab-btn active" : "ref-tab-btn";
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
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fuDocContable == null || !fuDocContable.HasFile) throw new InvalidOperationException("Seleccione un archivo contable.");
                int anio = int.Parse(ddlAnioDocContable.SelectedValue, CultureInfo.InvariantCulture);
                decimal? monto = decimal.TryParse((txtMontoDocContable.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal mVal) ? (decimal?)decimal.Round(mVal, 2) : null;
                byte[] bytes;
                using (var ms = new MemoryStream()) { fuDocContable.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                RentaEmpresasFlujoService.GuardarDocumentoContable(
                    ctx.OrdenId, ctx.VentaId, anio, ddlTipoDocContable.SelectedValue, fuDocContable.FileName,
                    bytes, monto, txtObsDocContable.Text, UsuarioId, UsuarioNombre, Server.MapPath("~/"));

                MostrarMensaje("Documento contable cargado en estado CARGADO (pendiente de revisión del analista).", false);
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
                decimal? monto = decimal.TryParse((txtRevMonto.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal mVal) ? (decimal?)decimal.Round(mVal, 2) : null;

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
            var cert = docs.FirstOrDefault(d => d.CodigoTipo == "CERTIFICADO_DOC" && d.AnioFiscal == 0 && !string.IsNullOrEmpty(d.RutaArchivo));
            lblEstadoCertificado.Text = ObtenerTextoEstadoGenerado(cert);
            lblEstadoCertificado.CssClass = "ref-badge " + ObtenerBadgeCssGenerado(cert);
            hlDescargarCertificado.Visible = cert != null;
            if (cert != null)
                hlDescargarCertificado.NavigateUrl = ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=CERT&v=" + cert.Version);

            string raiz = Server.MapPath("~/");
            var itemsRet = ctx.Periodos.Select(anio =>
            {
                var docRet = docs.FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anio && !string.IsNullOrEmpty(d.RutaArchivo));
                int cnt = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(ctx.ClienteId, ctx.Ruc, anio, raiz).Count;
                return new
                {
                    Anio = anio,
                    RetencionesCount = cnt,
                    TieneArchivo = docRet != null,
                    EstadoVisual = ObtenerTextoEstadoGenerado(docRet),
                    BadgeCss = ObtenerBadgeCssGenerado(docRet),
                    UrlDescarga = docRet != null
                        ? ResolveUrl("~/GestionTributaria/AnalisisRentaEmpresasFlujo.aspx?venta=" + ctx.VentaId + "&descargarGen=RET&anio=" + anio + "&v=" + docRet.Version)
                        : "#"
                };
            }).ToList();

            rptRetencionesGeneradas.DataSource = itemsRet;
            rptRetencionesGeneradas.DataBind();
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
                var datos = new DatosCertificadoRentaDto
                {
                    RazonSocial = ctx.RazonSocial,
                    Ruc = ctx.Ruc,
                    Ciudad = txtCertCiudad != null ? txtCertCiudad.Text : "Quito",
                    NombreRepresentante = txtCertRepLegal != null ? txtCertRepLegal.Text : string.Empty,
                    CargoRepresentante = txtCertCargoRep != null ? txtCertCargoRep.Text : "Representante Legal"
                };
                RentaDocumentosGeneracionService.GenerarYGuardarCertificadoWord(ctx, datos, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje("Certificado de documentación Word generado y guardado en el expediente (Cliente 360).", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void btnSubirCertEditado_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                if (fuCertEditado == null || !fuCertEditado.HasFile)
                    throw new InvalidOperationException("Seleccione el archivo Word (.docx) o PDF firmado para cargar la versión editada.");
                byte[] bytes;
                using (var ms = new MemoryStream()) { fuCertEditado.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                RentaDocumentosGeneracionService.CargarVersionEditadaDocumentoGenerado(
                    ctx, 0, "CERTIFICADO_DOC", fuCertEditado.FileName, bytes, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                MostrarMensaje("Versión editada del Certificado cargada para revisión.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
        }

        protected void rptRetencionesGeneradas_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            hfTabActiva.Value = "4";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                int anio = int.Parse(Convert.ToString(e.CommandArgument), CultureInfo.InvariantCulture);
                if (e.CommandName == "GENERAR")
                {
                    var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                        AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, 68);
                    decimal? decl857 = matriz.ResumenPorAnio.TryGetValue(anio, out var rAnio) ? (decimal?)rAnio.RetencionesDeclarado : null;
                    RentaDocumentosGeneracionService.GenerarYGuardarDetalleRetencionesExcel(ctx, anio, decl857, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
                    MostrarMensaje("Detalle de retenciones de Renta " + anio + " generado en Excel y guardado en el expediente.", false);
                }
                else if (e.CommandName == "SUBIR_EDITADO")
                {
                    var fu = e.Item.FindControl("fuRetEditado") as FileUpload;
                    if (fu == null || !fu.HasFile)
                        throw new InvalidOperationException("Seleccione el archivo Excel (.xlsx/.xlsm) editado del ejercicio " + anio + ".");
                    byte[] bytes;
                    using (var ms = new MemoryStream()) { fu.PostedFile.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                    RentaDocumentosGeneracionService.CargarVersionEditadaDocumentoGenerado(
                        ctx, anio, "COMPROBANTES_RETENCION", fu.FileName, bytes, UsuarioId, UsuarioNombre, Server.MapPath("~/"));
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

        protected void btnGenerarWordFlujo_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "9";
            try
            {
                var ctx = RentaEmpresasFlujoService.CargarContextoOrden(int.Parse(hfVentaId.Value, CultureInfo.InvariantCulture), UsuarioId);
                decimal? valFin = decimal.TryParse((txtValorFinalCierre.Text ?? "").Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal v) ? (decimal?)v : null;
                var inf = RentaInformeDiagnosticoWordService.GenerarYGuardarBorrador(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Ruc, ctx.RazonSocial, ctx.Periodos, valFin, UsuarioId, UsuarioNombre, 68);
                MostrarMensaje("Informe Diagnóstico Word v" + inf.Version + " generado correctamente.", false);
                RefrescarHojas(ctx);
            }
            catch (Exception ex) { MostrarMensaje(ex.Message, true); }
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

        private string RenderKpisHoja4(List<DocContableRentaDto> docs, List<int> periodos)
        {
            int cargados = 0, pendientes = 0, validados = 0, observados = 0;
            foreach (var def in RentaEmpresasFlujoService.CatalogoDocumentos)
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
                }
            }
            return string.Format(CultureInfo.InvariantCulture,
                "<div class='h4-kpis'>"
                + "<div class='h4-kpi h4-kpi-load'><span>Cargados / Rev.:</span><strong>{0}</strong></div>"
                + "<div class='h4-kpi h4-kpi-pend'><span>Pendientes:</span><strong>{1}</strong></div>"
                + "<div class='h4-kpi h4-kpi-ok'><span>Validados:</span><strong>{2}</strong></div>"
                + "<div class='h4-kpi h4-kpi-obs'><span>Observados:</span><strong>{3}</strong></div>"
                + "</div>", cargados, pendientes, validados, observados);
        }

        private string RenderDocsContables(List<DocContableRentaDto> docs, List<int> periodos)
        {
            var sb = new StringBuilder("<table class='h4-table'><thead><tr><th style='width:120px;'>Categoría</th><th style='min-width:240px;'>Documento</th><th style='width:85px;'>Ejercicio</th><th style='width:120px;'>Estado</th><th style='min-width:170px;'>Archivo</th><th class='ref-num' style='width:130px;'>Monto Sustentado</th><th style='min-width:190px;'>Revisión</th></tr></thead><tbody>");
            string categoriaActual = null;
            foreach (var def in RentaEmpresasFlujoService.CatalogoDocumentos)
            {
                if (!string.Equals(categoriaActual, def.Categoria, StringComparison.OrdinalIgnoreCase))
                {
                    categoriaActual = def.Categoria;
                    string tituloGrupo = categoriaActual == "PRINCIPAL"
                        ? "Documentación Principal (obligatoria para cierre)"
                        : "Documentación Complementaria (soporte y trazabilidad)";
                    string clsGrupo = categoriaActual == "PRINCIPAL" ? "h4-group-row" : "h4-group-row h4-group-comp";
                    sb.AppendFormat("<tr class='{0}'><td colspan='7'>{1}</td></tr>", clsGrupo, tituloGrupo);
                }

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
                    string estLabel = est == "EN_REVISION" ? "EN REVISIÓN" : (est == "NO_APLICA" ? "NO APLICA" : est);
                    string rowCls = est == "OBSERVADO" ? " class='h4-row-obs'" : (est == "PENDIENTE" ? " class='h4-row-pend'" : "");
                    string catCls = def.Categoria == "PRINCIPAL" ? "h4-cat-pill" : "h4-cat-pill h4-cat-comp";
                    string revText = d != null ? (d.JustificacionNoAplica + " " + d.ObservacionesAnalista).Trim() : "";

                    sb.AppendFormat("<tr{0}><td><span class='{1}'>{2}</span></td><td class='h4-doc-title'>{3}</td><td>{4}</td><td><span class='ref-badge {5}'>{6}</span></td><td>{7}</td><td class='ref-num'>{8}</td><td>{9}</td></tr>",
                        rowCls, catCls, def.Categoria, Server.HtmlEncode(def.Nombre), a == 0 ? "General" : a.ToString(CultureInfo.InvariantCulture),
                        clsBadge, estLabel,
                        d != null && !string.IsNullOrEmpty(d.NombreArchivo) ? Server.HtmlEncode(d.NombreArchivo) + " <span style='color:#64748b;font-size:11px;'>(v" + d.Version + ")</span>" : "<span style='color:#94a3b8;'>—</span>",
                        d != null && d.MontoSustentado.HasValue ? "$ " + d.MontoSustentado.Value.ToString("N2", CultureInfo.InvariantCulture) : "<span style='color:#94a3b8;'>—</span>",
                        string.IsNullOrEmpty(revText) ? "<span style='color:#94a3b8;'>—</span>" : Server.HtmlEncode(revText));
                }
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
