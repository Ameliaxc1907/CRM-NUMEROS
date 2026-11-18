using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class ProyeccionGastosAnalisis : Page
    {
        private ProyeccionGastosStore.Caso caso;
        private ProyeccionGastosMotor.Parametros parametros;
        private List<ProyeccionGastosStore.Trabajador> trabajadores;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        protected int CasoId { get { int id; return int.TryParse(Request.QueryString["idServicio"], out id) ? id : 0; } }
        private int UsuarioId { get { int id; return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0; } }
        private int Perfil { get { int id; return int.TryParse(Convert.ToString(Session["tipouser"]), out id) ? id : 0; } }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioId <= 0) { Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx"); return; }
            try
            {
                caso = ProyeccionGastosStore.ObtenerCaso(CasoId);
                ProyeccionGastosStore.ValidarAcceso(caso, UsuarioId, Perfil, false);
                int clienteUrl;
                if (int.TryParse(Request.QueryString["idCli"], out clienteUrl) && clienteUrl != caso.ClienteId)
                    throw new InvalidOperationException("El cliente no corresponde a este caso.");
                parametros = caso.AnioFiscal.HasValue ? ProyeccionGastosStore.ObtenerParametros(caso.AnioFiscal.Value) : null;
                trabajadores = ProyeccionGastosStore.Listar(CasoId);
                if (!IsPostBack)
                {
                    var cabecera = ProyeccionGastosStore.ObtenerCabecera(CasoId);
                    txtRuc.Text = cabecera != null ? cabecera.RucEmpleador :
                        (caso.IdentificacionCliente.Length == 13 ? caso.IdentificacionCliente : "");
                    txtEmpleador.Text = cabecera != null ? cabecera.NombreEmpleador : caso.Cliente;
                    hfTab.Value = "trabajadores";
                    LimpiarEditor();
                }
                Refrescar();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Proyección de Gastos: " + ex.GetType().Name + " - " + ex.Message);
                Mostrar("No se pudo cargar esta gestión: " + ex.Message, true);
                Bloquear();
            }
        }

        private void Bloquear()
        {
            btnNuevo.Enabled = btnGuardar.Enabled = btnCalcular.Enabled = btnValidar.Enabled = btnFinalizar.Enabled = btnImportarRdep.Enabled = false;
            pnlRdep.Visible = pnlRdepModal.Visible = false;
        }

        private static string E(string texto) { return HttpUtility.HtmlEncode(texto ?? ""); }
        private static string Moneda(decimal? valor) { return valor.HasValue ? "$ " + valor.Value.ToString("N2", new CultureInfo("es-EC")) : "—"; }
        protected string FormatoImporte(object valor)
        {
            return valor == null || valor == DBNull.Value ? "—" : Moneda(Convert.ToDecimal(valor, Inv));
        }

        protected string ParametrosVista()
        {
            if (parametros == null) return "null";
            return new JavaScriptSerializer().Serialize(new
            {
                canasta = parametros.CanastaEnero,
                porcentaje = parametros.PorcentajeRebaja,
                factores = new[] { parametros.Factor0Cargas, parametros.Factor1Carga, parametros.Factor2Cargas,
                    parametros.Factor3Cargas, parametros.Factor4Cargas, parametros.Factor5OMas },
                especial = parametros.FactorCondicionEspecial
            });
        }

        private void Refrescar()
        {
            caso = ProyeccionGastosStore.ObtenerCaso(CasoId);
            ProyeccionGastosStore.ValidarAcceso(caso, UsuarioId, Perfil, false);
            trabajadores = ProyeccionGastosStore.Listar(CasoId);
            parametros = caso.AnioFiscal.HasValue ? ProyeccionGastosStore.ObtenerParametros(caso.AnioFiscal.Value) : null;
            CompletarVistaPrevia();
            litCliente.Text = E(caso.Cliente);
            litRuc.Text = E(txtRuc.Text.Length > 0 ? txtRuc.Text : "Pendiente");
            litAnio.Text = caso.AnioFiscal.HasValue ? caso.AnioFiscal.Value.ToString(Inv) : "AÑO FISCAL PENDIENTE";
            litEstado.Text = caso.Editable ? "En Análisis" : "Consulta / finalizado";
            pnlAnioPendiente.Visible = !caso.AnioFiscal.HasValue;
            pnlSinParametros.Visible = caso.AnioFiscal.HasValue && parametros == null;
            litAnioSinParametro.Text = caso.AnioFiscal.HasValue ? caso.AnioFiscal.Value.ToString(Inv) : "";
            bool editable = caso.Editable && caso.AnioFiscal.HasValue;
            btnNuevo.Enabled = btnGuardar.Enabled = editable;
            btnCalcular.Enabled = btnValidar.Enabled = btnFinalizar.Enabled = editable && parametros != null;
            foreach (var c in new WebControl[] { ddlTipo,txtIdentificacion,txtApellidos,txtNombres,txtRuc,txtEmpleador,
                txtCiudad,txtFecha,txtIngresoEste,txtIngresoOtros,txtVivienda,txtEducacion,txtSalud,txtVestimenta,
                txtAlimentacion,txtTurismo,ddlEspecial,txtCargas }) c.Enabled = editable;
            repTrabajadores.DataSource = trabajadores;
            repTrabajadores.DataBind();
            foreach (RepeaterItem item in repTrabajadores.Items)
                ((LinkButton)item.FindControl("btnEliminarTrabajador")).Enabled = caso.Editable;
            litVacio.Text = trabajadores.Count == 0 ? "<p class='pg-note'>Todavía no hay trabajadores en este caso.</p>" : "";
            CargarCandidatos(editable);
            int id; int.TryParse(hfTrabajador.Value, out id);
            var elegido = trabajadores.FirstOrDefault(t => t.Id == id);
            litFichaNombre.Text = elegido == null ? "· Nuevo trabajador" : "· " + E((elegido.Apellidos + " " + elegido.Nombres).Trim());
            CargarResumen(elegido);
            litFormulario.Text = elegido == null ? "<p>Seleccione un trabajador de la lista para ver su formulario.</p>" : Formulario(elegido);
        }

        private void CompletarVistaPrevia()
        {
            foreach (var t in trabajadores)
            {
                if (!t.TotalIngresos.HasValue && (t.IngresoEsteEmpleador.HasValue || t.IngresoOtrosEmpleadores.HasValue))
                    t.TotalIngresos = t.IngresoEsteEmpleador.GetValueOrDefault() + t.IngresoOtrosEmpleadores.GetValueOrDefault();
                if (!t.TotalGastos.HasValue && (t.GastoVivienda.HasValue || t.GastoEducacionArteCultura.HasValue ||
                    t.GastoSalud.HasValue || t.GastoVestimenta.HasValue || t.GastoAlimentacion.HasValue || t.GastoTurismo.HasValue))
                    t.TotalGastos = t.GastoVivienda.GetValueOrDefault() + t.GastoEducacionArteCultura.GetValueOrDefault() +
                        t.GastoSalud.GetValueOrDefault() + t.GastoVestimenta.GetValueOrDefault() +
                        t.GastoAlimentacion.GetValueOrDefault() + t.GastoTurismo.GetValueOrDefault();
                if (t.RebajaProyectada.HasValue || t.ParametroId.HasValue || !t.TotalGastos.HasValue ||
                    !t.NumeroCargas.HasValue || !t.CondicionEspecial.HasValue || parametros == null || !caso.AnioFiscal.HasValue) continue;
                try
                {
                    t.RebajaProyectada = ProyeccionGastosMotor.Calcular(new ProyeccionGastosMotor.Entrada
                    {
                        AnioFiscal = caso.AnioFiscal.Value, NumeroCargas = t.NumeroCargas.Value,
                        CondicionEspecial = t.CondicionEspecial.Value, GastoVivienda = t.GastoVivienda.GetValueOrDefault(),
                        GastoEducacionArteCultura = t.GastoEducacionArteCultura.GetValueOrDefault(),
                        GastoSalud = t.GastoSalud.GetValueOrDefault(), GastoVestimenta = t.GastoVestimenta.GetValueOrDefault(),
                        GastoAlimentacion = t.GastoAlimentacion.GetValueOrDefault(), GastoTurismo = t.GastoTurismo.GetValueOrDefault()
                    }, parametros).Rebaja;
                }
                catch (InvalidOperationException) { /* El borrador sigue pendiente de cálculo confirmado. */ }
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            if (trabajadores == null) return;
            int seleccionado; int.TryParse(hfTrabajador.Value, out seleccionado);
            foreach (var lista in new[] { ddlTrabajadorCalculo, ddlTrabajadorFormulario })
            {
                lista.Items.Clear();
                lista.Items.Add(new ListItem("Seleccione trabajador", "0"));
                foreach (var t in trabajadores)
                    lista.Items.Add(new ListItem((t.Apellidos + " " + t.Nombres).Trim() + " · " + t.Identificacion, t.Id.ToString(Inv)));
                if (lista.Items.FindByValue(seleccionado.ToString(Inv)) != null)
                    lista.SelectedValue = seleccionado.ToString(Inv);
            }
        }

        private void CargarCandidatos(bool editable)
        {
            pnlRdep.Visible = pnlRdepModal.Visible = false;
            btnImportarRdep.Enabled = false;
            if (!editable || !caso.AnioFiscal.HasValue) return;
            var candidatos = ProyeccionGastosStore.CandidatosRdep(CasoId);
            bool disponibles = candidatos.Any(c => !c.YaRegistrado || c.PuedeCompletar);
            pnlRdep.Visible = pnlRdepModal.Visible = disponibles;
            btnImportarRdep.Enabled = disponibles;
            if (!disponibles) return;
            var html = new StringBuilder();
            var repetidos = new HashSet<string>(candidatos.GroupBy(c => ProyeccionGastosStore.Clave(c.TipoIdentificacion, c.Identificacion))
                .Where(g => g.Count() > 1).Select(g => g.Key), StringComparer.Ordinal);
            foreach (var c in candidatos)
            {
                string id = c.Id.ToString(Inv);
                string disabled = c.YaRegistrado && !c.PuedeCompletar ? " disabled='disabled'" : "";
                string conflicto = repetidos.Contains(ProyeccionGastosStore.Clave(c.TipoIdentificacion, c.Identificacion)) ? " data-conflict='1'" : "";
                html.Append("<tr><td><input type='checkbox' name='pgRdepSel' value='").Append(id).Append("'").Append(disabled)
                    .Append(conflicto).Append(" onchange='pgRdepSeleccion(this)' /></td><td>").Append(E(c.Identificacion)).Append("</td><td>")
                    .Append(E((c.Apellidos + " " + c.Nombres).Trim())).Append("</td><td>RDEP #")
                    .Append(c.CasoOrigen.ToString(Inv)).Append("</td><td>");
                if (c.NumeroCargas.HasValue)
                    html.Append(c.NumeroCargas.Value.ToString(Inv)).Append(" <label><input type='checkbox' name='pgRdepCargas' value='")
                        .Append(id).Append("'").Append(disabled).Append(" onchange='pgRdepSeleccion(this)' /> Usar valor</label>");
                else html.Append("—");
                html.Append("</td><td>").Append(c.PuedeCompletar ? "Completar importes" : c.YaRegistrado ? "YA REGISTRADO" : "Disponible").Append("</td></tr>");
            }
            litRdepCandidatos.Text = html.ToString();
        }

        private void CargarResumen(ProyeccionGastosStore.Trabajador t)
        {
            bool calculado = t != null && t.ParametroId.HasValue && t.RebajaProyectada.HasValue;
            pnlCalculo.Visible = calculado;
            litCalculoVacio.Text = calculado ? "" : "<p class='pg-note'>Seleccione y calcule un trabajador para ver el desglose.</p>";
            if (!calculado) return;
            litCanasta.Text = Moneda(t.CanastaAplicada);
            litCargas.Text = t.NumeroCargas.HasValue ? t.NumeroCargas.Value.ToString(Inv) +
                (t.CondicionEspecial == true ? " · CONDICIÓN ESPECIAL" : "") : "—";
            litCanastas.Text = t.NumeroCanastas.HasValue ? t.NumeroCanastas.Value.ToString(Inv) : "—";
            litLimite.Text = Moneda(t.LimiteGastos);
            litGastos.Text = Moneda(t.TotalGastos);
            litBase.Text = Moneda(t.BaseRebaja);
            litPorcentaje.Text = t.PorcentajeAplicado.HasValue ? (t.PorcentajeAplicado.Value * 100m).ToString("0.##", Inv) + " %" : "—";
            litResultado.Text = Moneda(t.RebajaProyectada);
        }

        private void LimpiarEditor()
        {
            hfTrabajador.Value = "0"; ddlTipo.SelectedValue = "";
            foreach (var t in new[] { txtIdentificacion,txtApellidos,txtNombres,txtCiudad,txtFecha,txtIngresoEste,
                txtIngresoOtros,txtVivienda,txtEducacion,txtSalud,txtVestimenta,txtAlimentacion,txtTurismo,
                txtTotalIngresos,txtTotalGastos,txtRebaja,txtCargas }) t.Text = "";
            ddlEspecial.SelectedValue = "";
        }

        private static string M(decimal? valor) { return valor.HasValue ? valor.Value.ToString("0.00", Inv) : ""; }
        private void Seleccionar(int id, string tab)
        {
            var t = ProyeccionGastosStore.Listar(CasoId).FirstOrDefault(x => x.Id == id);
            if (t == null) throw new InvalidOperationException("El trabajador no pertenece a este caso.");
            hfTrabajador.Value = id.ToString(Inv);
            ddlTipo.SelectedValue = t.TipoIdentificacion;
            txtIdentificacion.Text = t.Identificacion; txtNombres.Text = t.Nombres; txtApellidos.Text = t.Apellidos;
            txtCiudad.Text = t.Ciudad; txtFecha.Text = t.FechaEntrega.HasValue ? t.FechaEntrega.Value.ToString("yyyy-MM-dd", Inv) : "";
            txtIngresoEste.Text = M(t.IngresoEsteEmpleador); txtIngresoOtros.Text = M(t.IngresoOtrosEmpleadores);
            txtTotalIngresos.Text = M(t.TotalIngresos); txtVivienda.Text = M(t.GastoVivienda);
            txtEducacion.Text = M(t.GastoEducacionArteCultura); txtSalud.Text = M(t.GastoSalud);
            txtVestimenta.Text = M(t.GastoVestimenta); txtAlimentacion.Text = M(t.GastoAlimentacion);
            txtTurismo.Text = M(t.GastoTurismo); txtTotalGastos.Text = M(t.TotalGastos);
            ddlEspecial.SelectedValue = t.CondicionEspecial.HasValue ? (t.CondicionEspecial.Value ? "SI" : "NO") : "";
            txtCargas.Text = t.NumeroCargas.HasValue ? t.NumeroCargas.Value.ToString(Inv) : "";
            txtRebaja.Text = M(t.RebajaProyectada);
            hfTab.Value = tab;
            Refrescar();
        }

        protected void repTrabajadores_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            try
            {
                int id = Convert.ToInt32(e.CommandArgument, Inv);
                if (e.CommandName == "Eliminar")
                {
                    ProyeccionGastosStore.EliminarTrabajador(CasoId, id, UsuarioId, Perfil);
                    if (hfTrabajador.Value == id.ToString(Inv)) LimpiarEditor();
                    hfTab.Value = "trabajadores";
                    Refrescar();
                    Mostrar("Trabajador eliminado solo de esta Proyección de Gastos.", false);
                }
                else Seleccionar(id, e.CommandName == "Formulario" ? "formulario" : "proyeccion");
            }
            catch (Exception ex) { Mostrar(ex.Message, true); }
        }

        protected void ddlTrabajadorCalculo_SelectedIndexChanged(object sender, EventArgs e)
        {
            CambiarTrabajador(ddlTrabajadorCalculo, "calculo");
        }

        protected void ddlTrabajadorFormulario_SelectedIndexChanged(object sender, EventArgs e)
        {
            CambiarTrabajador(ddlTrabajadorFormulario, "formulario");
        }

        private void CambiarTrabajador(DropDownList lista, string tab)
        {
            try
            {
                int id;
                if (int.TryParse(lista.SelectedValue, out id) && id > 0) Seleccionar(id, tab);
                else { LimpiarEditor(); hfTab.Value = tab; Refrescar(); }
            }
            catch (Exception ex) { Mostrar(ex.Message, true); }
        }

        protected void btnNuevo_Click(object sender, EventArgs e)
        {
            LimpiarEditor(); hfTab.Value = "proyeccion"; Refrescar();
        }

        private static decimal? LeerDinero(string texto, string campo)
        {
            texto = (texto ?? "").Trim();
            if (texto.Length == 0) return null;
            texto = texto.Replace(" ", "");
            int coma = texto.LastIndexOf(','); int punto = texto.LastIndexOf('.');
            if (coma >= 0 && punto >= 0)
                texto = coma > punto ? texto.Replace(".", "").Replace(',', '.') : texto.Replace(",", "");
            else texto = texto.Replace(',', '.');
            decimal valor;
            if (!decimal.TryParse(texto, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, Inv, out valor) ||
                valor < 0 || decimal.Round(valor, 2) != valor)
                throw new InvalidOperationException("Ingrese " + campo + " como importe positivo con máximo dos decimales.");
            return valor;
        }

        private ProyeccionGastosStore.Trabajador LeerFormulario()
        {
            int id; int.TryParse(hfTrabajador.Value, out id);
            int cargas = 0; DateTime fecha = DateTime.MinValue;
            if (txtCargas.Text.Trim().Length > 0 && (!int.TryParse(txtCargas.Text.Trim(), NumberStyles.None, Inv, out cargas) || cargas < 0))
                throw new InvalidOperationException("Ingrese un número entero de cargas igual o mayor que cero.");
            if (txtFecha.Text.Trim().Length > 0 && !DateTime.TryParseExact(txtFecha.Text.Trim(), "yyyy-MM-dd", Inv, DateTimeStyles.None, out fecha))
                throw new InvalidOperationException("La fecha de entrega no es válida.");
            return new ProyeccionGastosStore.Trabajador
            {
                Id = id, TipoIdentificacion = ddlTipo.SelectedValue, Identificacion = txtIdentificacion.Text,
                Nombres = txtNombres.Text, Apellidos = txtApellidos.Text, Ciudad = txtCiudad.Text,
                FechaEntrega = txtFecha.Text.Trim().Length == 0 ? (DateTime?)null : fecha,
                IngresoEsteEmpleador = LeerDinero(txtIngresoEste.Text, "el ingreso con este empleador"),
                IngresoOtrosEmpleadores = LeerDinero(txtIngresoOtros.Text, "el ingreso con otros empleadores"),
                GastoVivienda = LeerDinero(txtVivienda.Text, "vivienda"),
                GastoEducacionArteCultura = LeerDinero(txtEducacion.Text, "educación, arte y cultura"),
                GastoSalud = LeerDinero(txtSalud.Text, "salud"),
                GastoVestimenta = LeerDinero(txtVestimenta.Text, "vestimenta"),
                GastoAlimentacion = LeerDinero(txtAlimentacion.Text, "alimentación"),
                GastoTurismo = LeerDinero(txtTurismo.Text, "turismo"),
                NumeroCargas = txtCargas.Text.Trim().Length == 0 ? (int?)null : cargas,
                CondicionEspecial = ddlEspecial.SelectedValue == "" ? (bool?)null : ddlEspecial.SelectedValue == "SI"
            };
        }

        private void Guardar(bool calcular)
        {
            try
            {
                int id = ProyeccionGastosStore.Guardar(CasoId, UsuarioId, Perfil, LeerFormulario(), txtRuc.Text, txtEmpleador.Text, calcular);
                Seleccionar(id, calcular ? "calculo" : "proyeccion");
                Mostrar(calcular ? "Cálculo guardado con los parámetros del ejercicio." : "Borrador guardado. Puede salir y volver para continuarlo.", false);
            }
            catch (Exception ex) { Mostrar(ex.Message, true); hfTab.Value = "proyeccion"; }
        }

        protected void btnGuardar_Click(object sender, EventArgs e) { Guardar(false); }
        protected void btnCalcular_Click(object sender, EventArgs e) { Guardar(true); }

        private static List<int> Seleccion(string nombre)
        {
            return (HttpContext.Current.Request.Form.GetValues(nombre) ?? new string[0])
                .SelectMany(s => s.Split(',')).Select(s => { int id; return int.TryParse(s, out id) ? id : 0; })
                .Where(x => x > 0).Distinct().ToList();
        }

        protected void btnImportarRdep_Click(object sender, EventArgs e)
        {
            try
            {
                var cargas = Seleccion("pgRdepCargas");
                int cantidad = ProyeccionGastosStore.ImportarRdep(CasoId, UsuarioId, Perfil,
                    Seleccion("pgRdepSel").Concat(cargas).Distinct(), cargas);
                hfTab.Value = "trabajadores"; Refrescar();
                Mostrar(cantidad > 0 ? cantidad + " trabajador(es) importado(s) o completado(s) en Proyección. Revise los importes y calcule." :
                    "Seleccione al menos un trabajador disponible.", false);
            }
            catch (Exception ex) { Mostrar(ex.Message, true); hfTab.Value = "trabajadores"; }
        }

        protected void btnValidar_Click(object sender, EventArgs e)
        {
            try
            {
                var errores = ProyeccionGastosStore.ValidarFinalizacion(CasoId, UsuarioId, Perfil);
                Mostrar(errores.Count == 0 ? "Los formularios están listos para finalizar." : string.Join(" · ", errores), errores.Count > 0);
                hfTab.Value = "calculo";
            }
            catch (Exception ex) { Mostrar(ex.Message, true); }
        }

        protected void btnFinalizar_Click(object sender, EventArgs e)
        {
            try
            {
                var errores = ProyeccionGastosStore.ValidarFinalizacion(CasoId, UsuarioId, Perfil);
                if (errores.Count > 0) { Mostrar(string.Join(" · ", errores), true); hfTab.Value = "calculo"; return; }
                ServicioArchivos.Generar(CasoId);
                if (!VentasFlujoService.FinalizarVenta(CasoId, UsuarioId))
                    throw new InvalidOperationException("No se pudo finalizar el caso en el flujo de Análisis.");
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { Mostrar(ex.Message, true); }
        }

        private void Mostrar(string texto, bool error)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = error ? "pg-message pg-error" : "pg-message";
            litMensaje.Text = E(texto);
        }

        private string Formulario(ProyeccionGastosStore.Trabajador t)
        {
            var b = new StringBuilder();
            var cabecera = ProyeccionGastosStore.ObtenerCabecera(CasoId);
            string anio = caso.AnioFiscal.HasValue ? caso.AnioFiscal.Value.ToString(Inv) : "AÑO PENDIENTE";
            b.Append("<h2>PROYECCIÓN DE GASTOS PERSONALES</h2>")
                .Append("<p><strong>Ejercicio fiscal: </strong>").Append(E(anio))
                .Append(" &nbsp; <strong>Ciudad: </strong>").Append(E(t.Ciudad))
                .Append(" &nbsp; <strong>Fecha: </strong>").Append(t.FechaEntrega.HasValue ? t.FechaEntrega.Value.ToString("dd/MM/yyyy", Inv) : "Pendiente")
                .Append("</p><table><tr><th>101 · Cédula/pasaporte</th><td>").Append(E(t.Identificacion))
                .Append("</td></tr><tr><th>102 · Apellidos y nombres</th><td>").Append(E((t.Apellidos + " " + t.Nombres).Trim())).Append("</td></tr></table>")
                .Append("<table><tr><th>INGRESOS PROYECTADOS</th><th>USD</th></tr>");
            Fila(b, "103 · Total ingresos con este empleador", t.IngresoEsteEmpleador);
            Fila(b, "104 · Total ingresos con otros empleadores", t.IngresoOtrosEmpleadores);
            Fila(b, "105 · Total ingresos proyectados", t.TotalIngresos);
            b.Append("</table><table><tr><th>GASTOS PROYECTADOS</th><th>USD</th></tr>");
            Fila(b, "106 · Vivienda", t.GastoVivienda); Fila(b, "107 · Educación, arte y cultura", t.GastoEducacionArteCultura);
            Fila(b, "108 · Salud", t.GastoSalud); Fila(b, "109 · Vestimenta", t.GastoVestimenta);
            Fila(b, "110 · Alimentación", t.GastoAlimentacion); Fila(b, "111 · Turismo", t.GastoTurismo);
            Fila(b, "112 · Total gastos proyectados", t.TotalGastos);
            b.Append("</table><table>")
                .Append("<tr><th>113 · Condición especial</th><td>").Append(t.CondicionEspecial.HasValue ? (t.CondicionEspecial.Value ? "Sí" : "No") : "Pendiente").Append("</td></tr>")
                .Append("<tr><th>114 · Cargas familiares</th><td>").Append(t.NumeroCargas.HasValue ? t.NumeroCargas.Value.ToString(Inv) : "Pendiente").Append("</td></tr>");
            Fila(b, "115 · Rebaja proyectada", t.RebajaProyectada);
            b.Append("</table><table><tr><th colspan='2'>IDENTIFICACIÓN DEL AGENTE DE RETENCIÓN</th></tr>")
                .Append("<tr><th>116 · RUC empleador</th><td>").Append(E(cabecera == null ? "" : cabecera.RucEmpleador)).Append("</td></tr>")
                .Append("<tr><th>117 · Nombre empleador</th><td>").Append(E(cabecera == null ? "" : cabecera.NombreEmpleador)).Append("</td></tr></table>")
                .Append("<div class='pg-signatures'><div>Firma empleador / agente de retención</div><div>Firma trabajador</div></div>");
            return b.ToString();
        }

        private static void Fila(StringBuilder b, string etiqueta, decimal? valor)
        {
            b.Append("<tr><th>").Append(E(etiqueta)).Append("</th><td>").Append(Moneda(valor)).Append("</td></tr>");
        }
    }
}
