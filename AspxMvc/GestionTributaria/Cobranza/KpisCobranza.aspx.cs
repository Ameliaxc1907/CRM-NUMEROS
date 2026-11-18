using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class KpisCobranza : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();
        private static readonly CultureInfo CulturaMoneda = CultureInfo.GetCultureInfo("es-EC");

        protected string DonutBackground { get; private set; }
        protected string TotalVencidoTexto { get; private set; }

        // Controles de Analisis de Gestion y Recuperacion
        protected DropDownList ddlPeriodoAnalisis;
        protected TextBox txtAnalisisDesde;
        protected TextBox txtAnalisisHasta;
        protected Button btnAplicarAnalisis;
        protected Label lblAnRangoActivo;
        protected Label lblAnMontoRecuperado;
        protected Label lblAnMontoRecuperadoDetalle;
        protected Label lblAnCarteraPendiente;
        protected Label lblAnCarteraPendienteDetalle;
        protected Label lblAnPctRecuperacion;
        protected Literal litAnBarraPct;
        protected Label lblAnBaseComparable;
        protected Label lblAnPagosRegistrados;
        protected Label lblAnPagosRegistradosDetalle;
        protected Literal litAnEvolucionCobros;
        protected Literal litAnPagosComparativo;
        protected Literal litAnGestionCategorias;
        protected Repeater rptSeguimientoAnalisis;
        protected Panel pnlAnSeguimientoVacio;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/KpisCobranza.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (!IsPostBack)
            {
                CargarResponsables();
                AplicarPresetPeriodoAnalisis("30D");
                CargarDashboard();
            }
        }

        protected void ddlPeriodoAnalisis_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlPeriodoAnalisis.SelectedValue != "PERSONALIZADO")
                AplicarPresetPeriodoAnalisis(ddlPeriodoAnalisis.SelectedValue);
            CargarDashboard();
        }

        protected void btnAplicarAnalisis_Click(object sender, EventArgs e)
        {
            ddlPeriodoAnalisis.SelectedValue = "PERSONALIZADO";
            CargarDashboard();
        }

        protected void btnAplicar_Click(object sender, EventArgs e)
        {
            CargarDashboard();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtCliente.Text = string.Empty;
            ddlResponsable.SelectedIndex = 0;
            ddlTipoCliente.SelectedIndex = 0;
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            CargarDashboard();
        }

        private void CargarResponsables()
        {
            ddlResponsable.Items.Clear();
            ddlResponsable.Items.Add(new ListItem("Todos", "0"));
            DataTable responsables = _dataAccess.ObtenerResponsablesCobranza();
            foreach (DataRow row in responsables.Rows)
            {
                ddlResponsable.Items.Add(new ListItem(
                    Convert.ToString(row["usu_nombre"]),
                    Convert.ToString(row["usu_secuencial"])));
            }
        }

        private void CargarDashboard()
        {
            InicializarVisualesVacios();

            bool esquemaDisponible = _dataAccess.EsquemaCobranzaDisponible();
            lblSchemaWarning.Visible = !esquemaDisponible;
            lblSchemaWarning.Text = esquemaDisponible ? string.Empty : _dataAccess.ObtenerMensajeEsquema();
            if (!esquemaDisponible)
                return;

            try
            {
                CobranzaFiltro filtro = ConstruirFiltro();
                DataTable cartera = _dataAccess.ObtenerCartera(filtro);
                CargarResumenYCartera(cartera, filtro);
                CargarEvolucion(_dataAccess.ObtenerKpiEvolucionCartera(filtro));
                CargarGestiones(_dataAccess.ObtenerKpiGestionesMes(filtro));
                CargarCompromisos(
                    _dataAccess.ObtenerKpiResumenAcuerdos(filtro),
                    _dataAccess.ObtenerKpiResumenPromesas(filtro));
                CargarAnalisisGestionYRecuperacion(filtro);
            }
            catch (Exception ex)
            {
                lblSchemaWarning.Visible = true;
                lblSchemaWarning.Text = "No fue posible cargar todos los indicadores. " + HttpUtility.HtmlEncode(ex.Message);
            }
        }

        private CobranzaFiltro ConstruirFiltro()
        {
            CobranzaFiltro filtro = new CobranzaFiltro();
            string busqueda = (txtCliente.Text ?? string.Empty).Trim();
            if (busqueda.Length > 0 && busqueda.All(char.IsDigit))
                filtro.Identificacion = busqueda;
            else
                filtro.Cliente = busqueda;

            int responsable;
            int.TryParse(ddlResponsable.SelectedValue, out responsable);
            filtro.ResponsableCobranzaId = responsable;
            filtro.TipoCliente = ddlTipoCliente.SelectedValue;

            DateTime fecha;
            if (DateTime.TryParseExact(txtFechaDesde.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                filtro.FechaDesde = fecha.Date;
            if (DateTime.TryParseExact(txtFechaHasta.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                filtro.FechaHasta = fecha.Date;

            return filtro;
        }

        private void InicializarVisualesVacios()
        {
            DonutBackground = "#edf2f8";
            TotalVencidoTexto = FormatearMoneda(0m);
            lblTotalPorCobrar.Text = FormatearMoneda(0m);
            lblVencido30.Text = FormatearMoneda(0m);
            lblVencido60.Text = FormatearMoneda(0m);
            lblVencido90.Text = FormatearMoneda(0m);
            lblVencidoMas90.Text = FormatearMoneda(0m);
            lblCobradoPendiente.Text = FormatearMoneda(0m);
            lblClientesTotal.Text = "0 clientes";
            lblClientes30.Text = "0 clientes";
            lblClientes60.Text = "0 clientes";
            lblClientes90.Text = "0 clientes";
            lblClientesMas90.Text = "0 clientes";
            lblClientesCobrado.Text = "0 clientes";
            lblGestionPrincipal.Text = "Sin gestiones";
            lblGestionPrincipalDetalle.Text = "0 acciones registradas";
            lblAcuerdosAlDia.Text = "0";
            lblAcuerdosCurso.Text = "0";
            lblAcuerdosIncumplidos.Text = "0";
            lblPromesasAlDia.Text = "0";
            lblPromesasCurso.Text = "0";
            lblPromesasIncumplidas.Text = "0";
            rptAntiguedad.DataSource = new List<AntiguedadKpi>();
            rptAntiguedad.DataBind();
            rptEstadoCartera.DataSource = new List<EstadoCarteraKpi>();
            rptEstadoCartera.DataBind();
            rptGestionesMes.DataSource = new List<GestionKpi>();
            rptGestionesMes.DataBind();
            rptTopClientes.DataSource = new List<TopClienteKpi>();
            rptTopClientes.DataBind();
            litEvolucion.Text = ConstruirGraficoEvolucion(new List<EvolucionKpi>());
            pnlTopVacio.Visible = true;
        }

        private void CargarResumenYCartera(DataTable cartera, CobranzaFiltro filtro)
        {
            decimal total = 0m;
            decimal vigente = 0m;
            decimal vencido30 = 0m;
            decimal vencido60 = 0m;
            decimal vencido90 = 0m;
            decimal vencidoMas90 = 0m;
            HashSet<int> clientesTotal = new HashSet<int>();
            HashSet<int> clientes30 = new HashSet<int>();
            HashSet<int> clientes60 = new HashSet<int>();
            HashSet<int> clientes90 = new HashSet<int>();
            HashSet<int> clientesMas90 = new HashSet<int>();
            Dictionary<int, TopClienteAcumulado> top = new Dictionary<int, TopClienteAcumulado>();

            if (cartera != null)
            {
                foreach (DataRow row in cartera.Rows)
                {
                    decimal saldo = ObtenerDecimal(row, "SaldoPendiente");
                    if (saldo <= 0)
                        continue;

                    int idCliente = ObtenerEntero(row, "IdCliente");
                    int diasMora = ObtenerEntero(row, "DiasMora");
                    total += saldo;
                    clientesTotal.Add(idCliente);

                    if (diasMora <= 0)
                    {
                        vigente += saldo;
                        continue;
                    }

                    if (diasMora <= 30)
                    {
                        vencido30 += saldo;
                        clientes30.Add(idCliente);
                    }
                    else if (diasMora <= 60)
                    {
                        vencido60 += saldo;
                        clientes60.Add(idCliente);
                    }
                    else if (diasMora <= 90)
                    {
                        vencido90 += saldo;
                        clientes90.Add(idCliente);
                    }
                    else
                    {
                        vencidoMas90 += saldo;
                        clientesMas90.Add(idCliente);
                    }

                    TopClienteAcumulado cliente;
                    if (!top.TryGetValue(idCliente, out cliente))
                    {
                        cliente = new TopClienteAcumulado
                        {
                            Cliente = Convert.ToString(row["Cliente"]),
                            Identificacion = Convert.ToString(row["Identificacion"])
                        };
                        top[idCliente] = cliente;
                    }
                    cliente.Saldo += saldo;
                    cliente.DiasMora = Math.Max(cliente.DiasMora, diasMora);
                }
            }

            DataTable cobrado = _dataAccess.ObtenerKpiCobradoPendienteFacturar(filtro);
            decimal cobradoPendiente = cobrado.Rows.Count == 0 ? 0m : ObtenerDecimal(cobrado.Rows[0], "MontoCobrado");
            int clientesCobrado = cobrado.Rows.Count == 0 ? 0 : ObtenerEntero(cobrado.Rows[0], "TotalClientes");

            lblTotalPorCobrar.Text = FormatearMoneda(total);
            lblVencido30.Text = FormatearMoneda(vencido30);
            lblVencido60.Text = FormatearMoneda(vencido60);
            lblVencido90.Text = FormatearMoneda(vencido90);
            lblVencidoMas90.Text = FormatearMoneda(vencidoMas90);
            lblCobradoPendiente.Text = FormatearMoneda(cobradoPendiente);
            lblClientesTotal.Text = FormatearClientes(clientesTotal.Count);
            lblClientes30.Text = FormatearClientes(clientes30.Count);
            lblClientes60.Text = FormatearClientes(clientes60.Count);
            lblClientes90.Text = FormatearClientes(clientes90.Count);
            lblClientesMas90.Text = FormatearClientes(clientesMas90.Count);
            lblClientesCobrado.Text = FormatearClientes(clientesCobrado);

            decimal totalVencido = vencido30 + vencido60 + vencido90 + vencidoMas90;
            List<AntiguedadKpi> antiguedad = new List<AntiguedadKpi>
            {
                CrearAntiguedad("0 - 30 días", vencido30, totalVencido, "#28ad72"),
                CrearAntiguedad("31 - 60 días", vencido60, totalVencido, "#ff941f"),
                CrearAntiguedad("61 - 90 días", vencido90, totalVencido, "#ef4d55"),
                CrearAntiguedad("Más de 90 días", vencidoMas90, totalVencido, "#7a4de8")
            };
            rptAntiguedad.DataSource = antiguedad;
            rptAntiguedad.DataBind();
            TotalVencidoTexto = FormatearMoneda(totalVencido);
            DonutBackground = ConstruirGradienteDonut(antiguedad, totalVencido);

            decimal estadoTotal = vigente + totalVencido + cobradoPendiente;
            List<EstadoCarteraKpi> estados = new List<EstadoCarteraKpi>
            {
                CrearEstado("Vigente", vigente, estadoTotal, "#28ad72"),
                CrearEstado("Vencida", totalVencido, estadoTotal, "#ef4d55"),
                CrearEstado("Cobrado pendiente de facturar", cobradoPendiente, estadoTotal, "#506fe8")
            };
            rptEstadoCartera.DataSource = estados;
            rptEstadoCartera.DataBind();

            List<TopClienteKpi> topClientes = top
                .OrderByDescending(x => x.Value.Saldo)
                .ThenByDescending(x => x.Value.DiasMora)
                .Take(8)
                .Select(x => new TopClienteKpi
                {
                    IdCliente = x.Key,
                    Cliente = x.Value.Cliente,
                    Identificacion = x.Value.Identificacion,
                    MontoTexto = FormatearMoneda(x.Value.Saldo),
                    DiasTexto = x.Value.DiasMora.ToString(CultureInfo.InvariantCulture) + " días"
                }).ToList();
            rptTopClientes.DataSource = topClientes;
            rptTopClientes.DataBind();
            pnlTopVacio.Visible = topClientes.Count == 0;
        }

        private void CargarEvolucion(DataTable table)
        {
            List<EvolucionKpi> puntos = new List<EvolucionKpi>();
            if (table != null)
            {
                foreach (DataRow row in table.Rows)
                {
                    DateTime mes = row["InicioMes"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(row["InicioMes"]);
                    puntos.Add(new EvolucionKpi
                    {
                        Mes = mes.ToString("MMM yy", CulturaMoneda),
                        Saldo = ObtenerDecimal(row, "SaldoCartera"),
                        Cobrado = ObtenerDecimal(row, "MontoCobrado")
                    });
                }
            }
            litEvolucion.Text = ConstruirGraficoEvolucion(puntos);
        }

        private void CargarGestiones(DataTable table)
        {
            List<GestionKpi> gestiones = new List<GestionKpi>();
            if (table != null)
            {
                foreach (DataRow row in table.Rows)
                {
                    decimal porcentaje = ObtenerDecimal(row, "Porcentaje");
                    gestiones.Add(new GestionKpi
                    {
                        Nombre = ObtenerNombreGestion(Convert.ToString(row["TipoGestion"])),
                        Total = ObtenerEntero(row, "TotalGestiones"),
                        Porcentaje = Math.Round(porcentaje, 1).ToString("0.#", CultureInfo.InvariantCulture),
                        PorcentajeTexto = porcentaje.ToString("0.#", CulturaMoneda) + "%"
                    });
                }
            }

            rptGestionesMes.DataSource = gestiones;
            rptGestionesMes.DataBind();
            if (gestiones.Count > 0)
            {
                GestionKpi principal = gestiones[0];
                lblGestionPrincipal.Text = principal.Nombre;
                lblGestionPrincipalDetalle.Text = principal.Total + " acciones · " + principal.PorcentajeTexto + " del total";
            }
        }

        private void CargarCompromisos(DataTable acuerdos, DataTable promesas)
        {
            if (acuerdos != null && acuerdos.Rows.Count > 0)
            {
                lblAcuerdosAlDia.Text = ObtenerEntero(acuerdos.Rows[0], "AlDia").ToString(CulturaMoneda);
                lblAcuerdosCurso.Text = ObtenerEntero(acuerdos.Rows[0], "EnCurso").ToString(CulturaMoneda);
                lblAcuerdosIncumplidos.Text = ObtenerEntero(acuerdos.Rows[0], "Incumplidas").ToString(CulturaMoneda);
            }
            if (promesas != null && promesas.Rows.Count > 0)
            {
                lblPromesasAlDia.Text = ObtenerEntero(promesas.Rows[0], "AlDia").ToString(CulturaMoneda);
                lblPromesasCurso.Text = ObtenerEntero(promesas.Rows[0], "EnCurso").ToString(CulturaMoneda);
                lblPromesasIncumplidas.Text = ObtenerEntero(promesas.Rows[0], "Incumplidas").ToString(CulturaMoneda);
            }
        }

        private static AntiguedadKpi CrearAntiguedad(string nombre, decimal monto, decimal total, string color)
        {
            decimal porcentaje = total <= 0 ? 0 : monto * 100m / total;
            return new AntiguedadKpi
            {
                Nombre = nombre,
                Monto = monto,
                MontoTexto = FormatearMoneda(monto),
                Porcentaje = porcentaje,
                PorcentajeTexto = porcentaje.ToString("0.#", CulturaMoneda) + "%",
                Color = color
            };
        }

        private static EstadoCarteraKpi CrearEstado(string nombre, decimal monto, decimal total, string color)
        {
            decimal porcentaje = total <= 0 ? 0 : monto * 100m / total;
            return new EstadoCarteraKpi
            {
                Nombre = nombre,
                MontoTexto = FormatearMoneda(monto),
                PorcentajeTexto = porcentaje.ToString("0.#", CulturaMoneda) + "%",
                Altura = Math.Max(4m, porcentaje).ToString("0.#", CultureInfo.InvariantCulture),
                Color = color
            };
        }

        private static string ConstruirGradienteDonut(IList<AntiguedadKpi> items, decimal total)
        {
            if (total <= 0)
                return "#edf2f8";

            decimal inicio = 0m;
            List<string> segmentos = new List<string>();
            foreach (AntiguedadKpi item in items)
            {
                decimal fin = inicio + item.Porcentaje;
                segmentos.Add(item.Color + " " + inicio.ToString("0.###", CultureInfo.InvariantCulture) + "% " + fin.ToString("0.###", CultureInfo.InvariantCulture) + "%");
                inicio = fin;
            }
            return "conic-gradient(" + string.Join(",", segmentos) + ")";
        }

        private static string ConstruirGraficoEvolucion(IList<EvolucionKpi> puntos)
        {
            if (puntos == null || puntos.Count == 0)
                return "<div class=\"empty-state\">No existe información histórica para los filtros seleccionados.</div>";

            const decimal width = 820m;
            const decimal height = 250m;
            const decimal left = 62m;
            const decimal right = 18m;
            const decimal top = 16m;
            const decimal bottom = 42m;
            decimal plotWidth = width - left - right;
            decimal plotHeight = height - top - bottom;
            decimal max = puntos.Max(punto => Math.Max(punto.Saldo, punto.Cobrado));
            if (max <= 0)
                max = 1m;

            Func<int, decimal> x = delegate(int index)
            {
                return left + (puntos.Count == 1 ? plotWidth / 2m : plotWidth * index / (puntos.Count - 1m));
            };
            Func<decimal, decimal> y = delegate(decimal value)
            {
                return top + plotHeight - (value / max * plotHeight);
            };

            StringBuilder svg = new StringBuilder();
            svg.Append("<svg class=\"evolution-svg\" viewBox=\"0 0 820 250\" role=\"img\" aria-label=\"Evolución mensual de cartera y cobros\">");
            for (int i = 0; i <= 4; i++)
            {
                decimal gy = top + (plotHeight * i / 4m);
                decimal value = max * (4 - i) / 4m;
                svg.AppendFormat(CultureInfo.InvariantCulture, "<line x1=\"{0}\" y1=\"{1}\" x2=\"{2}\" y2=\"{1}\" stroke=\"#e6edf6\" stroke-width=\"1\" />", left, gy, width - right);
                svg.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#8291a7\" font-size=\"10\" text-anchor=\"end\">{2}</text>", left - 8m, gy + 3m, HttpUtility.HtmlEncode(FormatearMontoCorto(value)));
            }

            string puntosSaldo = string.Join(" ", puntos.Select((p, i) => x(i).ToString("0.##", CultureInfo.InvariantCulture) + "," + y(p.Saldo).ToString("0.##", CultureInfo.InvariantCulture)));
            string puntosCobrado = string.Join(" ", puntos.Select((p, i) => x(i).ToString("0.##", CultureInfo.InvariantCulture) + "," + y(p.Cobrado).ToString("0.##", CultureInfo.InvariantCulture)));
            svg.Append("<polyline fill=\"none\" stroke=\"#0d57f2\" stroke-width=\"4\" stroke-linecap=\"round\" stroke-linejoin=\"round\" points=\"").Append(puntosSaldo).Append("\" />");
            svg.Append("<polyline fill=\"none\" stroke=\"#25a66f\" stroke-width=\"3\" stroke-linecap=\"round\" stroke-linejoin=\"round\" points=\"").Append(puntosCobrado).Append("\" />");

            for (int i = 0; i < puntos.Count; i++)
            {
                decimal px = x(i);
                svg.AppendFormat(CultureInfo.InvariantCulture, "<circle cx=\"{0}\" cy=\"{1}\" r=\"4\" fill=\"#fff\" stroke=\"#0d57f2\" stroke-width=\"3\"><title>{2}: {3}</title></circle>", px, y(puntos[i].Saldo), HttpUtility.HtmlEncode(puntos[i].Mes), HttpUtility.HtmlEncode(FormatearMoneda(puntos[i].Saldo)));
                svg.AppendFormat(CultureInfo.InvariantCulture, "<circle cx=\"{0}\" cy=\"{1}\" r=\"3.5\" fill=\"#fff\" stroke=\"#25a66f\" stroke-width=\"2.5\"><title>{2}: {3}</title></circle>", px, y(puntos[i].Cobrado), HttpUtility.HtmlEncode(puntos[i].Mes), HttpUtility.HtmlEncode(FormatearMoneda(puntos[i].Cobrado)));
                svg.AppendFormat(CultureInfo.InvariantCulture, "<text x=\"{0}\" y=\"{1}\" fill=\"#72839d\" font-size=\"9.5\" text-anchor=\"middle\">{2}</text>", px, height - 17m, HttpUtility.HtmlEncode(puntos[i].Mes));
            }
            svg.Append("</svg>");
            return svg.ToString();
        }

        private static string ObtenerNombreGestion(string codigo)
        {
            switch ((codigo ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "LLAMADA": return "Llamadas";
                case "WHATSAPP": return "Mensajes de WhatsApp";
                case "CORREO": return "Correos enviados";
                case "SUSPENSION": return "Suspensiones";
                case "ACUERDO": return "Acuerdos de pago";
                case "RECORDATORIO": return "Recordatorios";
                case "ESTADO_CUENTA": return "Estados de cuenta";
                case "REGISTRAR_PAGO": return "Pagos registrados";
                default: return string.IsNullOrWhiteSpace(codigo) ? "Otras acciones" : codigo.Replace("_", " ");
            }
        }

        private static decimal ObtenerDecimal(DataRow row, string columna)
        {
            if (row == null || !row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return 0m;
            decimal value;
            return decimal.TryParse(Convert.ToString(row[columna]), out value) ? value : 0m;
        }

        private static int ObtenerEntero(DataRow row, string columna)
        {
            if (row == null || !row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return 0;
            int value;
            return int.TryParse(Convert.ToString(row[columna]), out value) ? value : 0;
        }

        private static string FormatearMoneda(decimal valor)
        {
            return "$ " + valor.ToString("N2", CulturaMoneda);
        }

        private static string FormatearMontoCorto(decimal valor)
        {
            if (valor >= 1000000m)
                return "$" + (valor / 1000000m).ToString("0.#", CulturaMoneda) + "M";
            if (valor >= 1000m)
                return "$" + (valor / 1000m).ToString("0.#", CulturaMoneda) + "K";
            return "$" + valor.ToString("0", CulturaMoneda);
        }

        private static string FormatearClientes(int cantidad)
        {
            return cantidad.ToString(CulturaMoneda) + (cantidad == 1 ? " cliente" : " clientes");
        }

        private static DateTime ObtenerFechaLocalEcuador()
        {
            try
            {
                TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                return DateTime.Now;
            }
        }

        private void AplicarPresetPeriodoAnalisis(string preset)
        {
            DateTime hoy = ObtenerFechaLocalEcuador().Date;
            DateTime desde = hoy.AddDays(-29);
            DateTime hasta = hoy;

            switch ((preset ?? "30D").Trim().ToUpperInvariant())
            {
                case "HOY":
                    desde = hoy;
                    hasta = hoy;
                    break;
                case "7D":
                    desde = hoy.AddDays(-6);
                    hasta = hoy;
                    break;
                case "MES_ACTUAL":
                    desde = new DateTime(hoy.Year, hoy.Month, 1);
                    hasta = hoy;
                    break;
                case "MES_ANTERIOR":
                    DateTime primerDiaActual = new DateTime(hoy.Year, hoy.Month, 1);
                    desde = primerDiaActual.AddMonths(-1);
                    hasta = primerDiaActual.AddDays(-1);
                    break;
                default:
                    desde = hoy.AddDays(-29);
                    hasta = hoy;
                    break;
            }

            if (txtAnalisisDesde != null)
                txtAnalisisDesde.Text = desde.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (txtAnalisisHasta != null)
                txtAnalisisHasta.Text = hasta.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private void ObtenerRangoAnalisis(out DateTime desde, out DateTime hasta)
        {
            DateTime hoy = ObtenerFechaLocalEcuador().Date;
            if (!DateTime.TryParseExact(txtAnalisisDesde != null ? txtAnalisisDesde.Text : string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde))
                desde = hoy.AddDays(-29);
            if (!DateTime.TryParseExact(txtAnalisisHasta != null ? txtAnalisisHasta.Text : string.Empty, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out hasta))
                hasta = hoy;

            if (desde > hasta)
            {
                DateTime tmp = desde;
                desde = hasta;
                hasta = tmp;
            }
        }

        private void CargarAnalisisGestionYRecuperacion(CobranzaFiltro filtro)
        {
            DateTime desde;
            DateTime hasta;
            ObtenerRangoAnalisis(out desde, out hasta);
            DateTime hoyEc = ObtenerFechaLocalEcuador().Date;

            if (lblAnRangoActivo != null)
                lblAnRangoActivo.Text = desde.ToString("dd/MM/yyyy") + " al " + hasta.ToString("dd/MM/yyyy");

            CobranzaAnalisisResult an = _dataAccess.ObtenerAnalisisGestionYRecuperacion(filtro, desde, hasta, hoyEc);

            decimal baseComparable = an.MontoRecuperado + an.CarteraPendienteActual;
            decimal pctRec = baseComparable > 0m ? Math.Round(an.MontoRecuperado * 100m / baseComparable, 1) : 0m;
            decimal pctPend = baseComparable > 0m ? Math.Round(100m - pctRec, 1) : 0m;

            lblAnMontoRecuperado.Text = FormatearMoneda(an.MontoRecuperado);
            lblAnMontoRecuperadoDetalle.Text = an.PagosAplicadosDirectosCantidad + " pago(s) · " + an.ClientesRecuperados + " cliente(s) recuperado(s)";
            lblAnCarteraPendiente.Text = FormatearMoneda(an.CarteraPendienteActual);
            lblAnCarteraPendienteDetalle.Text = an.ClientesConSaldoPendiente + " cliente(s) con saldo > 0";

            if (baseComparable > 0m)
            {
                lblAnPctRecuperacion.Text = pctRec.ToString("0.0", CulturaMoneda) + "% / " + pctPend.ToString("0.0", CulturaMoneda) + "%";
                litAnBarraPct.Text = string.Format(CultureInfo.InvariantCulture,
                    "<span class='an-pct-fill' style='width:{0:0.#}%'></span><span class='an-pct-pend' style='width:{1:0.#}%'></span>",
                    pctRec, pctPend);
                lblAnBaseComparable.Text = "Base comparable: " + FormatearMoneda(baseComparable);
            }
            else
            {
                lblAnPctRecuperacion.Text = "N/D";
                litAnBarraPct.Text = string.Empty;
                lblAnBaseComparable.Text = "Sin base comparable en el rango";
            }

            lblAnPagosRegistrados.Text = an.PagosRegistradosCantidad.ToString(CulturaMoneda) + " / " + an.PagosAprobadosCantidad.ToString(CulturaMoneda);
            lblAnPagosRegistradosDetalle.Text = "Stand-By actual: " + an.PagosPendientesAprobacionActualCantidad + " (" + FormatearMoneda(an.PagosPendientesAprobacionActualMonto) + ")";

            litAnEvolucionCobros.Text = ConstruirSvgLineaCobros(an.SerieCobros, desde, hasta);
            litAnPagosComparativo.Text = ConstruirComparativoPagos(an);
            litAnGestionCategorias.Text = ConstruirBarrasGestion(an);

            var filas = new List<SeguimientoAnalisisItem>();
            foreach (CobranzaAnalisisClienteRow c in an.SeguimientoClientes)
            {
                string estadoSeg;
                string clase;
                if (c.SaldoPendiente <= 0m)
                {
                    estadoSeg = "Recuperado";
                    clase = "an-badge ok";
                }
                else if (c.MontoRecuperado > 0m)
                {
                    estadoSeg = "Recuperación parcial";
                    clase = "an-badge";
                }
                else if (c.UltimaGestionFecha.HasValue)
                {
                    estadoSeg = "En seguimiento";
                    clase = "an-badge warn";
                }
                else
                {
                    estadoSeg = "Sin gestión";
                    clase = "an-badge bad";
                }

                filas.Add(new SeguimientoAnalisisItem
                {
                    IdCliente = c.IdCliente,
                    Cliente = string.IsNullOrWhiteSpace(c.Cliente) ? "Cliente #" + c.IdCliente : c.Cliente,
                    Identificacion = c.Identificacion,
                    MontoRecuperadoTexto = FormatearMoneda(c.MontoRecuperado),
                    SaldoPendienteTexto = FormatearMoneda(c.SaldoPendiente),
                    UltimaGestionTexto = c.UltimaGestionFecha.HasValue
                        ? c.UltimaGestionFecha.Value.ToString("dd/MM/yyyy") + (string.IsNullOrWhiteSpace(c.UltimaGestionTipo) ? "" : " · " + c.UltimaGestionTipo)
                        : "Sin registro",
                    UltimoPagoTexto = c.UltimoPagoFecha.HasValue
                        ? c.UltimoPagoFecha.Value.ToString("dd/MM/yyyy") + (string.IsNullOrWhiteSpace(c.UltimoPagoEstado) ? "" : " · " + c.UltimoPagoEstado)
                        : "Sin registro",
                    EstadoSeguimiento = estadoSeg,
                    EstadoClase = clase,
                    ProximaAccionTexto = c.ProximaAccionFecha.HasValue ? c.ProximaAccionFecha.Value.ToString("dd/MM/yyyy") : "-"
                });
            }

            rptSeguimientoAnalisis.DataSource = filas;
            rptSeguimientoAnalisis.DataBind();
            pnlAnSeguimientoVacio.Visible = filas.Count == 0;
        }

        private string ConstruirSvgLineaCobros(List<CobranzaAnalisisPuntoSerie> serie, DateTime desde, DateTime hasta)
        {
            List<CobranzaAnalisisPuntoSerie> puntos = AgruparSeriePorPeriodo(serie, desde, hasta);
            if (puntos.Count == 0)
                return "<div class='empty-state'>No hay cobros aplicados en el período seleccionado.</div>";

            decimal maxVal = Math.Max(1m, puntos.Max(x => x.Monto));
            int width = 520;
            int height = 170;
            int padLeft = 52;
            int padRight = 16;
            int padTop = 16;
            int padBottom = 28;
            int plotW = width - padLeft - padRight;
            int plotH = height - padTop - padBottom;

            StringBuilder svg = new StringBuilder();
            svg.Append("<svg viewBox='0 0 520 170' style='width:100%;height:auto;display:block;' role='img' aria-label='Evolución de cobros'>");

            for (int i = 0; i <= 3; i++)
            {
                decimal val = maxVal * (3 - i) / 3m;
                int y = padTop + (plotH * i / 3);
                svg.AppendFormat(CultureInfo.InvariantCulture,
                    "<line x1='{0}' y1='{1}' x2='{2}' y2='{1}' stroke='rgba(148,163,184,0.25)' stroke-dasharray='3,3' />",
                    padLeft, y, width - padRight);
                svg.AppendFormat(CultureInfo.InvariantCulture,
                    "<text x='{0}' y='{1}' text-anchor='end' fill='currentColor' opacity='0.65' font-size='9'>{2}</text>",
                    padLeft - 6, y + 3, HttpUtility.HtmlEncode(FormatearMontoCorto(val)));
            }

            StringBuilder poly = new StringBuilder();
            StringBuilder dots = new StringBuilder();
            int count = puntos.Count;
            for (int i = 0; i < count; i++)
            {
                double x = count == 1 ? padLeft + plotW / 2.0 : padLeft + (plotW * i / (double)(count - 1));
                double y = padTop + plotH - (double)(puntos[i].Monto / maxVal) * plotH;
                poly.AppendFormat(CultureInfo.InvariantCulture, "{0:0.##},{1:0.##} ", x, y);
                dots.AppendFormat(CultureInfo.InvariantCulture,
                    "<circle cx='{0:0.##}' cy='{1:0.##}' r='3.5' fill='#22a66f'><title>{2}: {3}</title></circle>",
                    x, y, HttpUtility.HtmlEncode(puntos[i].Fecha.ToString("dd/MM/yyyy")), HttpUtility.HtmlEncode(FormatearMoneda(puntos[i].Monto)));

                if (i == 0 || i == count - 1 || (count <= 8) || (i % Math.Max(1, count / 4) == 0))
                {
                    svg.AppendFormat(CultureInfo.InvariantCulture,
                        "<text x='{0:0.##}' y='{1}' text-anchor='middle' fill='currentColor' opacity='0.65' font-size='8.5'>{2}</text>",
                        x, height - 8, HttpUtility.HtmlEncode(puntos[i].Fecha.ToString("dd/MM")));
                }
            }

            svg.AppendFormat("<polyline fill='none' stroke='#22a66f' stroke-width='2.5' stroke-linecap='round' stroke-linejoin='round' points='{0}' />", poly.ToString().Trim());
            svg.Append(dots.ToString());
            svg.Append("</svg>");
            return svg.ToString();
        }

        private string ConstruirComparativoPagos(CobranzaAnalisisResult an)
        {
            decimal totalEmitido = an.SerieObligacionesEmitidas.Sum(x => x.Monto);
            int maxCant = Math.Max(1, Math.Max(an.PagosRegistradosCantidad, Math.Max(an.PagosAprobadosCantidad, an.PagosStandByPeriodoCantidad)));
            decimal maxMonto = Math.Max(1m, Math.Max(totalEmitido, an.MontoRecuperado));
            StringBuilder sb = new StringBuilder("<div class='an-bar-list'>");
            AgregarBarraComparativa(sb, "Pagos registrados", an.PagosRegistradosCantidad + " · " + FormatearMoneda(an.PagosRegistradosMonto), an.PagosRegistradosCantidad, maxCant, "#446ce7");
            AgregarBarraComparativa(sb, "Pagos aprobados / aplicados", an.PagosAprobadosCantidad + " · " + FormatearMoneda(an.PagosAprobadosMonto), an.PagosAprobadosCantidad, maxCant, "#22a66f");
            AgregarBarraComparativa(sb, "Pendientes Stand-By", an.PagosStandByPeriodoCantidad + " · " + FormatearMoneda(an.PagosStandByPeriodoMonto), an.PagosStandByPeriodoCantidad, maxCant, "#ff941f");
            AgregarBarraComparativa(sb, "Obligaciones emitidas", FormatearMoneda(totalEmitido), totalEmitido, maxMonto, "#0d57f2");
            AgregarBarraComparativa(sb, "Cobrado aplicado", FormatearMoneda(an.MontoRecuperado), an.MontoRecuperado, maxMonto, "#159957");
            sb.Append("</div>");
            return sb.ToString();
        }

        private string ConstruirBarrasGestion(CobranzaAnalisisResult an)
        {
            int max = Math.Max(1, new[] {
                an.GestionesRealizadas, an.ComunicacionesRegistradas, an.WhatsAppRegistrados,
                an.CorreosRegistrados, an.LlamadasRegistradas, an.NotasInternas,
                an.RecordatoriosPendientes, an.CompromisosCumplidos, an.PromesasIncumplidas, an.AcuerdosActivos
            }.Max());
            StringBuilder sb = new StringBuilder("<div class='an-bar-list'>");
            AgregarBarraComparativa(sb, "Gestiones (" + an.GestionesSinRecuperacion + " sin cobro)", an.GestionesRealizadas.ToString(CulturaMoneda), an.GestionesRealizadas, max, "#0d57f2");
            AgregarBarraComparativa(sb, "Comunicaciones (WA/Correo/Llam.)", an.ComunicacionesRegistradas.ToString(CulturaMoneda), an.ComunicacionesRegistradas, max, "#22a66f");
            AgregarBarraComparativa(sb, "WhatsApp / Correo / Llamada", an.WhatsAppRegistrados + " / " + an.CorreosRegistrados + " / " + an.LlamadasRegistradas, Math.Max(an.WhatsAppRegistrados, Math.Max(an.CorreosRegistrados, an.LlamadasRegistradas)), max, "#10b981");
            AgregarBarraComparativa(sb, "Notas internas", an.NotasInternas.ToString(CulturaMoneda), an.NotasInternas, max, "#ff941f");
            AgregarBarraComparativa(sb, "Recordatorios (Creados / Pend.)", an.RecordatoriosCreados + " / " + an.RecordatoriosPendientes, Math.Max(an.RecordatoriosCreados, an.RecordatoriosPendientes), max, "#446ce7");
            AgregarBarraComparativa(sb, "Compromisos cumplidos / Acuerdos activos", an.CompromisosCumplidos + " / " + an.AcuerdosActivos, Math.Max(an.CompromisosCumplidos, an.AcuerdosActivos), max, "#7a4de8");
            AgregarBarraComparativa(sb, "Promesas por vencer / Incumplidas", an.PromesasProximasVencer + " / " + an.PromesasIncumplidas, Math.Max(an.PromesasProximasVencer, an.PromesasIncumplidas), max, "#ef4d55");
            sb.Append("</div>");
            return sb.ToString();
        }

        private static void AgregarBarraComparativa(StringBuilder sb, string etiqueta, string valorTexto, decimal valor, decimal maximo, string color)
        {
            decimal pct = maximo > 0m ? Math.Min(100m, Math.Round(valor * 100m / maximo, 1)) : 0m;
            if (valor > 0m && pct < 3m)
                pct = 3m;

            sb.Append("<div>");
            sb.AppendFormat("<div class='an-bar-row-head'><span>{0}</span><span>{1}</span></div>",
                HttpUtility.HtmlEncode(etiqueta), HttpUtility.HtmlEncode(valorTexto));
            sb.AppendFormat(CultureInfo.InvariantCulture,
                "<div class='an-bar-track'><div class='an-bar-fill' style='width:{0:0.#}%;background:{1};'></div></div>",
                pct, color);
            sb.Append("</div>");
        }

        private static List<CobranzaAnalisisPuntoSerie> AgruparSeriePorPeriodo(List<CobranzaAnalisisPuntoSerie> serie, DateTime desde, DateTime hasta)
        {
            if (serie == null || serie.Count == 0)
                return new List<CobranzaAnalisisPuntoSerie>();

            double dias = (hasta.Date - desde.Date).TotalDays;
            if (dias <= 35)
                return serie.OrderBy(x => x.Fecha).ToList();

            if (dias <= 120)
            {
                return serie
                    .GroupBy(x => x.Fecha.Date.AddDays(-(int)x.Fecha.DayOfWeek))
                    .Select(g => new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = g.Key,
                        Cantidad = g.Sum(i => i.Cantidad),
                        Monto = g.Sum(i => i.Monto)
                    })
                    .OrderBy(x => x.Fecha)
                    .ToList();
            }

            return serie
                .GroupBy(x => new DateTime(x.Fecha.Year, x.Fecha.Month, 1))
                .Select(g => new CobranzaAnalisisPuntoSerie
                {
                    Fecha = g.Key,
                    Cantidad = g.Sum(i => i.Cantidad),
                    Monto = g.Sum(i => i.Monto)
                })
                .OrderBy(x => x.Fecha)
                .ToList();
        }

        private sealed class SeguimientoAnalisisItem
        {
            public int IdCliente { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public string MontoRecuperadoTexto { get; set; }
            public string SaldoPendienteTexto { get; set; }
            public string UltimaGestionTexto { get; set; }
            public string UltimoPagoTexto { get; set; }
            public string EstadoSeguimiento { get; set; }
            public string EstadoClase { get; set; }
            public string ProximaAccionTexto { get; set; }
        }

        private sealed class AntiguedadKpi
        {
            public string Nombre { get; set; }
            public decimal Monto { get; set; }
            public string MontoTexto { get; set; }
            public decimal Porcentaje { get; set; }
            public string PorcentajeTexto { get; set; }
            public string Color { get; set; }
        }

        private sealed class EstadoCarteraKpi
        {
            public string Nombre { get; set; }
            public string MontoTexto { get; set; }
            public string PorcentajeTexto { get; set; }
            public string Altura { get; set; }
            public string Color { get; set; }
        }

        private sealed class EvolucionKpi
        {
            public string Mes { get; set; }
            public decimal Saldo { get; set; }
            public decimal Cobrado { get; set; }
        }

        private sealed class GestionKpi
        {
            public string Nombre { get; set; }
            public int Total { get; set; }
            public string Porcentaje { get; set; }
            public string PorcentajeTexto { get; set; }
        }

        private sealed class TopClienteAcumulado
        {
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public decimal Saldo { get; set; }
            public int DiasMora { get; set; }
        }

        private sealed class TopClienteKpi
        {
            public int IdCliente { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
            public string MontoTexto { get; set; }
            public string DiasTexto { get; set; }
        }
    }
}
