using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class NominaAnalisis : Page
    {
        private NominaStore.Venta venta;
        private NominaStore.EstadoPeriodo estado;
        private bool puedeEditar;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] Meses = { "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
            "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };

        protected int IdVenta { get { int id; return int.TryParse(Request.QueryString["idServicio"], out id) ? id : 0; } }
        private int UsuarioId { get { int id; return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0; } }
        private string Tab { get { return Convert.ToString(ViewState["NominaTab"]) ?? "empleados"; }
            set { ViewState["NominaTab"] = value; } }
        private string NovedadTab { get { return Convert.ToString(ViewState["NominaNovedadTab"]) ?? "fondo"; }
            set { ViewState["NominaNovedadTab"] = value; } }
        private bool EditorAbierto { get { return Convert.ToBoolean(ViewState["NominaEditor"] ?? false); }
            set { ViewState["NominaEditor"] = value; } }
        private bool NovedadLegado { get { return Convert.ToBoolean(ViewState["NominaNovedadLegado"] ?? false); }
            set { ViewState["NominaNovedadLegado"] = value; } }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioId <= 0) { Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx"); return; }
            if (IdVenta <= 0) { Mensaje("Seleccione una venta de Nómina desde Análisis.", false); Bloquear(); return; }
            try
            {
                venta = NominaStore.ObtenerVenta(IdVenta);
                ValidarAcceso();
                estado = NominaStore.ObtenerEstado(IdVenta);
                puedeEditar = (venta.EstadoProceso == 2 || venta.EstadoProceso == 6) && estado.Estado != "CERRADO";
                if (!IsPostBack) { Tab = "empleados"; NovedadTab = "fondo"; }
                if (NovedadTab == "comisiones") NovedadTab = "fondo";
                foreach (var campo in new[] { txtSueldo,txtSueldoCompleto,txtHorasSemanales,txtHorasDiarias,
                    txtBaseIessOcupacional,txtNovedadImporte,txtNovedadHoras,txtDiasAusencia,txtDiasRemunerados,
                    txtDiasIess,txtValorMedico })
                    campo.Attributes["step"] = "any";
                Refrescar(true, !IsPostBack);
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); Bloquear(); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Nómina: " + ex.GetType().Name + " - " + ex.Message);
                Mensaje("No se pudo cargar la gestión de Nómina. Revise la conexión o los datos de la venta.", false);
                Bloquear();
            }
        }

        private void ValidarAcceso()
        {
            if (venta == null || venta.ClienteId <= 0) throw new InvalidOperationException("La venta no tiene un cliente válido.");
            int clienteUrl;
            if (int.TryParse(Request.QueryString["idCli"], out clienteUrl) && clienteUrl != venta.ClienteId)
                throw new InvalidOperationException("El cliente no corresponde a esta venta.");
            if (string.Equals(venta.EstadoVenta, "COTIZACION", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(venta.EstadoVenta, "ELIMINADO", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La gestión requiere una venta disponible en Análisis.");
            int perfil; int.TryParse(Convert.ToString(Session["tipouser"]), out perfil);
            bool global = perfil == 1 || perfil == 7 || perfil == 13;
            if (!global && perfil != 4 && perfil != 10)
                throw new InvalidOperationException("Su perfil no tiene acceso a esta gestión de Análisis.");
            if (!global && venta.AsignacionUsuario != UsuarioId)
                throw new InvalidOperationException("Ingrese con el analista asignado a esta venta.");
        }

        private void ValidarEdicion()
        {
            venta = NominaStore.ObtenerVenta(IdVenta);
            ValidarAcceso();
            estado = NominaStore.ObtenerEstado(IdVenta);
            if (estado.Estado == "CERRADO" || (venta.EstadoProceso != 2 && venta.EstadoProceso != 6))
                throw new InvalidOperationException("El período no está disponible para edición en Análisis.");
        }

        private void Bloquear()
        {
            btnAgregarEmpleado.Enabled = btnGuardarEmpleado.Enabled = btnGuardarNovedad.Enabled = false;
            btnCalcular.Enabled = btnGuardarBorrador.Enabled = btnCerrar.Enabled = btnFinalizar.Enabled = false;
        }

        private void Refrescar(bool conservarSeleccion, bool rebindLista = true)
        {
            lblCliente.Text = E(venta.Cliente); lblIdentificacion.Text = E(venta.Identificacion);
            lblAnio.Text = venta.Anio.ToString(Inv); lblPaquete.Text = NombrePaquete(venta.ServicioId);
            lblVenta.Text = venta.Id.ToString(Inv); lblPeriodo.Text = Meses[venta.Mes] + " " + venta.Anio;
            lblEstado.Text = estado.Estado == "SIN GUARDAR" ? "Sin guardar" : E(estado.Estado);
            lnkVolver.NavigateUrl = "~/GestionTributaria/PrincipalFlujo.aspx";
            ltAnual.Text = VistaAnual();
            var empleados = NominaStore.ObtenerEmpleados(venta.ClienteId, venta.Anio, venta.Mes);
            // El resumen deja visible a quien todavía no tiene configuración, para completar sus datos.
            repEmpleados.DataSource = empleados.Select(x => {
                var c = x.Configuracion;
                bool esParcial = c != null && c.HorasSemanales < 40m;
                int diasAf = c == null ? 30 : (esParcial ? (int)Math.Floor((30m * c.HorasSemanales) / 40m) : 30);
                decimal? sCompleto = c == null ? (decimal?)null : (c.SueldoReferencialCompleto ?? (esParcial ? (c.SueldoAplicable * 40m / (c.HorasSemanales > 0m ? c.HorasSemanales : 40m)) : c.SueldoAplicable));
                decimal? sIess = c == null ? (decimal?)null : (esParcial ? ((sCompleto ?? c.SueldoAplicable) * c.HorasSemanales / 40m) : c.SueldoAplicable);
                string decimos = c == null ? "—" : ("D13: " + (c.ModalidadD13 == "MENSUAL" ? "Mensual" : "Acumulado") + " · D14: " + (c.ModalidadD14 == "MENSUAL" ? "Mensual" : "Acumulado"));
                string fondo = c == null ? "—" : (c.ModalidadFondo == "ROL" ? "Rol" : "IESS");
                return new {
                    x.Id, x.Identificacion, x.Nombres, x.Apellidos,
                    Tiempo = c == null ? "—" : (esParcial ? "PARCIAL" : "COMPLETO"),
                    Estado = c == null ? "Sin vigencia" : x.Estado,
                    FechaIngreso = c == null ? (DateTime?)null : c.FechaIngreso,
                    FechaSalida = c == null ? null : c.FechaSalida,
                    Departamento = c == null ? "" : c.Departamento,
                    Cargo = c == null ? "" : c.Cargo,
                    HorasSemanales = c == null ? (decimal?)null : c.HorasSemanales,
                    DiasAfiliar = diasAf,
                    SueldoReferencialCompleto = sCompleto,
                    SueldoIess = sIess,
                    SueldoAplicable = c == null ? (decimal?)null : c.SueldoAplicable,
                    AfiliadoIess = c == null ? "—" : c.AfiliadoIess ? "Sí" : "No",
                    D13 = c == null ? "" : c.ModalidadD13,
                    D14 = c == null ? "" : c.ModalidadD14,
                    Decimos = decimos,
                    Fondo = fondo
                };
            }).ToList();
            repEmpleados.DataBind();
            var idsPeriodo = NominaStore.ObtenerTrabajadoresDelPeriodo(venta);
            var disponibles = empleados.Where(x => x.Configuracion != null && idsPeriodo.Contains(x.Id)).ToList();
            RebindTrabajadores(ddlTrabajadorNovedad, disponibles, conservarSeleccion);
            pnlEditorNovedad.Attributes["data-grupo"] = NovedadLegado ? "legacy" : NovedadTab;
            if (Tab == "novedades" && NovedadTab == "sobretiempo")
            {
                var factores = NominaStore.ObtenerFactoresSobretiempo(venta);
                hfFactor50.Value = factores.Item2.ToString("0.############################", Inv);
                hfFactor100.Value = factores.Item3.ToString("0.############################", Inv);
                foreach (var empleado in disponibles)
                {
                    var item = ddlTrabajadorNovedad.Items.FindByValue(empleado.Id.ToString(Inv));
                    if (item == null) continue;
                    var config = empleado.Configuracion;
                    item.Attributes["data-sueldo"] = Numero(config.SueldoReferencialCompleto ?? config.SueldoAplicable);
                    item.Attributes["data-basehora"] = factores.Item1 > 0m && config.HorasSemanales > 0m
                        ? (config.SueldoAplicable / (config.HorasSemanales * factores.Item1)).ToString("0.############################", Inv) : "0";
                }
                var elegido = ddlTrabajadorNovedad.SelectedItem;
                txtSueldoSobretiempo.Text = elegido == null ? "" : (elegido.Attributes["data-sueldo"] ?? "");
            }
            bool calculado = estado.Estado == "CALCULADO" || estado.Estado == "CERRADO";
            var roles = NominaStore.ObtenerRoles(venta.Id);
            RebindTrabajadores(ddlTrabajadorRol, disponibles, conservarSeleccion);
            if (string.IsNullOrEmpty(ddlTrabajadorRol.SelectedValue) && ddlTrabajadorRol.Items.Count > 1)
                ddlTrabajadorRol.SelectedIndex = 1;
            var novedades = NominaStore.ObtenerNovedadesVenta(venta.Id);
            tabEmpleados.Text = "1. Básico · " + disponibles.Count.ToString(Inv);
            tabLista.Text = "2. Lista mensual · " + (disponibles.Count == 0 ? "pendiente" : "lista");
            tabNovedades.Text = "3. Novedades · " + (novedades.Count == 0 ? "sin novedades" : novedades.Count.ToString(Inv));
            tabCalculo.Text = "4. Resumen · " + (calculado ? "calculado" : "pendiente");
            tabRoles.Text = "5. Roles · " + (calculado ? "calculados" : "pendientes");
            tabIess.Text = "6. Valores a reportar";
            BindConceptos(conservarSeleccion);
            foreach (ListItem opcion in ddlNaturaleza.Items)
                opcion.Enabled = opcion.Value == "" ||
                    (NovedadTab == "alimentacion" && new[] { "REMUNERACION", "REEMBOLSO", "ESPECIE_TERCERO" }.Contains(opcion.Value)) ||
                    (NovedadTab == "bonos" && new[] { "REMUNERATIVO", "NO_REMUNERATIVO" }.Contains(opcion.Value));
            if (ddlNaturaleza.SelectedValue == "" && NovedadTab == "alimentacion") Seleccionar(ddlNaturaleza, "REMUNERACION");
            if (ddlNaturaleza.SelectedValue == "" && NovedadTab == "bonos") Seleccionar(ddlNaturaleza, "REMUNERATIVO");
            var grupo = ConceptosGrupo(NovedadTab);
            lblNovedadGrupo.Text = E(NombreGrupo(NovedadTab));
            repNovedades.DataSource = novedades.Where(n => grupo.Contains(n.Concepto)).Select(n => new {
                n.Id, n.Concepto, n.Naturaleza, n.Detalle, n.Referencia, n.Importe, n.Horas, n.DiasAusencia,
                n.FechaAplicacion, Trabajador = NombreTrabajador(empleados, n.EmpleadoId)
            }).ToList();
            repNovedades.DataBind();
            ltNovedadResumen.Text = NovedadTab == "fondo" ? "" : RenderNovedadesGrid(disponibles, novedades, roles,
                NovedadTab, ddlTrabajadorNovedad.ClientID, puedeEditar);
            ltFondo.Text = NovedadTab == "fondo" ? RenderFondo(disponibles, roles, calculado,
                new DateTime(venta.Anio, venta.Mes, DateTime.DaysInMonth(venta.Anio, venta.Mes))) : "";
            pnlFondo.Visible = NovedadTab == "fondo";
            pnlEditorNovedad.Visible = NovedadTab != "fondo";
            foreach (var b in new[] { subFondo, subAlimentacion, subBonos, subSobretiempo, subDescuentos })
                b.CssClass = "nm-subtab" + (b.CommandArgument == NovedadTab ? " nm-subtab--active" : "");
            if (Tab == "lista")
            {
                if (rebindLista)
                {
                    var listaFilas = NominaStore.ObtenerListaMensual(venta, calculado);
                    repListaMensual.DataSource = listaFilas.Select(f => {
                        var emp = empleados.FirstOrDefault(e => e.Id == f.EmpleadoId);
                        return new {
                            f.EmpleadoId,
                            Trabajador = emp != null ? (emp.Apellidos + " " + emp.Nombres) : ("Empleado #" + f.EmpleadoId),
                            Identificacion = emp != null ? emp.Identificacion : "",
                            MesNombre = Meses[venta.Mes] + " " + venta.Anio,
                            f.DiasComputables,
                            f.DiasRemunerados,
                            f.DiasAusencia,
                            f.DiasTrabajadosStr,
                            Observacion = f.Observacion ?? "",
                            f.Estado
                        };
                    }).ToList();
                    repListaMensual.DataBind();
                }
                ltListaAnual.Text = RenderListaAnual(venta.ClienteId, venta.Anio);
            }
            ltResumen.Text = RenderResumen(disponibles, roles);
            ltRolIndividual.Text = RenderRolIndividual(disponibles, roles, novedades, ddlTrabajadorRol.SelectedValue);
            ltRolGeneral.Text = RenderRolGeneral(disponibles, roles);
            lblIessAnio.Text = Meses[venta.Mes] + " " + venta.Anio.ToString(Inv);
            if (Tab == "iess") ltIess.Text = RenderIess(NominaStore.ObtenerHorasIessAnual(venta.ClienteId, venta.Anio)
                .Where(x => x.VentaId == venta.Id && x.Mes == venta.Mes).ToList());
            pnlEmpleados.Visible = Tab == "empleados"; pnlNovedades.Visible = Tab == "novedades";
            pnlLista.Visible = Tab == "lista"; pnlCalculo.Visible = Tab == "calculo";
            pnlRoles.Visible = Tab == "roles"; pnlIess.Visible = Tab == "iess";
            pnlEditorEmpleado.Visible = EditorAbierto && pnlEmpleados.Visible;
            tabEmpleados.CssClass = TabClass("empleados"); tabNovedades.CssClass = TabClass("novedades");
            tabLista.CssClass = TabClass("lista"); tabCalculo.CssClass = TabClass("calculo");
            tabRoles.CssClass = TabClass("roles"); tabIess.CssClass = TabClass("iess");
            btnAgregarEmpleado.Enabled = btnGuardarEmpleado.Enabled = btnGuardarNovedad.Enabled = btnGuardarListaMensual.Enabled = puedeEditar;
            btnCalcular.Enabled = btnGuardarBorrador.Enabled = btnCerrar.Enabled = puedeEditar;
            btnFinalizar.Enabled = estado.Estado == "CERRADO" && (venta.EstadoProceso == 2 || venta.EstadoProceso == 6);
        }

        private string TabClass(string nombre) { return "nm-tab" + (Tab == nombre ? " nm-tab--active" : ""); }
        private static string E(string texto) { return HttpUtility.HtmlEncode(texto ?? ""); }
        private static string Dinero(decimal valor) { return valor.ToString("C2", CultureInfo.GetCultureInfo("es-EC")); }
        private static string Numero(decimal valor) { return valor.ToString("0.######", Inv); }
        private static string NombrePaquete(int id) { return id == 85 ? "Básico" : id == 86 ? "Ideal" : "Premium"; }

        private string VistaAnual()
        {
            var meses = NominaStore.ObtenerAnual(venta.ClienteId, venta.Anio).GroupBy(x => x.Mes).ToDictionary(x => x.Key, x => x.ToList());
            var html = new StringBuilder();
            html.Append("<nav class='nm-year-switch' aria-label='Año de Nómina'><strong>Año:</strong>");
            foreach (var anio in NominaStore.ObtenerAniosCliente(venta.ClienteId))
            {
                string urlAnio = ResolveUrl("~/GestionTributaria/NominaAnalisis.aspx?idServicio=" + anio.Value);
                html.Append("<a href='").Append(HttpUtility.HtmlAttributeEncode(urlAnio)).Append("'")
                    .Append(anio.Key == venta.Anio ? " aria-current='page'" : "")
                    .Append(">").Append(anio.Key).Append("</a>");
            }
            html.Append("</nav><label class='nm-field' for='nmMesVenta'>Mes con venta registrada</label>");
            html.Append("<select id='nmMesVenta' class='nm-month-select' aria-label='Seleccione un mes con venta' onchange=\"if(this.value)location.href=this.value\">");
            foreach (var par in meses.OrderBy(x => x.Key))
            {
                foreach (var caso in par.Value)
                {
                    string url = ResolveUrl("~/GestionTributaria/NominaAnalisis.aspx?idServicio=" + caso.Id);
                    html.Append("<option value='").Append(HttpUtility.HtmlAttributeEncode(url)).Append("'")
                        .Append(caso.Id == venta.Id ? " selected='selected'" : "").Append(">")
                        .Append(E(Meses[par.Key])).Append(" · Caso ").Append(caso.Id.ToString(Inv))
                        .Append(" · ").Append(E(NombrePaquete(caso.ServicioId))).Append(" · ").Append(E(caso.Estado))
                        .Append("</option>");
                }
            }
            return html.Append("</select>").ToString();
        }

        private static void RebindTrabajadores(DropDownList ddl, List<NominaStore.Empleado> empleados, bool conservar)
        {
            string previo = conservar ? (HttpContext.Current.Request.Form[ddl.UniqueID] ?? ddl.SelectedValue) : "";
            ddl.Items.Clear(); ddl.Items.Add(new ListItem("Seleccione trabajador", ""));
            foreach (var e in empleados) ddl.Items.Add(new ListItem(e.Apellidos + " " + e.Nombres + " · " + e.Identificacion, e.Id.ToString(Inv)));
            if (previo.Length > 0 && ddl.Items.FindByValue(previo) != null) ddl.SelectedValue = previo;
        }
        private static string[] ConceptosGrupo(string grupo)
        {
            switch (grupo)
            {
                case "comisiones": return new[] { "COMISION" };
                case "alimentacion": return new[] { "ALIMENTACION" };
                case "bonos": return new[] { "BONO" };
                case "sobretiempo": return new[] { "HORA_25", "HORA_50", "HORA_100" };
                case "descuentos": return new[] { "ANTICIPO", "OTRO_DESCUENTO", "PRESTAMO_HIPOTECARIO",
                    "PRESTAMO_QUIROGRAFARIO", "IMPUESTO_RENTA", "RETENCION_JUDICIAL", "AUSENCIA", "PERMISO_MEDICO" };
                default: return new string[0];
            }
        }
        private static string NombreGrupo(string grupo)
        {
            switch (grupo)
            {
                case "comisiones": return "Comisiones"; case "fondo": return "Fondo de Reserva";
                case "alimentacion": return "Alimentación"; case "bonos": return "Bonos";
                case "sobretiempo": return "Sobretiempo"; default: return "Descuentos";
            }
        }
        private static string GrupoConcepto(string concepto)
        {
            foreach (var grupo in new[] { "comisiones", "alimentacion", "bonos", "sobretiempo", "descuentos" })
                if (ConceptosGrupo(grupo).Contains(concepto)) return grupo;
            return "fondo";
        }
        private void BindConceptos(bool conservar)
        {
            string previo = conservar ? (Request.Form[ddlConcepto.UniqueID] ?? ddlConcepto.SelectedValue) : "";
            ddlConcepto.Items.Clear();
            foreach (var concepto in ConceptosGrupo(NovedadTab))
                ddlConcepto.Items.Add(new ListItem(concepto.Replace('_', ' '), concepto));
            if (ddlConcepto.Items.FindByValue(previo) != null) ddlConcepto.SelectedValue = previo;
        }
        private static string NombreTrabajador(IEnumerable<NominaStore.Empleado> empleados, int id)
        {
            var e = empleados.FirstOrDefault(x => x.Id == id);
            return e == null ? "Trabajador " + id.ToString(Inv) : e.Apellidos + " " + e.Nombres;
        }
        private static decimal Valor(NominaStore.RolEmpleado r, string concepto, string tipo = null)
        {
            return r == null ? 0m : r.Lineas.Where(x => x.Concepto == concepto &&
                (tipo == null || x.Tipo == tipo)).Sum(x => x.Importe);
        }
        private static string Celda(decimal? n, bool dinero = false)
        { return n.HasValue ? E(dinero ? Dinero(n.Value) : Numero(n.Value)) : "—"; }

        private string RenderListaAnual(int cliente, int anio)
        {
            var filas = NominaStore.ObtenerListaAnual(cliente, anio);
            if (filas.Count == 0) return "<div class='nm-muted'>No existen otros períodos registrados para este año.</div>";
            var h = new StringBuilder("<div class='nm-sheet'><table><thead><tr><th style='width:50px;text-align:center'>No.</th><th>Trabajador</th><th>Identificación</th><th>Mes</th><th style='width:120px;text-align:center'>Días trabajados</th><th>Observación</th><th>Estado</th></tr></thead><tbody>");
            int no = 1;
            foreach (var f in filas)
            {
                h.Append("<tr><td style='text-align:center'><strong>").Append(no++).Append("</strong></td><td><strong>")
                    .Append(E(f.Trabajador)).Append("</strong></td><td>").Append(E(f.Identificacion))
                    .Append("</td><td>").Append(E(Meses[f.Mes])).Append(" ").Append(anio.ToString(Inv))
                    .Append("</td><td style='text-align:center'><strong>").Append(f.DiasRemunerados.HasValue ? f.DiasRemunerados.Value.ToString("0.##", Inv) : "—")
                    .Append("</strong></td><td>").Append(E(string.IsNullOrEmpty(f.Observacion) ? "—" : f.Observacion))
                    .Append("</td><td>").Append(E(f.Estado))
                    .Append("</td></tr>");
            }
            return h.Append("</tbody></table></div>").ToString();
        }

        private static string RenderNovedadesGrid(List<NominaStore.Empleado> empleados,
            List<NominaStore.NovedadDatos> novedades, List<NominaStore.RolEmpleado> roles, string grupo,
            string selectorId, bool editable)
        {
            var conceptos = ConceptosGrupo(grupo).Where(x => x != "AUSENCIA").ToArray();
            if (conceptos.Length == 0) return "";
            var h = new StringBuilder("<div class='nm-sheet' style='margin-bottom:15px'><table><thead><tr><th>Trabajador</th>");
            foreach (var co in conceptos)
            {
                string titulo = co == "HORA_25" ? "Horas extras 25 %" : co == "HORA_50" ? "Horas extras 50 %" :
                    co == "HORA_100" ? "Horas extras 100 %" : co == "PERMISO_MEDICO" ? "Días permiso médico" : co.Replace('_', ' ');
                h.Append("<th class='nm-money'>").Append(E(titulo)).Append("</th>");
                if (co == "HORA_25") h.Append("<th class='nm-money'>Sueldo completo</th>");
            }
            if (grupo == "sobretiempo") h.Append("<th class='nm-money'>Valor 50 %</th><th class='nm-money'>Valor 100 %</th>");
            h.Append("<th class='nm-center'>Registros</th>");
            if (editable) h.Append("<th class='nm-center'>Acción</th>");
            h.Append("</tr></thead><tbody>");
            foreach (var emp in empleados)
            {
                var propios = novedades.Where(x => x.EmpleadoId == emp.Id).ToList();
                h.Append("<tr><td><strong>").Append(E(emp.Apellidos + " " + emp.Nombres)).Append("</strong></td>");
                foreach (var co in conceptos)
                {
                    var lineas = propios.Where(x => x.Concepto == co).ToList();
                    string valor = co.StartsWith("HORA_", StringComparison.Ordinal) ?
                        (lineas.Count == 0 ? "—" : Numero(lineas.Sum(x => x.Horas ?? 0m)) + " h") :
                        (co == "AUSENCIA" || co == "PERMISO_MEDICO" ?
                            (lineas.Count == 0 ? "—" : Numero(lineas.Sum(x => x.DiasAusencia ?? 0m)) + " días") :
                            (lineas.Count == 0 ? "—" : Dinero(lineas.Sum(x => x.Importe ?? 0m))));
                    h.Append("<td class='nm-money'>").Append(E(valor)).Append("</td>");
                    if (co == "HORA_25") h.Append("<td class='nm-money'>")
                        .Append(E(Dinero(emp.Configuracion.SueldoReferencialCompleto ?? emp.Configuracion.SueldoAplicable)))
                        .Append("</td>");
                }
                if (grupo == "sobretiempo")
                {
                    var rol = roles.FirstOrDefault(x => x.EmpleadoId == emp.Id);
                    h.Append("<td class='nm-money'>").Append(rol == null ? "—" : E(Dinero(Valor(rol, "HORA_50", "INGRESO"))))
                        .Append("</td><td class='nm-money'>").Append(rol == null ? "—" : E(Dinero(Valor(rol, "HORA_100", "INGRESO"))))
                        .Append("</td>");
                }
                h.Append("<td class='nm-center'>").Append(propios.Count(x => conceptos.Contains(x.Concepto))).Append("</td>");
                if (editable) h.Append("<td class='nm-center'><a class='nm-btn nm-btn--secondary' href='#nmNovedadEditor' onclick=\"document.getElementById('")
                    .Append(HttpUtility.HtmlAttributeEncode(selectorId)).Append("').value='")
                    .Append(emp.Id.ToString(Inv)).Append("';nmCalcularSobretiempo()\">Agregar</a></td>");
                h.Append("</tr>");
            }
            return h.Append("</tbody></table></div>").ToString();
        }

        private static string Antiguedad(DateTime ingreso, DateTime corte)
        {
            if (ingreso > corte) return "Aún no ingresa";
            int meses = (corte.Year - ingreso.Year) * 12 + corte.Month - ingreso.Month - (corte.Day < ingreso.Day ? 1 : 0);
            return (meses / 12).ToString(Inv) + " años · " + (meses % 12).ToString(Inv) + " meses";
        }
        private static string RenderFondo(List<NominaStore.Empleado> empleados,
            List<NominaStore.RolEmpleado> roles, bool calculado, DateTime corte)
        {
            var h = new StringBuilder();
            h.Append("<div class='nm-note'>Estructura correspondiente a Fondo.R del Excel. Se separan datos base, elegibilidad y resultados calculados procedentes de NominaMotor.</div>");
            h.Append("<div class='nm-sheet'><table><thead>");
            h.Append("<tr>");
            h.Append("<th colspan='3' class='nm-th-group'>DATOS BASE</th>");
            h.Append("<th colspan='3' class='nm-th-group'>ELEGIBILIDAD</th>");
            h.Append("<th colspan='5' class='nm-th-group'>RESULTADO CALCULADO</th>");
            h.Append("</tr><tr>");
            h.Append("<th>Trabajador</th><th class='nm-center'>Fecha Ingreso</th><th class='nm-center'>Modalidad</th>");
            h.Append("<th class='nm-center'>Fecha Cálculo</th><th>Antigüedad</th><th class='nm-center'>Aplica Fondo</th>");
            h.Append("<th class='nm-money'>Base Afecta</th><th class='nm-center'>% Fondo</th><th class='nm-money'>Valor Fondo</th><th class='nm-money'>Fondo en Rol</th><th class='nm-money'>Fondo Acumulado</th>");
            h.Append("</tr></thead><tbody>");

            foreach (var emp in empleados)
            {
                var c = emp.Configuracion;
                var r = roles.FirstOrDefault(x => x.EmpleadoId == emp.Id);
                var fondo = r == null ? null : r.Lineas.FirstOrDefault(x => x.Concepto == "FONDO_RESERVA");
                bool aplica = fondo != null && fondo.Importe > 0m;
                string modalidad = c == null ? "—" : (c.ModalidadFondo == "ROL" ? "ROL" : "IESS / Acumulado");

                h.Append("<tr>");
                // DATOS BASE
                h.Append("<td><strong>").Append(E(emp.Apellidos + " " + emp.Nombres)).Append("</strong></td>");
                h.Append("<td class='nm-center'>").Append(c == null ? "—" : E(c.FechaIngreso.ToString("dd/MM/yyyy", Inv))).Append("</td>");
                h.Append("<td class='nm-center'><span class='nm-badge'>").Append(E(modalidad)).Append("</span></td>");

                // ELEGIBILIDAD
                h.Append("<td class='nm-center'>").Append(E(corte.ToString("dd/MM/yyyy", Inv))).Append("</td>");
                h.Append("<td>").Append(c == null ? "—" : E(Antiguedad(c.FechaIngreso, corte))).Append("</td>");
                h.Append("<td class='nm-center'><span class='").Append(!calculado ? "nm-badge nm-badge--muted" : aplica ? "nm-badge" : "nm-badge nm-badge--warning").Append("'>")
                 .Append(!calculado ? "Pendiente" : aplica ? "SÍ" : "NO").Append("</span></td>");

                // RESULTADO CALCULADO
                h.Append("<td class='nm-money'>").Append(fondo != null && fondo.Base.HasValue ? E(Dinero(fondo.Base.Value)) : "—").Append("</td>");
                h.Append("<td class='nm-center'>").Append(fondo != null && fondo.Tasa.HasValue ? E(fondo.Tasa.Value.ToString("0.##%", CultureInfo.GetCultureInfo("es-EC"))) : (aplica ? "8,33%" : "—")).Append("</td>");
                h.Append("<td class='nm-money'><strong>").Append(fondo != null ? E(Dinero(fondo.Importe)) : "—").Append("</strong></td>");
                h.Append("<td class='nm-money'>").Append(fondo != null && fondo.Tipo == "INGRESO" ? E(Dinero(fondo.Importe)) : "—").Append("</td>");
                h.Append("<td class='nm-money'>").Append(fondo != null && fondo.Tipo == "INFORMATIVO" ? E(Dinero(fondo.Importe)) : "—").Append("</td>");
                h.Append("</tr>");
            }
            return h.Append("</tbody></table></div>").ToString();
        }
        private static string RenderDesglose(List<NominaStore.RolEmpleado> roles, string empleado)
        {
            if (string.IsNullOrEmpty(empleado))
                return "<div class='nm-empty' style='margin-top:12px'>Seleccione un trabajador.</div>";
            var r = roles.FirstOrDefault(x => x.EmpleadoId.ToString(Inv) == empleado);
            if (r == null) return "<div class='nm-empty' style='margin-top:12px'>Aún no hay un cálculo vigente para este trabajador. Pulse Calcular / recalcular para generar el desglose.</div>";
            var h = new StringBuilder("<div class='nm-table-wrap' style='margin-top:12px'><table><thead><tr><th>Concepto</th><th>Tipo</th><th>Base</th><th>Cantidad</th><th>Factor / tasa</th><th>Importe</th><th>Regla</th></tr></thead><tbody>");
            foreach (var l in r.Lineas)
                h.Append("<tr><td>").Append(E(l.Concepto)).Append("</td><td>").Append(E(l.Tipo)).Append("</td><td>")
                    .Append(l.Base.HasValue ? E(Numero(l.Base.Value)) : "—").Append("</td><td>")
                    .Append(l.Cantidad.HasValue ? E(Numero(l.Cantidad.Value)) : "—").Append("</td><td>")
                    .Append(l.Tasa.HasValue ? E(Numero(l.Tasa.Value)) : "—").Append("</td><td>")
                    .Append(E(Dinero(l.Importe))).Append("</td><td>").Append(E(l.Regla)).Append("</td></tr>");
            return h.Append("</tbody></table></div>").ToString();
        }

        private static readonly string[][] IngresosResumen = {
            new[] { "Sueldo", "SUELDO", "INGRESO" }, new[] { "Comisiones", "COMISION", "INGRESO" },
            new[] { "Fondo rol", "FONDO_RESERVA", "INGRESO" }, new[] { "Bonos", "BONO", "INGRESO" },
            new[] { "Alimentación", "ALIMENTACION", "INGRESO" }, new[] { "Horas 50 %", "HORA_50", "INGRESO" },
            new[] { "Horas 100 %", "HORA_100", "INGRESO" }, new[] { "D13 pago", "D13", "INGRESO" },
            new[] { "D14 pago", "D14", "INGRESO" } };
        private static readonly string[][] EgresosResumen = {
            new[] { "IESS personal", "IESS_PERSONAL", "EGRESO" },
            new[] { "IR", "IMPUESTO_RENTA", "EGRESO" }, new[] { "Otros", "OTRO_DESCUENTO", "EGRESO" },
            new[] { "Anticipos", "ANTICIPO", "EGRESO" }, new[] { "Quirografario", "PRESTAMO_QUIROGRAFARIO", "EGRESO" },
            new[] { "Hipotecario", "PRESTAMO_HIPOTECARIO", "EGRESO" },
            new[] { "Retención judicial", "RETENCION_JUDICIAL", "EGRESO" } };
        private static readonly string[][] InformativosResumen = {
            new[] { "IESS patronal", "IESS_PATRONAL", "COSTO_PATRONAL" },
            new[] { "Salud parcial", "IESS_SALUD_PARCIAL", "COSTO_PATRONAL" },
            new[] { "D13 devengado", "D13", "INFORMATIVO" }, new[] { "D14 devengado", "D14", "INFORMATIVO" },
            new[] { "Fondo acumulado", "FONDO_RESERVA", "INFORMATIVO" },
            new[] { "Alimentación especie", "ALIMENTACION", "INFORMATIVO" } };

        private static string RenderTablaConceptos(List<NominaStore.Empleado> empleados,
            List<NominaStore.RolEmpleado> roles, bool rolGeneral)
        {
            var ingresos = rolGeneral ? new[] { IngresosResumen[0], IngresosResumen[1], IngresosResumen[3],
                IngresosResumen[4], IngresosResumen[2], IngresosResumen[7], IngresosResumen[8],
                IngresosResumen[5], IngresosResumen[6] } : IngresosResumen;
            var h = new StringBuilder("<div " + (rolGeneral ? "id='nmRolGeneralDoc' " : "") + "class='nm-sheet" + (rolGeneral ? " nm-general" : "") + "' style='margin-top:15px'><table><thead><tr><th class='nm-group-head' rowspan='2'>Trabajador</th><th class='nm-group-head' rowspan='2'>Días</th><th class='nm-group-head' colspan='")
                .Append(ingresos.Length + 1).Append("'>Ingresos / beneficios</th><th class='nm-group-head' colspan='")
                .Append(EgresosResumen.Length + 1).Append("'>Egresos / descuentos</th><th class='nm-group-head' rowspan='2'>Líquido</th><th class='nm-group-head' colspan='")
                .Append(InformativosResumen.Length).Append("'>Aportes e informativos</th></tr><tr>");
            foreach (var col in ingresos) h.Append("<th>").Append(E(col[0])).Append("</th>");
            h.Append("<th>Total ingresos</th>");
            foreach (var col in EgresosResumen) h.Append("<th>").Append(E(col[0])).Append("</th>");
            h.Append("<th>Total egresos</th>");
            foreach (var col in InformativosResumen) h.Append("<th>").Append(E(col[0])).Append("</th>");
            h.Append("</tr></thead><tbody>");
            foreach (var emp in empleados)
            {
                var r = roles.FirstOrDefault(x => x.EmpleadoId == emp.Id);
                h.Append("<tr><td>").Append(E(r == null ? emp.Apellidos + " " + emp.Nombres : r.Apellidos + " " + r.Nombres)).Append("<br/><small>")
                    .Append(E(r == null ? emp.Identificacion : r.Identificacion)).Append("</small></td><td>").Append(r == null ? "—" : E(Numero(r.Dias)))
                    .Append("</td>");
                foreach (var col in ingresos) h.Append("<td class='nm-money'>").Append(r == null ? "—" : E(Dinero(Valor(r, col[1], col[2])))).Append("</td>");
                h.Append("<td class='nm-money'><strong>").Append(r == null ? "—" : E(Dinero(r.Ingresos))).Append("</strong></td>");
                foreach (var col in EgresosResumen) h.Append("<td class='nm-money'>").Append(r == null ? "—" : E(Dinero(Valor(r, col[1], col[2])))).Append("</td>");
                h.Append("<td class='nm-money'><strong>").Append(r == null ? "—" : E(Dinero(r.Egresos))).Append("</strong></td><td class='nm-money'><strong>")
                    .Append(r == null ? "—" : E(Dinero(r.Liquido))).Append("</strong></td>");
                foreach (var col in InformativosResumen) h.Append("<td class='nm-money'>").Append(r == null ? "—" : E(Dinero(Valor(r, col[1], col[2])))).Append("</td>");
                h.Append("</tr>");
            }
            if (roles.Count > 0) h.Append("<tr><th>Total del mes</th><th></th><td colspan='")
                .Append(ingresos.Length).Append("'></td><th class='nm-money'>")
                .Append(E(Dinero(roles.Sum(x => x.Ingresos)))).Append("</th><td colspan='")
                .Append(EgresosResumen.Length).Append("'></td><th class='nm-money'>")
                .Append(E(Dinero(roles.Sum(x => x.Egresos)))).Append("</th><th class='nm-money'>")
                .Append(E(Dinero(roles.Sum(x => x.Liquido)))).Append("</th><td colspan='")
                .Append(InformativosResumen.Length).Append("'></td></tr>");
            return h.Append("</tbody></table></div>").ToString();
        }
        private static string RenderResumen(List<NominaStore.Empleado> empleados, List<NominaStore.RolEmpleado> roles)
        { return RenderTablaConceptos(empleados, roles, false); }

        private string RenderRolIndividual(List<NominaStore.Empleado> empleados,
            List<NominaStore.RolEmpleado> roles, List<NominaStore.NovedadDatos> novedades, string empleado)
        {
            if (string.IsNullOrEmpty(empleado))
                return "<div class='nm-empty' style='margin-top:12px'>Seleccione un trabajador.</div>";
            int id; if (!int.TryParse(empleado, out id)) return "";
            var emp = empleados.FirstOrDefault(x => x.Id == id);
            if (emp == null) return "";
            var r = roles.FirstOrDefault(x => x.EmpleadoId == id);
            var c = emp.Configuracion;
            var h = new StringBuilder();
            h.Append("<article id='nmRolIndividualDoc' class='nm-document'>");
            h.Append("<div class='nm-document-title'>Rol Individual de Pagos</div>");
            if (r == null) h.Append("<div class='nm-pending' style='margin-bottom:12px'>PENDIENTE DE CÁLCULO · valores estimados</div>");
            h.Append("<div class='nm-context'>");
            h.Append("<span><strong>Empleador:</strong> ").Append(E(venta.Cliente)).Append("</span>");
            h.Append("<span><strong>Período:</strong> ").Append(E(Meses[venta.Mes] + " " + venta.Anio)).Append("</span>");
            h.Append("<span><strong>Caso:</strong> ").Append(venta.Id.ToString(Inv)).Append("</span>");
            h.Append("<span><strong>Trabajador:</strong> ").Append(E(emp.Apellidos + " " + emp.Nombres)).Append("</span>");
            h.Append("<span><strong>Cédula / ID:</strong> ").Append(E(emp.Identificacion)).Append("</span>");
            h.Append("<span><strong>Cargo:</strong> ").Append(E(r == null ? (c == null ? "—" : c.Cargo) : r.Cargo)).Append("</span>");
            h.Append("<span><strong>Departamento:</strong> ").Append(E(r == null ? (c == null ? "—" : c.Departamento) : r.Departamento)).Append("</span>");
            h.Append("<span><strong>Fecha Ingreso:</strong> ").Append(r != null && r.FechaIngreso.HasValue ? E(r.FechaIngreso.Value.ToString("dd/MM/yyyy", Inv)) : c == null ? "—" : E(c.FechaIngreso.ToString("dd/MM/yyyy", Inv))).Append("</span>");
            h.Append("<span><strong>Días remunerados:</strong> <strong>").Append(r == null ? "—" : E(Numero(r.Dias))).Append("</strong></span>");
            h.Append("</div>");

            h.Append("<div class='nm-document-grid' style='margin-top:16px'>");

            // INGRESOS
            h.Append("<div class='nm-rol-box'><h3>INGRESOS</h3><table class='nm-rol-table'><tbody>");
            var colsIngresos = new[] {
                IngresosResumen[0], IngresosResumen[5], IngresosResumen[6], IngresosResumen[2],
                IngresosResumen[1], IngresosResumen[3], IngresosResumen[4], IngresosResumen[7], IngresosResumen[8]
            };
            foreach (var col in colsIngresos)
            {
                decimal val = r == null ? 0m : Valor(r, col[1], col[2]);
                h.Append("<tr><td class='nm-concept'>").Append(E(col[0]))
                 .Append("</td><td class='nm-money'>").Append(r == null ? "—" : E(Dinero(val)))
                 .Append("</td></tr>");
            }
            h.Append("<tr class='nm-total-row'><th>TOTAL INGRESOS</th><th class='nm-money'>")
             .Append(r == null ? "—" : E(Dinero(r.Ingresos)))
             .Append("</th></tr></tbody></table></div>");

            // EGRESOS
            h.Append("<div class='nm-rol-box'><h3>EGRESOS / DESCUENTOS</h3><table class='nm-rol-table'><tbody>");
            foreach (var col in EgresosResumen)
            {
                decimal val = r == null ? 0m : Valor(r, col[1], col[2]);
                h.Append("<tr><td class='nm-concept'>").Append(E(col[0]))
                 .Append("</td><td class='nm-money'>").Append(r == null ? "—" : E(Dinero(val)))
                 .Append("</td></tr>");
            }
            for (int k = 0; k < colsIngresos.Length - EgresosResumen.Length; k++)
            {
                h.Append("<tr class='nm-blank-row'><td class='nm-concept'>&nbsp;</td><td class='nm-money'>&nbsp;</td></tr>");
            }
            h.Append("<tr class='nm-total-row'><th>TOTAL EGRESOS</th><th class='nm-money'>")
             .Append(r == null ? "—" : E(Dinero(r.Egresos)))
             .Append("</th></tr></tbody></table></div>");

            h.Append("</div>"); // nm-document-grid

            // NETO
            h.Append("<div class='nm-amount'><span>VALOR NETO A RECIBIR:</span><span>")
             .Append(r == null ? "—" : E(Dinero(r.Liquido)))
             .Append("</span></div>");

            // INFORMATIVOS
            h.Append("<div class='nm-info-box' style='margin-top:14px'>");
            h.Append("<strong style='display:block;margin-bottom:6px;font-size:0.75rem;color:#475569;text-transform:uppercase;letter-spacing:.04em'>Aportes Patronales e Informativos:</strong>");
            h.Append("<div style='display:flex;gap:18px;flex-wrap:wrap;font-size:0.8rem'>");
            foreach (var col in InformativosResumen)
            {
                h.Append("<div><span class='nm-muted'>").Append(E(col[0])).Append(":</span> <strong>")
                 .Append(r == null ? "—" : E(Dinero(Valor(r, col[1], col[2])))).Append("</strong></div>");
            }
            var novedadesRol = novedades.Where(x => x.EmpleadoId == id).ToList();
            decimal horas25 = novedadesRol.Where(x => x.Concepto == "HORA_25").Sum(x => x.Horas ?? 0m);
            decimal diasMedicos = novedadesRol.Where(x => x.Concepto == "PERMISO_MEDICO").Sum(x => x.DiasAusencia ?? 0m);
            if (horas25 > 0m) h.Append("<div><span class='nm-muted'>Horas 25 % (informativas):</span> <strong>")
                .Append(E(Numero(horas25))).Append("</strong></div>");
            if (diasMedicos > 0m) h.Append("<div><span class='nm-muted'>Días permiso médico:</span> <strong>")
                .Append(E(Numero(diasMedicos))).Append("</strong></div>");
            h.Append("</div>");
            if (!string.IsNullOrWhiteSpace(c != null ? c.Observacion : ""))
            {
                h.Append("<div class='nm-muted' style='margin-top:6px;font-size:0.78rem'><em>Observaciones: ")
                 .Append(E(c.Observacion)).Append("</em></div>");
            }
            h.Append("</div>");

            // FIRMAS
            h.Append("<div class='nm-signatures'>");
            h.Append("<div><span>Recibí conforme · Trabajador</span></div>");
            h.Append("<div><span>Pagado por · Empleador</span></div>");
            h.Append("</div>");

            h.Append("</article>");
            return h.ToString();
        }

        private static string RenderRolGeneral(List<NominaStore.Empleado> empleados, List<NominaStore.RolEmpleado> roles)
        {
            return RenderTablaConceptos(empleados, roles, true);
        }

        private string RenderIess(List<NominaStore.HoraIess> horas)
        {
            var empleados = NominaStore.ObtenerEmpleados(venta.ClienteId, venta.Anio, venta.Mes);
            var novedades = NominaStore.ObtenerNovedadesVenta(venta.Id);
            var ids = empleados.Select(x => x.Id).Concat(horas.Select(x => x.EmpleadoId)).Distinct().ToList();
            if (ids.Count == 0) return "<div class='nm-empty'>Sin trabajadores para el período.</div>";
            var h = new StringBuilder("<div class='nm-sheet' style='margin-top:15px'><table><thead><tr><th>Trabajador</th><th>Horas 50 %</th><th>Valor 50 %</th><th>Horas 100 %</th><th>Valor 100 %</th><th>Total del mes</th></tr></thead><tbody>");
            foreach (int id in ids)
            {
                var propios = horas.Where(x => x.EmpleadoId == id).ToList();
                h.Append("<tr><td>").Append(E(propios.Count > 0 ? propios[0].Trabajador : NombreTrabajador(empleados, id))).Append("</td>");
                foreach (string co in new[] { "HORA_50", "HORA_100" })
                {
                    var valores = propios.Where(x => x.Concepto == co).ToList();
                    h.Append("<td class='nm-money'>").Append(valores.Count == 0 ? "—" :
                        E(Numero(novedades.Where(x => x.EmpleadoId == id && x.Concepto == co).Sum(x => x.Horas ?? 0m))))
                        .Append("</td><td class='nm-money'>").Append(valores.Count == 0 ? "—" : E(Dinero(valores.Sum(x => x.Importe)))).Append("</td>");
                }
                h.Append("<td class='nm-money'>").Append(propios.Count == 0 ? "—" : E(Dinero(propios.Sum(x => x.Importe))))
                    .Append("</td></tr>");
            }
            return h.Append("</tbody></table></div>").ToString();
        }

        protected void Tab_Click(object sender, EventArgs e)
        {
            var boton = sender as LinkButton;
            if (boton == null) return;
            string[] permitidos = { "empleados", "lista", "novedades", "calculo", "roles", "iess" };
            if (!permitidos.Contains(boton.CommandArgument)) return;
            Tab = boton.CommandArgument; Refrescar(true);
        }
        protected void NovedadTab_Click(object sender, EventArgs e)
        {
            var boton = sender as LinkButton;
            if (boton == null || !new[] { "fondo", "alimentacion", "bonos", "sobretiempo", "descuentos" }
                .Contains(boton.CommandArgument)) return;
            NovedadTab = boton.CommandArgument; Tab = "novedades"; LimpiarNovedad(); Refrescar(true);
        }
        protected void btnIrDescuentos_Click(object sender, EventArgs e)
        { Tab = "novedades"; NovedadTab = "descuentos"; Refrescar(true); }

        protected void btnGuardarListaMensual_Click(object sender, EventArgs e)
        {
            Operar(() => {
                ValidarEdicion();
                var ajustes = new List<NominaStore.AjusteListaMensual>();
                foreach (RepeaterItem item in repListaMensual.Items)
                {
                    var hfEmp = (HiddenField)item.FindControl("hfEmpleadoIdLista");
                    var txtDias = (TextBox)item.FindControl("txtDiasTrabajados");
                    var txtObs = (TextBox)item.FindControl("txtObservacionLista");
                    if (hfEmp == null || txtDias == null) continue;
                    int empId;
                    if (!int.TryParse(hfEmp.Value, out empId)) continue;

                    string rawDias = Request.Form[txtDias.UniqueID];
                    if (string.IsNullOrWhiteSpace(rawDias)) rawDias = txtDias.Text;

                    string rawObs = Request.Form[txtObs != null ? txtObs.UniqueID : ""];
                    if (rawObs == null && txtObs != null) rawObs = txtObs.Text;

                    decimal dias;
                    string cleanDias = (rawDias ?? "").Trim().Replace(',', '.');
                    if (!decimal.TryParse(cleanDias, NumberStyles.Number, CultureInfo.InvariantCulture, out dias) &&
                        !decimal.TryParse(rawDias ?? "", NumberStyles.Number, Inv, out dias))
                        throw new InvalidOperationException("Ingrese un número válido de días trabajados.");

                    ajustes.Add(new NominaStore.AjusteListaMensual {
                        EmpleadoId = empId,
                        DiasTrabajados = dias,
                        Observacion = rawObs != null ? rawObs.Trim() : ""
                    });
                }
                NominaStore.GuardarDiasListaMensual(venta, UsuarioId, ajustes);
                NominaStore.CalcularPeriodo(venta, UsuarioId);
                Tab = "lista";
                return "Días trabajados guardados y nómina recalculada exitosamente.";
            });
        }

        protected void btnAgregarEmpleado_Click(object sender, EventArgs e)
        {
            if (!puedeEditar) return;
            LimpiarEmpleado(); EditorAbierto = true; Tab = "empleados"; Refrescar(true);
        }
        protected void btnCancelarEmpleado_Click(object sender, EventArgs e)
        { EditorAbierto = false; Refrescar(true); }
        protected void repEmpleados_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "Editar" || !puedeEditar) return;
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
            var emp = NominaStore.ObtenerEmpleados(venta.ClienteId, venta.Anio, venta.Mes).FirstOrDefault(x => x.Id == id);
            if (emp == null) return;
            LimpiarEmpleado(); hfEmpleadoId.Value = id.ToString(Inv);
            Seleccionar(ddlTipoIdentificacion, emp.TipoIdentificacion);
            txtIdentificacionEmpleado.Text = emp.Identificacion; txtNombres.Text = emp.Nombres; txtApellidos.Text = emp.Apellidos;
            if (emp.Configuracion != null)
            {
                var c = emp.Configuracion;
                txtFechaIngreso.Text = Fecha(c.FechaIngreso); txtFechaSalida.Text = c.FechaSalida.HasValue ? Fecha(c.FechaSalida.Value) : "";
                txtDepartamento.Text = c.Departamento; txtCargo.Text = c.Cargo;
                txtSueldo.Text = Numero(c.SueldoAplicable);
                txtSueldoCompleto.Text = c.SueldoReferencialCompleto.HasValue ? Numero(c.SueldoReferencialCompleto.Value) : "";
                txtHorasSemanales.Text = Numero(c.HorasSemanales);
                txtHorasDiarias.Text = c.HorasJornadaDiaria.HasValue ? Numero(c.HorasJornadaDiaria.Value) : "";
                bool esParcial = c.HorasSemanales < 40m;
                Seleccionar(ddlTipoJornada, esParcial ? "PARCIAL" : "COMPLETA");
                int diasAf = esParcial ? (int)Math.Floor((30m * c.HorasSemanales) / 40m) : 30;
                lblDiasAfiliarCalculado.Text = diasAf.ToString(Inv) + (esParcial ? " días (jornada parcial)" : " días (completa)");
                decimal sueldoBaseParaIess = c.SueldoReferencialCompleto ?? c.SueldoAplicable;
                decimal sueldoIess = esParcial ? (sueldoBaseParaIess * c.HorasSemanales / 40m) : c.SueldoAplicable;
                lblSueldoIessCalculado.Text = Dinero(sueldoIess);
                Seleccionar(ddlIess, c.AfiliadoIess ? "SI" : "NO"); Seleccionar(ddlD13, c.ModalidadD13);
                Seleccionar(ddlOtroEmpleador, c.OtroEmpleadorTiempoCompleto.HasValue ?
                    (c.OtroEmpleadorTiempoCompleto.Value ? "SI" : "NO") : "");
                txtBaseIessOcupacional.Text = c.BaseMinimaIessOcupacional.HasValue ?
                    Numero(c.BaseMinimaIessOcupacional.Value) : "";
                Seleccionar(ddlD14, c.ModalidadD14); Seleccionar(ddlFondo, c.ModalidadFondo); Seleccionar(ddlRegion, c.RegionD14);
                txtObservacionEmpleado.Text = c.Observacion;
            }
            DateTime proximaVigencia = new DateTime(venta.Anio, venta.Mes, 1);
            if (emp.Configuracion != null && emp.Configuracion.Desde >= proximaVigencia)
                proximaVigencia = emp.Configuracion.Desde.AddMonths(1);
            txtDesde.Text = Fecha(proximaVigencia);
            EditorAbierto = true; Tab = "empleados"; Refrescar(true);
        }
        private void LimpiarEmpleado()
        {
            hfEmpleadoId.Value = "0";
            foreach (var t in new[] { txtIdentificacionEmpleado,txtNombres,txtApellidos,txtHasta,txtFechaSalida,
                txtDepartamento,txtCargo,txtSueldo,txtSueldoCompleto,txtHorasSemanales,txtHorasDiarias,
                txtBaseIessOcupacional,txtObservacionEmpleado }) t.Text = "";
            txtDesde.Text = txtFechaIngreso.Text = Fecha(new DateTime(venta.Anio, venta.Mes, 1));
            txtHorasSemanales.Text = "40";
            lblDiasAfiliarCalculado.Text = "30 días (completa)";
            lblSueldoIessCalculado.Text = "$ 0,00";
            ddlTipoIdentificacion.SelectedIndex = ddlIess.SelectedIndex = ddlOtroEmpleador.SelectedIndex =
                ddlD13.SelectedIndex = ddlD14.SelectedIndex = ddlFondo.SelectedIndex = ddlRegion.SelectedIndex = 0;
            if (ddlTipoJornada.Items.FindByValue("COMPLETA") != null) ddlTipoJornada.SelectedValue = "COMPLETA";
        }
        private static void Seleccionar(DropDownList ddl, string valor)
        { if (ddl.Items.FindByValue(valor) != null) ddl.SelectedValue = valor; }
        private static string Fecha(DateTime d) { return d.ToString("yyyy-MM-dd", Inv); }
        private static DateTime LeerFecha(TextBox t, string nombre)
        { DateTime d; if (!DateTime.TryParseExact(t.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out d))
                throw new InvalidOperationException("Revise " + nombre + "."); return d; }
        private static DateTime? FechaOpcional(TextBox t, string nombre)
        { return string.IsNullOrWhiteSpace(t.Text) ? (DateTime?)null : LeerFecha(t, nombre); }
        private static decimal LeerDecimal(TextBox t, string nombre)
        { decimal d; if (!decimal.TryParse(t.Text, NumberStyles.Number, Inv, out d))
                throw new InvalidOperationException("Revise " + nombre + "."); return d; }
        private static decimal? DecimalOpcional(TextBox t, string nombre)
        { return string.IsNullOrWhiteSpace(t.Text) ? (decimal?)null : LeerDecimal(t, nombre); }

        protected void btnGuardarEmpleado_Click(object sender, EventArgs e)
        {
            Operar(() => {
                ValidarEdicion(); int id; int.TryParse(hfEmpleadoId.Value, out id);
                var emp = new NominaStore.Empleado { Id = id, TipoIdentificacion = ddlTipoIdentificacion.SelectedValue,
                    Identificacion = txtIdentificacionEmpleado.Text, Nombres = txtNombres.Text, Apellidos = txtApellidos.Text };
                decimal horas = LeerDecimal(txtHorasSemanales, "las horas semanales");
                if (ddlTipoJornada.SelectedValue == "COMPLETA" && horas <= 0m) horas = 40m;
                decimal? sueldoCompleto = DecimalOpcional(txtSueldoCompleto, "el sueldo referencial completo");
                decimal sueldoAplicable;
                if (!decimal.TryParse(txtSueldo.Text, NumberStyles.Number, Inv, out sueldoAplicable) || sueldoAplicable <= 0m)
                {
                    if (sueldoCompleto.HasValue && sueldoCompleto.Value > 0m)
                    {
                        sueldoAplicable = ddlTipoJornada.SelectedValue == "PARCIAL" && horas < 40m
                            ? Math.Round((sueldoCompleto.Value * horas) / 40m, 2)
                            : sueldoCompleto.Value;
                    }
                    else throw new InvalidOperationException("Ingrese el sueldo aplicable.");
                }
                if (!sueldoCompleto.HasValue && ddlTipoJornada.SelectedValue == "COMPLETA")
                    sueldoCompleto = sueldoAplicable;

                var config = new NominaStore.ConfiguracionDatos { Desde = LeerFecha(txtDesde, "la vigencia desde"),
                    Hasta = FechaOpcional(txtHasta, "la vigencia hasta"), FechaIngreso = LeerFecha(txtFechaIngreso, "la fecha de ingreso"),
                    FechaSalida = FechaOpcional(txtFechaSalida, "la fecha de salida"), Departamento = txtDepartamento.Text,
                    Cargo = txtCargo.Text, SueldoAplicable = sueldoAplicable,
                    SueldoReferencialCompleto = sueldoCompleto,
                    HorasSemanales = horas,
                    HorasJornadaDiaria = DecimalOpcional(txtHorasDiarias, "las horas diarias"),
                    AfiliadoIess = ddlIess.SelectedValue == "SI", ModalidadD13 = ddlD13.SelectedValue,
                    OtroEmpleadorTiempoCompleto = ddlOtroEmpleador.SelectedValue == "" ? (bool?)null :
                        ddlOtroEmpleador.SelectedValue == "SI",
                    BaseMinimaIessOcupacional = DecimalOpcional(txtBaseIessOcupacional, "la base mínima IESS ocupacional"),
                    ModalidadD14 = ddlD14.SelectedValue, ModalidadFondo = ddlFondo.SelectedValue,
                    RegionD14 = ddlRegion.SelectedValue, Observacion = txtObservacionEmpleado.Text };
                NominaStore.GuardarEmpleado(venta, UsuarioId, emp, config);
                EditorAbierto = false; Tab = "empleados";
                return "Trabajador y nueva vigencia guardados. El cálculo queda pendiente de recálculo.";
            });
        }

        protected void ddlTrabajadorNovedad_Changed(object sender, EventArgs e) { Tab = "novedades"; Refrescar(true); }
        protected void ddlTrabajadorRol_Changed(object sender, EventArgs e) { Tab = "roles"; Refrescar(true); }
        protected void btnGuardarNovedad_Click(object sender, EventArgs e)
        {
            Operar(() => {
                ValidarEdicion(); int empleado;
                if (!int.TryParse(ddlTrabajadorNovedad.SelectedValue, out empleado)) throw new InvalidOperationException("Seleccione un trabajador.");
                long novedadId; long.TryParse(hfNovedadId.Value, out novedadId);
                if (NovedadTab == "sobretiempo" || (NovedadTab == "descuentos" && ddlConcepto.SelectedValue != "AUSENCIA"))
                {
                    var registros = new List<NominaStore.NovedadDatos>();
                    if (NovedadTab == "sobretiempo")
                    {
                        DateTime? fecha = FechaOpcional(txtFechaNovedad, "la fecha de las horas extra");
                        foreach (var campo in new[] { Tuple.Create("HORA_25", txtHoras25), Tuple.Create("HORA_50", txtHoras50), Tuple.Create("HORA_100", txtHoras100) })
                        {
                            decimal? horas = DecimalOpcional(campo.Item2, "las horas extra");
                            if (horas > 0m) registros.Add(new NominaStore.NovedadDatos {
                                EmpleadoId = empleado, Concepto = campo.Item1, Horas = horas, FechaAplicacion = fecha });
                        }
                    }
                    else
                    {
                        string detalle = (txtDesConcepto.Text ?? "").Trim();
                        foreach (var campo in new[] { Tuple.Create("ANTICIPO", txtDesAnticipo), Tuple.Create("OTRO_DESCUENTO", txtDesVarios),
                            Tuple.Create("PRESTAMO_HIPOTECARIO", txtDesHipotecario), Tuple.Create("PRESTAMO_QUIROGRAFARIO", txtDesQuirografario),
                            Tuple.Create("IMPUESTO_RENTA", txtDesRenta), Tuple.Create("RETENCION_JUDICIAL", txtDesJudicial) })
                        {
                            decimal? importe = DecimalOpcional(campo.Item2, "el descuento");
                            if (importe > 0m) registros.Add(new NominaStore.NovedadDatos {
                                EmpleadoId = empleado, Concepto = campo.Item1, Importe = importe, Detalle = detalle });
                        }
                        decimal? dias = DecimalOpcional(txtDesMedico, "los días de permiso médico");
                        if (dias > 0m) registros.Add(new NominaStore.NovedadDatos {
                            EmpleadoId = empleado, Concepto = "PERMISO_MEDICO", DiasAusencia = dias,
                            FechaAplicacion = FechaOpcional(txtFechaNovedad, "la fecha del permiso médico"),
                            Detalle = string.IsNullOrEmpty(detalle) ? "Permiso médico" : detalle });
                    }
                    if (registros.Count == 0) throw new InvalidOperationException("Ingrese al menos un valor mayor que cero.");
                    if (novedadId > 0)
                    {
                        if (registros.Count != 1) throw new InvalidOperationException("Para editar un registro, cambie solo su valor.");
                        var anterior = NominaStore.ObtenerNovedadesVenta(venta.Id).FirstOrDefault(x => x.Id == novedadId);
                        if (anterior == null || anterior.Concepto != registros[0].Concepto)
                            throw new InvalidOperationException("Edite únicamente el valor del registro seleccionado.");
                        var editado = registros[0];
                        editado.Id = novedadId;
                        editado.Naturaleza = anterior.Naturaleza;
                        editado.Cantidad = anterior.Cantidad; editado.Dias = anterior.Dias;
                        editado.DiasConfirmadosRemunerados = anterior.DiasConfirmadosRemunerados;
                        editado.DiasCubiertosIess = anterior.DiasCubiertosIess;
                        editado.ValorConfirmado = anterior.ValorConfirmado;
                        editado.Referencia = anterior.Referencia;
                        if (NovedadTab == "sobretiempo") editado.Detalle = anterior.Detalle;
                        if (!editado.FechaAplicacion.HasValue) editado.FechaAplicacion = anterior.FechaAplicacion;
                        NominaStore.ActualizarNovedad(venta, UsuarioId, editado);
                    }
                    else NominaStore.GuardarNovedades(venta, UsuarioId, registros);
                    LimpiarNovedad(); Tab = "novedades";
                    return "Novedades guardadas. El cálculo anterior quedó invalidado.";
                }
                if (!ConceptosGrupo(NovedadTab).Contains(ddlConcepto.SelectedValue))
                    throw new InvalidOperationException("Seleccione un concepto de esta sección.");
                var registro = new NominaStore.NovedadDatos {
                    Id = novedadId,
                    EmpleadoId = empleado, Concepto = ddlConcepto.SelectedValue, Naturaleza = ddlNaturaleza.SelectedValue,
                    Importe = DecimalOpcional(txtNovedadImporte, "el importe"), Horas = DecimalOpcional(txtNovedadHoras, "las horas"),
                    DiasAusencia = DecimalOpcional(txtDiasAusencia, "los días de ausencia"),
                    DiasConfirmadosRemunerados = DecimalOpcional(txtDiasRemunerados, "los días confirmados"),
                    DiasCubiertosIess = DecimalOpcional(txtDiasIess, "los días cubiertos"),
                    ValorConfirmado = DecimalOpcional(txtValorMedico, "el valor médico confirmado"),
                    FechaAplicacion = FechaOpcional(txtFechaNovedad, "la fecha de la novedad"),
                    Detalle = txtDetalleNovedad.Text, Referencia = txtReferenciaNovedad.Text };
                if (novedadId > 0) NominaStore.ActualizarNovedad(venta, UsuarioId, registro);
                else NominaStore.GuardarNovedad(venta, UsuarioId, registro);
                LimpiarNovedad(); Tab = "novedades";
                return "Novedad guardada. El cálculo anterior quedó invalidado.";
            });
        }
        private void LimpiarNovedad()
        {
            NovedadLegado = false;
            hfNovedadId.Value = "0"; btnGuardarNovedad.Text = "Agregar novedad";
            foreach (var t in new[] { txtNovedadImporte,txtNovedadHoras,txtDiasAusencia,txtDiasRemunerados,txtDiasIess,
                txtValorMedico,txtDetalleNovedad,txtReferenciaNovedad,txtFechaNovedad,txtHoras25,txtHoras50,txtHoras100,
                txtValorHoras50,txtValorHoras100,txtDesAnticipo,txtDesConcepto,txtDesVarios,txtDesHipotecario,
                txtDesQuirografario,txtDesRenta,txtDesJudicial,txtDesMedico }) t.Text = "";
            ddlNaturaleza.SelectedIndex = 0;
        }
        protected void btnCancelarNovedad_Click(object sender, EventArgs e)
        { LimpiarNovedad(); Refrescar(true); }
        protected void repNovedades_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "Eliminar" && e.CommandName != "Editar") return;
            if (e.CommandName == "Editar")
            {
                if (!puedeEditar) return;
                long id; if (!long.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
                var n = NominaStore.ObtenerNovedadesVenta(venta.Id).FirstOrDefault(x => x.Id == id);
                if (n == null) { Mensaje("No se encontró la novedad.", false); return; }
                LimpiarNovedad(); Tab = "novedades"; NovedadTab = GrupoConcepto(n.Concepto); Refrescar(true);
                hfNovedadId.Value = id.ToString(Inv); btnGuardarNovedad.Text = "Guardar cambios";
                Seleccionar(ddlTrabajadorNovedad, n.EmpleadoId.ToString(Inv));
                Seleccionar(ddlConcepto, n.Concepto); Seleccionar(ddlNaturaleza, n.Naturaleza);
                txtFechaNovedad.Text = n.FechaAplicacion.HasValue ? Fecha(n.FechaAplicacion.Value) : "";
                txtNovedadImporte.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                txtNovedadHoras.Text = n.Horas.HasValue ? Numero(n.Horas.Value) : "";
                txtDiasAusencia.Text = n.DiasAusencia.HasValue ? Numero(n.DiasAusencia.Value) : "";
                txtDiasRemunerados.Text = n.DiasConfirmadosRemunerados.HasValue ? Numero(n.DiasConfirmadosRemunerados.Value) : "";
                txtDiasIess.Text = n.DiasCubiertosIess.HasValue ? Numero(n.DiasCubiertosIess.Value) : "";
                txtValorMedico.Text = n.ValorConfirmado.HasValue ? Numero(n.ValorConfirmado.Value) : "";
                txtDetalleNovedad.Text = n.Detalle; txtReferenciaNovedad.Text = n.Referencia;
                if (n.Concepto == "HORA_25") txtHoras25.Text = n.Horas.HasValue ? Numero(n.Horas.Value) : "";
                if (n.Concepto == "HORA_50") txtHoras50.Text = n.Horas.HasValue ? Numero(n.Horas.Value) : "";
                if (n.Concepto == "HORA_100") txtHoras100.Text = n.Horas.HasValue ? Numero(n.Horas.Value) : "";
                if (n.Concepto == "ANTICIPO") txtDesAnticipo.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "OTRO_DESCUENTO") txtDesVarios.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "PRESTAMO_HIPOTECARIO") txtDesHipotecario.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "PRESTAMO_QUIROGRAFARIO") txtDesQuirografario.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "IMPUESTO_RENTA") txtDesRenta.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "RETENCION_JUDICIAL") txtDesJudicial.Text = n.Importe.HasValue ? Numero(n.Importe.Value) : "";
                if (n.Concepto == "PERMISO_MEDICO") txtDesMedico.Text = n.DiasAusencia.HasValue ? Numero(n.DiasAusencia.Value) : "";
                if (NovedadTab == "descuentos") txtDesConcepto.Text = n.Detalle;
                NovedadLegado = n.Concepto == "AUSENCIA";
                if (NovedadLegado) pnlEditorNovedad.Attributes["data-grupo"] = "legacy";
                return;
            }
            Operar(() => { ValidarEdicion(); long id;
                if (!long.TryParse(Convert.ToString(e.CommandArgument), out id)) throw new InvalidOperationException("Novedad inválida.");
                NominaStore.EliminarNovedad(venta, UsuarioId, id); LimpiarNovedad();
                Tab = "novedades"; return "Novedad eliminada; recalcule el período."; });
        }
        protected void btnCalcular_Click(object sender, EventArgs e)
        { Operar(() => { ValidarEdicion(); NominaStore.CalcularPeriodo(venta, UsuarioId); Tab = "calculo"; return "Nómina calculada y guardada en el servidor."; }); }
        protected void btnGuardarBorrador_Click(object sender, EventArgs e)
        { Operar(() => { ValidarEdicion(); NominaStore.GuardarBorrador(venta, UsuarioId); return "Borrador guardado. El caso permanece en Análisis."; }); }
        protected void btnCerrar_Click(object sender, EventArgs e)
        { Operar(() => { ValidarEdicion(); NominaStore.CerrarPeriodo(venta, UsuarioId); return "Período cerrado. Los resultados quedan en solo lectura; ya puede finalizar el caso en Análisis."; }); }
        protected void btnFinalizar_Click(object sender, EventArgs e)
        {
            Operar(() => {
                venta = NominaStore.ObtenerVenta(IdVenta); ValidarAcceso();
                if (NominaStore.ObtenerEstado(IdVenta).Estado != "CERRADO")
                    throw new InvalidOperationException("Primero cierre el período de Nómina.");
                if (venta.EstadoProceso != 2 && venta.EstadoProceso != 6)
                    throw new InvalidOperationException("Esta venta ya no está disponible para finalizar en Análisis.");
                ServicioArchivos.Generar(IdVenta);
                if (!VentasFlujoService.FinalizarVenta(IdVenta, UsuarioId))
                    throw new InvalidOperationException("El período está cerrado, pero no se pudo finalizar la venta. Puede reintentar sin cambiar el rol.");
                Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return "Servicio finalizado en el flujo de Análisis.";
            });
        }

        private void Operar(Func<string> accion)
        {
            try
            {
                string texto = accion();
                venta = NominaStore.ObtenerVenta(IdVenta); estado = NominaStore.ObtenerEstado(IdVenta);
                puedeEditar = (venta.EstadoProceso == 2 || venta.EstadoProceso == 6) && estado.Estado != "CERRADO";
                Refrescar(true); Mensaje(texto, true);
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Nómina: " + ex.GetType().Name + " - " + ex.Message);
                Mensaje("No se completó la operación. Los datos anteriores se conservan.", false);
            }
        }
        private void Mensaje(string texto, bool correcto)
        { lblMensaje.Text = E(texto); lblMensaje.CssClass = correcto ? "nm-alert nm-alert--ok" : "nm-alert nm-alert--error"; }
    }
}
