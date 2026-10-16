using System;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.Controls
{
    public partial class EfactIntegracionPanel : UserControl
    {
        protected Literal litEstadoEfact, litDetalleEfact;
        protected Button btnSaldoEfact, btnOperacionesEfact, btnConsultarEstadoEfact, btnConsultarDirecto;
        protected Button btnAbrirRecarga, btnConfirmarRecarga, btnCancelarRecarga;
        protected Button btnAbrirFirma, btnConfirmarFirma, btnCancelarFirma;
        protected Panel pnlOperacionesEfact, pnlRecargaAccion, pnlFirmaAccion;
        protected DropDownList ddlOperacionEfact, ddlPaqueteRecarga;
        protected TextBox txtIdentificadorDirecto;
        protected Label lblResumenFirma;
        protected Image imgEvidenciaEfact;
        protected HyperLink lnkEvidenciaEfact, lnkPagoFirma;

        private int ClienteId { get { return Convert.ToInt32(ViewState["ClienteEfact"] ?? 0); } }
        private string Modo { get { return Convert.ToString(ViewState["ModoEfact"]); } }
        private int VentaId { get { return Convert.ToInt32(ViewState["VentaEfact"] ?? 0); } }

        public void Preparar(int clienteId, string modo, int ventaId)
        {
            Visible = clienteId > 0 && ventaId > 0 && (modo == "DOCUMENTOS" || modo == "FIRMA");
            ViewState["ClienteEfact"] = clienteId; ViewState["ModoEfact"] = modo;
            ViewState["VentaEfact"] = ventaId;
            if (pnlOperacionesEfact != null) pnlOperacionesEfact.Visible = false;
            if (litDetalleEfact != null) litDetalleEfact.Text = "";
            if (pnlRecargaAccion != null) pnlRecargaAccion.Visible = false;
            if (pnlFirmaAccion != null) pnlFirmaAccion.Visible = false;
            if (imgEvidenciaEfact != null) imgEvidenciaEfact.Visible = false;
            if (lnkEvidenciaEfact != null) lnkEvidenciaEfact.Visible = false;
            if (lnkPagoFirma != null) lnkPagoFirma.Visible = false;
            var transporte = EfactApiFabrica.CrearSoloLecturaLocal(Context);
            bool consultaLocal = EfactApiFabrica.PuedeConsultarPersistenciaLocal(Context);
            PrepararDisponibilidad(modo, consultaLocal, transporte);

            if (Visible && consultaLocal)
            {
                try
                {
                    string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"] != null
                        ? ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString : null;
                    string ambiente = ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";
                    if (!string.IsNullOrEmpty(cadena))
                    {
                        var vinculo = new EfactVinculoRepositorio(cadena).Consultar(clienteId, "Efact", ambiente);
                        var repoOp = new EfactOperacionRepositorio(cadena);
                        EfactOperacionPersistida op = null;
                        if (repoOp.Disponible)
                        {
                            op = repoOp.ListarPorCliente(clienteId, "Efact", ambiente)
                                .FirstOrDefault(o => o.Solicitud.VentaId == ventaId
                                    && (modo == "FIRMA" ? o.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal) : !o.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal)));
                        }

                        if (op != null && op.Resultado != null)
                        {
                            if (modo == "DOCUMENTOS" && !string.IsNullOrWhiteSpace(op.Resultado.PurchaseId))
                            {
                                litEstadoEfact.Text = "Recarga registrada en Efact. PurchaseId: " + op.Resultado.PurchaseId + " (" + (op.Resultado.Estado ?? "PENDIENTE") + ").";
                                if (txtIdentificadorDirecto != null) txtIdentificadorDirecto.Text = op.Resultado.PurchaseId;
                            }
                            else if (modo == "FIRMA" && op.Resultado.SolicitudId.HasValue)
                            {
                                litEstadoEfact.Text = "Solicitud de firma registrada en Efact. SolicitudId: " + op.Resultado.SolicitudId.Value + " (" + (op.Resultado.Estado ?? "PENDIENTE") + ").";
                                if (txtIdentificadorDirecto != null) txtIdentificadorDirecto.Text = op.Resultado.SolicitudId.Value.ToString();
                            }
                        }
                        else if (vinculo != null && vinculo.IdUsuario.HasValue)
                        {
                            litEstadoEfact.Text = "Cliente vinculado a Efact (ID: " + vinculo.IdUsuario.Value + "). "
                                + (modo == "DOCUMENTOS" ? "Listo para consultar saldo o seguimiento." : "Listo para gestionar firma.");
                        }
                    }
                }
                catch { }
            }
        }

        internal void PrepararDisponibilidad(string modo, bool consultaLocal, IEfactApiTransporte transporte)
        {
            if (btnSaldoEfact != null)
            {
                btnSaldoEfact.Visible = modo == "DOCUMENTOS";
                btnSaldoEfact.Enabled = consultaLocal && EfactActivacionFunciones.Permite(transporte, EfactFuncion.Saldo);
            }
            if (btnOperacionesEfact != null) btnOperacionesEfact.Enabled = consultaLocal;
            if (btnAbrirRecarga != null) btnAbrirRecarga.Visible = modo == "DOCUMENTOS";
            if (btnAbrirFirma != null) btnAbrirFirma.Visible = modo == "FIRMA";
            if (btnConsultarEstadoEfact != null)
            {
                btnConsultarEstadoEfact.Enabled = consultaLocal && (modo == "DOCUMENTOS"
                    ? EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoRecarga)
                    : EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoPago) || EfactActivacionFunciones.Permite(transporte, EfactFuncion.Uanataca));
            }
            bool habilitado = (btnSaldoEfact != null && btnSaldoEfact.Visible && btnSaldoEfact.Enabled)
                || (btnConsultarEstadoEfact != null && btnConsultarEstadoEfact.Enabled);
            if (litEstadoEfact != null)
            {
                litEstadoEfact.Text = habilitado ? "Consulta pendiente. Se requiere un cliente vinculado a Efact."
                    : consultaLocal ? "Consultas externas Efact desactivadas. Puede revisar las operaciones guardadas en el CRM."
                        : "Integración Efact desactivada. El saldo y los estados externos aún no están disponibles.";
            }
        }

        private EfactVinculo ExigirVinculo(IEfactApiTransporte transporte, bool soloLocal = false)
        {
            if (!EfactApiFabrica.PuedeConsultarPersistenciaLocal(Context) || ClienteId <= 0
                || (!soloLocal && (transporte == null || !transporte.PermiteLecturas)))
                throw new InvalidOperationException("La consulta Efact está desactivada.");
            string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            string ambiente = ConfigurationManager.AppSettings["EfactAmbiente"];
            int usuario;
            if (!int.TryParse(Convert.ToString(Session["userId"]), out usuario)
                || !EfactPermisosConsulta.PuedeConsultar(cadena, usuario, ClienteId, VentaId, Modo))
                throw new InvalidOperationException("La sesión no permite consultar esta orden Efact.");
            var vinculo = new EfactVinculoRepositorio(cadena).Consultar(ClienteId, "Efact", ambiente);
            if (vinculo == null || !vinculo.IdUsuario.HasValue || !vinculo.IdVendedor.HasValue
                || (vinculo.Estado != "REGISTRO_CONFIRMADO" && vinculo.Estado != "USUARIO_EXISTENTE_VERIFICADO"))
                throw new InvalidOperationException("El cliente necesita una vinculación Efact verificada antes de consultar.");
            return vinculo;
        }

        protected void ConsultarSaldo_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(async () =>
            {
                if (Modo != "DOCUMENTOS") throw new InvalidOperationException("Esta consulta corresponde al servicio de facturación Efact.");
                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(Context);
                var vinculo = ExigirVinculo(transporte);
                var saldo = await new EfactDocumentosService(transporte).ConsultarSaldoAsync(vinculo.IdUsuario.Value);
                litEstadoEfact.Text = DescribirSaldo(saldo);
            });
        }

        protected void ListarOperaciones_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(() =>
            {
                var vinculo = ExigirVinculo(null, true);
                var repositorio = CrearRepositorio();
                if (!repositorio.Disponible) throw new InvalidOperationException("El seguimiento Efact aún no está disponible.");
                var operaciones = repositorio.ListarPorCliente(ClienteId, "Efact", vinculo.Ambiente)
                    .Where(o => o.Solicitud.VentaId == VentaId && (Modo == "FIRMA" ? o.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal)
                        : !o.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal))).ToArray();
                ddlOperacionEfact.Items.Clear();
                foreach (var operacion in operaciones)
                    ddlOperacionEfact.Items.Add(new ListItem(operacion.Solicitud.Tipo + " · " + operacion.Resultado.Estado
                        + " · " + operacion.Solicitud.RequestId, operacion.Solicitud.Tipo + "|" + operacion.Solicitud.ClaveOperacion));
                pnlOperacionesEfact.Visible = operaciones.Length > 0;
                if (operaciones.Length == 0)
                {
                    btnConsultarEstadoEfact.Enabled = false;
                    litEstadoEfact.Text = Modo == "FIRMA"
                        ? "No existen solicitudes de firma registradas para esta orden en el CRM. La consulta de pago y Uanataca requiere una solicitud previa con SolicitudId confirmado."
                        : "No existen operaciones de recarga de documentos registradas para esta orden en el CRM.";
                }
                else
                {
                    btnConsultarEstadoEfact.Enabled = true;
                    litEstadoEfact.Text = "Seleccione una operación para consultar su estado externo.";
                }
                litDetalleEfact.Text = "";
                return Task.FromResult(0);
            });
        }

        protected void ConsultarEstado_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(async () =>
            {
                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(Context);
                var vinculo = ExigirVinculo(transporte);
                var repositorio = CrearRepositorio();
                if (!repositorio.Disponible) throw new InvalidOperationException("El seguimiento Efact aún no está disponible.");
                var operacion = repositorio.ListarPorCliente(ClienteId, "Efact", vinculo.Ambiente).SingleOrDefault(o =>
                    o.Solicitud.VentaId == VentaId && o.Solicitud.Tipo + "|" + o.Solicitud.ClaveOperacion == ddlOperacionEfact.SelectedValue);
                if (operacion == null || operacion.Solicitud.IdUsuario != vinculo.IdUsuario.Value)
                    throw new InvalidOperationException("La operación no corresponde al cliente vinculado.");
                var resultado = operacion.Resultado;
                bool conservado = true;
                if (Modo == "DOCUMENTOS" && operacion.Solicitud.Tipo == "RECARGA_DOCUMENTOS")
                {
                    if (string.IsNullOrWhiteSpace(resultado.PurchaseId))
                        throw new InvalidOperationException("La operación de recarga no contiene un PurchaseId externo devuelto por Efact.");

                    var recarga = await new EfactDocumentosService(transporte).ConsultarRecargaAsync(resultado.PurchaseId, vinculo.IdUsuario.Value);
                    ExigirReporteCoherente(resultado.IdReporte, recarga.IdReporte);
                    MostrarEvidencia(recarga.Evidencia, operacion.Solicitud);
                    if (recarga.ConsultaCorrecta)
                        conservado = GuardarSeguimiento(repositorio, operacion.Solicitud, new EfactOperacionResultado {
                            IdUsuario = vinculo.IdUsuario, PurchaseId = recarga.PurchaseId, IdReporte = recarga.IdReporte, EstadoExterno = recarga.Estado,
                            Aprobada = recarga.Aprobada, SaldoAplicado = recarga.SaldoAplicado, FacturaAutorizada = recarga.FacturaAutorizada });
                    litDetalleEfact.Text = DescribirRecarga(recarga);
                    if (recarga.ConsultaCorrecta)
                    {
                        if (recarga.SaldoAplicado == true)
                            litEstadoEfact.Text = "Consulta finalizada. Saldo documental aplicado en Efact."
                                + (recarga.SaldoDocumentosActual.HasValue ? " Saldo actual: " + recarga.SaldoDocumentosActual.Value.ToString(CultureInfo.InvariantCulture) + " documentos." : "");
                        else if (recarga.Aprobada == true)
                            litEstadoEfact.Text = "Consulta finalizada. Recarga aprobada; acreditación de saldo documental pendiente en Efact.";
                        else
                            litEstadoEfact.Text = "Consulta finalizada. Solicitud en proceso; saldo documental pendiente de aplicación.";
                        if (!conservado)
                            litEstadoEfact.Text += " No se pudo conservar esta consulta; el resultado mostrado no quedó guardado.";
                    }
                    else
                    {
                        litEstadoEfact.Text = "Consulta finalizada con observaciones: " + recarga.Mensaje
                            + (conservado ? "" : " No se pudo conservar esta consulta; el resultado mostrado no quedó guardado.");
                    }
                }
                else if (Modo == "FIRMA")
                {
                    if (!resultado.SolicitudId.HasValue || resultado.SolicitudId.Value <= 0)
                        throw new InvalidOperationException("La operación de firma no contiene un SolicitudId externo confirmado por Efact. Las consultas de pago y Uanataca requieren el SolicitudId devuelto por la API.");

                    var firma = new EfactFirmaService(transporte);
                    var pago = EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoPago)
                        ? await firma.ConsultarPagoAsync(resultado.SolicitudId.Value, vinculo.IdUsuario.Value)
                        : new EfactFirmaEstadoResultado { Mensaje = "Consulta de pago desactivada." };
                    var proveedor = EfactActivacionFunciones.Permite(transporte, EfactFuncion.Uanataca)
                        ? await firma.ConsultarUanatacaAsync(resultado.SolicitudId.Value)
                        : new EfactFirmaEstadoResultado { Mensaje = "Consulta Uanataca desactivada." };
                    ExigirReporteCoherente(resultado.IdReporte, pago.IdReporte);
                    MostrarEvidencia(pago.Evidencia, operacion.Solicitud);
                    if (pago.Disponible || proveedor.Disponible)
                        conservado = GuardarSeguimiento(repositorio, operacion.Solicitud, new EfactOperacionResultado {
                            IdUsuario = vinculo.IdUsuario, SolicitudId = resultado.SolicitudId, IdReporte = pago.IdReporte,
                            EstadoPago = pago.Disponible ? pago.Estado : null,
                            PagoAprobado = pago.Disponible ? pago.PagoAprobado : null,
                            EstadoBackOffice = pago.Disponible ? pago.EstadoBackOffice : null,
                            EstadoExterno = proveedor.Disponible ? proveedor.ProviderStatus : null });
                    if (operacion.Resultado != null && (!string.IsNullOrWhiteSpace(operacion.Resultado.PaymentUrl) || !string.IsNullOrWhiteSpace(operacion.Resultado.CheckoutUrl)))
                    {
                        lnkPagoFirma.NavigateUrl = operacion.Resultado.CheckoutUrl ?? operacion.Resultado.PaymentUrl;
                        lnkPagoFirma.Visible = true;
                    }
                    litDetalleEfact.Text = "Pago: " + (pago.Estado ?? "Sin confirmar") + ". Aprobado: " + Indicador(pago.PagoAprobado)
                        + ". BackOffice: " + (pago.EstadoBackOffice ?? "Sin confirmar")
                        + ". Uanataca: " + (proveedor.ProviderStatus ?? "Sin confirmar")
                        + (proveedor.ProviderStatusText == null ? "" : " (" + proveedor.ProviderStatusText + ")")
                        + ". " + pago.Mensaje + " " + proveedor.Mensaje;
                    litEstadoEfact.Text = (pago.Disponible || proveedor.Disponible)
                        ? "Consulta de firma finalizada exitosamente." + (conservado ? "" : " No se pudo conservar el seguimiento.")
                        : "Consulta de firma finalizada con observaciones." + (conservado ? "" : " No se pudo conservar el seguimiento.");
                }
                else
                {
                    litDetalleEfact.Text = "Estado registrado: " + resultado.Estado + ". SRI: " + (resultado.EstadoSRI ?? "Sin confirmar")
                        + ". No hay una consulta externa documentada para recuperar esta operación.";
                    litEstadoEfact.Text = "Consulta finalizada. Un estado desconocido requiere revisión antes de repetir un envío."
                        + (conservado ? "" : " No se pudo conservar esta consulta; el resultado mostrado no quedó guardado.");
                }
            });
        }

        protected void ConsultarDirecto_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(async () =>
            {
                string id = (txtIdentificadorDirecto.Text ?? "").Trim();
                if (string.IsNullOrWhiteSpace(id))
                    throw new InvalidOperationException("Ingrese un PurchaseId o SolicitudId para consultar.");

                ValidarIdentificadorDirecto(Modo, id);

                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(Context);
                var vinculo = ExigirVinculo(transporte);
                var repositorio = CrearRepositorio();

                if (Modo == "DOCUMENTOS")
                {
                    var recarga = await new EfactDocumentosService(transporte).ConsultarRecargaAsync(id, vinculo.IdUsuario.Value);
                    litDetalleEfact.Text = DescribirRecarga(recarga);

                    EfactOperacionPersistida operacionExistente = null;
                    if (repositorio.Disponible)
                    {
                        operacionExistente = repositorio.ListarPorCliente(ClienteId, "Efact", vinculo.Ambiente)
                            .FirstOrDefault(o => o.Solicitud.VentaId == VentaId && o.Solicitud.Tipo == "RECARGA_DOCUMENTOS"
                                && string.Equals(o.Resultado.PurchaseId, id, StringComparison.OrdinalIgnoreCase));
                        if (operacionExistente != null && recarga.ConsultaCorrecta)
                        {
                            GuardarSeguimiento(repositorio, operacionExistente.Solicitud, new EfactOperacionResultado {
                                IdUsuario = vinculo.IdUsuario, PurchaseId = recarga.PurchaseId, IdReporte = recarga.IdReporte, EstadoExterno = recarga.Estado,
                                Aprobada = recarga.Aprobada, SaldoAplicado = recarga.SaldoAplicado, FacturaAutorizada = recarga.FacturaAutorizada
                            });
                            MostrarEvidencia(recarga.Evidencia, operacionExistente.Solicitud);
                        }
                    }

                    if (operacionExistente == null && recarga.Evidencia != null && recarga.Evidencia.Valida && recarga.Evidencia.PermiteVistaPrevia)
                    {
                        imgEvidenciaEfact.ImageUrl = "data:" + recarga.Evidencia.TipoMime + ";base64," + Convert.ToBase64String(recarga.Evidencia.Datos);
                        imgEvidenciaEfact.Visible = true;
                    }

                    if (recarga.ConsultaCorrecta)
                    {
                        string desc = (recarga.SaldoAplicado == true)
                            ? "Saldo documental aplicado en Efact." + (recarga.SaldoDocumentosActual.HasValue ? " Saldo actual: " + recarga.SaldoDocumentosActual.Value.ToString(CultureInfo.InvariantCulture) + " documentos." : "")
                            : (recarga.Aprobada == true ? "Recarga aprobada; acreditación de saldo documental pendiente en Efact." : "Solicitud en proceso; saldo documental pendiente de aplicación.");
                        litEstadoEfact.Text = (operacionExistente != null ? "Seguimiento de orden actualizado: " : "Consulta manual de PurchaseId (sin vincular a compra): ") + desc;
                    }
                    else
                    {
                        litEstadoEfact.Text = "Consulta directa de PurchaseId finalizada con observaciones: " + recarga.Mensaje;
                    }
                }
                else if (Modo == "FIRMA")
                {
                    long solicitudId;
                    if (!long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out solicitudId) || solicitudId <= 0)
                        throw new InvalidOperationException("No se puede utilizar un PurchaseId alfanumérico para consultar una firma electrónica. Ingrese el SolicitudId numérico devuelto por Efact.");

                    var firma = new EfactFirmaService(transporte);
                    var pago = EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoPago)
                        ? await firma.ConsultarPagoAsync(solicitudId, vinculo.IdUsuario.Value)
                        : new EfactFirmaEstadoResultado { Mensaje = "Consulta de pago desactivada." };
                    var proveedor = EfactActivacionFunciones.Permite(transporte, EfactFuncion.Uanataca)
                        ? await firma.ConsultarUanatacaAsync(solicitudId)
                        : new EfactFirmaEstadoResultado { Mensaje = "Consulta Uanataca desactivada." };

                    EfactOperacionPersistida operacionExistente = null;
                    if (repositorio.Disponible)
                    {
                        operacionExistente = repositorio.ListarPorCliente(ClienteId, "Efact", vinculo.Ambiente)
                            .FirstOrDefault(o => o.Solicitud.VentaId == VentaId && o.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal)
                                && o.Resultado.SolicitudId == solicitudId);
                        if (operacionExistente != null && (pago.Disponible || proveedor.Disponible))
                        {
                            GuardarSeguimiento(repositorio, operacionExistente.Solicitud, new EfactOperacionResultado {
                                IdUsuario = vinculo.IdUsuario, SolicitudId = solicitudId, IdReporte = pago.IdReporte,
                                EstadoPago = pago.Disponible ? pago.Estado : null,
                                PagoAprobado = pago.Disponible ? pago.PagoAprobado : null,
                                EstadoBackOffice = pago.Disponible ? pago.EstadoBackOffice : null,
                                EstadoExterno = proveedor.Disponible ? proveedor.ProviderStatus : null
                            });
                            MostrarEvidencia(pago.Evidencia, operacionExistente.Solicitud);
                        }
                    }

                    if (operacionExistente == null && pago.Evidencia != null && pago.Evidencia.Valida && pago.Evidencia.PermiteVistaPrevia)
                    {
                        imgEvidenciaEfact.ImageUrl = "data:" + pago.Evidencia.TipoMime + ";base64," + Convert.ToBase64String(pago.Evidencia.Datos);
                        imgEvidenciaEfact.Visible = true;
                    }

                    if (lnkPagoFirma != null) lnkPagoFirma.Visible = false;

                    litDetalleEfact.Text = "Pago: " + (pago.Estado ?? "Sin confirmar") + ". Aprobado: " + Indicador(pago.PagoAprobado)
                        + ". BackOffice: " + (pago.EstadoBackOffice ?? "Sin confirmar")
                        + ". Uanataca: " + (proveedor.ProviderStatus ?? "Sin confirmar")
                        + (proveedor.ProviderStatusText == null ? "" : " (" + proveedor.ProviderStatusText + ")")
                        + ". " + pago.Mensaje + " " + proveedor.Mensaje;

                    litEstadoEfact.Text = (operacionExistente != null ? "Seguimiento de firma actualizado: " : "Consulta manual de SolicitudId (sin vincular a solicitud): ")
                        + ((pago.Disponible || proveedor.Disponible) ? "Estados externos recuperados." : "Consulta finalizada con observaciones.");
                }
            });
        }

        protected void AbrirRecarga_Click(object sender, EventArgs e)
        {
            pnlRecargaAccion.Visible = true;
            litEstadoEfact.Text = "Seleccione el paquete de recarga comercial y confirme el envío.";
        }

        protected void CancelarRecarga_Click(object sender, EventArgs e)
        {
            pnlRecargaAccion.Visible = false;
        }

        protected void ConfirmarRecarga_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(async () =>
            {
                var transporte = EfactApiFabrica.CrearOperativo(Context);
                var vinculo = ExigirVinculo(transporte);
                var repositorio = CrearRepositorio();
                if (!repositorio.Disponible) throw new InvalidOperationException("El repositorio de operaciones no está disponible.");

                string[] partes = (ddlPaqueteRecarga.SelectedValue ?? "").Split('|');
                string nombrePaquete = partes[0];
                decimal importe = decimal.Parse(partes[1], CultureInfo.InvariantCulture);
                int docs = 0;
                bool ilimitado = false;
                if (nombrePaquete == "ILIMITADO") ilimitado = true;
                else int.TryParse(nombrePaquete, out docs);

                int ventaId = VentaId;
                if (ventaId <= 0) throw new InvalidOperationException("La recarga requiere una orden comercial válida.");

                var operacion = new EfactOperacionSolicitud
                {
                    ClienteId = ClienteId,
                    Proveedor = "Efact",
                    Ambiente = vinculo.Ambiente,
                    Tipo = "RECARGA_DOCUMENTOS",
                    ClaveOperacion = ventaId.ToString(CultureInfo.InvariantCulture),
                    RequestId = string.Format(CultureInfo.InvariantCulture, "recarga-crm-{0}-{1}", ventaId, vinculo.IdUsuario.Value),
                    VentaId = ventaId,
                    IdUsuario = vinculo.IdUsuario.Value
                };

                var paquete = new EfactPaqueteSolicitud
                {
                    Documentos = docs,
                    MontoTotal = importe,
                    EsIlimitado = ilimitado,
                    CorrespondenciaPlanConfirmada = true
                };

                var coordinador = new EfactOperacionCoordinador(repositorio);
                var service = new EfactDocumentosService(transporte, coordinador);
                var resultado = await service.SolicitarRecargaAsync(operacion, paquete);

                pnlRecargaAccion.Visible = false;
                litDetalleEfact.Text = "Operación: " + operacion.ClaveOperacion + ". Estado: " + resultado.Estado + ". " + resultado.Mensaje;
                litEstadoEfact.Text = (resultado.Estado == "CONFIRMADO" || resultado.Estado == "PENDIENTE")
                    ? "Recarga comercial registrada en Efact. PurchaseId: " + resultado.PurchaseId
                    : "Solicitud procesada: " + resultado.Mensaje;
            });
        }

        protected void AbrirFirma_Click(object sender, EventArgs e)
        {
            pnlFirmaAccion.Visible = true;
            lblResumenFirma.Text = "Venta ID: " + VentaId + " | Cliente ID: " + ClienteId;
            litEstadoEfact.Text = "Revise los datos de la firma y confirme la transferencia hacia Efact.";
        }

        protected void CancelarFirma_Click(object sender, EventArgs e)
        {
            pnlFirmaAccion.Visible = false;
        }

        protected void ConfirmarFirma_Click(object sender, EventArgs e)
        {
            EjecutarConsulta(async () =>
            {
                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(Context);
                var vinculo = ExigirVinculo(transporte);
                var repositorio = CrearRepositorio();
                if (!repositorio.Disponible) throw new InvalidOperationException("El repositorio de operaciones no está disponible.");

                pnlFirmaAccion.Visible = false;
                litEstadoEfact.Text = "La preparación de solicitud de firma requiere los documentos biométricos en Base64 (cédula frontal, posterior y selfie) y catálogos confirmados.";
                await Task.FromResult(0);
            });
        }

        private EfactOperacionRepositorio CrearRepositorio()
        {
            return new EfactOperacionRepositorio(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString);
        }

        internal static string DescribirSaldo(EfactSaldoDocumentosResultado saldo)
        {
            if (!saldo.ConsultaCorrecta || !saldo.SaldoDocumentos.HasValue) return saldo.Mensaje;
            return "Saldo documental Efact: " + saldo.SaldoDocumentos.Value.ToString(CultureInfo.InvariantCulture)
                + (saldo.SaldoDocumentos.Value == 0 ? ". Sin documentos disponibles; revise PAQUETE DE FACTURACION antes de emitir." : ".")
                + (saldo.FechaUltimaRecarga.HasValue ? " Última recarga: " + saldo.FechaUltimaRecarga.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + "." : "")
                + (saldo.CantidadHistorial.HasValue ? " Registros de historial informados: " + saldo.CantidadHistorial.Value.ToString(CultureInfo.InvariantCulture) + "." : "");
        }

        internal static string DescribirRecarga(EfactRecargaResultado recarga)
        {
            if (!recarga.ConsultaCorrecta) return recarga.Mensaje;
            return "Solicitud: " + recarga.Estado
                + ". Aprobada: " + Indicador(recarga.Aprobada) + ". Saldo aplicado: " + Indicador(recarga.SaldoAplicado)
                + ". Documentos: " + (recarga.Documentos.HasValue ? recarga.Documentos.Value.ToString(CultureInfo.InvariantCulture) : "Sin confirmar")
                + ". Monto: " + (recarga.MontoTotal.HasValue ? recarga.MontoTotal.Value.ToString(CultureInfo.InvariantCulture) : "Sin confirmar")
                + ". Saldo actual: " + (recarga.SaldoDocumentosActual.HasValue ? recarga.SaldoDocumentosActual.Value.ToString(CultureInfo.InvariantCulture) : "Sin confirmar")
                + (recarga.Referencia != null ? ". Referencia: " + recarga.Referencia : "")
                + ". Factura: " + (recarga.NumeroFactura ?? "Sin confirmar") + " / " + (recarga.EstadoFactura ?? "Sin confirmar")
                + ". Código factura: " + (recarga.CodFactura.HasValue ? recarga.CodFactura.Value.ToString(CultureInfo.InvariantCulture) : "Sin confirmar")
                + ". Autorizada: " + Indicador(recarga.FacturaAutorizada) + ". " + recarga.MensajeEvidencia;
        }

        internal static void ExigirReporteCoherente(long? registrado, long? consultado)
        {
            if (registrado.HasValue && consultado.HasValue && registrado != consultado)
                throw new InvalidOperationException("El reporte consultado no coincide con la operación Efact guardada.");
        }

        internal static void ValidarIdentificadorDirecto(string modo, string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new InvalidOperationException("Ingrese el identificador externo de la operación a consultar.");
            id = id.Trim();
            if (modo == "DOCUMENTOS")
            {
                long numTest;
                if (long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out numTest))
                    throw new InvalidOperationException("No se puede utilizar un SolicitudId numérico para consultar recargas de documentos. Ingrese el PurchaseId alfanumérico (GUID) de la recarga.");
            }
            else if (modo == "FIRMA")
            {
                long solicitudId;
                if (!long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out solicitudId) || solicitudId <= 0)
                    throw new InvalidOperationException("No se puede utilizar un PurchaseId alfanumérico para consultar una firma electrónica. Ingrese el SolicitudId numérico devuelto por Efact.");
            }
        }

        private static bool GuardarSeguimiento(EfactOperacionRepositorio repositorio, EfactOperacionSolicitud operacion, EfactOperacionResultado resultado)
        {
            try { return repositorio.ActualizarSeguimiento(operacion, resultado); }
            catch (Exception error)
            {
                System.Diagnostics.Trace.TraceWarning("No se conservó el seguimiento Efact: {0}.", error.GetType().Name);
                return false;
            }
        }

        private void MostrarEvidencia(EfactEvidenciaResultado evidencia, EfactOperacionSolicitud operacion)
        {
            imgEvidenciaEfact.Visible = false; lnkEvidenciaEfact.Visible = false;
            if (evidencia == null || !evidencia.Valida) return;
            if (evidencia.PermiteVistaPrevia)
            {
                imgEvidenciaEfact.ImageUrl = "data:" + evidencia.TipoMime + ";base64," + Convert.ToBase64String(evidencia.Datos);
                imgEvidenciaEfact.Visible = true;
            }
            int usuario;
            if (!int.TryParse(Convert.ToString(Session["userId"]), out usuario)) return;
            lnkEvidenciaEfact.NavigateUrl = ResolveUrl("~/GestionTributaria/EfactEvidencia.ashx?t=")
                + GestionTributaria.EfactEvidenciaDescarga.CrearToken(usuario, operacion);
            lnkEvidenciaEfact.Visible = true;
        }

        private void EjecutarConsulta(Func<Task> consultar)
        {
            Page.RegisterAsyncTask(new PageAsyncTask(async () =>
            {
                try { await consultar(); }
                catch (InvalidOperationException error) { litEstadoEfact.Text = error.Message; }
                catch { litEstadoEfact.Text = "No se pudo completar la consulta Efact. Intente consultarla nuevamente; no se realizó ningún envío."; }
                btnSaldoEfact.Text = "Consultar saldo documental"; btnConsultarEstadoEfact.Text = "Consultar estado";
            }));
        }

        private static string Indicador(bool? valor) { return !valor.HasValue ? "Sin confirmar" : valor.Value ? "Sí" : "No"; }
    }
}
