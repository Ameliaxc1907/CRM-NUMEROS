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
            var sm = ScriptManager.GetCurrent(Page);
            if (sm != null)
            {
                if (btnCargarDeclaracionRenta != null) sm.RegisterPostBackControl(btnCargarDeclaracionRenta);
                if (btnExportarPdfRenta != null) sm.RegisterPostBackControl(btnExportarPdfRenta);
                if (rptDocumentosRenta != null) sm.RegisterPostBackControl(rptDocumentosRenta);
            }
        }

        public void Ocultar()
        {
            pnlContenedorRenta.Visible = false;
        }

        public void Cargar(
            string origenTipo,
            int origenId,
            int servicioId,
            string rucContribuyente,
            string razonSocial,
            List<int> periodos,
            bool soloLectura = false)
        {
            if (servicioId != OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId || origenId <= 0)
            {
                pnlContenedorRenta.Visible = false;
                return;
            }

            pnlContenedorRenta.Visible = true;
            hfOrigenTipo.Value = origenTipo;
            hfOrigenId.Value = origenId.ToString(CultureInfo.InvariantCulture);
            hfServicioId.Value = servicioId.ToString(CultureInfo.InvariantCulture);
            hfRuc.Value = (rucContribuyente ?? string.Empty).Trim();
            hfRazonSocial.Value = (razonSocial ?? string.Empty).Trim();
            hfSoloLectura.Value = soloLectura ? "1" : "0";

            var listaPeriodos = (periodos ?? new List<int>()).Distinct().OrderBy(a => a).ToList();
            if (listaPeriodos.Count == 0)
                listaPeriodos.Add(DateTime.Today.Year);
            hfPeriodos.Value = string.Join(",", listaPeriodos);

            lblRazonSocial.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(razonSocial) ? "Contribuyente" : razonSocial);
            lblRuc.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(rucContribuyente) ? "N/D" : rucContribuyente);
            lblPeriodos.Text = Server.HtmlEncode(string.Join(", ", listaPeriodos));

            pnlCargaDocRenta.Visible = !soloLectura;
            btnGuardarAnalisisRenta.Visible = !soloLectura;

            ddlAnioCargaRenta.Items.Clear();
            foreach (int a in listaPeriodos)
            {
                string s = a.ToString(CultureInfo.InvariantCulture);
                ddlAnioCargaRenta.Items.Add(new ListItem(s, s));
            }

            lblMensajeRenta.Visible = false;
            RefrescarVista();
        }

        protected void btnCargarDeclaracionRenta_Click(object sender, EventArgs e)
        {
            if (hfSoloLectura.Value == "1") return;
            try
            {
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
                    tessDir);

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
                    chkReemplazoRenta.Checked);

                chkReemplazoRenta.Checked = false;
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

        protected void btnTabSri_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "SRI";
            RefrescarVista();
        }

        protected void btnTabAnalisis_Click(object sender, EventArgs e)
        {
            hfTabActiva.Value = "ANALISIS";
            RefrescarVista();
        }

        protected void btnGuardarAnalisisRenta_Click(object sender, EventArgs e)
        {
            if (hfSoloLectura.Value == "1") return;
            try
            {
                var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
                var catalogo = RentaCasilleroCatalogo.ObtenerCatalogoSociedadesMatriz();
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

        private void RefrescarVista()
        {
            if (!int.TryParse(hfOrigenId.Value, out int origenId) || origenId <= 0) return;
            var periodos = ReclamoRentaPeriodosService.ParsearAnios(hfPeriodos.Value);
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(hfOrigenTipo.Value, origenId, periodos);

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
            pnlTabDeclaracionSri.Visible = esSri;
            pnlTabAnalisisAjustes.Visible = !esSri;
            btnTabSri.CssClass = esSri ? "adr-tab-btn active" : "adr-tab-btn";
            btnTabAnalisis.CssClass = !esSri ? "adr-tab-btn active" : "adr-tab-btn";

            litTablaDeclaracionSri.Text = RenderizarTablaSri(matriz);
            litTablaAnalisisAjustes.Text = RenderizarTablaAnalisis(matriz, hfSoloLectura.Value == "1");
        }

        private string RenderizarTablaSri(MatrizAnalisisRentaDto matriz)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("<table class='adr-sheet'><thead><tr>");
            sb.Append("<th>Cas.</th><th>Concepto (Formulario 101)</th>");
            foreach (int anio in matriz.Periodos)
                sb.AppendFormat(inv, "<th class='adr-num'>{0}<br/><span style='font-weight:400;font-size:10px;'>Declarado SRI</span></th><th>Origen</th>", anio);
            sb.Append("</tr></thead><tbody>");

            foreach (var f in matriz.Filas)
            {
                sb.AppendFormat("<tr class='{0}'>", f.EsCalculado ? "adr-calc" : "");
                sb.AppendFormat("<td><strong>{0}</strong></td><td>{1}</td>", Server.HtmlEncode(f.Casillero), Server.HtmlEncode(f.Descripcion));
                foreach (int anio in matriz.Periodos)
                {
                    f.PorAnio.TryGetValue(anio, out var c);
                    if (c == null || c.OrigenDato == "NO_APLICA_ANIO")
                    {
                        sb.Append("<td class='adr-num'>-</td><td style='color:#94a3b8;font-size:11px;'>N/A</td>");
                    }
                    else if (c.RequiereRevision)
                    {
                        sb.Append("<td class='adr-num adr-rev'>Pendiente</td><td class='adr-rev' style='font-size:11px;'>Revisión manual</td>");
                    }
                    else if (!c.ValorDeclarado.HasValue)
                    {
                        sb.Append("<td class='adr-num'>-</td><td style='color:#94a3b8;font-size:11px;'>Sin doc.</td>");
                    }
                    else
                    {
                        sb.AppendFormat(inv, "<td class='adr-num'>{0:N2}</td><td style='font-size:11px;color:#0369a1;'>{1}</td>",
                            c.ValorDeclarado.Value, Server.HtmlEncode(c.OrigenDato));
                    }
                }
                sb.Append("</tr>");
            }

            sb.Append("</tbody></table>");
            return sb.ToString();
        }

        private string RenderizarTablaAnalisis(MatrizAnalisisRentaDto matriz, bool soloLectura)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("<table class='adr-sheet'><thead><tr>");
            sb.Append("<th>Cas.</th><th>Concepto</th>");
            foreach (int anio in matriz.Periodos)
                sb.AppendFormat(inv, "<th class='adr-num'>{0} SRI</th><th class='adr-num'>{0} Ajustado</th><th class='adr-num'>Dif.</th><th>Obs. / Trazabilidad</th>", anio);
            sb.Append("</tr></thead><tbody>");

            foreach (var f in matriz.Filas)
            {
                sb.AppendFormat("<tr class='{0}'>", f.EsCalculado ? "adr-calc" : "");
                sb.AppendFormat("<td><strong>{0}</strong></td><td>{1}</td>", Server.HtmlEncode(f.Casillero), Server.HtmlEncode(f.Descripcion));

                foreach (int anio in matriz.Periodos)
                {
                    f.PorAnio.TryGetValue(anio, out var c);
                    if (c == null || c.OrigenDato == "NO_APLICA_ANIO")
                    {
                        sb.Append("<td class='adr-num'>-</td><td class='adr-num'>-</td><td class='adr-num'>-</td><td style='color:#94a3b8;'>N/A</td>");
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

            // Fila resumen calculado de evolución del crédito tributario
            sb.Append("<tr class='adr-calc'><td>RES</td><td>Saldo a favor calculado (Análisis)</td>");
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

        private void MostrarMensaje(string texto, bool esError)
        {
            lblMensajeRenta.Visible = true;
            lblMensajeRenta.CssClass = esError ? "adr-msg-err" : "adr-msg-ok";
            lblMensajeRenta.Text = Server.HtmlEncode(texto);
        }
    }
}
