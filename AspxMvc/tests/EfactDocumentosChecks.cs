using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AspxMvc.Clases;
using Newtonsoft.Json.Linq;

internal static class EfactDocumentosChecks
{
    private static int checks;
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; }
    private static void Rejected(Action action, string message)
    {
        try { action(); }
        catch (InvalidOperationException) { checks++; return; }
        throw new Exception(message);
    }
    private sealed class Transporte : IEfactApiTransporte
    {
        internal bool Lecturas = true, Escrituras = true;
        internal int Gets, Posts;
        internal string UltimaRuta;
        internal JObject UltimoCuerpo;
        internal Func<HttpMethod, string, JObject, Task<EfactApiRespuesta>> Responder;
        public bool PermiteLecturas { get { return Lecturas; } }
        public bool PermiteEscrituras { get { return Escrituras; } }
        public Task<EfactApiRespuesta> EnviarAsync(HttpMethod method, string route, JObject body)
        {
            if (method == HttpMethod.Get) Interlocked.Increment(ref Gets); else Interlocked.Increment(ref Posts);
            UltimaRuta = route; UltimoCuerpo = body == null ? null : (JObject)body.DeepClone();
            return Responder == null ? Task.FromResult(Response(200, "{}")) : Responder(method, route, body);
        }
    }
    private sealed class Repositorio : IEfactOperacionRepositorio
    {
        private readonly object sync = new object();
        private readonly Dictionary<string, EfactOperacionPersistida> values = new Dictionary<string, EfactOperacionPersistida>();
        internal int Reservas, Finalizaciones;
        internal bool FallarFinalizacion;
        public bool Disponible { get { return true; } }
        private static string Key(EfactOperacionSolicitud request) { return request.ClienteId + "|" + request.Tipo + "|" + request.ClaveOperacion; }
        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud request)
        {
            lock (sync)
            {
                EfactOperacionPersistida value;
                return values.TryGetValue(Key(request), out value) ? value : null;
            }
        }
        public bool IntentarIniciar(EfactOperacionSolicitud request)
        {
            lock (sync)
            {
                if (values.ContainsKey(Key(request))) return false;
                if (values.Values.Any(value => value.Solicitud.RequestId == request.RequestId && value.Solicitud.Tipo == request.Tipo))
                    throw new InvalidOperationException("Referencia duplicada simulada.");
                values.Add(Key(request), new EfactOperacionPersistida { Solicitud = request });
                Reservas++; return true;
            }
        }
        public void Completar(EfactOperacionSolicitud request, EfactOperacionResultado result)
        {
            if (FallarFinalizacion) throw new InvalidOperationException("Fallo de almacenamiento simulado.");
            lock (sync) { values[Key(request)].Resultado = result; Finalizaciones++; }
        }
    }
    private static EfactApiRespuesta Response(int status, string body)
    {
        return new EfactApiRespuesta { HttpStatus = status, Contenido = body, ResultadoDesconocido = status == 408 || status >= 500 };
    }
    private static EfactOperacionSolicitud Operacion(string tipo)
    {
        return new EfactOperacionSolicitud { ClienteId = 10, IdUsuario = 123, Proveedor = "Efact", Ambiente = "SIMULADO",
            Tipo = tipo, ClaveOperacion = tipo == EfactDocumentosService.TipoEmision ? "30" : "20", RequestId = "factura-api-000001", VentaId = 20,
            FacturaId = tipo == EfactDocumentosService.TipoEmision ? (int?)30 : null };
    }
    private static EfactPaqueteSolicitud Paquete()
    {
        return new EfactPaqueteSolicitud { Documentos = 50, MontoTotal = 23m, CorrespondenciaPlanConfirmada = true };
    }
    private static EfactFacturaSolicitud Factura()
    {
        return new EfactFacturaSolicitud { FormaPago = "efectivo", DocumentosNecesariosConfirmados = 1,
            Cliente = new EfactFacturaCliente { TipoIdentificacion = "05", Identificacion = "1712345678", RazonSocial = "Cliente Ficticio",
                Direccion = "Dirección simulada", Correo = "factura@example.invalid", Celular = "0999999999" },
            Detalles = new List<EfactFacturaDetalle> { new EfactFacturaDetalle { Descripcion = "Servicio simulado", Cantidad = 1, PrecioUnitario = 100, Iva = 15 } },
            ImportesCrm = new EfactFacturaImportes { Base15 = 100, Iva15 = 15, Total = 115 } };
    }
    private const string Saldo5 = "{\"idUsuario\":123,\"saldoDocumentos\":5,\"fechaUltimaRecargaDocumentos\":null,\"historial\":[]}";
    private const string CompraPendiente = "{\"purchaseId\":\"uuid-de-compra\",\"idReporte\":456,\"idUsuario\":123,\"status\":\"Pendiente\"}";
    private const string FacturaAutorizada = "{\"mensaje\":\"Factura guardada correctamente.\",\"codfactura\":9876,\"numeroComprobante\":\"001-001-000000123\",\"clienteId\":456,\"sri\":{\"estado\":\"AUTORIZADO\",\"mensaje\":\"Autorizado\"}}";

    private static void ComprobarSaldo()
    {
        var saldo = EfactDocumentosService.InterpretarSaldo(Response(200, Saldo5), 123);
        Check(saldo.ConsultaCorrecta && saldo.SaldoDocumentos == 5 && saldo.CantidadHistorial == 0 && !saldo.FechaUltimaRecarga.HasValue,
            "Saldo finito y datos de una cuenta sin recargas se interpretan sin inventar fecha");
        var cero = EfactDocumentosService.InterpretarSaldo(Response(200, Saldo5.Replace(":5,", ":0,")), 123);
        Check(cero.ConsultaCorrecta && cero.SaldoDocumentos == 0 && cero.Mensaje.Contains("PAQUETE DE FACTURACION"), "Saldo cero orienta al servicio de paquetes");
        foreach (string body in new[] { "", "[]", "{}", "invalid", "{\"idUsuario\":456,\"saldoDocumentos\":5}",
            "{\"idUsuario\":123}", "{\"idUsuario\":123,\"saldoDocumentos\":-1}", "{\"idUsuario\":123,\"saldoDocumentos\":\"5\"}",
            "{\"idUsuario\":123,\"saldoDocumentos\":2.5}", "{\"idUsuario\":123,\"saldoDocumentos\":null}" })
        {
            saldo = EfactDocumentosService.InterpretarSaldo(Response(200, body), 123);
            Check(!saldo.ConsultaCorrecta && !saldo.SaldoDocumentos.HasValue, "Saldo incompleto, ajeno o inválido nunca se convierte en cero");
        }
        foreach (int status in new[] { 401, 403, 404, 408, 500 })
            Check(!EfactDocumentosService.InterpretarSaldo(Response(status, Saldo5), 123).ConsultaCorrecta, "HTTP fallido no acepta un saldo aparente");
        Check(!EfactDocumentosService.InterpretarSaldo(Response(200, "{\"idUsuario\":456,\"idUsuario\":123,\"saldoDocumentos\":5}"), 123).ConsultaCorrecta,
            "Identificadores JSON duplicados no se reemplazan silenciosamente");
        var transport = new Transporte { Responder = (method, route, body) => Task.FromResult(Response(200, Saldo5)) };
        var service = new EfactDocumentosService(transport);
        Check(service.ConsultarSaldoAsync(123).GetAwaiter().GetResult().ConsultaCorrecta
            && transport.UltimaRuta == "/api/documentos/compra?idUsuario=123" && transport.UltimoCuerpo == null && transport.Posts == 0,
            "Consulta de saldo es GET sobre el usuario verificado, sin cuerpo ni descuentos locales");
        transport.Lecturas = false;
        Check(!service.ConsultarSaldoAsync(123).GetAwaiter().GetResult().ConsultaCorrecta && transport.Gets == 1,
            "Consulta de saldo desactivada no llama al transporte");
    }
    private static void ComprobarRecargas()
    {
        var previewOperation = Operacion(EfactDocumentosService.TipoRecarga);
        var package = Paquete();
        var preview = EfactDocumentosService.PrepararRecarga(previewOperation, package);
        Check(!preview.ListaParaEnviar && preview.Ruta == EfactDocumentosService.RutaCompra + "?idUsuario=123",
            "La preparación local conserva la ruta documentada y no autoriza una compra real");
        Check(preview.Cuerpo["idVendedor"] == null && preview.Cuerpo["idUsuario"] == null,
            "La compra no envía vendedor y mantiene el usuario en el parámetro documentado");
        Check(preview.Operacion.HuellaSolicitud == EfactOperacionValidacion.Huella(preview.Cuerpo)
            && preview.Operacion.RequestId == previewOperation.RequestId && preview.Operacion.ClaveOperacion == "20",
            "La revisión conserva huella y referencias estables sin generar otra operación");
        Check(!object.ReferenceEquals(preview.Operacion, previewOperation) && previewOperation.HuellaSolicitud == null,
            "Preparar la compra no modifica la operación original");
        package.MontoTotal = 99m; previewOperation.IdUsuario = 456;
        Check((decimal)preview.Cuerpo["montoTotal"] == 23m && preview.Operacion.IdUsuario == 123,
            "La preparación es una copia de los valores revisados");
        var repeated = EfactDocumentosService.PrepararRecarga(preview.Operacion, Paquete());
        Check(repeated.Operacion.RequestId == preview.Operacion.RequestId && repeated.Operacion.HuellaSolicitud == preview.Operacion.HuellaSolicitud,
            "Preparar dos veces no reemplaza requestId ni la huella");
        Rejected(() => EfactDocumentosService.PrepararRecarga(null, Paquete()), "Sin identidad no se prepara una compra");
        var missingUser = Operacion(EfactDocumentosService.TipoRecarga); missingUser.IdUsuario = 0;
        Rejected(() => EfactDocumentosService.PrepararRecarga(missingUser, Paquete()), "Sin idUsuario no se prepara una compra");
        var missingClient = Operacion(EfactDocumentosService.TipoRecarga); missingClient.ClienteId = 0;
        Rejected(() => EfactDocumentosService.PrepararRecarga(missingClient, Paquete()), "Sin cliente local no se prepara una compra");
        var missingReference = Operacion(EfactDocumentosService.TipoRecarga); missingReference.RequestId = null;
        Rejected(() => EfactDocumentosService.PrepararRecarga(missingReference, Paquete()), "Sin referencia estable no se prepara una compra");
        var changedPackage = Paquete(); changedPackage.MontoTotal = 99m;
        Rejected(() => EfactDocumentosService.PrepararRecarga(preview.Operacion, changedPackage), "Una compra revisada no cambia silenciosamente de importe");
        var wrongSale = Operacion(EfactDocumentosService.TipoRecarga); wrongSale.VentaId = 21;
        Rejected(() => EfactDocumentosService.PrepararRecarga(wrongSale, Paquete()), "La clave debe corresponder a la venta revisada");
        JObject body = EfactDocumentosService.CrearPaquete(Paquete());
        Check(body.Properties().Select(value => value.Name).OrderBy(value => value).SequenceEqual(
            new[] { "documentos", "esIlimitado", "esPermanente", "montoTotal" }), "JSON de compra contiene únicamente las cuatro claves documentadas");
        Check((int)body["documentos"] == 50 && (decimal)body["montoTotal"] == 23 && !(bool)body["esIlimitado"] && !(bool)body["esPermanente"],
            "Constructor de compra conserva documentos, monto y características seleccionadas");
        var invalid = Paquete(); invalid.CorrespondenciaPlanConfirmada = false;
        Rejected(() => EfactDocumentosService.CrearPaquete(invalid), "No se compra un plan de correspondencia no confirmada");
        invalid = Paquete(); invalid.MontoTotal = 23.001m;
        Rejected(() => EfactDocumentosService.CrearPaquete(invalid), "No se redondea silenciosamente el precio CRM");
        var pending = EfactDocumentosService.InterpretarSolicitudRecarga(Response(201, CompraPendiente), 123);
        Check(pending.Estado == "PENDIENTE" && pending.PurchaseId == "uuid-de-compra" && pending.IdReporte == 456
            && !pending.Aprobada.HasValue && !pending.SaldoAplicado.HasValue, "Solicitud creada no acredita aprobación ni saldo aplicado");
        Check(EfactDocumentosService.InterpretarSolicitudRecarga(Response(201, CompraPendiente), 456).Estado == "RESULTADO_DESCONOCIDO",
            "No se conserva una compra cuya cuenta no coincide");
        const string approved = "{\"purchaseId\":\"abc123\",\"idUsuario\":123,\"estado\":\"Aprobado\",\"aprobada\":true,\"saldoAplicado\":false,\"documentos\":50,\"montoTotal\":23,\"saldoDocumentosActual\":5,\"factura\":{\"codFactura\":456,\"numeroFactura\":\"001-001-000000123\",\"autorizada\":false,\"estado\":\"PENDIENTE\"}}";
        var recarga = EfactDocumentosService.InterpretarRecarga(Response(200, approved), 123, "abc123");
        Check(recarga.ConsultaCorrecta && recarga.Aprobada == true && recarga.SaldoAplicado == false && recarga.FacturaAutorizada == false
            && recarga.SaldoDocumentosActual == 5 && recarga.Documentos == 50 && recarga.CodFactura == 456,
            "Aprobación, saldo aplicado y autorización de factura permanecen independientes");

        const string casoAprobadoFacturaPendiente = "{\"purchaseId\":\"35606e4968164098b265942b9233bc5e\",\"idUsuario\":167,\"estado\":\"Aprobado\",\"aprobada\":true,\"saldoAplicado\":true,\"documentos\":50,\"montoTotal\":23,\"fecha\":\"2026-10-16T07:18:18.6708814-07:00\",\"descripcion\":\"Transferencia aprobada: Recarga de 50 documentos E-FACT\",\"referencia\":\"BO-98\",\"codigoAutorizacion\":\"S/N\",\"saldoDocumentosActual\":66,\"factura\":{\"codFactura\":3462,\"numeroFactura\":\"000000056\",\"fechaFactura\":\"2026-10-16T07:26:48.128508-07:00\",\"autorizada\":false,\"estado\":\"N\"}}";
        var recargaReal1 = EfactDocumentosService.InterpretarRecarga(Response(200, casoAprobadoFacturaPendiente), 167, "35606e4968164098b265942b9233bc5e");
        Check(recargaReal1.ConsultaCorrecta && recargaReal1.Aprobada == true && recargaReal1.SaldoAplicado == true
            && recargaReal1.FacturaAutorizada == false && recargaReal1.SaldoDocumentosActual == 66 && recargaReal1.Documentos == 50
            && recargaReal1.MontoTotal == 23m && recargaReal1.CodFactura == 3462 && recargaReal1.Referencia == "BO-98",
            "Caso 35606e4968164098b265942b9233bc5e: aprobada, saldo aplicado true y factura aún no autorizada en SRI");

        const string casoAprobadoFacturaAutorizada = "{\"purchaseId\":\"e28c9a421b7e42c6a8ef88ec6c96bacf\",\"idUsuario\":167,\"estado\":\"Aprobado\",\"aprobada\":true,\"saldoAplicado\":true,\"documentos\":11,\"montoTotal\":5,\"fecha\":\"2026-10-14T10:31:22.8832193-07:00\",\"descripcion\":\"Transferencia aprobada: Recarga de 11 documentos\",\"referencia\":\"BO-95\",\"codigoAutorizacion\":\"1234\",\"saldoDocumentosActual\":66,\"factura\":{\"codFactura\":3455,\"numeroFactura\":\"000000053\",\"fechaFactura\":\"2026-10-14T10:32:09.0017643-07:00\",\"autorizada\":true,\"estado\":\"AUTORIZADO\"}}";
        var recargaReal2 = EfactDocumentosService.InterpretarRecarga(Response(200, casoAprobadoFacturaAutorizada), 167, "e28c9a421b7e42c6a8ef88ec6c96bacf");
        Check(recargaReal2.ConsultaCorrecta && recargaReal2.Aprobada == true && recargaReal2.SaldoAplicado == true
            && recargaReal2.FacturaAutorizada == true && recargaReal2.SaldoDocumentosActual == 66 && recargaReal2.Documentos == 11
            && recargaReal2.MontoTotal == 5m && recargaReal2.CodFactura == 3455 && recargaReal2.Referencia == "BO-95",
            "Caso e28c9a421b7e42c6a8ef88ec6c96bacf: aprobada, saldo aplicado true y factura autorizada");

        const string casoPendiente = "{\"purchaseId\":\"35606e4968164098b265942b9233bc5e\",\"idUsuario\":167,\"estado\":\"Pendiente\",\"aprobada\":false,\"saldoAplicado\":false,\"documentos\":50,\"montoTotal\":23,\"saldoDocumentosActual\":16,\"factura\":null}";
        var recargaPendiente = EfactDocumentosService.InterpretarRecarga(Response(200, casoPendiente), 167, "35606e4968164098b265942b9233bc5e");
        Check(recargaPendiente.ConsultaCorrecta && recargaPendiente.Aprobada == false && recargaPendiente.SaldoAplicado == false
            && recargaPendiente.SaldoDocumentosActual == 16 && !recargaPendiente.FacturaAutorizada.HasValue,
            "Caso pendiente: aprobada false y saldoAplicado false permanecen no aplicados");

        Check(!EfactDocumentosService.InterpretarRecarga(Response(200, approved), 123, "OTRA-COMPRA").ConsultaCorrecta,
            "No se mezcla el estado de otra recarga");
        Check(!recarga.IdReporte.HasValue, "Una consulta sin idReporte no inventa el identificador del reporte");
        var conReporte = JObject.Parse(approved); conReporte["idReporte"] = 456;
        recarga = EfactDocumentosService.InterpretarRecarga(Response(200, conReporte.ToString()), 123, "abc123");
        Check(recarga.ConsultaCorrecta && recarga.IdReporte == 456, "El seguimiento conserva idReporte cuando Efact lo devuelve");
        foreach (JToken reporteInvalido in new JToken[] { new JValue(0), new JValue(-1), new JValue("456"), JValue.CreateNull() })
        {
            conReporte["idReporte"] = reporteInvalido;
            var reporteResultado = EfactDocumentosService.InterpretarRecarga(Response(200, conReporte.ToString()), 123, "abc123");
            Check(!reporteResultado.IdReporte.HasValue && reporteResultado.ConsultaCorrecta == (reporteInvalido.Type == JTokenType.Null),
                "Un idReporte inválido impide aceptar la consulta; null permanece opcional");
        }
        var identificadorConControl = JObject.Parse(approved); identificadorConControl["purchaseId"] = "abc123\n";
        Check(!EfactDocumentosService.InterpretarRecarga(Response(200, identificadorConControl.ToString()), 123, "abc123\n").ConsultaCorrecta,
            "Un salto de línea final no forma parte de un purchaseId válido");
        var incomplete = JObject.Parse(approved); incomplete.Remove("aprobada"); incomplete.Remove("saldoAplicado");
        recarga = EfactDocumentosService.InterpretarRecarga(Response(200, incomplete.ToString()), 123, "abc123");
        Check(recarga.ConsultaCorrecta && !recarga.Aprobada.HasValue && !recarga.SaldoAplicado.HasValue,
            "Propiedades de aprobación ausentes se conservan desconocidas");
        incomplete["imagenBase64"] = "<script>no-imagen</script>";
        recarga = EfactDocumentosService.InterpretarRecarga(Response(200, incomplete.ToString()), 123, "abc123");
        Check(!recarga.EvidenciaDisponible && !string.IsNullOrWhiteSpace(recarga.MensajeEvidencia), "Evidencia inválida no se muestra como imagen");

        var repository = new Repositorio();
        var transport = new Transporte { Responder = (method, route, request) => Task.FromResult(Response(201, CompraPendiente)) };
        var service = new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository));
        var operation = Operacion(EfactDocumentosService.TipoRecarga);
        Check(!service.ConsultarRecargaAsync(123, "abc123\n").GetAwaiter().GetResult().ConsultaCorrecta && transport.Gets == 0,
            "Un identificador de recarga con controles no se envía al transporte");
        Check(service.SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().PurchaseId == "uuid-de-compra"
            && repository.Reservas == 1 && repository.Finalizaciones == 1 && transport.Posts == 1,
            "Compra simulada reserva durablemente antes del POST y conserva su identificador");
        var reopened = new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository));
        Check(reopened.SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().PurchaseId == "uuid-de-compra" && transport.Posts == 1,
            "Reabrir y pulsar otra vez reutiliza la compra persistida sin POST duplicado");
        var changed = Paquete(); changed.Documentos = 100;
        Check(reopened.SolicitarRecargaAsync(operation, changed).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Posts == 1,
            "No se cambia el contenido de una compra ya reservada");
        transport.Escrituras = false;
        var disabledRepository = new Repositorio();
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(disabledRepository))
            .SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().Estado == "RECHAZADA"
            && disabledRepository.Reservas == 0 && transport.Posts == 1, "Compra desactivada no reserva ni llama al transporte");
    }
    private static void ComprobarFacturas()
    {
        var invoice = Factura();
        JObject body = EfactDocumentosService.CrearFactura(123, "factura-api-000001", invoice);
        Check(body.Properties().Select(value => value.Name).OrderBy(value => value).SequenceEqual(
            new[] { "cliente", "detalles", "formaPago", "idUsuario", "requestId" }), "La factura usa únicamente las claves del contrato proporcionado");
        Check((string)body["requestId"] == "factura-api-000001" && (string)body["formaPago"] == "efectivo"
            && (decimal)body["detalles"][0]["precioUnitario"] == 100, "RequestId, forma de pago y precio se conservan sin transformaciones inventadas");
        invoice = Factura(); invoice.FormaPago = "01";
        JObject body01 = EfactDocumentosService.CrearFactura(123, "factura-api-01", invoice);
        Check((string)body01["formaPago"] == "01", "El código '01' se conserva como cadena sin alteraciones");
        invoice.FormaPago = "tarjeta"; Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "No se inventa el valor de tarjeta de crédito");
        invoice = Factura(); invoice.Cliente.Identificacion = "1712";
        Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "Tipo de identificación exige el formato local correspondiente");
        invoice = Factura(); invoice.Detalles[0].Descuento = 5;
        Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "Descuento de semántica no confirmada bloquea la emisión");
        invoice = Factura(); invoice.ImportesCrm.Total = 200;
        Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "Diferencias con los importes CRM no se corrigen silenciosamente");
        Check(invoice.ImportesCrm.Total == 200 && invoice.Detalles[0].PrecioUnitario == 100, "La validación no modifica importes ni precios originales");
        invoice = Factura(); invoice.Detalles[0].Cantidad = 0;
        Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "Cantidad cero no genera un detalle ficticio");
        invoice = Factura(); invoice.Detalles[0].PrecioUnitario = 1.001m;
        Rejected(() => EfactDocumentosService.CrearFactura(123, "request-1", invoice), "No se elige una regla de redondeo externa desconocida");
        invoice = Factura(); invoice.Detalles.Add(new EfactFacturaDetalle { Descripcion = "Detalle base cero", Cantidad = 2, PrecioUnitario = 10, Iva = 0 });
        invoice.ImportesCrm.Base0 = 20; invoice.ImportesCrm.Total = 135;
        body = EfactDocumentosService.CrearFactura(123, "request-mixta", invoice);
        Check(((JArray)body["detalles"]).Count == 2 && (decimal)body["detalles"][1]["iva"] == 0
            && invoice.ImportesCrm.Total == 135, "Bases mixtas utilizan líneas reales y conservan los importes CRM");
        var authorized = EfactDocumentosService.InterpretarEmision(Response(200, FacturaAutorizada));
        Check(authorized.Estado == "CONFIRMADA" && authorized.EstadoSRI == "AUTORIZADO" && authorized.FacturaAutorizada == true
            && authorized.CodFactura == 9876 && authorized.ClienteExternoId == 456, "Emisión autorizada conserva IDs y el estado SRI por separado");
        var saved = EfactDocumentosService.InterpretarEmision(Response(200, FacturaAutorizada.Replace("AUTORIZADO", "EN_PROCESO")));
        Check(saved.Estado == "PENDIENTE" && !saved.FacturaAutorizada.HasValue && saved.CodFactura == 9876,
            "Factura guardada con estado no autorizado no se marca autorizada ni se vuelve a emitir");
        Check(EfactDocumentosService.InterpretarEmision(Response(200, "{\"mensaje\":\"guardada\"}")).Estado == "RESULTADO_DESCONOCIDO",
            "Un mensaje de guardado sin identificadores no confirma una factura");
        Check(EfactDocumentosService.InterpretarEmision(Response(422, "{\"mensaje\":\"datos inválidos\"}")).Estado == "RECHAZADA",
            "El rechazo HTTP se diferencia del timeout");
        Check(EfactDocumentosService.InterpretarEmision(Response(422, "{\"mensaje\":\"datos inválidos\"}")).Mensaje.Contains("datos inválidos"),
            "El mensaje externo permite diagnosticar el rechazo sin volcar el cuerpo completo");
        Check(!EfactDocumentosService.InterpretarEmision(Response(422, "{\"mensaje\":\"password secreto-simulado\"}")).Mensaje.Contains("secreto-simulado"),
            "Un mensaje externo que contiene credenciales no se conserva en auditoría");
        Check(EfactDocumentosService.InterpretarEmision(Response(200, FacturaAutorizada.Replace("{\"mensaje\"", "{\"success\":false,\"mensaje\""))).Estado == "RESULTADO_DESCONOCIDO",
            "Un rechazo funcional contradice una aparente autorización y no confirma la factura");
        Check(EfactDocumentosService.InterpretarEmision(Response(408, FacturaAutorizada)).Estado == "RESULTADO_DESCONOCIDO",
            "Timeout no se convierte en autorización aunque tenga un cuerpo aparente");
        var numeroConControl = JObject.Parse(FacturaAutorizada); numeroConControl["numeroComprobante"] = "001-001-000000123\n";
        Check(EfactDocumentosService.InterpretarEmision(Response(200, numeroConControl.ToString())).Estado == "RESULTADO_DESCONOCIDO",
            "Un comprobante con salto de línea final no confirma una emisión");

        var repository = new Repositorio();
        var transport = new Transporte { Responder = (method, route, request) => Task.FromResult(Response(200, method == HttpMethod.Get ? Saldo5 : FacturaAutorizada)) };
        var service = new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository));
        var operation = Operacion(EfactDocumentosService.TipoEmision);
        Check(service.EmitirFacturaAsync(operation, Factura()).GetAwaiter().GetResult().Estado == "CONFIRMADA"
            && transport.Gets == 1 && transport.Posts == 1 && repository.Reservas == 1 && repository.Finalizaciones == 1,
            "La emisión simulada consulta saldo y reserva antes del POST");
        Check((string)transport.UltimoCuerpo["requestId"] == operation.RequestId, "El POST conserva el requestId durable de la operación lógica");
        var duplicateInvoice = Operacion(EfactDocumentosService.TipoEmision); duplicateInvoice.ClaveOperacion = "OTRA-CLAVE"; duplicateInvoice.RequestId = "otra-referencia";
        Check(service.EmitirFacturaAsync(duplicateInvoice, Factura()).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Posts == 1,
            "Cambiar la clave y referencia no permite emitir dos veces la misma factura local");
        transport.Responder = (method, route, request) => Task.FromResult(Response(200, Saldo5.Replace(":5,", ":0,")));
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository))
            .EmitirFacturaAsync(operation, Factura()).GetAwaiter().GetResult().Estado == "CONFIRMADA" && transport.Gets == 1 && transport.Posts == 1,
            "La factura anterior se recupera antes de consultar el saldo ahora insuficiente");
        var emptyRepository = new Repositorio();
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(emptyRepository))
            .EmitirFacturaAsync(operation, Factura()).GetAwaiter().GetResult().Estado == "RECHAZADA"
            && emptyRepository.Reservas == 0 && transport.Posts == 1, "Saldo insuficiente no reserva ni emite");
        var missingConsumption = Factura(); missingConsumption.DocumentosNecesariosConfirmados = null;
        int previousGets = transport.Gets;
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(new Repositorio()))
            .EmitirFacturaAsync(operation, missingConsumption).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Gets == previousGets,
            "No se inventa el consumo documental por factura");
        transport.Escrituras = false;
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(new Repositorio()))
            .EmitirFacturaAsync(operation, Factura()).GetAwaiter().GetResult().Estado == "RECHAZADA" && transport.Gets == previousGets && transport.Posts == 1,
            "Emisión desactivada no consulta saldo ni reserva ni envía POST");
        var unknownBalance = new Transporte { Responder = (method, route, request) => Task.FromResult(Response(503, "{}")) };
        var unknownBalanceRepository = new Repositorio();
        Check(new EfactDocumentosService(unknownBalance, new EfactOperacionCoordinador(unknownBalanceRepository))
            .EmitirFacturaAsync(operation, Factura()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && unknownBalanceRepository.Reservas == 0 && unknownBalance.Posts == 0, "Fallo al consultar saldo no reserva ni emite");
        var delayedBalance = new TaskCompletionSource<EfactApiRespuesta>();
        var changingTransport = new Transporte { Responder = (method, route, request) => delayedBalance.Task };
        var changingRepository = new Repositorio();
        var changingInvoice = Factura(); changingInvoice.DocumentosNecesariosConfirmados = 6;
        Task<EfactOperacionResultado> changing = new EfactDocumentosService(changingTransport, new EfactOperacionCoordinador(changingRepository))
            .EmitirFacturaAsync(operation, changingInvoice);
        changingInvoice.DocumentosNecesariosConfirmados = null;
        delayedBalance.SetResult(Response(200, Saldo5));
        Check(changing.GetAwaiter().GetResult().Estado == "RECHAZADA" && changingRepository.Reservas == 0 && changingTransport.Posts == 0,
            "La cantidad documental revisada no cambia durante la consulta asíncrona del saldo");
    }
    private static void ComprobarIncertidumbreYConcurrencia()
    {
        var repository = new Repositorio();
        var transport = new Transporte { Responder = (method, route, request) => Task.FromResult(new EfactApiRespuesta()) };
        var operation = Operacion(EfactDocumentosService.TipoRecarga);
        var service = new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository));
        Check(service.SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && repository.Finalizaciones == 1, "El timeout conserva un resultado desconocido durable");
        Check(new EfactDocumentosService(transport, new EfactOperacionCoordinador(repository))
            .SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO" && transport.Posts == 1,
            "Resultado desconocido no se reenvía al perder la instancia o Session");
        var failed = new Repositorio { FallarFinalizacion = true };
        var successfulTransport = new Transporte { Responder = (method, route, request) => Task.FromResult(Response(201, CompraPendiente)) };
        service = new EfactDocumentosService(successfulTransport, new EfactOperacionCoordinador(failed));
        Check(service.SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && service.SolicitarRecargaAsync(operation, Paquete()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO" && successfulTransport.Posts == 1,
            "Una respuesta no conservada deja la reserva bloqueada sin duplicar compras");
        var raceRepository = new Repositorio();
        var pending = new TaskCompletionSource<EfactApiRespuesta>();
        var raceTransport = new Transporte { Responder = (method, route, request) => pending.Task };
        var left = new EfactDocumentosService(raceTransport, new EfactOperacionCoordinador(raceRepository));
        var right = new EfactDocumentosService(raceTransport, new EfactOperacionCoordinador(raceRepository));
        Task<EfactOperacionResultado> one = left.SolicitarRecargaAsync(operation, Paquete());
        Task<EfactOperacionResultado> two = right.SolicitarRecargaAsync(operation, Paquete());
        Check(raceTransport.Posts == 1 && raceRepository.Reservas == 1 && !one.IsCompleted && two.IsCompleted,
            "Dos compras solapadas obtienen una única reserva y un único POST");
        pending.SetResult(Response(201, CompraPendiente));
        Check(one.GetAwaiter().GetResult().Estado == "PENDIENTE" && two.GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && raceRepository.Finalizaciones == 1, "Solo el ganador conserva la respuesta de compra");
        var invoiceRepository = new Repositorio();
        var invoiceTransport = new Transporte { Responder = (method, route, request) => Task.FromResult(method == HttpMethod.Get
            ? Response(200, Saldo5) : new EfactApiRespuesta()) };
        var invoiceOperation = Operacion(EfactDocumentosService.TipoEmision);
        Check(new EfactDocumentosService(invoiceTransport, new EfactOperacionCoordinador(invoiceRepository))
            .EmitirFacturaAsync(invoiceOperation, Factura()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && invoiceTransport.Posts == 1 && invoiceRepository.Finalizaciones == 1, "Timeout de emisión conserva reserva, requestId y resultado incierto");
        Check(new EfactDocumentosService(invoiceTransport, new EfactOperacionCoordinador(invoiceRepository))
            .EmitirFacturaAsync(invoiceOperation, Factura()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && invoiceTransport.Posts == 1 && invoiceTransport.Gets == 1, "Reabrir una factura incierta no vuelve a consultar saldo ni emite de nuevo");
        var concurrentInvoiceRepository = new Repositorio();
        var pendingInvoice = new TaskCompletionSource<EfactApiRespuesta>();
        var concurrentInvoiceTransport = new Transporte { Responder = (method, route, request) => method == HttpMethod.Get
            ? Task.FromResult(Response(200, Saldo5)) : pendingInvoice.Task };
        Task<EfactOperacionResultado> invoiceOne = new EfactDocumentosService(concurrentInvoiceTransport, new EfactOperacionCoordinador(concurrentInvoiceRepository))
            .EmitirFacturaAsync(invoiceOperation, Factura());
        Task<EfactOperacionResultado> invoiceTwo = new EfactDocumentosService(concurrentInvoiceTransport, new EfactOperacionCoordinador(concurrentInvoiceRepository))
            .EmitirFacturaAsync(invoiceOperation, Factura());
        Check(concurrentInvoiceTransport.Posts == 1 && concurrentInvoiceRepository.Reservas == 1 && !invoiceOne.IsCompleted && invoiceTwo.IsCompleted,
            "Dos emisiones solapadas no duplican la factura");
        pendingInvoice.SetResult(Response(200, FacturaAutorizada));
        Check(invoiceOne.GetAwaiter().GetResult().Estado == "CONFIRMADA" && invoiceTwo.GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO"
            && concurrentInvoiceRepository.Finalizaciones == 1, "La emisión ganadora conserva la autorización sin eliminar la protección concurrente");
    }
    private static void ComprobarEstadoFactura()
    {
        var respAut = Response(200, "{\"codfactura\":5555,\"estado\":\"AUTORIZADO\",\"autorizada\":true,\"estadoSri\":\"AUTORIZADO\",\"mensaje\":\"Factura autorizada exitosamente\",\"numeroAutorizacion\":\"1234567890123456789012345678901234567890123456789\",\"fechaAutorizacion\":\"2026-10-21 15:00:00\"}");
        var estadoAut = EfactDocumentosService.InterpretarEstadoFactura(respAut, 5555);
        Check(estadoAut.CodFactura == 5555 && estadoAut.Autorizada == true && estadoAut.EstadoSri == "AUTORIZADO"
            && estadoAut.NumeroAutorizacion == "1234567890123456789012345678901234567890123456789", "Interpretar estado autorizada correcto");

        var respRech = Response(200, "{\"codfactura\":5555,\"estado\":\"RECHAZADO\",\"autorizada\":false,\"estadoSri\":\"RECHAZADO\",\"mensaje\":\"Error en comprobante\"}");
        var estadoRech = EfactDocumentosService.InterpretarEstadoFactura(respRech, 5555);
        Check(estadoRech.CodFactura == 5555 && estadoRech.Autorizada == false && estadoRech.EstadoSri == "RECHAZADO"
            && estadoRech.Mensaje == "Error en comprobante", "Interpretar estado rechazada correcto");

        var respErr = new EfactApiRespuesta { ResultadoDesconocido = true, MensajeSeguro = "Fallo de conexión" };
        var estadoErr = EfactDocumentosService.InterpretarEstadoFactura(respErr, 5555);
        Check(estadoErr.CodFactura == 5555 && estadoErr.Estado == "ERROR_CONEXION" && !estadoErr.Autorizada.HasValue,
            "Error de conexión preserva codFactura y no marca autorizada");

        var transport = new Transporte { Responder = (m, r, b) => Task.FromResult(respAut) };
        var service = new EfactDocumentosService(transport);
        var resConsult = service.ConsultarEstadoFacturaAsync(5555).GetAwaiter().GetResult();
        Check(resConsult.CodFactura == 5555 && transport.UltimaRuta == "/api/Facturas/estado/5555",
            "ConsultarEstadoFacturaAsync invoca GET /api/Facturas/estado/{codfactura}");
    }
    public static int Run()
    {
        checks = 0;
        ComprobarSaldo(); ComprobarRecargas(); ComprobarFacturas(); ComprobarIncertidumbreYConcurrencia(); ComprobarEstadoFactura();
        return checks;
    }
}
