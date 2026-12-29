using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Inicio1
    {

        const string SessionSriMensajeKey = "SriConsultaMensajeInicio";
        const string SessionSriPeticionKey = "SriConsultaPeticionInicio";
        const string SessionSriActividadKey = "SriConsultaActividadInicio";
        const string SessionSriCasillaSinKey = "SriConsultaCasillaSinInicio";
        const string SessionSriCasillaConKey = "SriConsultaCasillaConInicio";
        List<ListItem> _actividadesSriOpciones;
        List<ListItem> _casillasSriOpciones;
        string _actividadSriPredeterminada;

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            CargarPeriodosSri();
            CargarCredencialesSri(!IsPostBack);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ConfigurarPeriodoSri();

            if (!IsPostBack)
            {
                SeleccionarAnioSriPredeterminado();
                SeleccionarMesSriPredeterminado();
                SeleccionarDiaSriPredeterminado();
                SeleccionarSemestreSriPredeterminado();
                AbrirPestanaSolicitada();
                RestaurarResultadosSriSiExisten();
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtSriClave.Text))
                txtSriClave.Attributes["value"] = txtSriClave.Text;

            base.OnPreRender(e);
        }

        void AbrirPestanaSolicitada()
        {
            string tab = (Request.QueryString["tab"] ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(tab))
            {
                AbrirPestanaSri(0);
                return;
            }

            if (tab == "ventas")
            {
                AbrirPestanaSri(1);
                return;
            }

            if (tab == "compras")
            {
                AbrirPestanaSri(2);
                return;
            }

            if (tab == "declaracion")
                AbrirPestanaSri(3);
        }

        void AbrirPestanaSri(int index)
        {
            ltrCompras.Text = string.Empty;
            ltrDdeclaracion.Text = string.Empty;
            ltrVentas.Text = string.Empty;
            Session["idMovimiento"] = lblIdMovimiento.Text;
            RadTabStrip1.SelectedIndex = index;
            paginas.SelectedIndex = index;

            if (index == 1 && lblIdMovimiento.Text != string.Empty)
                ltrVentas.Text = @"<iframe width =""100%"" src=ingresos.aspx></iframe>";

            if (index == 2 && lblIdMovimiento.Text != string.Empty)
                ltrCompras.Text = @"<iframe width =""100%"" src=compras.aspx></iframe>";

            if (index == 3 && lblIdMovimiento.Text != string.Empty)
                ltrDdeclaracion.Text = @"<iframe width =""100%"" src=DeclaracionIva.aspx></iframe>";
        }

        void MostrarMensajeSri(string mensaje, bool exito)
        {
            lblSriMensaje.Text = mensaje;
            lblSriMensaje.ForeColor = exito ? System.Drawing.Color.DarkGreen : System.Drawing.Color.Firebrick;
        }

        int ObtenerIdClienteSri()
        {
            int idCliente = v.validaNumInt(lblIdCli.Text);
            if (idCliente > 0)
                return idCliente;

            return Session["idCliente"] == null ? 0 : v.validaNumInt(Session["idCliente"].ToString());
        }

        void CargarCredencialesSri(bool seleccionarAutomatica)
        {
            ddlSriCredencial.Items.Clear();
            ddlSriCredencial.Items.Add(new ListItem("Seleccione usuario guardado", string.Empty));

            int idCliente = ObtenerIdClienteSri();
            if (idCliente <= 0)
                return;

            List<Datos.CLIENTEPASSWORD> credenciales = db.CLIENTEPASSWORD
                .Where(a => a.idCliente == idCliente)
                .OrderBy(a => a.Institucion)
                .ThenBy(a => a.NombreUsuario)
                .ToList();

            Datos.CLIENTES cliente = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);
            if (cliente != null && !string.IsNullOrWhiteSpace(cliente.NombreUsuario))
            {
                bool existePrincipal = credenciales.Any(a =>
                    string.Equals((a.NombreUsuario ?? string.Empty).Trim(), (cliente.NombreUsuario ?? string.Empty).Trim(), System.StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((a.Password ?? string.Empty).Trim(), (cliente.Password ?? string.Empty).Trim(), System.StringComparison.Ordinal));

                if (!existePrincipal)
                {
                    credenciales.Insert(0, new Datos.CLIENTEPASSWORD
                    {
                        sec = -1,
                        Institucion = "Principal",
                        NombreUsuario = cliente.NombreUsuario,
                        Password = cliente.Password
                    });
                }
            }

            foreach (Datos.CLIENTEPASSWORD credencial in credenciales)
            {
                string institucion = string.IsNullOrWhiteSpace(credencial.Institucion) ? "Sin institucion" : credencial.Institucion.Trim();
                string usuario = (credencial.NombreUsuario ?? string.Empty).Trim();
                ddlSriCredencial.Items.Add(new ListItem(institucion + " - " + usuario, credencial.sec.ToString(CultureInfo.InvariantCulture)));
            }

            if (seleccionarAutomatica && ddlSriCredencial.Items.Count == 2)
            {
                ddlSriCredencial.SelectedIndex = 1;
                AplicarCredencialSriSeleccionada();
            }
        }

        void AplicarCredencialSriSeleccionada()
        {
            txtSriUsuario.Text = string.Empty;
            txtSriClave.Text = string.Empty;

            int idCliente = ObtenerIdClienteSri();
            if (idCliente <= 0 || string.IsNullOrWhiteSpace(ddlSriCredencial.SelectedValue))
                return;

            int sec = v.validaNumInt(ddlSriCredencial.SelectedValue);
            Datos.CLIENTEPASSWORD credencial = null;

            if (sec == -1)
            {
                Datos.CLIENTES cliente = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);
                if (cliente != null)
                {
                    credencial = new Datos.CLIENTEPASSWORD
                    {
                        NombreUsuario = cliente.NombreUsuario,
                        Password = cliente.Password
                    };
                }
            }
            else
            {
                credencial = db.CLIENTEPASSWORD.FirstOrDefault(a => a.sec == sec && a.idCliente == idCliente);
            }

            if (credencial == null)
                return;

            txtSriUsuario.Text = (credencial.NombreUsuario ?? string.Empty).Trim();
            txtSriClave.Text = credencial.Password ?? string.Empty;
            txtSriClave.Attributes["value"] = txtSriClave.Text;
        }

        void CargarPeriodosSri()
        {
            if (ddlSriAnioConsulta.Items.Count == 0)
            {
                int anioActual = DateTime.Today.Year;
                for (int anio = anioActual - 3; anio <= anioActual + 1; anio++)
                    ddlSriAnioConsulta.Items.Add(new ListItem(anio.ToString(CultureInfo.InvariantCulture), anio.ToString(CultureInfo.InvariantCulture)));
            }

            if (ddlSriMesConsulta.Items.Count == 0)
            {
                ddlSriMesConsulta.Items.Add(new ListItem("Seleccione mes", "0"));
                ddlSriMesFiltro.Items.Add(new ListItem("Todos los meses", "0"));
                for (int mes = 1; mes <= 12; mes++)
                {
                    string nombre = CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes);
                    string texto = char.ToUpper(nombre[0]) + nombre.Substring(1);
                    ddlSriMesConsulta.Items.Add(new ListItem(texto, mes.ToString(CultureInfo.InvariantCulture)));
                    ddlSriMesFiltro.Items.Add(new ListItem(texto, mes.ToString(CultureInfo.InvariantCulture)));
                }
            }

            if (ddlSriDiaConsulta.Items.Count == 0)
            {
                ddlSriDiaConsulta.Items.Add(new ListItem("Seleccione día", "0"));
                for (int dia = 1; dia <= 31; dia++)
                    ddlSriDiaConsulta.Items.Add(new ListItem(dia.ToString(CultureInfo.InvariantCulture), dia.ToString(CultureInfo.InvariantCulture)));
            }
        }

        void SeleccionarAnioSriPredeterminado()
        {
            string anio = DateTime.Today.Year.ToString(CultureInfo.InvariantCulture);
            ListItem item = ddlSriAnioConsulta.Items.FindByValue(anio);
            if (item != null)
                ddlSriAnioConsulta.SelectedValue = item.Value;
        }

        void SeleccionarMesSriPredeterminado()
        {
            string mes = DateTime.Today.Month.ToString(CultureInfo.InvariantCulture);
            ListItem item = ddlSriMesConsulta.Items.FindByValue(mes);
            if (item != null)
                ddlSriMesConsulta.SelectedValue = item.Value;
        }

        void SeleccionarDiaSriPredeterminado()
        {
            string dia = DateTime.Today.Day.ToString(CultureInfo.InvariantCulture);
            ListItem item = ddlSriDiaConsulta.Items.FindByValue(dia);
            if (item != null)
                ddlSriDiaConsulta.SelectedValue = item.Value;
        }

        void SeleccionarSemestreSriPredeterminado()
        {
            string semestre = DateTime.Today.Month <= 6 ? "1" : "2";
            ListItem item = ddlSriSemestreConsulta.Items.FindByValue(semestre);
            if (item != null)
                ddlSriSemestreConsulta.SelectedValue = item.Value;
        }

        void ConfigurarPeriodoSri()
        {
            bool esDiario = string.Equals(ddlSriPeriodoConsulta.SelectedValue, "DIARIO", StringComparison.OrdinalIgnoreCase);
            bool esSemestral = string.Equals(ddlSriPeriodoConsulta.SelectedValue, "SEMESTRAL", StringComparison.OrdinalIgnoreCase);
            ddlSriMesConsulta.Enabled = esDiario || !esSemestral;
            ddlSriDiaConsulta.Enabled = esDiario;
            ddlSriSemestreConsulta.Enabled = esSemestral;
        }

        Dictionary<string, string> ObtenerSeleccionesSri(string key)
        {
            var valores = Session[key] as Dictionary<string, string>;
            if (valores == null)
            {
                valores = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                Session[key] = valores;
            }

            return valores;
        }

        void LimpiarSeleccionesSri()
        {
            Session.Remove(SessionSriActividadKey);
            Session.Remove(SessionSriCasillaSinKey);
            Session.Remove(SessionSriCasillaConKey);
        }

        void PersistirSeleccionesSriVisibles()
        {
            Dictionary<string, string> actividades = ObtenerSeleccionesSri(SessionSriActividadKey);
            Dictionary<string, string> casillasSin = ObtenerSeleccionesSri(SessionSriCasillaSinKey);
            Dictionary<string, string> casillasCon = ObtenerSeleccionesSri(SessionSriCasillaConKey);

            foreach (GridViewRow row in gvSriResultados.Rows)
            {
                HiddenField hfAutorizacion = row.FindControl("hfSriAutorizacion") as HiddenField;
                DropDownList ddlActividad = row.FindControl("ddlSriActividadFila") as DropDownList;
                DropDownList ddlCasillaSin = row.FindControl("ddlSriCasillaSinFila") as DropDownList;
                DropDownList ddlCasillaCon = row.FindControl("ddlSriCasillaConFila") as DropDownList;
                string autorizacion = hfAutorizacion == null ? string.Empty : (hfAutorizacion.Value ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(autorizacion) || ddlActividad == null || ddlCasillaSin == null || ddlCasillaCon == null)
                    continue;

                if (ddlActividad.SelectedIndex > 0)
                    actividades[autorizacion] = ddlActividad.SelectedValue;
                else
                    actividades.Remove(autorizacion);

                if (ddlCasillaSin.SelectedIndex > 0)
                    casillasSin[autorizacion] = ddlCasillaSin.SelectedValue;
                else
                    casillasSin.Remove(autorizacion);

                if (ddlCasillaCon.SelectedIndex > 0)
                    casillasCon[autorizacion] = ddlCasillaCon.SelectedValue;
                else
                    casillasCon.Remove(autorizacion);
            }
        }

        List<Clases.SriComprobante> FiltrarResultadosSri(List<Clases.SriComprobante> resultados, Clases.SriConsultaPeticion peticion)
        {
            IEnumerable<Clases.SriComprobante> consulta = (resultados ?? new List<Clases.SriComprobante>());
            if (peticion != null &&
                string.Equals(peticion.TipoPeriodo, "SEMESTRAL", StringComparison.OrdinalIgnoreCase) &&
                peticion.MesFiltro > 0)
            {
                consulta = consulta.Where(a => ObtenerMesComprobanteSri(a) == peticion.MesFiltro);
            }

            return consulta.ToList();
        }

        void EnlazarResultadosSriDesdeSession()
        {
            var resultados = ObtenerResultadosSri();
            var peticion = Session[SessionSriPeticionKey] as Clases.SriConsultaPeticion;
            List<Clases.SriComprobante> visibles = FiltrarResultadosSri(resultados, peticion);
            gvSriResultados.DataSource = visibles;
            gvSriResultados.DataBind();
            pnlSriResultados.Visible = resultados.Count > 0;
            pnlSriFiltroMes.Visible = peticion != null && string.Equals(peticion.TipoPeriodo, "SEMESTRAL", StringComparison.OrdinalIgnoreCase) && resultados.Count > 0;
        }

        int ObtenerMesComprobanteSri(Clases.SriComprobante comprobante)
        {
            DateTime? fecha = ParsearFechaSri(comprobante == null ? string.Empty : comprobante.FechaEmision);
            return fecha.HasValue ? fecha.Value.Month : 0;
        }

        List<Clases.SriComprobante> ObtenerResultadosSri()
        {
            return Session[Clases.SriComprobantesClient.SessionResultadosKey] as List<Clases.SriComprobante>
                   ?? new List<Clases.SriComprobante>();
        }

        List<ListItem> ObtenerActividadesSriOpciones()
        {
            if (_actividadesSriOpciones != null)
                return _actividadesSriOpciones;

            _actividadesSriOpciones = db.GTACTIVIDADESPARAM
                .Where(a => a.tipo == "C" || a.tipo == "T" || a.tipo == "I")
                .OrderBy(a => a.descripcion)
                .ToList()
                .Select(a => new ListItem(a.descripcion, a.idActividad.ToString()))
                .ToList();

            return _actividadesSriOpciones;
        }

        string ObtenerActividadSriPredeterminada()
        {
            if (_actividadSriPredeterminada != null)
                return _actividadSriPredeterminada;

            int idCliente = ObtenerIdClienteSri();
            if (idCliente <= 0)
                return _actividadSriPredeterminada = string.Empty;

            Datos.CLIENTES cliente = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);
            if (cliente == null)
                return _actividadSriPredeterminada = string.Empty;

            string actividadPorTexto = BuscarActividadSriPorTexto(cliente.actividadContribuyente);
            if (string.IsNullOrWhiteSpace(actividadPorTexto))
                actividadPorTexto = BuscarActividadSriPorTexto(cliente.actividadEconomica);
            if (!string.IsNullOrWhiteSpace(actividadPorTexto))
                return _actividadSriPredeterminada = actividadPorTexto;

            Datos.GTINICIAL inicial = ObtenerInicialSri();
            string actividadPrincipal = MapearActividadClienteASri(inicial == null ? null : inicial.actividad);
            if (!string.IsNullOrWhiteSpace(actividadPrincipal))
                return _actividadSriPredeterminada = actividadPrincipal;

            return _actividadSriPredeterminada = MapearActividadClienteASri(inicial == null ? null : inicial.actividad2);
        }

        Datos.GTINICIAL ObtenerInicialSri()
        {
            int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
            if (idMovimiento <= 0)
                return null;

            return db.GTINICIAL.FirstOrDefault(a => a.sec == idMovimiento);
        }

        string BuscarActividadSriPorTexto(string actividadContribuyente)
        {
            string texto = (actividadContribuyente ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;

            Datos.GTACTIVIDADESPARAM actividad = db.GTACTIVIDADESPARAM
                .Where(a => (a.tipo == "C" || a.tipo == "T" || a.tipo == "I") && a.descripcion != null)
                .ToList()
                .OrderByDescending(a => a.descripcion.Length)
                .FirstOrDefault(a => texto.IndexOf(a.descripcion, StringComparison.OrdinalIgnoreCase) >= 0
                                  || a.descripcion.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0);

            return actividad == null ? string.Empty : actividad.idActividad.ToString(CultureInfo.InvariantCulture);
        }

        string MapearActividadClienteASri(string actividadCliente)
        {
            int idActividad = v.validaNumInt(actividadCliente);
            if (idActividad <= 0)
                return string.Empty;

            Datos.GTACTIVIDADESPARAM actividad = db.GTACTIVIDADESPARAM.FirstOrDefault(a => a.sec == idActividad)
                ?? db.GTACTIVIDADESPARAM.FirstOrDefault(a => a.idActividad == idActividad);
            return actividad == null ? string.Empty : actividad.idActividad.ToString(CultureInfo.InvariantCulture);
        }

        List<ListItem> ObtenerCasillasSriOpciones()
        {
            if (_casillasSriOpciones != null)
                return _casillasSriOpciones;

            _casillasSriOpciones = db.GTCASILLAS
                .Where(a => a.compras == true)
                .OrderBy(a => a.idCasilla)
                .ToList()
                .Select(a => new ListItem(a.idCasilla, a.idCasilla))
                .ToList();

            if (_casillasSriOpciones.All(a => a.Value != "530"))
                _casillasSriOpciones.Add(new ListItem("530", "530"));

            _casillasSriOpciones = _casillasSriOpciones.OrderBy(a => v.validaNum(a.Value)).ToList();
            return _casillasSriOpciones;
        }

        void RestaurarResultadosSriSiExisten()
        {
            if (!string.Equals((Request.QueryString["sri"] ?? string.Empty).Trim(), "1", StringComparison.OrdinalIgnoreCase))
                return;

            RestaurarPeticionSri();

            var resultados = ObtenerResultadosSri();
            if (resultados.Count == 0)
                return;

            EnlazarResultadosSriDesdeSession();

            string mensaje = Convert.ToString(Session[SessionSriMensajeKey], CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(mensaje))
                mensaje = "Documento enviado al formulario. Puede seguir usando la lista.";

            MostrarMensajeSri(mensaje, true);
            Session.Remove(SessionSriMensajeKey);
        }

        void RestaurarPeticionSri()
        {
            var peticion = Session[SessionSriPeticionKey] as Clases.SriConsultaPeticion;
            if (peticion == null)
                return;

            txtSriUsuario.Text = peticion.Usuario ?? string.Empty;
            txtSriClave.Text = peticion.Password ?? string.Empty;
            txtSriClave.Attributes["value"] = txtSriClave.Text;
            ListItem anio = ddlSriAnioConsulta.Items.FindByValue(peticion.AnioConsulta.ToString(CultureInfo.InvariantCulture));
            if (anio != null)
                ddlSriAnioConsulta.SelectedValue = anio.Value;
            ListItem periodo = ddlSriPeriodoConsulta.Items.FindByValue((peticion.TipoPeriodo ?? string.Empty).Trim().ToUpperInvariant());
            if (periodo != null)
                ddlSriPeriodoConsulta.SelectedValue = periodo.Value;
            ListItem mes = ddlSriMesConsulta.Items.FindByValue(peticion.MesConsulta.ToString(CultureInfo.InvariantCulture));
            if (mes != null)
                ddlSriMesConsulta.SelectedValue = mes.Value;
            ListItem dia = ddlSriDiaConsulta.Items.FindByValue(peticion.DiaConsulta.ToString(CultureInfo.InvariantCulture));
            if (dia != null)
                ddlSriDiaConsulta.SelectedValue = dia.Value;
            ListItem semestre = ddlSriSemestreConsulta.Items.FindByValue(peticion.SemestreConsulta.ToString(CultureInfo.InvariantCulture));
            if (semestre != null)
                ddlSriSemestreConsulta.SelectedValue = semestre.Value;
            ListItem mesFiltro = ddlSriMesFiltro.Items.FindByValue(peticion.MesFiltro.ToString(CultureInfo.InvariantCulture));
            if (mesFiltro != null)
                ddlSriMesFiltro.SelectedValue = mesFiltro.Value;

            ListItem item = ddlSriTipoComprobante.Items.FindByValue(peticion.TipoComprobante.ToString(CultureInfo.InvariantCulture));
            if (item != null)
                ddlSriTipoComprobante.SelectedValue = item.Value;

            ListItem contenidoItem = ddlSriContenido.Items.FindByValue("XML");
            if (contenidoItem != null)
                ddlSriContenido.SelectedValue = contenidoItem.Value;

            ConfigurarPeriodoSri();
        }

        protected void btnSriConsultar_Click(object sender, EventArgs e)
        {
            pnlSriResultados.Visible = false;
            gvSriResultados.DataSource = null;
            gvSriResultados.DataBind();
            MostrarMensajeSri(string.Empty, false);

            if (string.IsNullOrWhiteSpace(txtSriUsuario.Text))
            {
                MostrarMensajeSri("Ingrese el usuario del SRI.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtSriClave.Text))
            {
                MostrarMensajeSri("Ingrese la clave del SRI.", false);
                return;
            }

            if (ddlSriTipoComprobante.SelectedIndex <= 0)
            {
                MostrarMensajeSri("Seleccione el tipo de comprobante.", false);
                return;
            }

            try
            {
                int anioConsulta = v.validaNumInt(ddlSriAnioConsulta.SelectedValue);
                bool esDiario = string.Equals(ddlSriPeriodoConsulta.SelectedValue, "DIARIO", StringComparison.OrdinalIgnoreCase);
                bool esSemestral = string.Equals(ddlSriPeriodoConsulta.SelectedValue, "SEMESTRAL", StringComparison.OrdinalIgnoreCase);
                int mesConsulta = esSemestral ? 0 : v.validaNumInt(ddlSriMesConsulta.SelectedValue);
                int diaConsulta = esDiario ? v.validaNumInt(ddlSriDiaConsulta.SelectedValue) : 0;
                int semestreConsulta = esSemestral ? v.validaNumInt(ddlSriSemestreConsulta.SelectedValue) : 0;

                if (anioConsulta <= 0)
                {
                    MostrarMensajeSri("Seleccione el año de consulta.", false);
                    return;
                }

                if (!esSemestral && mesConsulta <= 0)
                {
                    MostrarMensajeSri("Seleccione el mes a consultar.", false);
                    return;
                }

                if (esDiario && diaConsulta <= 0)
                {
                    MostrarMensajeSri("Seleccione el día a consultar.", false);
                    return;
                }

                if (esSemestral && semestreConsulta <= 0)
                {
                    MostrarMensajeSri("Seleccione el semestre a consultar.", false);
                    return;
                }

                if (esDiario && diaConsulta > DateTime.DaysInMonth(anioConsulta, mesConsulta))
                {
                    MostrarMensajeSri("El día seleccionado no corresponde al mes indicado.", false);
                    return;
                }

                DateTime fechaInicio = esSemestral
                    ? new DateTime(anioConsulta, semestreConsulta == 1 ? 1 : 7, 1)
                    : esDiario
                        ? new DateTime(anioConsulta, mesConsulta, diaConsulta)
                        : new DateTime(anioConsulta, mesConsulta, 1);
                DateTime fechaFin = esSemestral
                    ? new DateTime(anioConsulta, semestreConsulta == 1 ? 6 : 12, DateTime.DaysInMonth(anioConsulta, semestreConsulta == 1 ? 6 : 12))
                    : esDiario
                        ? fechaInicio
                        : new DateTime(anioConsulta, mesConsulta, DateTime.DaysInMonth(anioConsulta, mesConsulta));

                var peticion = new Clases.SriConsultaPeticion
                {
                    Usuario = txtSriUsuario.Text.Trim(),
                    UsuarioAdicional = string.Empty,
                    Password = txtSriClave.Text,
                    Fecha = fechaInicio,
                    FechaHasta = fechaFin,
                    AnioConsulta = anioConsulta,
                    TipoPeriodo = esSemestral ? "SEMESTRAL" : esDiario ? "DIARIO" : "MENSUAL",
                    MesConsulta = mesConsulta,
                    DiaConsulta = diaConsulta,
                    SemestreConsulta = semestreConsulta,
                    MesFiltro = 0,
                    TipoComprobante = v.validaNumInt(ddlSriTipoComprobante.SelectedValue),
                    DescargarXml = true,
                    DescargarPdf = false,
                    ClienteId = ObtenerIdClienteSri(),
                    MovimientoId = v.validaNumInt(lblIdMovimiento.Text),
                    UsuarioSolicitanteId = v.validaNumInt(Session["userId"] != null ? Session["userId"].ToString() : "0")
                };

                Exception errorConsulta = null;
                Clases.SriConsultaRespuesta respuesta;

                try
                {
                    respuesta = Clases.SriComprobantesClient.ConsultarRecibidos(peticion);
                }
                catch (Exception exInterno)
                {
                    errorConsulta = exInterno;
                    respuesta = new Clases.SriConsultaRespuesta
                    {
                        listaComprobantes = new List<Clases.SriComprobante>()
                    };
                }

                if (errorConsulta != null && respuesta.listaComprobantes.Count > 0 && string.IsNullOrWhiteSpace(respuesta.Mensaje))
                    respuesta.Mensaje = "Se mostraron documentos recuperados desde los XML descargados.";
                else if (errorConsulta != null && respuesta.listaComprobantes.Count == 0)
                    throw errorConsulta;

                LimpiarSeleccionesSri();
                Session[SessionSriPeticionKey] = peticion;
                Session[Clases.SriComprobantesClient.SessionResultadosKey] = respuesta.listaComprobantes;
                ddlSriMesFiltro.SelectedValue = "0";
                EnlazarResultadosSriDesdeSession();

                if (respuesta.listaComprobantes.Count == 0)
                {
                    MostrarMensajeSri(string.IsNullOrWhiteSpace(respuesta.Mensaje)
                        ? "No se encontraron documentos con esos parametros."
                        : respuesta.Mensaje, false);
                    return;
                }

                string resumen = string.IsNullOrWhiteSpace(respuesta.NumeroComprobantes)
                    ? respuesta.listaComprobantes.Count.ToString(CultureInfo.InvariantCulture)
                    : respuesta.NumeroComprobantes;

                if (!string.IsNullOrWhiteSpace(respuesta.Mensaje))
                    resumen += ". " + respuesta.Mensaje;

                Session[SessionSriMensajeKey] = resumen + ". Asigne actividad y casilla a los documentos que quiera enviar a declaración.";
                MostrarMensajeSri(resumen + ". Asigne actividad y casilla a los documentos que quiera enviar a declaración.", true);
            }
            catch (Exception ex)
            {
                MostrarMensajeSri(ex.Message, false);
            }
        }

        protected void gvSriResultados_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "UsarDocumentoSri")
                return;

            int index = v.validaNumInt(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture));
            var resultados = ObtenerResultadosSri();
            if (index < 0 || index >= resultados.Count)
            {
                MostrarMensajeSri("No fue posible identificar el documento seleccionado.", false);
                return;
            }

            int tipoComprobante = v.validaNumInt(ddlSriTipoComprobante.SelectedValue);
            string destino = Clases.SriComprobantesClient.ObtenerDestinoInterno(tipoComprobante);
            if (string.IsNullOrWhiteSpace(destino))
            {
                MostrarMensajeSri("Ese tipo de comprobante todavia no tiene autollenado en el sistema.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(lblIdMovimiento.Text))
                ImageButton1_Click(null, null);

            if (string.IsNullOrWhiteSpace(lblIdMovimiento.Text))
            {
                MostrarMensajeSri("Primero guarde la informacion inicial del tramite antes de importar desde SRI.", false);
                return;
            }

            var prefill = Clases.SriComprobantesClient.CrearPrefill(resultados[index], tipoComprobante);
            if (prefill == null)
            {
                MostrarMensajeSri("La API no devolvio suficiente informacion para este documento.", false);
                return;
            }

            Session["idMovimiento"] = lblIdMovimiento.Text;
            Session[Clases.SriComprobantesClient.SessionPrefillKey] = prefill;
            Session[SessionSriMensajeKey] = "Documento enviado al formulario. Puede seguir usando la lista.";
            Response.Redirect("Inicio.aspx?tab=" + destino + "&sri=1", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void gvSriResultados_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            HiddenField hfAutorizacion = e.Row.FindControl("hfSriAutorizacion") as HiddenField;
            DropDownList ddlActividad = e.Row.FindControl("ddlSriActividadFila") as DropDownList;
            DropDownList ddlCasillaSin = e.Row.FindControl("ddlSriCasillaSinFila") as DropDownList;
            DropDownList ddlCasillaCon = e.Row.FindControl("ddlSriCasillaConFila") as DropDownList;

            if (hfAutorizacion == null || ddlActividad == null || ddlCasillaSin == null || ddlCasillaCon == null)
                return;

            ddlActividad.Items.Clear();
            ddlActividad.Items.Add(new ListItem("Seleccione tipo", string.Empty));
            foreach (ListItem item in ObtenerActividadesSriOpciones())
                ddlActividad.Items.Add(new ListItem(item.Text, item.Value));

            ddlCasillaSin.Items.Clear();
            ddlCasillaSin.Items.Add(new ListItem("Seleccione casilla", string.Empty));
            ddlCasillaCon.Items.Clear();
            ddlCasillaCon.Items.Add(new ListItem("Seleccione casilla", string.Empty));
            foreach (ListItem item in ObtenerCasillasSriOpciones())
            {
                ddlCasillaSin.Items.Add(new ListItem(item.Text, item.Value));
                ddlCasillaCon.Items.Add(new ListItem(item.Text, item.Value));
            }

            string autorizacion = (hfAutorizacion.Value ?? string.Empty).Trim();
            string actividadSeleccionada;
            string casillaSinSeleccionada;
            string casillaConSeleccionada;
            string actividadPredeterminada = ObtenerActividadSriPredeterminada();

            if (ObtenerSeleccionesSri(SessionSriActividadKey).TryGetValue(autorizacion, out actividadSeleccionada))
            {
                ListItem actividad = ddlActividad.Items.FindByValue(actividadSeleccionada);
                if (actividad != null)
                    ddlActividad.SelectedValue = actividad.Value;
            }
            else if (!string.IsNullOrWhiteSpace(actividadPredeterminada))
            {
                ListItem actividad = ddlActividad.Items.FindByValue(actividadPredeterminada);
                if (actividad != null)
                    ddlActividad.SelectedValue = actividad.Value;
            }

            if (ObtenerSeleccionesSri(SessionSriCasillaSinKey).TryGetValue(autorizacion, out casillaSinSeleccionada))
            {
                ListItem casilla = ddlCasillaSin.Items.FindByValue(casillaSinSeleccionada);
                if (casilla != null)
                    ddlCasillaSin.SelectedValue = casilla.Value;
            }

            if (ObtenerSeleccionesSri(SessionSriCasillaConKey).TryGetValue(autorizacion, out casillaConSeleccionada))
            {
                ListItem casilla = ddlCasillaCon.Items.FindByValue(casillaConSeleccionada);
                if (casilla != null)
                    ddlCasillaCon.SelectedValue = casilla.Value;
            }
        }

        protected void btnSriGuardarSeleccionados_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(lblIdMovimiento.Text))
                ImageButton1_Click(null, null);

            if (string.IsNullOrWhiteSpace(lblIdMovimiento.Text))
            {
                MostrarMensajeSri("Primero guarde la informacion inicial del tramite antes de guardar documentos en declaracion.", false);
                return;
            }

            List<Clases.SriComprobante> resultados = ObtenerResultadosSri();
            if (resultados.Count == 0)
            {
                MostrarMensajeSri("No hay documentos SRI para guardar.", false);
                return;
            }

            PersistirSeleccionesSriVisibles();
            Dictionary<string, string> actividades = ObtenerSeleccionesSri(SessionSriActividadKey);
            Dictionary<string, string> casillasSin = ObtenerSeleccionesSri(SessionSriCasillaSinKey);
            Dictionary<string, string> casillasCon = ObtenerSeleccionesSri(SessionSriCasillaConKey);

            int seleccionados = 0;
            int documentosProcesados = 0;
            int registrosGuardados = 0;
            List<string> errores = new List<string>();

            using (Datos.DB_9AE444_facturacionAvEntities dbContext = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idCliente = ObtenerIdClienteSri();
                Datos.CLIENTES cliente = dbContext.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);

                foreach (Clases.SriComprobante comprobante in resultados)
                {
                    string autorizacion = (comprobante == null ? string.Empty : comprobante.NumeroAutorizacion) ?? string.Empty;
                    string actividadSeleccionada;
                    string casillaSinSeleccionada;
                    string casillaConSeleccionada;
                    bool tieneActividad = actividades.TryGetValue(autorizacion, out actividadSeleccionada) && !string.IsNullOrWhiteSpace(actividadSeleccionada);
                    bool tieneCasillaSin = casillasSin.TryGetValue(autorizacion, out casillaSinSeleccionada) && !string.IsNullOrWhiteSpace(casillaSinSeleccionada);
                    bool tieneCasillaCon = casillasCon.TryGetValue(autorizacion, out casillaConSeleccionada) && !string.IsNullOrWhiteSpace(casillaConSeleccionada);
                    bool requiereCasillaSin = TieneBaseSinImpuestosSri(comprobante);
                    bool requiereCasillaCon = TieneBaseConImpuestosSri(comprobante);

                    if (!tieneActividad)
                        continue;

                    if ((requiereCasillaSin && !tieneCasillaSin) || (requiereCasillaCon && !tieneCasillaCon))
                    {
                        errores.Add("El documento " + (comprobante.NumeroFacturaVisible ?? comprobante.NumeroAutorizacion) + " requiere seleccionar la casilla de sin impuestos y/o con impuestos.");
                        continue;
                    }

                    seleccionados++;

                    int guardadosDocumento = GuardarDocumentoSriEnCompras(
                        dbContext,
                        comprobante,
                        v.validaNumInt(actividadSeleccionada),
                        casillaSinSeleccionada,
                        casillaConSeleccionada,
                        cliente);

                    if (guardadosDocumento <= 0)
                    {
                        errores.Add("El documento " + (comprobante.NumeroFacturaVisible ?? comprobante.NumeroAutorizacion) + " no tiene informacion utilizable para guardarse.");
                        continue;
                    }

                    documentosProcesados++;
                    registrosGuardados += guardadosDocumento;
                }

                dbContext.SaveChanges();
            }

            if (seleccionados == 0)
            {
                MostrarMensajeSri("Seleccione actividad y las casillas necesarias en al menos un documento.", false);
                return;
            }

            if (documentosProcesados == 0)
            {
                MostrarMensajeSri(errores.Count == 0 ? "No se pudo guardar ningun documento." : string.Join(" ", errores.Distinct().ToArray()), false);
                return;
            }

            string mensaje = "Se guardaron " + registrosGuardados.ToString(CultureInfo.InvariantCulture) + " registro(s) de " + documentosProcesados.ToString(CultureInfo.InvariantCulture) + " documento(s) en Compras para Declaracion.";
            if (errores.Count > 0)
                mensaje += " " + string.Join(" ", errores.Distinct().ToArray());

            Session[SessionSriMensajeKey] = mensaje;
            Response.Redirect("Inicio.aspx?tab=declaracion&sri=1", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        int GuardarDocumentoSriEnCompras(Datos.DB_9AE444_facturacionAvEntities dbContext, Clases.SriComprobante comprobante, int idActividad, string casillaSin, string casillaCon, Datos.CLIENTES cliente)
        {
            if (comprobante == null)
                return 0;

            if (!(comprobante.TipoDocumento ?? string.Empty).Trim().ToLowerInvariant().Contains("factura"))
                return 0;

            List<Clases.SriImpuestoDocumento> impuestos = (comprobante.ImpuestosDocumento ?? new List<Clases.SriImpuestoDocumento>())
                .Where(a => a != null && (a.BaseImponible != 0m || a.Valor != 0m || a.Tarifa == 0m))
                .ToList();

            if (impuestos.Count == 0)
                return 0;

            string serie = new string((comprobante.Serie ?? string.Empty).Where(char.IsDigit).ToArray());
            string numeroDocumento = Clases.SriComprobantesClient.LimpiarNumeroDocumento(comprobante.NumeroDocumento);
            if (numeroDocumento.Length > 9)
                numeroDocumento = numeroDocumento.Substring(numeroDocumento.Length - 9);
            if (numeroDocumento.Length < 9)
                numeroDocumento = numeroDocumento.PadLeft(9, '0');

            int numDocumento = v.validaNumInt(numeroDocumento);
            int idCliente = ObtenerIdClienteSri();
            int idServicio = v.validaNumInt(lblIdServicio.Text);
            int idMovimiento = v.validaNumInt(lblIdMovimiento.Text);
            int idUsuario = v.validaNumInt(Session["userId"].ToString());
            int guardados = 0;
            bool agregarDetalles = true;

            foreach (Clases.SriImpuestoDocumento impuesto in impuestos)
            {
                string casilla = EsImpuestoSinSri(impuesto) ? casillaSin : casillaCon;
                if (string.IsNullOrWhiteSpace(casilla))
                    continue;

                int tarifa = decimal.ToInt32(decimal.Round(impuesto.Tarifa, 0, MidpointRounding.AwayFromZero));
                Datos.GTCOMPRAS compra = dbContext.GTCOMPRAS.FirstOrDefault(a =>
                    a.serie == serie &&
                    a.numFactura == numeroDocumento &&
                    a.ruc == comprobante.RucEmisor &&
                    a.tarifa == tarifa &&
                    a.estado == true &&
                    a.idCliente == idCliente);

                bool nueva = compra == null;
                if (nueva)
                    compra = new Datos.GTCOMPRAS();

                compra.idMovimiento = idMovimiento;
                compra.idServicio = idServicio;
                compra.idCliente = idCliente;
                compra.tipoFacturacion = idActividad;
                compra.serie = serie;
                compra.numFactura = numeroDocumento;
                compra.fechaEmision = ParsearFechaSri(comprobante.FechaEmision);
                compra.ruc = comprobante.RucEmisor;
                compra.razonSocial = comprobante.RazonSocial;
                compra.concepto = LimitarTextoSri(comprobante.Concepto, 150);
                compra.casilla = casilla;
                compra.tarifa = tarifa;
                compra.@base = impuesto.BaseImponible;
                compra.valorAlIva = impuesto.Valor;
                compra.valorIva = impuesto.Valor;
                compra.anulados = false;
                compra.estado = true;
                compra.idUserIngreso = idUsuario;
                compra.numDocumento = numDocumento;
                compra.tipo = "IVA";
                compra.identificacionComprador = cliente == null ? string.Empty : cliente.numeroIdentificacion;

                if (nueva)
                {
                    dbContext.GTCOMPRAS.Add(compra);
                    dbContext.SaveChanges();
                }

                guardados++;

                if (!nueva || !agregarDetalles)
                    continue;

                foreach (string detalle in (comprobante.ConceptosDetalle ?? new List<string>()).Where(a => !string.IsNullOrWhiteSpace(a)).Distinct())
                {
                    dbContext.GTCOMPRASDETALLE.Add(new Datos.GTCOMPRASDETALLE
                    {
                        detalle = LimitarTextoSri(detalle, 250),
                        idFactura = compra.sec
                    });
                }

                agregarDetalles = false;
            }

            return guardados;
        }

        bool TieneBaseSinImpuestosSri(Clases.SriComprobante comprobante)
        {
            return (comprobante.ImpuestosDocumento ?? new List<Clases.SriImpuestoDocumento>())
                .Any(a => a != null && EsImpuestoSinSri(a) && a.BaseImponible != 0m);
        }

        bool TieneBaseConImpuestosSri(Clases.SriComprobante comprobante)
        {
            return (comprobante.ImpuestosDocumento ?? new List<Clases.SriImpuestoDocumento>())
                .Any(a => a != null && !EsImpuestoSinSri(a) && (a.BaseImponible != 0m || a.Valor != 0m));
        }

        bool EsImpuestoSinSri(Clases.SriImpuestoDocumento impuesto)
        {
            return impuesto != null && ((impuesto.CodigoPorcentaje ?? string.Empty).Trim() == "0" || impuesto.Tarifa == 0m);
        }

        DateTime? ParsearFechaSri(string fecha)
        {
            DateTime valor;
            if (DateTime.TryParseExact(fecha ?? string.Empty, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out valor))
                return valor;
            if (DateTime.TryParse(fecha, out valor))
                return valor;
            return null;
        }

        string LimitarTextoSri(string valor, int maximo)
        {
            string limpio = (valor ?? string.Empty).Trim();
            if (limpio.Length <= maximo)
                return limpio;
            return limpio.Substring(0, maximo);
        }

        protected void ddlSriPeriodoConsulta_SelectedIndexChanged(object sender, EventArgs e)
        {
            ConfigurarPeriodoSri();
        }

        protected void ddlSriMesFiltro_SelectedIndexChanged(object sender, EventArgs e)
        {
            PersistirSeleccionesSriVisibles();

            var peticion = Session[SessionSriPeticionKey] as Clases.SriConsultaPeticion;
            if (peticion != null)
            {
                peticion.MesFiltro = v.validaNumInt(ddlSriMesFiltro.SelectedValue);
                Session[SessionSriPeticionKey] = peticion;
            }

            EnlazarResultadosSriDesdeSession();
        }

        protected void ddlSriCredencial_SelectedIndexChanged(object sender, EventArgs e)
        {
            AplicarCredencialSriSeleccionada();
        }
    }
}
