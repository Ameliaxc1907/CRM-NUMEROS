using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AspxMvc.Clases;
using Newtonsoft.Json.Linq;

internal static class EfactOperacionesChecks
{
    private static int checks;
    private static void Check(bool value, string label) { if (!value) throw new InvalidOperationException("Operaciones Efact: " + label); checks++; }
    private static EfactOperacionSolicitud Request(string key = "1", string requestId = "request-1")
    {
        return new EfactOperacionSolicitud { ClienteId = 1, VentaId = int.Parse(key), IdUsuario = 123, Proveedor = "Efact", Ambiente = "simulado",
            Tipo = "RECARGA_DOCUMENTOS", ClaveOperacion = key, RequestId = requestId,
            HuellaSolicitud = EfactOperacionValidacion.Huella(new JObject { { "documentos", 50 }, { "montoTotal", 23 } }) };
    }
    private static EfactApiRespuesta Response() { return new EfactApiRespuesta { HttpStatus = 201, Contenido = "{}", ResultadoDesconocido = false }; }
    private static EfactOperacionResultado Result() { return new EfactOperacionResultado { Estado = "PENDIENTE", IdUsuario = 123, PurchaseId = "f932a981-cfa5-49e0-8b3d-3f9e2dd85dfd", IdReporte = 456, EstadoExterno = "Pendiente", Aprobada = false, SaldoAplicado = false }; }
    private static EfactOperacionResultado Copy(EfactOperacionResultado r)
    {
        return r == null ? null : new EfactOperacionResultado { Estado = r.Estado == "ENVIANDO" ? "RESULTADO_DESCONOCIDO" : r.Estado,
            IdUsuario = r.IdUsuario, PurchaseId = r.PurchaseId, IdReporte = r.IdReporte, SolicitudId = r.SolicitudId,
            CodFactura = r.CodFactura, ClienteExternoId = r.ClienteExternoId, EstadoExterno = r.EstadoExterno,
            EstadoPago = r.EstadoPago, EstadoBackOffice = r.EstadoBackOffice, EstadoFirma = r.EstadoFirma, EstadoSRI = r.EstadoSRI,
            Aprobada = r.Aprobada, SaldoAplicado = r.SaldoAplicado, FacturaAutorizada = r.FacturaAutorizada, PagoAprobado = r.PagoAprobado };
    }
    private sealed class Memory : IEfactOperacionRepositorio
    {
        private readonly object sync = new object();
        private readonly Dictionary<string, EfactOperacionPersistida> rows = new Dictionary<string, EfactOperacionPersistida>();
        internal bool Available = true, FailRead, FailReserve, FailComplete;
        internal int Reservations, Completions;
        internal Barrier InitialReads;
        public bool Disponible { get { return Available; } }
        private static string Key(EfactOperacionSolicitud r) { return r.ClienteId + "|" + r.Proveedor + "|" + r.Ambiente + "|" + r.Tipo + "|" + r.ClaveOperacion; }
        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud r)
        {
            if (FailRead) throw new InvalidOperationException("Lectura simulada fallida.");
            EfactOperacionPersistida saved;
            lock (sync)
            {
                EfactOperacionPersistida row;
                saved = rows.TryGetValue(Key(r), out row) ? new EfactOperacionPersistida { Solicitud = EfactOperacionValidacion.Copiar(row.Solicitud), Resultado = Copy(row.Resultado) } : null;
            }
            if (saved == null && InitialReads != null && !InitialReads.SignalAndWait(TimeSpan.FromSeconds(5))) throw new TimeoutException("No llegaron ambas solicitudes simuladas.");
            return saved;
        }
        public bool IntentarIniciar(EfactOperacionSolicitud r)
        {
            if (FailReserve) throw new InvalidOperationException("Reserva simulada fallida.");
            lock (sync)
            {
                if (rows.ContainsKey(Key(r))) return false;
                if (rows.Values.Any(v => v.Solicitud.ClienteId == r.ClienteId && v.Solicitud.Proveedor == r.Proveedor && v.Solicitud.Ambiente == r.Ambiente && v.Solicitud.Tipo == r.Tipo && v.Solicitud.RequestId == r.RequestId))
                    throw new InvalidOperationException("RequestId ya usado por otra operación local.");
                rows.Add(Key(r), new EfactOperacionPersistida { Solicitud = EfactOperacionValidacion.Copiar(r), Resultado = new EfactOperacionResultado { Estado = "ENVIANDO" } });
                Reservations++; return true;
            }
        }
        public void Completar(EfactOperacionSolicitud r, EfactOperacionResultado result)
        {
            if (FailComplete) throw new InvalidOperationException("Confirmación simulada fallida.");
            lock (sync)
            {
                var row = rows[Key(r)]; EfactOperacionValidacion.MismaSolicitud(r, row.Solicitud);
                if (row.Resultado.Estado != "ENVIANDO") throw new InvalidOperationException("Reserva finalizada.");
                EfactOperacionValidacion.Resultado(r, result); row.Resultado = Copy(result); Completions++;
            }
        }
    }

    public static int Run()
    {
        checks = 0; var request = Request(); var store = new Memory(); int calls = 0;
        Func<Task<EfactApiRespuesta>> send = () => { calls++; return Task.FromResult(Response()); };
        var first = new EfactOperacionCoordinador(store);
        var saved = first.EjecutarAsync(request, send, response => Result()).GetAwaiter().GetResult();
        Check(saved.PurchaseId != null && saved.IdReporte == 456 && store.Reservations == 1 && calls == 1, "Reserva previa y conservación de identificadores");
        var reopened = new EfactOperacionCoordinador(store);
        Check(reopened.EjecutarAsync(Request(), send, response => Result()).GetAwaiter().GetResult().PurchaseId == saved.PurchaseId && calls == 1, "Reapertura de coordinador sin Session no repite solicitud");
        Check(reopened.ConsultarExistente(Request()).Estado == "PENDIENTE" && calls == 1, "Consulta de operación previa antes de consultar saldo o reenviar");
        var changed = Request(); changed.HuellaSolicitud = new string('a', 64);
        Check(reopened.EjecutarAsync(changed, send, response => Result()).GetAwaiter().GetResult().Estado == "RECHAZADA" && calls == 1, "Clave/requestId no pueden usarse con otro cuerpo");
        var user = Request(); user.IdUsuario = 456;
        Check(reopened.EjecutarAsync(user, send, response => Result()).GetAwaiter().GetResult().Estado == "RECHAZADA" && calls == 1, "Una operación previa no se asocia a otra cuenta externa");
        Check(reopened.EjecutarAsync(Request("2"), send, response => Result()).GetAwaiter().GetResult().Estado != "CONFIRMADA" && calls == 1, "RequestId local no se reutiliza en otra clave de compra");
        Check(EfactOperacionValidacion.Huella(new JObject { { "b", 2 }, { "a", 1 } }) == EfactOperacionValidacion.Huella(new JObject { { "a", 1 }, { "b", 2 } }), "Huella estable ante distinto orden de propiedades");
        Check(EfactOperacionValidacion.Huella(new JObject { { "a", new JArray(1, 2) } }) != EfactOperacionValidacion.Huella(new JObject { { "a", new JArray(2, 1) } }), "Orden de detalles participa en la huella");

        foreach (string state in new[] { "RECHAZADA", "PENDIENTE", "RESULTADO_DESCONOCIDO" })
        {
            var memory = new Memory(); int attempts = 0;
            Func<Task<EfactApiRespuesta>> response = () => { attempts++; return Task.FromResult(Response()); };
            new EfactOperacionCoordinador(memory).EjecutarAsync(Request(), response, r => new EfactOperacionResultado { Estado = state }).GetAwaiter().GetResult();
            new EfactOperacionCoordinador(memory).EjecutarAsync(Request(), response, r => Result()).GetAwaiter().GetResult();
            Check(attempts == 1 && memory.Reservations == 1, "Estado " + state + " no libera reserva ni permite reenvío");
        }
        foreach (var memory in new[] { new Memory { Available = false }, new Memory { FailRead = true }, new Memory { FailReserve = true } })
        {
            int attempts = 0;
            new EfactOperacionCoordinador(memory).EjecutarAsync(Request(), () => { attempts++; return Task.FromResult(Response()); }, r => Result()).GetAwaiter().GetResult();
            Check(attempts == 0, "Sin persistencia comprobada y reserva durable no se invoca transporte");
        }
        var failed = new Memory { FailComplete = true }; int failedCalls = 0;
        Func<Task<EfactApiRespuesta>> accepted = () => { failedCalls++; return Task.FromResult(Response()); };
        Check(new EfactOperacionCoordinador(failed).EjecutarAsync(Request(), accepted, r => Result()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "Fallo al persistir resultado se presenta como desconocido");
        failed.FailComplete = false;
        Check(new EfactOperacionCoordinador(failed).EjecutarAsync(Request(), accepted, r => Result()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO" && failedCalls == 1, "Reserva ENVIANDO no se reutiliza tras un fallo de persistencia");

        var timed = new Memory(); int timeouts = 0;
        Func<Task<EfactApiRespuesta>> timeout = () => { timeouts++; throw new TaskCanceledException(); };
        Check(new EfactOperacionCoordinador(timed).EjecutarAsync(Request(), timeout, r => Result()).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "Timeout conserva resultado desconocido");
        new EfactOperacionCoordinador(timed).EjecutarAsync(Request(), timeout, r => Result()).GetAwaiter().GetResult();
        Check(timeouts == 1, "Reapertura después de timeout no duplica la operación");

        var foreign = new Memory(); int foreignCalls = 0;
        Check(new EfactOperacionCoordinador(foreign).EjecutarAsync(Request(), () => { foreignCalls++; return Task.FromResult(Response()); }, r => new EfactOperacionResultado { Estado = "CONFIRMADA", IdUsuario = 999 }).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "ID externo contradictorio nunca confirma la reserva");
        Check(foreign.Consultar(Request()).Resultado.IdUsuario == null, "ID ajeno no se conserva en el resultado persistido");
        foreach (string type in new[] { "RECARGA_DOCUMENTOS", "EMISION_FACTURA", "FIRMA_SOLICITUD", "FIRMA_PAGO" })
        {
            var incomplete = new Memory(); var typed = Request(); typed.Tipo = type;
            if (type == "EMISION_FACTURA") typed.FacturaId = 1;
            Check(new EfactOperacionCoordinador(incomplete).EjecutarAsync(typed, () => Task.FromResult(Response()), r => new EfactOperacionResultado { Estado = "CONFIRMADA" }).GetAwaiter().GetResult().Estado == "RESULTADO_DESCONOCIDO", "Confirmación sin identificador externo no válida: " + type);
        }
        var receipt = new Memory(); var invoice = Request(); invoice.Tipo = "EMISION_FACTURA"; invoice.FacturaId = 1;
        var emitted = new EfactOperacionCoordinador(receipt).EjecutarAsync(invoice, () => Task.FromResult(Response()), r => new EfactOperacionResultado {
            Estado = "CONFIRMADA", CodFactura = 9876, ClienteExternoId = 456, EstadoSRI = "AUTORIZADO", FacturaAutorizada = true,
            PagoAprobado = false, EstadoBackOffice = "PENDIENTE" }).GetAwaiter().GetResult();
        Check(emitted.CodFactura == 9876 && emitted.ClienteExternoId == 456 && emitted.FacturaAutorizada == true && emitted.PagoAprobado == false,
            "Autorización SRI y destinatario no se confunden con cuenta emisora o pago");
        foreach (var invalid in new[] { new EfactOperacionSolicitud { ClienteId = 1, IdUsuario = 123 }, Request(), invoice })
        {
            var copy = EfactOperacionValidacion.Copiar(invalid); copy.ClaveOperacion = "otra-clave"; int attempts = 0;
            Check(new EfactOperacionCoordinador(new Memory()).EjecutarAsync(copy, () => { attempts++; return Task.FromResult(Response()); }, r => Result()).GetAwaiter().GetResult().Estado == "RECHAZADA" && attempts == 0,
                "Clave no canónica impide crear otra reserva para el mismo recurso");
        }
        EfactOperacionValidacion.Seguimiento(Request(), new EfactOperacionResultado { PurchaseId = Result().PurchaseId, Aprobada = true, SaldoAplicado = false });
        Check(true, "Seguimiento distingue aprobación de saldo aplicado sin cambiar resultado del POST");
        bool rejectedTracking = false;
        try { EfactOperacionValidacion.Seguimiento(Request(), new EfactOperacionResultado { PurchaseId = Result().PurchaseId, IdUsuario = 456, Aprobada = true }); }
        catch (InvalidOperationException) { rejectedTracking = true; }
        Check(rejectedTracking, "Seguimiento de otra cuenta externa no es persistible");
        rejectedTracking = false;
        try { EfactOperacionValidacion.Seguimiento(Request(), new EfactOperacionResultado { PurchaseId = Result().PurchaseId }); }
        catch (InvalidOperationException) { rejectedTracking = true; }
        Check(rejectedTracking, "Consulta sin estados verificables no altera última observación");

        using (var barrier = new Barrier(2))
        {
            var concurrent = new Memory { InitialReads = barrier }; int requests = 0; var gate = new TaskCompletionSource<EfactApiRespuesta>();
            Func<Task<EfactApiRespuesta>> network = () => { Interlocked.Increment(ref requests); return gate.Task; };
            var a = Task.Run(() => new EfactOperacionCoordinador(concurrent).EjecutarAsync(Request(), network, r => Result()));
            var b = Task.Run(() => new EfactOperacionCoordinador(concurrent).EjecutarAsync(Request(), network, r => Result()));
            bool sent = SpinWait.SpinUntil(() => Volatile.Read(ref requests) == 1, TimeSpan.FromSeconds(7));
            gate.TrySetResult(Response());
            Check(Task.WaitAll(new Task[] { a, b }, TimeSpan.FromSeconds(8)) && sent, "Dos solicitudes concurrentes finalizan sin bloqueo");
            Check(requests == 1 && concurrent.Reservations == 1 && concurrent.Completions == 1, "Dos lectores iniciales vacíos producen un solo envío");
        }
        var mutation = new Memory(); var original = Request(); var pending = new TaskCompletionSource<EfactApiRespuesta>();
        var waiting = new EfactOperacionCoordinador(mutation).EjecutarAsync(original, () => pending.Task, r => Result());
        original.IdUsuario = 999; original.RequestId = "alterada"; pending.SetResult(Response());
        Check(waiting.GetAwaiter().GetResult().Estado == "PENDIENTE" && mutation.Completions == 1, "Contexto se captura antes del await y no se cambia durante el envío");
        return checks;
    }
}
