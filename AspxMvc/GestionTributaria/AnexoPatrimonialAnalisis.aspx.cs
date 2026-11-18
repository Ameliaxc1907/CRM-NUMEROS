using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class AnexoPatrimonialAnalisis : System.Web.UI.Page
    {
        private Clases.valida _validador = new Clases.valida();

        protected int SecServicio
        {
            get
            {
                int sec = _validador.validaNumInt(Request.QueryString["idServicio"]);
                if (sec <= 0)
                    sec = _validador.validaNumInt(Request.QueryString["id"]);
                if (sec <= 0 && Session["idServicio"] != null)
                    sec = _validador.validaNumInt(Session["idServicio"].ToString());
                return sec;
            }
        }

        protected int IdClienteParam
        {
            get
            {
                int id = _validador.validaNumInt(Request.QueryString["idCli"]);
                if (id <= 0 && Session["idCliente"] != null)
                    id = _validador.validaNumInt(Session["idCliente"].ToString());
                return id;
            }
        }

        protected int UsuarioActualId
        {
            get
            {
                if (Session["userId"] == null)
                    return 0;
                return Convert.ToInt32(Session["userId"], CultureInfo.InvariantCulture);
            }
        }

        protected string UsuarioActualNombre
        {
            get
            {
                return Session["userName"] != null ? Session["userName"].ToString() : "Analista";
            }
        }

        public string AnioAnteriorTexto { get; set; } = "Año Ant.";
        public string AnioActualTexto { get; set; } = "Año Act.";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (SecServicio <= 0)
            {
                MostrarMensaje("No se especificó un servicio válido para el análisis.", false);
                return;
            }

            if (Request.QueryString["action"] == "downloadZip")
            {
                DescargarZipBinario();
                return;
            }

            if (!IsPostBack)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == SecServicio);
                    if (cs != null && cs.estadoProceso == 1)
                    {
                        Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx");
                        return;
                    }
                }

                CargarDatosAnalisis();
            }
        }

        private void CargarDatosAnalisis()
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == SecServicio);
                if (cs == null)
                {
                    MostrarMensaje("El registro de servicio especificado no existe.", false);
                    return;
                }

                int idServicio = cs.idServicio ?? 0;
                var srv = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServicio);
                string descServicio = srv != null ? (srv.descripcion ?? "") : "";
                if (!AnexoPatrimonialStore.EsAnexoPatrimonial(idServicio, descServicio))
                {
                    MostrarMensaje("El servicio seleccionado no corresponde a un Anexo Patrimonial.", false);
                    return;
                }

                // Cliente info
                string ruc = "";
                string razonSocial = "";
                if (cs.idCliente.HasValue)
                {
                    var cli = db.CLIENTES.FirstOrDefault(c => c.codCliente == cs.idCliente.Value);
                    if (cli != null)
                    {
                        ruc = cli.numeroIdentificacion ?? "";
                        razonSocial = cli.nombreRazonSocial ?? "";
                    }
                }

                int anioFiscal = 0;
                int.TryParse(cs.anio, out anioFiscal);
                if (anioFiscal <= 0)
                    anioFiscal = DateTime.Now.Year;

                lblNombreCliente.Text = string.IsNullOrWhiteSpace(razonSocial) ? "Cliente #" + cs.idCliente : razonSocial;
                lblRucCliente.Text = string.IsNullOrWhiteSpace(ruc) ? "Sin RUC" : ruc;
                lblAnioFiscal.Text = anioFiscal.ToString(CultureInfo.InvariantCulture);
                lblSecServicio.Text = cs.sec.ToString(CultureInfo.InvariantCulture);

                // Configuración de nombres de archivo sugeridos
                string nombreLimpio = AnexoPatrimonialStore.SanitizarNombreArchivo(razonSocial);
                lblNombreArchivoZip.Text = nombreLimpio + ".zip";
                lblNombreArchivoXml.Text = nombreLimpio + ".xml";

                // Año anterior
                int secAnterior = 0;
                string anioEncontrado = string.Empty;
                bool tieneAnterior = AnexoPatrimonialStore.ObtenerServicioAnterior(
                    cs.idCliente ?? 0,
                    idServicio,
                    anioFiscal,
                    out secAnterior,
                    out anioEncontrado);

                int anioEsperado = anioFiscal - 1;
                AnioAnteriorTexto = !string.IsNullOrEmpty(anioEncontrado) ? anioEncontrado : anioEsperado.ToString(CultureInfo.InvariantCulture);
                AnioActualTexto = anioFiscal.ToString(CultureInfo.InvariantCulture);
                lblAnioAnteriorTexto.Text = AnioAnteriorTexto;

                string errorCarga;
                string jsonActual = AnexoPatrimonialStore.Cargar(cs.sec, out errorCarga);
                var listaActual = AnexoPatrimonialStore.LeerPayload(jsonActual);

                IList<AnexoPatrimonialRegistro> listaAnterior = new List<AnexoPatrimonialRegistro>();
                if (tieneAnterior && secAnterior > 0)
                {
                    pnlSinServicioAnterior.Visible = false;
                    divReferencia.Attributes["class"] = "patrimonial-reference-box has-prior";
                    divReferencia.Style["display"] = "none";
                    lblBadgeReferencia.CssClass = "badge-status badge-continuacion";
                    lblBadgeReferencia.Text = "Declaración previa encontrada (" + anioEncontrado + ")";
                    lblDetalleReferencia.Text = "Contrastando bienes declarados contra el servicio #" + secAnterior + " del periodo " + anioEncontrado + ".";

                    string jsonAnt = AnexoPatrimonialStore.Cargar(secAnterior, out errorCarga);
                    listaAnterior = AnexoPatrimonialStore.LeerPayload(jsonAnt);
                }
                else
                {
                    pnlSinServicioAnterior.Visible = true;
                    lblAvisoSinServicioAnterior.Text = "No se encontró un servicio de Anexo Patrimonial registrado para años anteriores de este cliente. Los activos, pasivos y patrimonios declarados se gestionan como incorporaciones nuevas para el presente periodo fiscal " + anioFiscal + ".";
                    divReferencia.Attributes["class"] = "patrimonial-reference-box no-prior";
                    divReferencia.Style["display"] = "none";
                    lblBadgeReferencia.CssClass = "badge-status badge-nuevo";
                    lblBadgeReferencia.Text = "Sin declaración anterior";
                    lblDetalleReferencia.Text = "No se localizó una declaración registrada para el año " + anioEsperado + ". Los bienes actuales se analizan como nuevas incorporaciones.";
                }

                // 1. Dinero en Efectivo e Inversiones (A)
                var compDinero = AnexoPatrimonialStore.CompararCategoria("A", listaActual, listaAnterior);
                rptDinero.DataSource = compDinero;
                rptDinero.DataBind();
                pnlSinDinero.Visible = compDinero.Count == 0;
                AsignarCabeceraAnios(rptDinero, "litHeaderDinAnt", "litHeaderDinAct");
                AsignarTotalesFooter(rptDinero, compDinero, "lblTotDinAnt", "lblTotDinAct", "lblTotDinVar");

                // 2. Capital y Participaciones (B)
                var compCapital = AnexoPatrimonialStore.CompararCategoria("B", listaActual, listaAnterior);
                rptCapital.DataSource = compCapital;
                rptCapital.DataBind();
                pnlSinCapital.Visible = compCapital.Count == 0;
                AsignarCabeceraAnios(rptCapital, "litHeaderCapAnt", "litHeaderCapAct");
                AsignarTotalesFooter(rptCapital, compCapital, "lblTotCapAnt", "lblTotCapAct", "lblTotCapVar");

                // 3. Cuentas y Documentos por Cobrar (C)
                var compCobrar = AnexoPatrimonialStore.CompararCategoria("C", listaActual, listaAnterior);
                rptCobrar.DataSource = compCobrar;
                rptCobrar.DataBind();
                pnlSinCobrar.Visible = compCobrar.Count == 0;
                AsignarCabeceraAnios(rptCobrar, "litHeaderCobAnt", "litHeaderCobAct");
                AsignarTotalesFooter(rptCobrar, compCobrar, "lblTotCobAnt", "lblTotCobAct", "lblTotCobVar");

                // 4. Bienes Muebles (D)
                var compMuebles = AnexoPatrimonialStore.CompararCategoria("D", listaActual, listaAnterior);
                rptMuebles.DataSource = compMuebles;
                rptMuebles.DataBind();
                pnlSinMuebles.Visible = compMuebles.Count == 0;
                AsignarCabeceraAnios(rptMuebles, "litHeaderMueAnt", "litHeaderMueAct");
                AsignarTotalesFooter(rptMuebles, compMuebles, "lblTotMueAnt", "lblTotMueAct", "lblTotMueVar");

                // 5. Vehículos (E)
                var compVehiculos = AnexoPatrimonialStore.CompararCategoria("E", listaActual, listaAnterior);
                rptVehiculos.DataSource = compVehiculos;
                rptVehiculos.DataBind();
                pnlSinVehiculos.Visible = compVehiculos.Count == 0;
                AsignarCabeceraAnios(rptVehiculos, "litHeaderVehAnt", "litHeaderVehAct");
                AsignarTotalesFooter(rptVehiculos, compVehiculos, "lblTotVehAnt", "lblTotVehAct", "lblTotVehVar");

                // 6. Derechos (F)
                var compDerechos = AnexoPatrimonialStore.CompararCategoria("F", listaActual, listaAnterior);
                rptDerechos.DataSource = compDerechos;
                rptDerechos.DataBind();
                pnlSinDerechos.Visible = compDerechos.Count == 0;
                AsignarCabeceraAnios(rptDerechos, "litHeaderDerAnt", "litHeaderDerAct");
                AsignarTotalesFooter(rptDerechos, compDerechos, "lblTotDerAnt", "lblTotDerAct", "lblTotDerVar");

                // 7. Bienes Inmuebles (G)
                var compInmuebles = AnexoPatrimonialStore.CompararCategoria("G", listaActual, listaAnterior);
                rptInmuebles.DataSource = compInmuebles;
                rptInmuebles.DataBind();
                pnlSinInmuebles.Visible = compInmuebles.Count == 0;
                AsignarCabeceraAnios(rptInmuebles, "litHeaderInmAnt", "litHeaderInmAct");
                AsignarTotalesFooter(rptInmuebles, compInmuebles, "lblTotInmAnt", "lblTotInmAct", "lblTotInmVar");

                // 8. Otros Activos (H)
                var compOtrosActivos = AnexoPatrimonialStore.CompararCategoria("H", listaActual, listaAnterior);
                rptOtrosActivos.DataSource = compOtrosActivos;
                rptOtrosActivos.DataBind();
                pnlSinOtrosActivos.Visible = compOtrosActivos.Count == 0;
                AsignarCabeceraAnios(rptOtrosActivos, "litHeaderOtrAnt", "litHeaderOtrAct");
                AsignarTotalesFooter(rptOtrosActivos, compOtrosActivos, "lblTotOtrAnt", "lblTotOtrAct", "lblTotOtrVar");

                // 9. Deudas y Pasivos (I)
                var compPasivos = AnexoPatrimonialStore.CompararCategoria("I", listaActual, listaAnterior);
                rptPasivos.DataSource = compPasivos;
                rptPasivos.DataBind();
                pnlSinPasivos.Visible = compPasivos.Count == 0;
                AsignarCabeceraAnios(rptPasivos, "litHeaderPasAnt", "litHeaderPasAct");
                AsignarTotalesFooter(rptPasivos, compPasivos, "lblTotPasAnt", "lblTotPasAct", "lblTotPasVar");

                // 4. Variación Patrimonial
                decimal patActual, patAnterior, patCrecimiento, patDecrecimiento;
                bool requiereJustificacion;
                string justificacionActual;
                AnexoPatrimonialStore.CalcularVariacionPatrimonial(
                    listaActual,
                    listaAnterior,
                    out patActual,
                    out patAnterior,
                    out patCrecimiento,
                    out patDecrecimiento,
                    out requiereJustificacion,
                    out justificacionActual);

                lblVarPatActual.Text = FormatoMoneda(patActual);
                lblVarPatAnterior.Text = FormatoMoneda(patAnterior);
                lblVarPatCrecimiento.Text = FormatoMoneda(patCrecimiento);
                lblVarPatDecrecimiento.Text = FormatoMoneda(patDecrecimiento);

                if (requiereJustificacion)
                {
                    pnlJustificacionCrecimiento.Visible = true;
                    pnlSinJustificacionRequerida.Visible = false;

                    if (!string.IsNullOrWhiteSpace(justificacionActual) && ddlJustificacionVariacion.Items.FindByValue(justificacionActual) != null)
                    {
                        ddlJustificacionVariacion.SelectedValue = justificacionActual;
                    }

                    if (string.IsNullOrWhiteSpace(justificacionActual))
                    {
                        lblEstadoVariacion.CssClass = "badge-pendiente";
                        lblEstadoVariacion.Text = "Requiere Justificación";
                        lblResumenDetVar.Text = "Crecimiento patrimonial";
                        lblResumenValVar.Text = FormatoMoneda(patCrecimiento);
                        lblResumenValVar.CssClass = "diff-pos";
                        lblResumenEstVar.CssClass = "badge-pendiente";
                        lblResumenEstVar.Text = "Pendiente Justificar";
                    }
                    else
                    {
                        lblEstadoVariacion.CssClass = "badge-confirmado";
                        lblEstadoVariacion.Text = "Justificado";
                        lblResumenDetVar.Text = "Crecimiento patrimonial";
                        lblResumenValVar.Text = FormatoMoneda(patCrecimiento);
                        lblResumenValVar.CssClass = "diff-pos";
                        lblResumenEstVar.CssClass = "badge-confirmado";
                        string nomJust = ddlJustificacionVariacion.SelectedItem != null ? ddlJustificacionVariacion.SelectedItem.Text : "Justificado";
                        lblResumenEstVar.Text = nomJust.Length > 20 ? nomJust.Substring(0, 18) + "..." : nomJust;
                    }
                }
                else
                {
                    pnlJustificacionCrecimiento.Visible = false;
                    pnlSinJustificacionRequerida.Visible = true;
                    lblEstadoVariacion.CssClass = "badge-confirmado";
                    lblEstadoVariacion.Text = "Conforme";

                    if (patDecrecimiento > 0)
                    {
                        lblResumenDetVar.Text = "Decrecimiento patrimonial";
                        lblResumenValVar.Text = FormatoMoneda(patDecrecimiento);
                        lblResumenValVar.CssClass = "diff-neg";
                    }
                    else
                    {
                        lblResumenDetVar.Text = "Sin variación";
                        lblResumenValVar.Text = "$ 0.00";
                        lblResumenValVar.CssClass = "diff-zero";
                    }
                    lblResumenEstVar.CssClass = "badge-confirmado";
                    lblResumenEstVar.Text = "Conforme";
                }

                // Estado del Análisis
                var estadoAnalisis = AnexoPatrimonialStore.ObtenerEstadoAnalisis(cs.sec);
                estadoAnalisis.RequiereJustificacion = requiereJustificacion;
                estadoAnalisis.JustificacionVariacion = justificacionActual;

                // Si una categoría no tiene registros ni actuales ni anteriores, se considera validada por defecto
                if (compDinero.Count == 0 && !estadoAnalisis.DineroConfirmado) estadoAnalisis.DineroConfirmado = true;
                if (compCapital.Count == 0 && !estadoAnalisis.CapitalConfirmado) estadoAnalisis.CapitalConfirmado = true;
                if (compCobrar.Count == 0 && !estadoAnalisis.CobrarConfirmado) estadoAnalisis.CobrarConfirmado = true;
                if (compMuebles.Count == 0 && !estadoAnalisis.MueblesConfirmado) estadoAnalisis.MueblesConfirmado = true;
                if (compVehiculos.Count == 0 && !estadoAnalisis.VehiculosConfirmado) estadoAnalisis.VehiculosConfirmado = true;
                if (compDerechos.Count == 0 && !estadoAnalisis.DerechosConfirmado) estadoAnalisis.DerechosConfirmado = true;
                if (compInmuebles.Count == 0 && !estadoAnalisis.InmueblesConfirmado) estadoAnalisis.InmueblesConfirmado = true;
                if (compOtrosActivos.Count == 0 && !estadoAnalisis.OtrosActivosConfirmado) estadoAnalisis.OtrosActivosConfirmado = true;
                if (compPasivos.Count == 0 && !estadoAnalisis.PasivosConfirmado) estadoAnalisis.PasivosConfirmado = true;

                ActualizarUIEstadoCategoria(estadoAnalisis.DineroConfirmado, lblEstadoDinero, btnConfirmarDinero, lblResumenEstDin);
                ActualizarUIEstadoCategoria(estadoAnalisis.CapitalConfirmado, lblEstadoCapital, btnConfirmarCapital, lblResumenEstCap);
                ActualizarUIEstadoCategoria(estadoAnalisis.CobrarConfirmado, lblEstadoCobrar, btnConfirmarCobrar, lblResumenEstCob);
                ActualizarUIEstadoCategoria(estadoAnalisis.MueblesConfirmado, lblEstadoMuebles, btnConfirmarMuebles, lblResumenEstMue);
                ActualizarUIEstadoCategoria(estadoAnalisis.VehiculosConfirmado, lblEstadoVehiculos, btnConfirmarVehiculos, lblResumenEstVeh);
                ActualizarUIEstadoCategoria(estadoAnalisis.DerechosConfirmado, lblEstadoDerechos, btnConfirmarDerechos, lblResumenEstDer);
                ActualizarUIEstadoCategoria(estadoAnalisis.InmueblesConfirmado, lblEstadoInmuebles, btnConfirmarInmuebles, lblResumenEstInm);
                ActualizarUIEstadoCategoria(estadoAnalisis.OtrosActivosConfirmado, lblEstadoOtrosActivos, btnConfirmarOtrosActivos, lblResumenEstOtr);
                ActualizarUIEstadoCategoria(estadoAnalisis.PasivosConfirmado, lblEstadoPasivos, btnConfirmarPasivos, lblResumenEstPas);

                // Valores resumen
                Action<List<AnexoPatrimonialComparacionItem>, Label, Label> asignarResumen = (comp, lblCant, lblVal) =>
                {
                    decimal val = comp.Where(i => i.EstadoComparativo != "Dado de baja").Sum(i => i.ValorActual);
                    int cant = comp.Count(i => i.EstadoComparativo != "Dado de baja");
                    lblCant.Text = cant.ToString(CultureInfo.InvariantCulture);
                    lblVal.Text = FormatoMoneda(val);
                };

                asignarResumen(compDinero, lblResumenCantDin, lblResumenValDin);
                asignarResumen(compCapital, lblResumenCantCap, lblResumenValCap);
                asignarResumen(compCobrar, lblResumenCantCob, lblResumenValCob);
                asignarResumen(compMuebles, lblResumenCantMue, lblResumenValMue);
                asignarResumen(compVehiculos, lblResumenCantVeh, lblResumenValVeh);
                asignarResumen(compDerechos, lblResumenCantDer, lblResumenValDer);
                asignarResumen(compInmuebles, lblResumenCantInm, lblResumenValInm);
                asignarResumen(compOtrosActivos, lblResumenCantOtr, lblResumenValOtr);
                asignarResumen(compPasivos, lblResumenCantPas, lblResumenValPas);

                // Bloque 11: Confirmación del Análisis
                bool todasConfirmadas = estadoAnalisis.PuedeConfirmarAnalisis;
                if (estadoAnalisis.AnalisisConfirmado)
                {
                    lblResumenBadge.CssClass = "badge-confirmado";
                    lblResumenBadge.Text = "Análisis Confirmado";
                    lblAnalisisEstadoTitulo.Text = "Análisis Confirmado por " + (estadoAnalisis.ConfirmadoPor ?? "Analista");
                    lblAnalisisEstadoDetalle.Text = "Fecha de confirmación: " + (estadoAnalisis.FechaConfirmacion ?? "");
                    btnConfirmarAnalisis.Text = "Análisis ya Confirmado";
                    btnConfirmarAnalisis.Enabled = false;
                    btnConfirmarAnalisis.CssClass = "btn-action-primary";

                    pillValidacion.Attributes["class"] = "patrimonial-workflow-pill is-completed";
                    pillConfirmacion.Attributes["class"] = "patrimonial-workflow-pill is-completed";
                }
                else
                {
                    if (todasConfirmadas)
                    {
                        lblResumenBadge.CssClass = "badge-confirmado";
                        lblResumenBadge.Text = "Validación Completa";
                        lblAnalisisEstadoTitulo.Text = "Listo para Confirmar Análisis";
                        lblAnalisisEstadoDetalle.Text = "Todas las categorías patrimoniales y la variación patrimonial han sido validadas. Haga clic para confirmar el análisis.";
                        btnConfirmarAnalisis.Enabled = true;

                        pillValidacion.Attributes["class"] = "patrimonial-workflow-pill is-completed";
                        pillConfirmacion.Attributes["class"] = "patrimonial-workflow-pill is-active";
                    }
                    else
                    {
                        lblResumenBadge.CssClass = "badge-pendiente";
                        lblResumenBadge.Text = "Validación Incompleta";

                        if (!estadoAnalisis.VariacionValida)
                        {
                            lblAnalisisEstadoTitulo.Text = "Falta justificación de variación patrimonial";
                            lblAnalisisEstadoDetalle.Text = "Debe registrar la justificación correspondiente al crecimiento patrimonial detectado antes de confirmar el análisis.";
                        }
                        else
                        {
                            lblAnalisisEstadoTitulo.Text = "Faltan categorías por validar";
                            lblAnalisisEstadoDetalle.Text = "Revise y confirme las categorías patrimoniales pendientes para desbloquear la confirmación del análisis.";
                        }

                        btnConfirmarAnalisis.Enabled = false;
                        pillValidacion.Attributes["class"] = "patrimonial-workflow-pill is-active";
                        pillConfirmacion.Attributes["class"] = "patrimonial-workflow-pill";
                    }
                }

                // Bloque 5: Generación del Archivo ZIP
                if (estadoAnalisis.ArchivoGenerado)
                {
                    lblArchivoBadge.CssClass = "badge-confirmado";
                    lblArchivoBadge.Text = "ZIP Generado";
                    btnDescargarZip.Enabled = true;
                    btnDescargarZip.Text = "Descargar ZIP (" + lblNombreArchivoZip.Text + ")";
                    pillArchivo.Attributes["class"] = "patrimonial-workflow-pill is-completed";

                    // Sincronizar análisis como confirmado si ya existe archivo generado
                    if (!estadoAnalisis.AnalisisConfirmado)
                    {
                        estadoAnalisis.AnalisisConfirmado = true;
                        if (string.IsNullOrWhiteSpace(estadoAnalisis.ConfirmadoPor))
                            estadoAnalisis.ConfirmadoPor = UsuarioActualNombre;
                        if (string.IsNullOrWhiteSpace(estadoAnalisis.FechaConfirmacion))
                            estadoAnalisis.FechaConfirmacion = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
                        string errSync;
                        AnexoPatrimonialStore.GuardarEstadoAnalisis(cs.sec, estadoAnalisis, UsuarioActualId, out errSync);
                    }
                }
                else if (estadoAnalisis.AnalisisConfirmado)
                {
                    lblArchivoBadge.CssClass = "badge-pendiente";
                    lblArchivoBadge.Text = "Listo para Descarga";
                    btnDescargarZip.Enabled = true;
                    pillArchivo.Attributes["class"] = "patrimonial-workflow-pill is-active";
                }
                else
                {
                    lblArchivoBadge.CssClass = "badge-pendiente";
                    lblArchivoBadge.Text = "Bloqueado";
                    btnDescargarZip.Enabled = false;
                    pillArchivo.Attributes["class"] = "patrimonial-workflow-pill";
                }

                // Bloque 6: Finalización del Servicio
                bool estaFinalizado = cs.estadoProceso == 1;
                if (estaFinalizado)
                {
                    lblFinalizadoBadge.CssClass = "badge-confirmado";
                    lblFinalizadoBadge.Text = "Finalizado";
                    btnFinalizarServicio.Enabled = false;
                    btnFinalizarServicio.Text = "Servicio Finalizado Exitosamente";
                    pillFinalizado.Attributes["class"] = "patrimonial-workflow-pill is-completed";
                }
                else if (estadoAnalisis.PuedeFinalizar || estadoAnalisis.ArchivoGenerado)
                {
                    lblFinalizadoBadge.CssClass = "badge-continuacion";
                    lblFinalizadoBadge.Text = "Listo para Finalizar";
                    btnFinalizarServicio.Enabled = true;
                    pillFinalizado.Attributes["class"] = "patrimonial-workflow-pill is-active";
                }
                else
                {
                    lblFinalizadoBadge.CssClass = "badge-pendiente";
                    lblFinalizadoBadge.Text = "Requisitos Pendientes";
                    btnFinalizarServicio.Enabled = false;
                    pillFinalizado.Attributes["class"] = "patrimonial-workflow-pill";
                }
            }
        }

        private void ActualizarUIEstadoCategoria(bool confirmada, Label lblBadge, Button btn, Label lblResumen)
        {
            if (confirmada)
            {
                lblBadge.CssClass = "badge-confirmado";
                lblBadge.Text = "Confirmado";
                btn.Text = "Reabrir Valoración";
                btn.CssClass = "btn-action-secondary";
                if (lblResumen != null)
                {
                    lblResumen.CssClass = "badge-confirmado";
                    lblResumen.Text = "Confirmado";
                }
            }
            else
            {
                lblBadge.CssClass = "badge-pendiente";
                lblBadge.Text = "Pendiente";
                btn.Text = "Confirmar Valoración";
                btn.CssClass = "btn-action-primary";
                if (lblResumen != null)
                {
                    lblResumen.CssClass = "badge-pendiente";
                    lblResumen.Text = "Pendiente";
                }
            }
        }

        public static string FormatoMoneda(object valor)
        {
            if (valor == null || valor == DBNull.Value) return "$ 0.00";
            decimal val;
            if (valor is decimal)
                val = (decimal)valor;
            else if (!decimal.TryParse(valor.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                val = 0m;
            return string.Format(new CultureInfo("en-US"), "$ {0:N2}", val);
        }

        public static string FormatoVariacion(object monto, object porcentaje)
        {
            decimal m = 0m;
            decimal p = 0m;
            if (monto != null && monto != DBNull.Value)
            {
                if (monto is decimal) m = (decimal)monto;
                else decimal.TryParse(monto.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out m);
            }
            if (porcentaje != null && porcentaje != DBNull.Value)
            {
                if (porcentaje is decimal) p = (decimal)porcentaje;
                else decimal.TryParse(porcentaje.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out p);
            }

            string signo = m > 0 ? "+" : (m < 0 ? "-" : "");
            decimal absM = Math.Abs(m);
            return string.Format(new CultureInfo("en-US"), "{0}$ {1:N2} ({2:+0.##;-0.##;0}%)", signo, absM, p);
        }

        private void AsignarTotalesFooter(
            Repeater rpt,
            List<AnexoPatrimonialComparacionItem> items,
            string idAnt,
            string idAct,
            string idVar)
        {
            if (rpt.Controls.Count > 0)
            {
                Control footer = rpt.Controls[rpt.Controls.Count - 1];
                Label lblAnt = footer.FindControl(idAnt) as Label;
                Label lblAct = footer.FindControl(idAct) as Label;
                Label lblVar = footer.FindControl(idVar) as Label;

                decimal totAnt = items.Sum(i => i.ValorAnterior);
                decimal totAct = items.Sum(i => i.ValorActual);
                decimal totVar = totAct - totAnt;

                if (lblAnt != null) lblAnt.Text = FormatoMoneda(totAnt);
                if (lblAct != null) lblAct.Text = FormatoMoneda(totAct);
                if (lblVar != null)
                {
                    string signo = totVar > 0 ? "+" : (totVar < 0 ? "-" : "");
                    lblVar.Text = string.Format(new CultureInfo("en-US"), "{0}$ {1:N2}", signo, Math.Abs(totVar));
                    lblVar.CssClass = ObtenerClaseVariacion(totVar);
                }
            }
        }

        private void AsignarCabeceraAnios(Repeater rpt, string idLitAnt, string idLitAct)
        {
            if (rpt != null && rpt.Controls.Count > 0)
            {
                Control header = rpt.Controls[0];
                Literal litAnt = header.FindControl(idLitAnt) as Literal;
                Literal litAct = header.FindControl(idLitAct) as Literal;
                if (litAnt != null) litAnt.Text = "VALOR " + AnioAnteriorTexto;
                if (litAct != null) litAct.Text = "VALOR " + AnioActualTexto;
            }
        }

        public static string FormatearValorParaEdicion(object valor)
        {
            if (valor == null || valor == DBNull.Value) return "0.00";
            decimal val;
            if (valor is decimal)
                val = (decimal)valor;
            else if (!decimal.TryParse(valor.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                val = 0m;
            return val.ToString("N2", new CultureInfo("en-US"));
        }

        private bool GuardarValoresDesdeRepeater(Repeater rpt, string categoria)
        {
            if (rpt == null || rpt.Items.Count == 0 || SecServicio <= 0)
                return false;

            var dictValores = new Dictionary<string, decimal>();
            foreach (RepeaterItem item in rpt.Items)
            {
                HiddenField hfUid = item.FindControl("hfUid") as HiddenField;
                TextBox txtValor = item.FindControl("txtValorAct") as TextBox;
                if (hfUid != null && txtValor != null && !string.IsNullOrWhiteSpace(hfUid.Value))
                {
                    decimal val = 0m;
                    string raw = txtValor.Text.Trim().Replace("$", "").Trim();
                    if (!decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                    {
                        if (!decimal.TryParse(raw.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                        {
                            decimal.TryParse(raw, NumberStyles.Any, new CultureInfo("es-EC"), out val);
                        }
                    }
                    if (val < 0) val = 0m;
                    dictValores[hfUid.Value.Trim()] = val;
                }
            }

            if (dictValores.Count == 0)
                return false;

            return AnexoPatrimonialStore.ActualizarValoresRegistros(SecServicio, UsuarioActualId, dictValores);
        }

        protected string ObtenerClaseBadge(string estado)
        {
            if (string.Equals(estado, "Continuación", StringComparison.OrdinalIgnoreCase))
                return "badge-continuacion";
            if (string.Equals(estado, "Nuevo", StringComparison.OrdinalIgnoreCase))
                return "badge-nuevo";
            return "badge-baja";
        }

        protected string ObtenerClaseVariacion(decimal variacion)
        {
            if (variacion > 0) return "diff-pos";
            if (variacion < 0) return "diff-neg";
            return "diff-zero";
        }

        // --- CATEGORÍA A: DINERO E INVERSIONES ---
        protected void btnGuardarDinero_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptDinero, "A");
            MostrarMensaje("✓ Valores de Dinero e Inversiones guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarDinero_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptDinero, "A");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.DineroConfirmado = !estado.DineroConfirmado;
            if (!estado.DineroConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA B: CAPITAL Y PARTICIPACIONES ---
        protected void btnGuardarCapital_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptCapital, "B");
            MostrarMensaje("✓ Valores de Capital y Participaciones guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarCapital_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptCapital, "B");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.CapitalConfirmado = !estado.CapitalConfirmado;
            if (!estado.CapitalConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA C: CUENTAS POR COBRAR ---
        protected void btnGuardarCobrar_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptCobrar, "C");
            MostrarMensaje("✓ Valores de Cuentas por Cobrar guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarCobrar_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptCobrar, "C");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.CobrarConfirmado = !estado.CobrarConfirmado;
            if (!estado.CobrarConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA D: BIENES MUEBLES ---
        protected void btnGuardarMuebles_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptMuebles, "D");
            MostrarMensaje("✓ Valores de Bienes Muebles guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarMuebles_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptMuebles, "D");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.MueblesConfirmado = !estado.MueblesConfirmado;
            if (!estado.MueblesConfirmado)
                estado.AnalisisConfirmado = false;

            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA E: VEHÍCULOS ---
        protected void btnGuardarVehiculos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptVehiculos, "E");
            MostrarMensaje("✓ Valores de Vehículos guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarVehiculos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptVehiculos, "E");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.VehiculosConfirmado = !estado.VehiculosConfirmado;
            if (!estado.VehiculosConfirmado)
                estado.AnalisisConfirmado = false;

            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA F: DERECHOS ---
        protected void btnGuardarDerechos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptDerechos, "F");
            MostrarMensaje("✓ Valores de Derechos guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarDerechos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptDerechos, "F");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.DerechosConfirmado = !estado.DerechosConfirmado;
            if (!estado.DerechosConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA G: BIENES INMUEBLES ---
        protected void btnGuardarInmuebles_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptInmuebles, "G");
            MostrarMensaje("✓ Valores de Bienes Inmuebles guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarInmuebles_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptInmuebles, "G");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.InmueblesConfirmado = !estado.InmueblesConfirmado;
            if (!estado.InmueblesConfirmado)
                estado.AnalisisConfirmado = false;

            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA H: OTROS ACTIVOS ---
        protected void btnGuardarOtrosActivos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptOtrosActivos, "H");
            MostrarMensaje("✓ Valores de Otros Activos guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarOtrosActivos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptOtrosActivos, "H");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.OtrosActivosConfirmado = !estado.OtrosActivosConfirmado;
            if (!estado.OtrosActivosConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        // --- CATEGORÍA I: DEUDAS Y PASIVOS ---
        protected void btnGuardarPasivos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptPasivos, "I");
            MostrarMensaje("✓ Valores de Deudas y Pasivos guardados correctamente.", true);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarPasivos_Click(object sender, EventArgs e)
        {
            GuardarValoresDesdeRepeater(rptPasivos, "I");
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            estado.PasivosConfirmado = !estado.PasivosConfirmado;
            if (!estado.PasivosConfirmado) estado.AnalisisConfirmado = false;
            string error;
            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            CargarDatosAnalisis();
        }

        protected void btnConfirmarTodoVacio_Click(object sender, EventArgs e)
        {
            string error;
            string jsonAct = AnexoPatrimonialStore.Cargar(SecServicio, out error);
            var lAct = AnexoPatrimonialStore.LeerPayload(jsonAct);

            int secAnt = 0;
            string anioEnc = string.Empty;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == SecServicio);
                if (cs != null)
                {
                    int anioF = 0;
                    int.TryParse(cs.anio, out anioF);
                    AnexoPatrimonialStore.ObtenerServicioAnterior(cs.idCliente ?? 0, cs.idServicio ?? 0, anioF, out secAnt, out anioEnc);
                }
            }
            var lAnt = secAnt > 0 ? AnexoPatrimonialStore.LeerPayload(AnexoPatrimonialStore.Cargar(secAnt, out error)) : new List<AnexoPatrimonialRegistro>();

            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);

            if (!lAct.Any(r => r.categoria == "A") && !lAnt.Any(r => r.categoria == "A")) estado.DineroConfirmado = true;
            if (!lAct.Any(r => r.categoria == "B") && !lAnt.Any(r => r.categoria == "B")) estado.CapitalConfirmado = true;
            if (!lAct.Any(r => r.categoria == "C") && !lAnt.Any(r => r.categoria == "C")) estado.CobrarConfirmado = true;
            if (!lAct.Any(r => r.categoria == "D") && !lAnt.Any(r => r.categoria == "D")) estado.MueblesConfirmado = true;
            if (!lAct.Any(r => r.categoria == "E") && !lAnt.Any(r => r.categoria == "E")) estado.VehiculosConfirmado = true;
            if (!lAct.Any(r => r.categoria == "F") && !lAnt.Any(r => r.categoria == "F")) estado.DerechosConfirmado = true;
            if (!lAct.Any(r => r.categoria == "G") && !lAnt.Any(r => r.categoria == "G")) estado.InmueblesConfirmado = true;
            if (!lAct.Any(r => r.categoria == "H") && !lAnt.Any(r => r.categoria == "H")) estado.OtrosActivosConfirmado = true;
            if (!lAct.Any(r => r.categoria == "I") && !lAnt.Any(r => r.categoria == "I")) estado.PasivosConfirmado = true;

            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);
            MostrarMensaje("✓ Se han confirmado todas las categorías que no registran bienes ni deudas.", true);
            CargarDatosAnalisis();
        }

        protected void btnGuardarJustificacion_Click(object sender, EventArgs e)
        {
            string motivo = ddlJustificacionVariacion.SelectedValue;
            if (string.IsNullOrWhiteSpace(motivo))
            {
                MostrarMensaje("Debe seleccionar un motivo de justificación de la variación patrimonial.", false);
                return;
            }

            string error;
            if (AnexoPatrimonialStore.GuardarJustificacionVariacion(SecServicio, motivo, UsuarioActualId, out error))
            {
                MostrarMensaje("✓ Justificación de variación patrimonial registrada correctamente.", true);
            }
            else
            {
                MostrarMensaje("Error al registrar justificación: " + error, false);
            }
            CargarDatosAnalisis();
        }

        protected void btnConfirmarAnalisis_Click(object sender, EventArgs e)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == SecServicio);
                if (cs == null)
                {
                    MostrarMensaje("El registro de servicio no fue encontrado.", false);
                    return;
                }

                int anioFiscal = 0;
                int.TryParse(cs.anio, out anioFiscal);
                if (anioFiscal <= 0) anioFiscal = DateTime.Now.Year;

                int secAnterior = 0;
                string anioEnc = string.Empty;
                AnexoPatrimonialStore.ObtenerServicioAnterior(cs.idCliente ?? 0, cs.idServicio ?? 0, anioFiscal, out secAnterior, out anioEnc);

                string err;
                string jsonAct = AnexoPatrimonialStore.Cargar(cs.sec, out err);
                var lAct = AnexoPatrimonialStore.LeerPayload(jsonAct);
                var lAnt = secAnterior > 0 ? AnexoPatrimonialStore.LeerPayload(AnexoPatrimonialStore.Cargar(secAnterior, out err)) : new List<AnexoPatrimonialRegistro>();

                decimal pAct, pAnt, pCrec, pDecr;
                bool reqJust;
                string justAct;
                AnexoPatrimonialStore.CalcularVariacionPatrimonial(lAct, lAnt, out pAct, out pAnt, out pCrec, out pDecr, out reqJust, out justAct);

                var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
                estado.RequiereJustificacion = reqJust;
                estado.JustificacionVariacion = justAct;

                // Las categorías sin registros se consideran validadas automáticamente
                var compDin = AnexoPatrimonialStore.CompararCategoria("A", lAct, lAnt);
                var compCap = AnexoPatrimonialStore.CompararCategoria("B", lAct, lAnt);
                var compCob = AnexoPatrimonialStore.CompararCategoria("C", lAct, lAnt);
                var compMue = AnexoPatrimonialStore.CompararCategoria("D", lAct, lAnt);
                var compVeh = AnexoPatrimonialStore.CompararCategoria("E", lAct, lAnt);
                var compDer = AnexoPatrimonialStore.CompararCategoria("F", lAct, lAnt);
                var compInm = AnexoPatrimonialStore.CompararCategoria("G", lAct, lAnt);
                var compOtr = AnexoPatrimonialStore.CompararCategoria("H", lAct, lAnt);
                var compPas = AnexoPatrimonialStore.CompararCategoria("I", lAct, lAnt);

                if (compDin.Count == 0) estado.DineroConfirmado = true;
                if (compCap.Count == 0) estado.CapitalConfirmado = true;
                if (compCob.Count == 0) estado.CobrarConfirmado = true;
                if (compMue.Count == 0) estado.MueblesConfirmado = true;
                if (compVeh.Count == 0) estado.VehiculosConfirmado = true;
                if (compDer.Count == 0) estado.DerechosConfirmado = true;
                if (compInm.Count == 0) estado.InmueblesConfirmado = true;
                if (compOtr.Count == 0) estado.OtrosActivosConfirmado = true;
                if (compPas.Count == 0) estado.PasivosConfirmado = true;

                if (!estado.DineroConfirmado || !estado.CapitalConfirmado || !estado.CobrarConfirmado ||
                    !estado.MueblesConfirmado || !estado.VehiculosConfirmado || !estado.DerechosConfirmado ||
                    !estado.InmueblesConfirmado || !estado.OtrosActivosConfirmado || !estado.PasivosConfirmado)
                {
                    MostrarMensaje("Debe confirmar la valoración de todas las categorías patrimoniales requeridas.", false);
                    return;
                }

                if (reqJust && string.IsNullOrWhiteSpace(justAct))
                {
                    MostrarMensaje("Debe registrar la justificación de la variación patrimonial antes de confirmar el análisis.", false);
                    return;
                }

                estado.AnalisisConfirmado = true;
                estado.ConfirmadoPor = UsuarioActualNombre;
                estado.FechaConfirmacion = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

                string error;
                if (AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error))
                {
                    MostrarMensaje("✓ Análisis confirmado exitosamente. Se ha habilitado la descarga del archivo ZIP.", true);
                }
                else
                {
                    MostrarMensaje("Error al confirmar el análisis: " + error, false);
                }
                CargarDatosAnalisis();
            }
        }

        protected void btnDescargarZip_Click(object sender, EventArgs e)
        {
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            if (!estado.AnalisisConfirmado && !estado.ArchivoGenerado && !estado.PuedeConfirmarAnalisis)
            {
                MostrarMensaje("Debe completar la validación de las categorías antes de generar el archivo ZIP.", false);
                return;
            }

            string nombreZip;
            byte[] zipBytes;
            string error;
            if (!AnexoPatrimonialStore.GenerarZipDecPat(SecServicio, out nombreZip, out zipBytes, out error))
            {
                MostrarMensaje("Error al generar el archivo ZIP: " + error, false);
                return;
            }

            try { ServicioArchivos.Guardar(SecServicio, "Anexo_patrimonial_DIMM.zip", zipBytes); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Archivo patrimonial {0}: {1}", SecServicio, ex.GetType().Name);
                MostrarMensaje("No fue posible archivar el ZIP. Intente nuevamente.", false);
                return;
            }

            // Marcar como generado y análisis confirmado
            estado.ArchivoGenerado = true;
            estado.FechaArchivo = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            estado.AnalisisConfirmado = true;
            if (string.IsNullOrWhiteSpace(estado.ConfirmadoPor))
                estado.ConfirmadoPor = UsuarioActualNombre;
            if (string.IsNullOrWhiteSpace(estado.FechaConfirmacion))
                estado.FechaConfirmacion = DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

            AnexoPatrimonialStore.GuardarEstadoAnalisis(SecServicio, estado, UsuarioActualId, out error);

            // Guardar temporalmente en sesión para la descarga inmediata por iframe
            Session["DecPatZip_" + SecServicio] = zipBytes;
            Session["DecPatZipName_" + SecServicio] = nombreZip;

            // Recargar datos para que la UI se actualice completamente (se habilite botón finalizar servicio)
            CargarDatosAnalisis();
            MostrarMensaje("✓ Archivo ZIP generado exitosamente. Se ha habilitado la opción de finalizar el servicio.", true);

            // Iniciar descarga en cliente mediante iframe invisible (evita que el loader se quede pegado)
            string downloadUrl = ResolveUrl(string.Format(CultureInfo.InvariantCulture, "~/GestionTributaria/AnexoPatrimonialAnalisis.aspx?idServicio={0}&action=downloadZip", SecServicio));
            ScriptManager.RegisterStartupScript(this, GetType(), "triggerZipDownload",
                "descargarArchivoEnIframe('" + downloadUrl + "');", true);
        }

        private void DescargarZipBinario()
        {
            byte[] zipBytes = Session["DecPatZip_" + SecServicio] as byte[];
            string nombreZip = Session["DecPatZipName_" + SecServicio] as string;

            if (zipBytes == null || string.IsNullOrEmpty(nombreZip))
            {
                string error;
                if (!AnexoPatrimonialStore.GenerarZipDecPat(SecServicio, out nombreZip, out zipBytes, out error))
                {
                    Response.Clear();
                    Response.Write("Error al generar el archivo ZIP: " + error);
                    Response.End();
                    return;
                }
            }

            Response.Clear();
            Response.ContentType = "application/zip";
            Response.AddHeader("content-disposition", "attachment; filename=\"" + nombreZip + "\"");
            Response.BinaryWrite(zipBytes);
            Response.Flush();
            Response.End();
        }

        protected void btnFinalizarServicio_Click(object sender, EventArgs e)
        {
            var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(SecServicio);
            if (!estado.PuedeFinalizar && !estado.ArchivoGenerado)
            {
                MostrarMensaje("Para finalizar el servicio es obligatorio haber generado y descargado el archivo ZIP oficial.", false);
                return;
            }

            try { ServicioArchivos.Generar(SecServicio); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Archivo del servicio {0}: {1}", SecServicio, ex.GetType().Name);
                MostrarMensaje("No fue posible archivar los documentos. Intente nuevamente antes de finalizar.", false);
                return;
            }
            if (VentasFlujoService.FinalizarVenta(SecServicio, UsuarioActualId))
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cs = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == SecServicio);
                    if (cs != null)
                    {
                        cs.observacionAnalisis = "Anexo Patrimonial validado y confirmado por " + UsuarioActualNombre + ". Archivo ZIP generado.";
                        cs.fechaAnalisis = DateTime.Now.Date;
                        db.SaveChanges();
                    }
                }

                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx");
                return;
            }
            else
            {
                MostrarMensaje("No fue posible finalizar el servicio.", false);
            }
        }

        private void MostrarMensaje(string mensaje, bool exito)
        {
            pnlMensajeGeneral.Visible = true;
            lblMensajeGeneral.Text = mensaje;
            if (exito)
            {
                pnlMensajeGeneral.BackColor = System.Drawing.Color.FromArgb(240, 253, 244);
                lblMensajeGeneral.ForeColor = System.Drawing.Color.FromArgb(22, 101, 52);
                pnlMensajeGeneral.BorderColor = System.Drawing.Color.FromArgb(187, 247, 208);
                pnlMensajeGeneral.BorderStyle = BorderStyle.Solid;
                pnlMensajeGeneral.BorderWidth = 1;
            }
            else
            {
                pnlMensajeGeneral.BackColor = System.Drawing.Color.FromArgb(254, 242, 242);
                lblMensajeGeneral.ForeColor = System.Drawing.Color.FromArgb(153, 27, 27);
                pnlMensajeGeneral.BorderColor = System.Drawing.Color.FromArgb(254, 202, 202);
                pnlMensajeGeneral.BorderStyle = BorderStyle.Solid;
                pnlMensajeGeneral.BorderWidth = 1;
            }
        }
    }
}
