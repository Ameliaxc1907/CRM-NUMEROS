using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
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
        protected DropDownList ddlServicioAnalisis;
        protected DropDownList ddlModoFechaAnalisis;
        protected TextBox txtMetaCobranza;
        protected Button btnAplicarAnalisis;
        protected Label lblAnRangoActivo;
        protected Label lblAnCriterioFecha;
        protected Literal litAnChartDataScript;
        protected Label lblAnVentasMonto;
        protected Label lblAnVentasDetalle;
        protected Label lblAnMontoRecuperado;
        protected Label lblAnMontoRecuperadoDetalle;
        protected Label lblAnCarteraPendiente;
        protected Label lblAnCarteraPendienteDetalle;
        protected Label lblAnPctRecuperacion;
        protected Literal litAnBarraPct;
        protected Label lblAnBaseComparable;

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
                CargarServiciosAnalisis();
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
                    string tipoRaw = Convert.ToString(row["TipoGestion"]).Trim().ToUpperInvariant();
                    if (tipoRaw == "NOTA_INTERNA")
                        continue;

                    decimal porcentaje = ObtenerDecimal(row, "Porcentaje");
                    gestiones.Add(new GestionKpi
                    {
                        Nombre = ObtenerNombreGestion(tipoRaw),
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

        private void CargarServiciosAnalisis()
        {
            if (ddlServicioAnalisis == null)
                return;
            ddlServicioAnalisis.Items.Clear();
            ddlServicioAnalisis.Items.Add(new ListItem("Todos los servicios", "0"));
            DataTable dt = _dataAccess.ObtenerCatalogoServiciosAnalisis();
            foreach (DataRow row in dt.Rows)
            {
                ddlServicioAnalisis.Items.Add(new ListItem(
                    Convert.ToString(row["Descripcion"]),
                    Convert.ToString(row["IdServicio"])));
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
                case "12M":
                    desde = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-11);
                    hasta = hoy;
                    break;
                case "ANIO_ACTUAL":
                    desde = new DateTime(hoy.Year, 1, 1);
                    hasta = new DateTime(hoy.Year, 12, 31);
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

            int idServicio = 0;
            if (ddlServicioAnalisis != null)
                int.TryParse(ddlServicioAnalisis.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out idServicio);

            bool modoCohorte = ddlModoFechaAnalisis != null && string.Equals(ddlModoFechaAnalisis.SelectedValue, "COHORTE", StringComparison.OrdinalIgnoreCase);

            decimal meta = 0m;
            if (txtMetaCobranza != null)
            {
                string metaTxt = (txtMetaCobranza.Text ?? string.Empty).Trim().Replace("$", string.Empty).Replace(" ", string.Empty).Replace(",", ".");
                decimal.TryParse(metaTxt, NumberStyles.Number, CultureInfo.InvariantCulture, out meta);
                if (meta < 0m) meta = 0m;
            }

            if (lblAnRangoActivo != null)
                lblAnRangoActivo.Text = desde.ToString("dd/MM/yyyy") + " al " + hasta.ToString("dd/MM/yyyy");
            if (lblAnCriterioFecha != null)
                lblAnCriterioFecha.Text = modoCohorte
                    ? "Cohorte: ventas emitidas en el rango y su recuperación acumulada."
                    : "Actividad: ventas por FechaEmisión y cobros aplicados por FechaPago.";

            CobranzaComparativoResult data = _dataAccess.ObtenerAnalisisComparativoServicios(filtro, desde, hasta, idServicio, modoCohorte);

            decimal baseComparable = modoCohorte
                ? data.VentasMonto
                : (data.CobrosMonto + data.PendienteMonto);
            decimal pctRec = baseComparable > 0m ? Math.Round(data.CobrosMonto * 100m / baseComparable, 1) : 0m;
            decimal pctMeta = meta > 0m ? Math.Round(data.CobrosMonto * 100m / meta, 1) : 0m;
            decimal pctBarraRec = Math.Min(100m, Math.Max(0m, pctRec));
            decimal pctBarraPend = Math.Max(0m, 100m - pctBarraRec);

            lblAnVentasMonto.Text = FormatearMoneda(data.VentasMonto);
            lblAnVentasDetalle.Text = data.VentasCantidad.ToString(CulturaMoneda) + " documento(s) emitido(s)";
            lblAnMontoRecuperado.Text = FormatearMoneda(data.CobrosMonto);
            lblAnMontoRecuperadoDetalle.Text = data.CobrosDocumentosCantidad.ToString(CulturaMoneda) + " documento(s) con recuperación";
            lblAnCarteraPendiente.Text = FormatearMoneda(data.PendienteMonto);
            lblAnCarteraPendienteDetalle.Text = data.PendienteCantidad.ToString(CulturaMoneda) + " documento(s) pendiente(s)";

            lblAnPctRecuperacion.Text = (baseComparable > 0m ? pctRec.ToString("0.0", CulturaMoneda) + "%" : "N/D")
                + " / " + (meta > 0m ? pctMeta.ToString("0.0", CulturaMoneda) + "%" : "Sin meta");
            litAnBarraPct.Text = baseComparable > 0m
                ? string.Format(CultureInfo.InvariantCulture,
                    "<span class='an-pct-fill' style='width:{0:0.#}%'></span><span class='an-pct-pend' style='width:{1:0.#}%'></span>",
                    pctBarraRec, pctBarraPend)
                : string.Empty;
            lblAnBaseComparable.Text = string.Format(CulturaMoneda,
                "Total: {0} | Parcial: {1} | Sin cobro: {2}",
                data.DocsTotalCobrados, data.DocsPagoParcial, data.DocsSinCobro);

            var puntos = ConstruirBucketsZeroFill(data, desde, hasta);
            var payload = new
            {
                meta = meta,
                points = puntos.Select(p => new { l = p.Etiqueta, v = p.Ventas, c = p.Cobros, p = p.Pendiente }).ToList(),
                services = data.Servicios.Select(s => new { n = s.Servicio, v = s.VentasMonto, c = s.CobrosMonto, p = s.PendienteMonto }).ToList()
            };
            JavaScriptSerializer js = new JavaScriptSerializer();
            litAnChartDataScript.Text = "<script>window.anChartPayload=" + js.Serialize(payload) + ";if(window.anRenderChart){window.anRenderChart();}</script>";
        }

        private static List<BucketComparativo> ConstruirBucketsZeroFill(CobranzaComparativoResult data, DateTime desde, DateTime hasta)
        {
            var resultado = new List<BucketComparativo>();
            double dias = (hasta.Date - desde.Date).TotalDays;

            if (dias <= 35)
            {
                for (DateTime d = desde.Date; d <= hasta.Date; d = d.AddDays(1))
                {
                    resultado.Add(new BucketComparativo
                    {
                        Inicio = d,
                        Fin = d,
                        Etiqueta = d.ToString("dd/MM", CulturaMoneda)
                    });
                }
            }
            else if (dias <= 120)
            {
                for (DateTime d = desde.Date; d <= hasta.Date; d = d.AddDays(7))
                {
                    DateTime fin = d.AddDays(6) > hasta.Date ? hasta.Date : d.AddDays(6);
                    resultado.Add(new BucketComparativo
                    {
                        Inicio = d,
                        Fin = fin,
                        Etiqueta = "Sem " + d.ToString("dd/MM", CulturaMoneda)
                    });
                }
            }
            else
            {
                DateTime mesInicio = new DateTime(desde.Year, desde.Month, 1);
                DateTime mesLimite = new DateTime(hasta.Year, hasta.Month, 1);
                for (DateTime m = mesInicio; m <= mesLimite; m = m.AddMonths(1))
                {
                    DateTime fin = m.AddMonths(1).AddDays(-1);
                    resultado.Add(new BucketComparativo
                    {
                        Inicio = m,
                        Fin = fin,
                        Etiqueta = m.ToString("MMM yy", CulturaMoneda)
                    });
                }
            }

            foreach (BucketComparativo b in resultado)
            {
                b.Ventas = data.SerieVentas.Where(x => x.Fecha.Date >= b.Inicio && x.Fecha.Date <= b.Fin).Sum(x => x.Monto);
                b.Cobros = data.SerieCobros.Where(x => x.Fecha.Date >= b.Inicio && x.Fecha.Date <= b.Fin).Sum(x => x.Monto);
                b.Pendiente = data.SeriePendiente.Where(x => x.Fecha.Date >= b.Inicio && x.Fecha.Date <= b.Fin).Sum(x => x.Monto);
            }

            return resultado;
        }

        private sealed class BucketComparativo
        {
            public DateTime Inicio { get; set; }
            public DateTime Fin { get; set; }
            public string Etiqueta { get; set; }
            public decimal Ventas { get; set; }
            public decimal Cobros { get; set; }
            public decimal Pendiente { get; set; }
        }

        private sealed class ServicioComparativoItem
        {
            public string Servicio { get; set; }
            public string VentasTexto { get; set; }
            public string CobrosTexto { get; set; }
            public string PendienteTexto { get; set; }
            public string PctRecuperacionTexto { get; set; }
            public string EstadoClase { get; set; }
            public string BrechaTexto { get; set; }
            public string ConversionTexto { get; set; }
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
