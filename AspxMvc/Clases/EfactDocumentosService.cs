using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal sealed class EfactSaldoDocumentosResultado
    {
        internal bool ConsultaCorrecta { get; set; }
        internal long? IdUsuario { get; set; }
        internal long? SaldoDocumentos { get; set; }
        internal DateTimeOffset? FechaUltimaRecarga { get; set; }
        internal int? CantidadHistorial { get; set; }
        internal List<EfactRecargaHistorialItem> Historial { get; set; }
        internal int? HttpStatus { get; set; }
        internal string Mensaje { get; set; }
    }

    internal sealed class EfactRecargaHistorialItem
    {
        internal string Id { get; set; }
        internal DateTimeOffset? Fecha { get; set; }
        internal long? Documentos { get; set; }
        internal decimal? MontoTotal { get; set; }
        internal string Estado { get; set; }
        internal string FormaPago { get; set; }
        internal string Referencia { get; set; }
        internal string NumeroFactura { get; set; }
        internal string EstadoFactura { get; set; }
        internal bool? FacturaAutorizada { get; set; }
        internal bool? SaldoAplicado { get; set; }
        internal string Descripcion { get; set; }
        internal string CodigoAutorizacion { get; set; }
        internal long? CodFactura { get; set; }
        internal string CustomValue { get; set; }
        internal string EmailDestino { get; set; }
    }

    internal sealed class EfactRecargaResultado
    {
        internal bool ConsultaCorrecta { get; set; }
        internal string PurchaseId { get; set; }
        internal long? IdUsuario { get; set; }
        internal long? IdReporte { get; set; }
        internal string Estado { get; set; }
        internal bool? Aprobada { get; set; }
        internal bool? SaldoAplicado { get; set; }
        internal long? Documentos { get; set; }
        internal decimal? MontoTotal { get; set; }
        internal long? SaldoDocumentosActual { get; set; }
        internal DateTimeOffset? Fecha { get; set; }
        internal string Descripcion { get; set; }
        internal string Referencia { get; set; }
        internal string CodigoAutorizacion { get; set; }
        internal long? CodFactura { get; set; }
        internal string NumeroFactura { get; set; }
        internal bool? FacturaAutorizada { get; set; }
        internal string EstadoFactura { get; set; }
        internal bool EvidenciaDisponible { get; set; }
        internal EfactEvidenciaResultado Evidencia { get; set; }
        internal string MensajeEvidencia { get; set; }
        internal int? HttpStatus { get; set; }
        internal string Mensaje { get; set; }
    }

    internal sealed class EfactPaqueteSolicitud
    {
        internal int Documentos { get; set; }
        internal decimal MontoTotal { get; set; }
        internal bool EsIlimitado { get; set; }
        internal bool EsPermanente { get; set; }
        internal bool CorrespondenciaPlanConfirmada { get; set; }
    }

    internal sealed class EfactRecargaPreparacion
    {
        internal bool ListaParaEnviar { get { return false; } }
        internal string Ruta { get; set; }
        internal JObject Cuerpo { get; set; }
        internal EfactOperacionSolicitud Operacion { get; set; }
    }

    internal sealed class EfactFacturaCliente
    {
        internal string TipoIdentificacion { get; set; }
        internal string Identificacion { get; set; }
        internal string RazonSocial { get; set; }
        internal string Direccion { get; set; }
        internal string Correo { get; set; }
        internal string Celular { get; set; }
    }

    internal sealed class EfactFacturaDetalle
    {
        internal string Descripcion { get; set; }
        internal decimal Cantidad { get; set; }
        internal decimal PrecioUnitario { get; set; }
        internal decimal Descuento { get; set; }
        internal decimal Iva { get; set; }
    }

    internal sealed class EfactFacturaImportes
    {
        internal decimal Base0 { get; set; }
        internal decimal Base15 { get; set; }
        internal decimal Iva15 { get; set; }
        internal decimal Total { get; set; }
    }

    internal sealed class EfactFacturaSolicitud
    {
        internal string FormaPago { get; set; }
        internal EfactFacturaCliente Cliente { get; set; }
        internal IList<EfactFacturaDetalle> Detalles { get; set; }
        internal EfactFacturaImportes ImportesCrm { get; set; }
        // No equivale a Cantidad del ítem. Debe proceder del consumo confirmado con Efact.
        internal int? DocumentosNecesariosConfirmados { get; set; }
    }

    internal sealed class EfactDocumentosService
    {
        internal const string RutaCompra = "/api/documentos/solicitud-recarga-backoffice";
        internal const string TipoRecarga = "RECARGA_DOCUMENTOS";
        internal const string TipoEmision = "EMISION_FACTURA";
        private readonly IEfactApiTransporte transporte;
        private readonly EfactOperacionCoordinador operaciones;

        internal EfactDocumentosService(IEfactApiTransporte transporte, EfactOperacionCoordinador operaciones = null)
        {
            if (transporte == null) throw new ArgumentNullException("transporte");
            this.transporte = transporte;
            this.operaciones = operaciones;
        }

        internal async Task<EfactSaldoDocumentosResultado> ConsultarSaldoAsync(long idUsuario)
        {
            if (idUsuario <= 0)
                return new EfactSaldoDocumentosResultado { Mensaje = "Falta un vínculo Efact válido para el cliente seleccionado." };

            if (transporte == null || !transporte.PermiteLecturas)
                return new EfactSaldoDocumentosResultado { Mensaje = "La consulta de saldo no está autorizada. Verifique las credenciales y configuración de lectura para producción." };

            var concreto = transporte as EfactApiTransporte;
            if (concreto != null && !concreto.PermiteFuncion(EfactFuncion.Saldo))
                return new EfactSaldoDocumentosResultado { Mensaje = "La integración de consulta de saldo está desactivada en la configuración del sistema." };

            try
            {
                var respuesta = await transporte.EnviarAsync(HttpMethod.Get,
                    "/api/documentos/compra?idUsuario=" + idUsuario.ToString(CultureInfo.InvariantCulture), null).ConfigureAwait(false);
                if (respuesta == null)
                    return new EfactSaldoDocumentosResultado { Mensaje = "Error de conexión al consultar el saldo en Efact." };

                if (respuesta.HttpStatus.HasValue)
                {
                    int status = respuesta.HttpStatus.Value;
                    if (status == 401 || status == 403)
                        return new EfactSaldoDocumentosResultado { HttpStatus = status, Mensaje = "Error de autenticación o autorización al consultar el saldo en Efact (HTTP " + status + ")." };
                    if (status == 404)
                        return new EfactSaldoDocumentosResultado { HttpStatus = status, Mensaje = "El endpoint de consulta de saldo no fue encontrado en Efact (HTTP 404)." };
                    if (status == 408)
                        return new EfactSaldoDocumentosResultado { HttpStatus = status, Mensaje = "Tiempo de espera agotado al consultar el saldo en Efact (HTTP 408)." };
                    if (status >= 500)
                        return new EfactSaldoDocumentosResultado { HttpStatus = status, Mensaje = "Error del servidor de Efact al consultar el saldo (HTTP " + status + ")." };
                }

                if (!string.IsNullOrWhiteSpace(respuesta.MensajeSeguro) && !respuesta.HttpStatus.HasValue)
                {
                    return new EfactSaldoDocumentosResultado { Mensaje = "Error de comunicación o timeout al conectar con Efact: " + respuesta.MensajeSeguro };
                }

                return InterpretarSaldo(respuesta, idUsuario);
            }
            catch (TimeoutException)
            {
                return new EfactSaldoDocumentosResultado { Mensaje = "Tiempo de espera agotado al comunicarse con Efact." };
            }
            catch (HttpRequestException ex)
            {
                return new EfactSaldoDocumentosResultado { Mensaje = "Error de conexión de red al comunicarse con Efact: " + ex.Message };
            }
            catch (Exception ex)
            {
                return new EfactSaldoDocumentosResultado { Mensaje = "Error al consultar saldo en Efact: " + ex.Message };
            }
        }

        internal async Task<EfactRecargaResultado> ConsultarRecargaAsync(long idUsuario, string purchaseId)
        {
            if (idUsuario <= 0 || !PurchaseValido(purchaseId) || !EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoRecarga))
                return new EfactRecargaResultado { Mensaje = "La consulta de recarga está desactivada o faltan sus identificadores verificados." };
            try
            {
                var respuesta = await transporte.EnviarAsync(HttpMethod.Get,
                    "/api/documentos/recargas/" + Uri.EscapeDataString(purchaseId) + "?idUsuario="
                    + idUsuario.ToString(CultureInfo.InvariantCulture), null).ConfigureAwait(false);
                return InterpretarRecarga(respuesta, idUsuario, purchaseId);
            }
            catch (Exception)
            {
                return new EfactRecargaResultado { Mensaje = "No se pudo verificar la recarga. Se conserva su estado anterior." };
            }
        }

        internal Task<EfactRecargaResultado> ConsultarRecargaAsync(string purchaseId, long idUsuario)
        {
            return ConsultarRecargaAsync(idUsuario, purchaseId);
        }

        internal async Task<List<EfactFormaPagoDto>> ConsultarFormasPagoAsync()
        {
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.FormasPago))
                return EfactFormaPagoDto.CatalogoEstandar;
            try
            {
                var respuesta = await transporte.EnviarAsync(HttpMethod.Get, "/api/Facturas/formas-pago", null).ConfigureAwait(false);
                if (respuesta != null && respuesta.HttpStatus == 200 && !string.IsNullOrWhiteSpace(respuesta.Contenido))
                {
                    var lista = new List<EfactFormaPagoDto>();
                    var token = JToken.Parse(respuesta.Contenido);
                    var arreglo = token as JArray;
                    if (arreglo != null)
                    {
                        foreach (var elem in arreglo)
                        {
                            var obj = elem as JObject;
                            if (obj != null)
                            {
                                string cod = Texto(obj["codigo"] ?? obj["id"] ?? obj["cod"]);
                                string desc = Texto(obj["descripcion"] ?? obj["nombre"]);
                                if (!string.IsNullOrWhiteSpace(cod))
                                    lista.Add(new EfactFormaPagoDto { Codigo = cod.Trim(), Descripcion = string.IsNullOrWhiteSpace(desc) ? cod : cod + " — " + desc.Trim() });
                            }
                        }
                    }
                    if (lista.Count > 0) return lista;
                }
            }
            catch (Exception)
            {
                // Fallback defensivo a catálogo estándar SRI
            }
            return EfactFormaPagoDto.CatalogoEstandar;
        }

        internal async Task<EfactFacturaEstadoResponse> ConsultarEstadoFacturaAsync(long codFactura)
        {
            if (codFactura <= 0)
                throw new ArgumentOutOfRangeException("codFactura", "El código de factura debe ser un entero positivo.");

            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.EstadoFactura))
                return new EfactFacturaEstadoResponse
                {
                    CodFactura = codFactura,
                    Estado = "DESACTIVADO",
                    Mensaje = "La consulta de estado de facturas Efact está desactivada en la configuración."
                };

            try
            {
                string ruta = string.Format(CultureInfo.InvariantCulture, "/api/Facturas/estado/{0}", codFactura);
                EfactApiRespuesta resp = await transporte.EnviarAsync(HttpMethod.Get, ruta, null).ConfigureAwait(false);
                return InterpretarEstadoFactura(resp, codFactura);
            }
            catch (Exception ex)
            {
                return new EfactFacturaEstadoResponse
                {
                    CodFactura = codFactura,
                    Estado = "ERROR_CONEXION",
                    Mensaje = "Error de conexión al consultar estado en Efact: " + ex.Message
                };
            }
        }

        internal async Task<EfactOperacionResultado> SolicitarRecargaAsync(EfactOperacionSolicitud operacion, EfactPaqueteSolicitud paquete)
        {
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.CompraDocumentos) || operaciones == null)
                return Detener("Las solicitudes de compra Efact están desactivadas; no se reservó ni envió ninguna operación.");
            try
            {
                EfactRecargaPreparacion preparada = PrepararRecarga(operacion, paquete);
                return await operaciones.EjecutarAsync(preparada.Operacion, () => transporte.EnviarAsync(HttpMethod.Post,
                    preparada.Ruta, preparada.Cuerpo),
                    respuesta => InterpretarSolicitudRecarga(respuesta, preparada.Operacion.IdUsuario)).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex) { return Detener(ex.Message); }
        }

        internal async Task<EfactOperacionResultado> EmitirFacturaAsync(EfactOperacionSolicitud operacion, EfactFacturaSolicitud factura)
        {
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.EmisionFactura)
                || !EfactActivacionFunciones.Permite(transporte, EfactFuncion.Saldo) || operaciones == null)
                return Detener("La emisión Efact está desactivada; no se reservó ni emitió ninguna factura.");
            try
            {
                if (operacion == null) throw new InvalidOperationException("Falta la operación de emisión persistente.");
                JObject cuerpo = CrearFactura(operacion.IdUsuario, operacion.RequestId, factura);
                EfactOperacionSolicitud preparada = PrepararOperacion(operacion, TipoEmision, cuerpo);
                EfactOperacionResultado anterior = operaciones.ConsultarExistente(preparada);
                if (anterior != null) return anterior;
                if (!factura.DocumentosNecesariosConfirmados.HasValue || factura.DocumentosNecesariosConfirmados <= 0)
                    return Detener("Debe confirmarse con Efact cuántos documentos consume esta emisión antes de enviarla.");
                int documentosNecesarios = factura.DocumentosNecesariosConfirmados.Value;
                EfactSaldoDocumentosResultado saldo = await ConsultarSaldoAsync(preparada.IdUsuario).ConfigureAwait(false);
                if (!saldo.ConsultaCorrecta || !saldo.SaldoDocumentos.HasValue)
                    return Desconocido("No se verificó el saldo documental; no se emitió la factura.");
                if (saldo.SaldoDocumentos < documentosNecesarios)
                    return Detener("Saldo documental insuficiente. Revise PAQUETE DE FACTURACION; no se emitió la factura.");
                return await operaciones.EjecutarAsync(preparada,
                    () => transporte.EnviarAsync(HttpMethod.Post, "/api/Facturas/emitir", cuerpo), InterpretarEmision).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex) { return Detener(ex.Message); }
        }

        internal static JObject CrearPaquete(EfactPaqueteSolicitud paquete)
        {
            if (paquete == null || !paquete.CorrespondenciaPlanConfirmada)
                throw new InvalidOperationException("Confirme la correspondencia del plan y monto vigentes con Efact.");
            if (paquete.EsIlimitado && paquete.Documentos <= 0) paquete.Documentos = 1;
            if (paquete.Documentos <= 0 || paquete.MontoTotal <= 0 || decimal.Round(paquete.MontoTotal, 2) != paquete.MontoTotal)
                throw new InvalidOperationException("Ingrese documentos positivos y el monto vigente del paquete con hasta dos decimales.");
            var cuerpo = new JObject(); cuerpo["documentos"] = paquete.Documentos; cuerpo["montoTotal"] = paquete.MontoTotal;
            cuerpo["esIlimitado"] = paquete.EsIlimitado; cuerpo["esPermanente"] = paquete.EsPermanente;
            return cuerpo;
        }

        internal static EfactRecargaPreparacion PrepararRecarga(EfactOperacionSolicitud operacion, EfactPaqueteSolicitud paquete)
        {
            JObject cuerpo = CrearPaquete(paquete);
            EfactOperacionSolicitud preparada = PrepararOperacion(operacion, TipoRecarga, cuerpo);
            EfactOperacionValidacion.Solicitud(preparada);
            // Preparar no comprueba el vínculo SQL ni acredita autenticación o aprobación de la compra productiva.
            return new EfactRecargaPreparacion
            {
                Ruta = RutaCompra + "?idUsuario=" + preparada.IdUsuario.ToString(CultureInfo.InvariantCulture),
                Cuerpo = cuerpo, Operacion = preparada
            };
        }

        internal static JObject CrearFactura(long idUsuario, string requestId, EfactFacturaSolicitud factura)
        {
            if (idUsuario <= 0 || string.IsNullOrWhiteSpace(requestId) || requestId.Length > 64 || requestId.Any(char.IsControl))
                throw new InvalidOperationException("Faltan el usuario Efact y requestId estable de la emisión.");
            if (factura == null || string.IsNullOrWhiteSpace(factura.FormaPago))
                throw new InvalidOperationException("Debe seleccionar una forma de pago válida.");
            string fp = factura.FormaPago.Trim();
            bool esValida = fp == "efectivo" || EfactFormaPagoDto.CatalogoEstandar.Any(c => c.Codigo == fp)
                || Regex.IsMatch(fp, @"^[0-9]{2}$");
            if (!esValida)
                throw new InvalidOperationException("Forma de pago no válida o no reconocida en el catálogo.");
            factura.FormaPago = fp;
            EfactFacturaCliente cliente = factura.Cliente;
            if (cliente == null || !new[] { "04", "05", "06", "07", "08", "09" }.Contains(cliente.TipoIdentificacion)
                || !TextoCompleto(cliente.Identificacion) || !TextoCompleto(cliente.RazonSocial) || !TextoCompleto(cliente.Direccion)
                || !TextoCompleto(cliente.Correo) || !TextoCompleto(cliente.Celular))
                throw new InvalidOperationException("Complete el tipo de identificación y los datos del destinatario de la factura.");
            if ((cliente.TipoIdentificacion == "04" && !Regex.IsMatch(cliente.Identificacion, @"^[0-9]{13}$"))
                || (cliente.TipoIdentificacion == "05" && !Regex.IsMatch(cliente.Identificacion, @"^[0-9]{10}$")))
                throw new InvalidOperationException("La identificación no corresponde al formato local de cédula o RUC seleccionado.");
            try
            {
                if (new MailAddress(cliente.Correo).Address != cliente.Correo)
                    throw new FormatException();
            }
            catch (FormatException) { throw new InvalidOperationException("Revise el correo del destinatario de la factura."); }
            if (factura.Detalles == null || factura.Detalles.Count == 0)
                throw new InvalidOperationException("La factura necesita al menos un detalle real.");
            var detalles = new JArray();
            foreach (EfactFacturaDetalle detalle in factura.Detalles)
            {
                if (detalle == null || !TextoCompleto(detalle.Descripcion) || detalle.Cantidad <= 0 || detalle.PrecioUnitario < 0
                    || decimal.Round(detalle.Cantidad, 4) != detalle.Cantidad || decimal.Round(detalle.PrecioUnitario, 4) != detalle.PrecioUnitario)
                    throw new InvalidOperationException("Revise descripción, cantidad y precio unitario de cada detalle, con hasta cuatro decimales.");
                if (detalle.Descuento != 0)
                    throw new InvalidOperationException("Falta confirmar si descuento representa monto o porcentaje; no se alterará el importe CRM.");
                if (detalle.Iva != 0 && detalle.Iva != 15)
                    throw new InvalidOperationException("El detalle no corresponde a las bases 0 % y 15 % del formulario actual.");
                var item = new JObject(); item["descripcion"] = detalle.Descripcion; item["cantidad"] = detalle.Cantidad;
                item["precioUnitario"] = detalle.PrecioUnitario; item["descuento"] = detalle.Descuento; item["iva"] = detalle.Iva;
                detalles.Add(item);
            }
            ValidarImportes(factura);
            var destinatario = new JObject(); destinatario["tipoIdentificacion"] = cliente.TipoIdentificacion;
            destinatario["identificacion"] = cliente.Identificacion; destinatario["razonSocial"] = cliente.RazonSocial;
            destinatario["direccion"] = cliente.Direccion; destinatario["correo"] = cliente.Correo; destinatario["celular"] = cliente.Celular;
            var cuerpo = new JObject(); cuerpo["idUsuario"] = idUsuario; cuerpo["requestId"] = requestId;
            cuerpo["formaPago"] = factura.FormaPago; cuerpo["cliente"] = destinatario; cuerpo["detalles"] = detalles;
            return cuerpo;
        }

        private static void ValidarImportes(EfactFacturaSolicitud factura)
        {
            if (factura.ImportesCrm == null)
                throw new InvalidOperationException("Faltan los importes guardados del CRM para comprobar su correspondencia sin modificarlos.");
            decimal base0 = 0, base15 = 0;
            try
            {
                foreach (EfactFacturaDetalle detalle in factura.Detalles)
                {
                    decimal importe = detalle.Cantidad * detalle.PrecioUnitario;
                    // No se elige una regla de redondeo externa todavía no documentada.
                    if (decimal.Round(importe, 2) != importe)
                        throw new InvalidOperationException("El detalle requiere una regla de redondeo que debe confirmarse con Efact.");
                    if (detalle.Iva == 0) base0 += importe; else base15 += importe;
                }
                decimal iva = base15 * 0.15m;
                if (decimal.Round(iva, 2) != iva)
                    throw new InvalidOperationException("El IVA requiere una regla de redondeo que debe confirmarse con Efact.");
                var original = factura.ImportesCrm;
                if (original.Base0 != base0 || original.Base15 != base15 || original.Iva15 != iva || original.Total != base0 + base15 + iva)
                    throw new InvalidOperationException("Las líneas no corresponden a los importes guardados en el CRM; no se corregirán automáticamente.");
            }
            catch (OverflowException) { throw new InvalidOperationException("Los importes del detalle exceden la capacidad admitida."); }
        }

        internal static EfactSaldoDocumentosResultado InterpretarSaldo(EfactApiRespuesta respuesta, long idUsuario)
        {
            var resultado = new EfactSaldoDocumentosResultado { HttpStatus = respuesta == null ? null : respuesta.HttpStatus,
                Mensaje = "No se pudo verificar el saldo documental; no equivale a saldo cero." };
            if (respuesta != null && respuesta.HttpStatus.HasValue && respuesta.HttpStatus.Value != 200)
            {
                int status = respuesta.HttpStatus.Value;
                if (status == 401 || status == 403)
                    resultado.Mensaje = "Error de autenticación o autorización al consultar el saldo en Efact (HTTP " + status + ").";
                else if (status == 404)
                    resultado.Mensaje = "El endpoint de consulta de saldo no fue encontrado en Efact (HTTP 404).";
                else if (status == 408)
                    resultado.Mensaje = "Tiempo de espera agotado al consultar el saldo en Efact (HTTP 408).";
                else if (status >= 500)
                    resultado.Mensaje = "Error del servidor de Efact al consultar el saldo (HTTP " + status + ").";
                return resultado;
            }
            JObject cuerpo = LeerObjeto(respuesta);
            if (idUsuario <= 0 || cuerpo == null || Entero(ObtenerToken(cuerpo, "idUsuario"), false) != idUsuario) return resultado;
            long? saldo = Entero(ObtenerToken(cuerpo, "saldoDocumentos"), true);
            if (!saldo.HasValue) return resultado;
            resultado.ConsultaCorrecta = true; resultado.IdUsuario = idUsuario; resultado.SaldoDocumentos = saldo;
            resultado.FechaUltimaRecarga = Fecha(ObtenerToken(cuerpo, "fechaUltimaRecargaDocumentos", "fechaUltimaRecarga"));

            var historialArray = ObtenerToken(cuerpo, "historial") as JArray;
            resultado.Historial = new List<EfactRecargaHistorialItem>();
            if (historialArray != null)
            {
                resultado.CantidadHistorial = historialArray.Count;
                foreach (JToken elem in historialArray)
                {
                    var itemObj = elem as JObject;
                    if (itemObj == null) continue;
                    var item = new EfactRecargaHistorialItem();
                    item.Id = Texto(ObtenerToken(itemObj, "id", "purchaseId"));
                    item.Fecha = Fecha(ObtenerToken(itemObj, "fecha", "date", "fechaCreacion"));
                    item.Documentos = EnteroFlexible(ObtenerToken(itemObj, "documentos", "cantidadDocumentos", "cantidad"), true);
                    item.MontoTotal = ImporteFlexible(ObtenerToken(itemObj, "montoTotal", "monto", "total"));
                    item.Estado = Texto(ObtenerToken(itemObj, "estado", "status"));
                    item.FormaPago = Texto(ObtenerToken(itemObj, "formaPago", "paymentMethod"));
                    item.Referencia = Texto(ObtenerToken(itemObj, "reference", "referencia"));
                    item.CodigoAutorizacion = Texto(ObtenerToken(itemObj, "authorizationCode", "codigoAutorizacion"));
                    item.Descripcion = Texto(ObtenerToken(itemObj, "descripcion", "description"));
                    item.SaldoAplicado = BooleanoFlexible(ObtenerToken(itemObj, "saldoAplicado"));

                    JObject facturaObj = ObtenerToken(itemObj, "factura") as JObject;
                    item.CodFactura = EnteroFlexible(ObtenerToken(facturaObj, "codFactura", "codfactura") ?? ObtenerToken(itemObj, "codFactura", "codfactura"), false);
                    item.NumeroFactura = Texto(ObtenerToken(facturaObj, "numeroFactura", "numeroComprobante") ?? ObtenerToken(itemObj, "numeroFactura", "numeroComprobante"));
                    item.FacturaAutorizada = BooleanoFlexible(ObtenerToken(facturaObj, "autorizada", "facturaAutorizada") ?? ObtenerToken(itemObj, "facturaAutorizada", "autorizada"));
                    item.EstadoFactura = Texto(ObtenerToken(facturaObj, "estado", "estadoFactura") ?? ObtenerToken(itemObj, "estadoFactura", "estado"));
                    item.CustomValue = Texto(ObtenerToken(itemObj, "customValue", "customvalue"));
                    item.EmailDestino = Texto(ObtenerToken(itemObj, "emailDestino", "email", "correo"));

                    resultado.Historial.Add(item);
                }
            }
            else
            {
                resultado.CantidadHistorial = null;
            }

            resultado.Mensaje = saldo == 0
                ? "No tienes documentos de facturación electrónica disponibles. Adquiere un paquete de facturación (PAQUETE DE FACTURACION) para continuar con la venta."
                : "Saldo documental consultado en Efact.";
            return resultado;
        }

        internal static EfactRecargaResultado InterpretarRecarga(EfactApiRespuesta respuesta, long idUsuario, string purchaseId)
        {
            var resultado = new EfactRecargaResultado { HttpStatus = respuesta == null ? null : respuesta.HttpStatus,
                Mensaje = "No se pudo verificar el estado de la recarga; no se supone aprobada ni rechazada." };
            JObject cuerpo = LeerObjeto(respuesta);
            if (idUsuario <= 0 || !PurchaseValido(purchaseId) || cuerpo == null || Entero(cuerpo["idUsuario"], false) != idUsuario
                || Texto(cuerpo["purchaseId"]) != purchaseId || string.IsNullOrWhiteSpace(Texto(cuerpo["estado"]))) return resultado;
            long? reporte = Entero(cuerpo["idReporte"], false);
            if (cuerpo["idReporte"] != null && cuerpo["idReporte"].Type != JTokenType.Null && !reporte.HasValue) return resultado;
            resultado.ConsultaCorrecta = true; resultado.IdUsuario = idUsuario; resultado.PurchaseId = purchaseId;
            resultado.IdReporte = reporte;
            resultado.Estado = Texto(cuerpo["estado"]); resultado.Aprobada = Booleano(cuerpo["aprobada"]);
            resultado.SaldoAplicado = Booleano(cuerpo["saldoAplicado"]); resultado.Documentos = Entero(cuerpo["documentos"], true);
            resultado.MontoTotal = Importe(cuerpo["montoTotal"]); resultado.SaldoDocumentosActual = Entero(cuerpo["saldoDocumentosActual"], true);
            resultado.Fecha = Fecha(cuerpo["fecha"]);
            resultado.Descripcion = Texto(cuerpo["descripcion"]);
            resultado.Referencia = Texto(cuerpo["referencia"]);
            resultado.CodigoAutorizacion = Texto(cuerpo["codigoAutorizacion"]);
            var factura = cuerpo["factura"] as JObject;
            if (factura != null)
            {
                resultado.CodFactura = Entero(factura["codFactura"], false); resultado.NumeroFactura = Texto(factura["numeroFactura"]);
                resultado.FacturaAutorizada = Booleano(factura["autorizada"]); resultado.EstadoFactura = Texto(factura["estado"]);
            }
            if (cuerpo["imagenBase64"] != null && cuerpo["imagenBase64"].Type != JTokenType.Null)
            {
                EfactEvidenciaResultado evidencia = EfactEvidenciaValidacion.ValidarImagen(Texto(cuerpo["imagenBase64"]));
                resultado.EvidenciaDisponible = evidencia.Valida; resultado.MensajeEvidencia = evidencia.Mensaje;
                resultado.Evidencia = evidencia.Valida ? evidencia : null;
            }
            resultado.Mensaje = "Estado de recarga consultado. Aprobación, saldo aplicado y autorización de factura se muestran por separado.";
            return resultado;
        }

        internal static EfactOperacionResultado InterpretarSolicitudRecarga(EfactApiRespuesta respuesta, long idUsuario)
        {
            EfactOperacionResultado fallo = FalloRespuesta(respuesta);
            JObject cuerpo = LeerObjeto(respuesta);
            if (cuerpo == null) return fallo;
            string purchaseId = Texto(cuerpo["purchaseId"]);
            long? reporte = Entero(cuerpo["idReporte"], false);
            if (Entero(cuerpo["idUsuario"], false) != idUsuario || !PurchaseValido(purchaseId) || !reporte.HasValue
                || string.IsNullOrWhiteSpace(Texto(cuerpo["status"]))) return Desconocido("La respuesta de compra no tiene identidad e identificadores completos.", respuesta.HttpStatus);
            return new EfactOperacionResultado { Estado = "PENDIENTE", IdUsuario = idUsuario, PurchaseId = purchaseId, IdReporte = reporte,
                HttpStatus = respuesta.HttpStatus, EstadoExterno = Texto(cuerpo["status"]),
                Mensaje = MensajeSeguro("Solicitud de compra registrada; todavía no acredita aprobación ni saldo aplicado.", cuerpo) };
        }

        internal static EfactOperacionResultado InterpretarEmision(EfactApiRespuesta respuesta)
        {
            EfactOperacionResultado fallo = FalloRespuesta(respuesta);
            JObject cuerpo = LeerObjeto(respuesta);
            if (cuerpo == null) return fallo;
            long? codigo = Entero(cuerpo["codfactura"], false), cliente = Entero(cuerpo["clienteId"], false);
            string numero = Texto(cuerpo["numeroComprobante"]);
            if (!codigo.HasValue || !cliente.HasValue || string.IsNullOrWhiteSpace(numero)
                || !Regex.IsMatch(numero, @"\A[0-9]{3}-[0-9]{3}-[0-9]{9}\z"))
                return Desconocido("La respuesta de emisión no contiene identificadores completos; no se autoriza repetirla.", respuesta.HttpStatus);
            JObject sri = cuerpo["sri"] as JObject;
            string estado = sri == null ? null : Texto(sri["estado"]);
            bool autorizada = string.Equals(estado, "AUTORIZADO", StringComparison.Ordinal);
            return new EfactOperacionResultado { Estado = autorizada ? "CONFIRMADA" : "PENDIENTE", CodFactura = codigo,
                ClienteExternoId = cliente, NumeroComprobante = numero, HttpStatus = respuesta.HttpStatus, EstadoSRI = estado,
                FacturaAutorizada = autorizada ? (bool?)true : null,
                Mensaje = MensajeSeguro(autorizada ? "Factura autorizada por el SRI."
                    : "La factura está guardada; la autorización SRI no está confirmada. No vuelva a emitirla.", sri ?? cuerpo) };
        }

        internal static EfactFacturaEstadoResponse InterpretarEstadoFactura(EfactApiRespuesta respuesta, long codFacturaOriginal)
        {
            if (respuesta == null || respuesta.ResultadoDesconocido || !respuesta.HttpStatus.HasValue)
                return new EfactFacturaEstadoResponse
                {
                    CodFactura = codFacturaOriginal,
                    Estado = "ERROR_CONEXION",
                    Mensaje = respuesta != null && !string.IsNullOrWhiteSpace(respuesta.MensajeSeguro)
                        ? respuesta.MensajeSeguro
                        : "No se pudo comunicar con el servicio Efact para consultar el estado."
                };

            if (respuesta.HttpStatus < 200 || respuesta.HttpStatus > 299)
            {
                return new EfactFacturaEstadoResponse
                {
                    CodFactura = codFacturaOriginal,
                    Estado = "ERROR",
                    Mensaje = !string.IsNullOrWhiteSpace(respuesta.MensajeSeguro)
                        ? respuesta.MensajeSeguro
                        : "Error HTTP " + respuesta.HttpStatus.Value + " devuelto por Efact al consultar estado."
                };
            }

            JObject json = LeerObjeto(respuesta) ?? LeerJsonSeguro(respuesta.Contenido);
            if (json == null)
            {
                return new EfactFacturaEstadoResponse
                {
                    CodFactura = codFacturaOriginal,
                    Estado = "ERROR_PARSING",
                    Mensaje = "Respuesta no estructurada de Efact al consultar estado."
                };
            }

            long? cod = Entero(json["codfactura"] ?? json["codFactura"] ?? json["id"], false) ?? codFacturaOriginal;
            string estado = Texto(json["estado"] ?? json["status"]);
            string estadoSri = Texto(json["estadoSri"] ?? json["estadoSRI"]);
            string mensaje = Texto(json["mensaje"] ?? json["message"]);
            string numAut = Texto(json["numeroAutorizacion"] ?? json["numAutorizacion"] ?? json["claveAcceso"]);
            string fechaAut = Texto(json["fechaAutorizacion"]);

            JObject sri = json["sri"] as JObject;
            if (sri != null)
            {
                if (string.IsNullOrWhiteSpace(estadoSri)) estadoSri = Texto(sri["estado"] ?? sri["estadoSri"]);
                if (string.IsNullOrWhiteSpace(mensaje)) mensaje = Texto(sri["mensaje"] ?? sri["observacion"] ?? sri["observaciones"] ?? sri["detalles"]);
                if (string.IsNullOrWhiteSpace(numAut)) numAut = Texto(sri["numeroAutorizacion"] ?? sri["claveAcceso"] ?? sri["autorizacion"]);
                if (string.IsNullOrWhiteSpace(fechaAut)) fechaAut = Texto(sri["fechaAutorizacion"] ?? sri["fecha"]);
            }

            bool? autorizada = null;
            JToken autToken = json["autorizada"] ?? json["facturaAutorizada"];
            if (autToken != null && (autToken.Type == JTokenType.Boolean || autToken.Type == JTokenType.Integer))
            {
                autorizada = autToken.Type == JTokenType.Boolean ? (bool)autToken : (int)autToken == 1;
            }
            else if (string.Equals(estadoSri, "AUTORIZADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
            {
                autorizada = true;
            }
            else if (string.Equals(estadoSri, "RECHAZADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estadoSri, "DEVUELTO", StringComparison.OrdinalIgnoreCase))
            {
                autorizada = false;
            }

            return new EfactFacturaEstadoResponse
            {
                CodFactura = cod,
                Estado = estado ?? (autorizada == true ? "CONFIRMADA" : (autorizada == false ? "RECHAZADA" : "PENDIENTE")),
                Autorizada = autorizada,
                EstadoSri = estadoSri,
                Mensaje = mensaje,
                NumeroAutorizacion = numAut,
                FechaAutorizacion = fechaAut,
                Sri = sri
            };
        }

        private static EfactOperacionSolicitud PrepararOperacion(EfactOperacionSolicitud operacion, string tipo, JObject cuerpo)
        {
            if (operacion == null || operacion.Tipo != tipo || operacion.IdUsuario <= 0)
                throw new InvalidOperationException("Falta la operación del cliente y servicio Efact correspondientes.");
            if (!operacion.VentaId.HasValue || operacion.VentaId <= 0
                || (tipo == TipoEmision && (!operacion.FacturaId.HasValue || operacion.FacturaId <= 0)))
                throw new InvalidOperationException("Falta la venta o factura local de la operación Efact.");
            string claveEsperada = (tipo == TipoEmision ? operacion.FacturaId.Value : operacion.VentaId.Value).ToString(CultureInfo.InvariantCulture);
            if (operacion.ClaveOperacion != claveEsperada)
                throw new InvalidOperationException("La clave estable debe corresponder a la factura local o venta de paquete; no se admite otra operación para el mismo registro.");
            string huella = EfactOperacionValidacion.Huella(cuerpo);
            if (!string.IsNullOrWhiteSpace(operacion.HuellaSolicitud) && operacion.HuellaSolicitud != huella)
                throw new InvalidOperationException("La solicitud difiere de la operación preparada; no se cambiará ni reenviará.");
            return new EfactOperacionSolicitud { ClienteId = operacion.ClienteId, VentaId = operacion.VentaId, FacturaId = operacion.FacturaId,
                Proveedor = operacion.Proveedor, Ambiente = operacion.Ambiente, Tipo = tipo, ClaveOperacion = operacion.ClaveOperacion,
                RequestId = operacion.RequestId, HuellaSolicitud = huella, IdUsuario = operacion.IdUsuario };
        }

        private static JObject LeerObjeto(EfactApiRespuesta respuesta)
        {
            if (respuesta == null || respuesta.ResultadoDesconocido || !respuesta.HttpStatus.HasValue
                || respuesta.HttpStatus < 200 || respuesta.HttpStatus > 299 || string.IsNullOrWhiteSpace(respuesta.Contenido)) return null;
            var cuerpo = LeerJsonSeguro(respuesta.Contenido);
            if (cuerpo != null && cuerpo["success"] != null && cuerpo["success"].Type == JTokenType.Boolean && !(bool)cuerpo["success"]) return null;
            return cuerpo;
        }
        private static EfactOperacionResultado FalloRespuesta(EfactApiRespuesta respuesta)
        {
            if (respuesta != null && !respuesta.ResultadoDesconocido && respuesta.HttpStatus >= 400 && respuesta.HttpStatus < 500 && respuesta.HttpStatus != 408)
            {
                JObject detalle = LeerJsonSeguro(respuesta.Contenido);
                return new EfactOperacionResultado { Estado = "RECHAZADA", HttpStatus = respuesta.HttpStatus,
                    Mensaje = MensajeSeguro("Efact rechazó la operación. Revise el resultado antes de intentar otra solicitud.", detalle) };
            }
            return Desconocido("No se conoce el resultado externo; no se repetirá el envío.", respuesta == null ? null : respuesta.HttpStatus);
        }
        private static JObject LeerJsonSeguro(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido) || contenido.Length > EfactApiTransporte.MaximoRespuestaBytes) return null;
            try
            {
                using (var reader = new JsonTextReader(new StringReader(contenido)) { DateParseHandling = DateParseHandling.None, MaxDepth = 32 })
                {
                    var cuerpo = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    return reader.Read() ? null : cuerpo;
                }
            }
            catch (JsonException) { return null; }
        }
        private static string MensajeSeguro(string resumen, JObject objeto)
        {
            string detalle = objeto == null ? null : Texto(objeto["mensaje"]) ?? Texto(objeto["message"]);
            if (string.IsNullOrWhiteSpace(detalle)) return resumen;
            if (Regex.IsMatch(detalle, @"password|contrase|token|base64|authorization|secret|bearer|api[_ -]?key|clave", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                return resumen + " El detalle externo contenía datos sensibles y fue omitido.";
            detalle = new string(detalle.Where(c => !char.IsControl(c)).ToArray());
            string mensaje = resumen + " " + detalle;
            return mensaje.Length <= 1000 ? mensaje : mensaje.Substring(0, 1000);
        }
        private static EfactOperacionResultado Detener(string mensaje) { return new EfactOperacionResultado { Estado = "RECHAZADA", Mensaje = mensaje }; }
        private static EfactOperacionResultado Desconocido(string mensaje, int? httpStatus = null)
        { return new EfactOperacionResultado { Estado = "RESULTADO_DESCONOCIDO", Mensaje = mensaje, HttpStatus = httpStatus }; }
        private static bool TextoCompleto(string texto) { return !string.IsNullOrWhiteSpace(texto) && !texto.Any(char.IsControl); }
        private static string Texto(JToken valor) { return valor != null && valor.Type == JTokenType.String ? (string)valor : null; }
        private static bool PurchaseValido(string valor) { return valor != null && Regex.IsMatch(valor, @"\A[A-Za-z0-9._-]{1,128}\z"); }
        private static bool? Booleano(JToken valor) { return valor != null && valor.Type == JTokenType.Boolean ? (bool?)valor : null; }
        private static long? Entero(JToken valor, bool permiteCero)
        {
            long numero;
            return valor != null && valor.Type == JTokenType.Integer && long.TryParse(valor.ToString(Formatting.None), NumberStyles.None,
                CultureInfo.InvariantCulture, out numero) && (permiteCero ? numero >= 0 : numero > 0) ? (long?)numero : null;
        }
        private static decimal? Importe(JToken valor)
        {
            decimal numero;
            return valor != null && (valor.Type == JTokenType.Integer || valor.Type == JTokenType.Float)
                && decimal.TryParse(valor.ToString(Formatting.None), NumberStyles.Float, CultureInfo.InvariantCulture, out numero)
                && numero >= 0 ? (decimal?)numero : null;
        }
        private static DateTimeOffset? Fecha(JToken valor)
        {
            DateTimeOffset fecha;
            return valor != null && (valor.Type == JTokenType.String || valor.Type == JTokenType.Date)
                && DateTimeOffset.TryParse(valor.ToString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out fecha) ? (DateTimeOffset?)fecha : null;
        }
        private static JToken ObtenerToken(JObject obj, params string[] nombres)
        {
            if (obj == null || nombres == null) return null;
            foreach (string n in nombres)
            {
                JToken val = obj[n];
                if (val != null) return val;
                foreach (JProperty p in obj.Properties())
                {
                    if (string.Equals(p.Name, n, StringComparison.OrdinalIgnoreCase))
                        return p.Value;
                }
            }
            return null;
        }
        private static long? EnteroFlexible(JToken valor, bool permiteCero)
        {
            if (valor == null || valor.Type == JTokenType.Null) return null;
            long numero;
            if (valor.Type == JTokenType.Integer && long.TryParse(valor.ToString(Formatting.None), NumberStyles.None, CultureInfo.InvariantCulture, out numero))
                return permiteCero ? (numero >= 0 ? (long?)numero : null) : (numero > 0 ? (long?)numero : null);
            if (valor.Type == JTokenType.String && long.TryParse((string)valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out numero))
                return permiteCero ? (numero >= 0 ? (long?)numero : null) : (numero > 0 ? (long?)numero : null);
            return null;
        }
        private static decimal? ImporteFlexible(JToken valor)
        {
            if (valor == null || valor.Type == JTokenType.Null) return null;
            decimal numero;
            if ((valor.Type == JTokenType.Integer || valor.Type == JTokenType.Float)
                && decimal.TryParse(valor.ToString(Formatting.None), NumberStyles.Float, CultureInfo.InvariantCulture, out numero)
                && numero >= 0) return numero;
            if (valor.Type == JTokenType.String
                && decimal.TryParse((string)valor, NumberStyles.Number, CultureInfo.InvariantCulture, out numero)
                && numero >= 0) return numero;
            return null;
        }
        private static bool? BooleanoFlexible(JToken valor)
        {
            if (valor == null || valor.Type == JTokenType.Null) return null;
            if (valor.Type == JTokenType.Boolean) return (bool)valor;
            if (valor.Type == JTokenType.String)
            {
                string s = ((string)valor).Trim();
                bool b;
                if (bool.TryParse(s, out b)) return b;
                if (s == "1" || string.Equals(s, "si", StringComparison.OrdinalIgnoreCase) || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) return true;
                if (s == "0" || string.Equals(s, "no", StringComparison.OrdinalIgnoreCase) || string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) return false;
            }
            if (valor.Type == JTokenType.Integer)
            {
                long n = (long)valor;
                if (n == 1) return true;
                if (n == 0) return false;
            }
            return null;
        }
    }
}
