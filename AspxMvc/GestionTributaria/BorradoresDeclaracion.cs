using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using AspxMvc.Datos;

namespace AspxMvc.GestionTributaria
{
    internal static class BorradoresDeclaracion
    {
        internal const string EstadoEnRevision = "EN_REVISION";
        internal const string EstadoEnCorreccion = "EN_CORRECCION";
        internal const string EstadoAplazada = "APLAZADA";
        internal const string EstadoAutorizada = "AUTORIZADA";
        internal const int LimitePdf = 8 * 1024 * 1024;

        internal sealed class Documento
        {
            public int Id { get; set; }
            public int Periodo { get; set; }
            public int Version { get; set; }
            public int AutorId { get; set; }
            public Respuesta[] Respuestas { get; set; }
        }

        internal sealed class Respuesta
        {
            public int Id { get; set; }
            public int BorradorId { get; set; }
            public string Estado { get; set; }
            public string Motivo { get; set; }
            public DateTime? FechaPrevista { get; set; }
            public string Autor { get; set; }
            public DateTime FechaUtc { get; set; }
        }

        internal sealed class Periodo
        {
            public int Codigo { get; set; }
            public bool Registrado { get; set; }
            public Documento[] Documentos { get; set; }
            public Documento Vigente { get { return Documentos.FirstOrDefault(); } }
            public Respuesta UltimaRespuesta { get { return Vigente?.Respuestas.FirstOrDefault(); } }
            public string Estado
            {
                get
                {
                    return Vigente == null ? VentasFlujoService.EstadoPendienteDeBorrador
                        : UltimaRespuesta?.Estado ?? EstadoEnRevision;
                }
            }
            public bool AdmiteEnvio
            {
                get { return Registrado && (Vigente == null || Estado == EstadoEnCorreccion); }
            }
            public bool AdmiteRespuesta
            {
                get { return Registrado && (Estado == EstadoEnRevision || Estado == EstadoAplazada); }
            }
        }

        internal sealed class Vista
        {
            public GTCLIENTESSERVICIOS Venta;
            public string Categoria;
            public string Estado;
            public int VendedorId;
            public bool PuedeEnviar;
            public bool PuedeConsultar;
            public bool PuedeResponder;
            public Periodo[] Periodos;
        }

        internal static Vista Consultar(int ventaId, int usuarioId, bool desdeAnalisis)
        {
            if (ventaId <= 0 || usuarioId <= 0)
                return null;

            using (var db = new DB_9AE444_facturacionAvEntities())
            {
                var caso = CargarCaso(db, ventaId, usuarioId, bloquear: false);
                if (caso == null || (desdeAnalisis ? !caso.PuedeEnviar : !caso.PuedeConsultar))
                    return null;

                caso.Periodos = CargarPeriodos(db, caso);
                return caso;
            }
        }

        internal static void Enviar(int ventaId, int usuarioId, int periodo, int documentoBase, string nombre, byte[] pdf)
        {
            if (pdf == null || pdf.Length > LimitePdf)
                throw new InvalidOperationException("Seleccione un PDF de hasta 8 MB.");
            DevolucionDocumentalService.ValidarArchivo(nombre, pdf);

            using (var db = new DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var caso = CargarCaso(db, ventaId, usuarioId, bloquear: true);
                if (caso == null || !caso.PuedeEnviar)
                    throw new InvalidOperationException("Esta venta no está disponible para enviar un borrador.");
                if (caso.VendedorId <= 0)
                    throw new InvalidOperationException("La venta debe tener un vendedor responsable con usuario activo.");

                var periodos = CargarPeriodos(db, caso);
                var actual = periodos.SingleOrDefault(p => p.Codigo == periodo);
                if (actual == null || !actual.AdmiteEnvio || (actual.Vigente?.Id ?? 0) != documentoBase)
                    throw new InvalidOperationException("El período o la versión cambió. Revise los borradores antes de enviar.");

                int version = (actual.Vigente?.Version ?? 0) + 1;
                ActualizarEstado(db, ventaId, periodos, actual, EstadoEnRevision);
                db.Database.ExecuteSqlCommand(@"INSERT dbo.VentaDeclaracionBorrador
                    (VentaId, Periodo, Version, Contenido, AutorId)
                    VALUES (@venta, @periodo, @version, @pdf, @autor)",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@periodo", periodo),
                    new SqlParameter("@version", version),
                    new SqlParameter("@pdf", SqlDbType.VarBinary, -1) { Value = pdf },
                    new SqlParameter("@autor", usuarioId));

                NotificacionesAutomaticasService.RegistrarConFlujo(db, caso.Venta, usuarioId, new[] { caso.VendedorId },
                    NotificacionesAutomaticasService.BorradorDeclaracionEnviado,
                    "Análisis envió la versión " + version + " del borrador de " + NombrePeriodo(periodo) +
                    ". Revisar en Comercial → Ventas → Consulta.",
                    siempre: true);
                db.SaveChanges();
                tx.Commit();
            }
        }

        internal static void RegistrarRespuesta(int ventaId, int usuarioId, int documentoId, int respuestaAnterior,
            string estado, string motivo, DateTime? fechaPrevista)
        {
            if (estado != EstadoEnCorreccion && estado != EstadoAplazada && estado != EstadoAutorizada)
                throw new InvalidOperationException("Seleccione una respuesta válida.");
            motivo = (motivo ?? string.Empty).Trim();
            if (estado != EstadoAutorizada && motivo.Length == 0)
                throw new InvalidOperationException("Ingrese la observación o el motivo indicado por el cliente.");
            if (motivo.Length > 1000)
                throw new InvalidOperationException("Ingrese hasta 1000 caracteres.");
            if (estado != EstadoAplazada)
                fechaPrevista = null;

            using (var db = new DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var caso = CargarCaso(db, ventaId, usuarioId, bloquear: true);
                if (caso == null || !caso.PuedeResponder)
                    throw new InvalidOperationException("Solo el vendedor responsable puede registrar la respuesta de una venta activa en Análisis.");

                var periodos = CargarPeriodos(db, caso);
                var actual = periodos.SingleOrDefault(p => p.Vigente?.Id == documentoId);
                if (actual == null || !actual.AdmiteRespuesta || (actual.UltimaRespuesta?.Id ?? 0) != respuestaAnterior
                    || actual.Estado == estado)
                    throw new InvalidOperationException("La versión o la respuesta cambió. Revise el estado actual antes de continuar.");

                ActualizarEstado(db, ventaId, periodos, actual, estado);
                db.Database.ExecuteSqlCommand(@"INSERT dbo.VentaDeclaracionRespuesta
                    (BorradorId, Estado, Motivo, FechaPrevista, AutorId)
                    VALUES (@borrador, @estado, @motivo, @fecha, @autor)",
                    new SqlParameter("@borrador", documentoId), new SqlParameter("@estado", estado),
                    new SqlParameter("@motivo", SqlDbType.NVarChar, 1000) { Value = motivo.Length > 0 ? (object)motivo : DBNull.Value },
                    new SqlParameter("@fecha", SqlDbType.Date) { Value = (object)fechaPrevista?.Date ?? DBNull.Value },
                    new SqlParameter("@autor", usuarioId));

                if (estado != EstadoAplazada)
                {
                    int asignado = caso.Venta.asignacionUsuario.GetValueOrDefault();
                    int responsable = asignado > 0 ? asignado : actual.Vigente.AutorId;
                    var analistas = db.Usuario.Where(u => u.usu_estado == "A" &&
                        u.usu_secuencial == responsable && (u.tipoUsuario == 1 || u.tipoUsuario == 4
                            || (asignado > 0 && u.tipoUsuario == 10))).Select(u => u.usu_secuencial).ToList();
                    if (analistas.Count == 0)
                        analistas = db.Usuario.Where(u => u.usu_estado == "A" && u.tipoUsuario == 4)
                            .Select(u => u.usu_secuencial).ToList();
                    NotificacionesAutomaticasService.RegistrarConFlujo(db, caso.Venta, usuarioId, analistas,
                        NotificacionesAutomaticasService.BorradorDeclaracionRespondido,
                        (estado == EstadoEnCorreccion ? "El cliente solicitó cambios" : "El cliente autorizó la presentación")
                            + " para " + NombrePeriodo(actual.Codigo) + ". Consulte Borradores de declaración en Análisis.",
                        siempre: true);
                }
                db.SaveChanges();
                tx.Commit();
            }
        }

        private static Periodo[] CargarPeriodos(DB_9AE444_facturacionAvEntities db, Vista caso)
        {
            int ventaId = caso.Venta.sec;
            var documentos = db.Database.SqlQuery<Documento>(@"SELECT Id, Periodo, Version, AutorId FROM dbo.VentaDeclaracionBorrador
                WHERE VentaId = @venta ORDER BY Version DESC", new SqlParameter("@venta", ventaId)).ToList();
            var respuestas = db.Database.SqlQuery<Respuesta>(@"SELECT R.Id, R.BorradorId, R.Estado, R.Motivo,
                R.FechaPrevista, U.usu_nombre AS Autor, R.FechaUtc
                FROM dbo.VentaDeclaracionRespuesta R
                INNER JOIN dbo.VentaDeclaracionBorrador B ON B.Id = R.BorradorId
                LEFT JOIN dbo.Usuario U ON U.usu_secuencial = R.AutorId
                WHERE B.VentaId = @venta ORDER BY R.Id DESC", new SqlParameter("@venta", ventaId)).ToLookup(r => r.BorradorId);
            foreach (var documento in documentos)
                documento.Respuestas = respuestas[documento.Id].ToArray();
            var porPeriodo = documentos.ToLookup(d => d.Periodo);
            var registrados = new HashSet<int>(PeriodosVenta(caso.Venta, caso.Categoria));
            return registrados.Union(porPeriodo.Select(p => p.Key)).OrderBy(p => p)
                .Select(p => new Periodo { Codigo = p, Registrado = registrados.Contains(p), Documentos = porPeriodo[p].ToArray() }).ToArray();
        }

        private static void ActualizarEstado(DB_9AE444_facturacionAvEntities db, int ventaId, Periodo[] periodos,
            Periodo actualizado, string nuevoEstado)
        {
            var estados = periodos.Where(p => p.Registrado).Select(p => p == actualizado ? nuevoEstado : p.Estado).ToArray();
            string estado = new[] { EstadoEnCorreccion, EstadoEnRevision, VentasFlujoService.EstadoPendienteDeBorrador,
                EstadoAplazada, EstadoAutorizada }.First(estados.Contains);
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.GTCLIENTESSERVICIOS SET EstadoBorradorDeclaracion = @estado WHERE sec = @venta",
                new SqlParameter("@estado", estado), new SqlParameter("@venta", ventaId));
        }

        internal static byte[] Descargar(int ventaId, int documentoId, int usuarioId)
        {
            if (ventaId <= 0 || documentoId <= 0 || usuarioId <= 0)
                return null;

            using (var db = new DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.RepeatableRead))
            {
                var caso = CargarCaso(db, ventaId, usuarioId, bloquear: false);
                if (caso == null || !caso.PuedeConsultar)
                    return null;
                var pdf = db.Database.SqlQuery<byte[]>(@"SELECT Contenido FROM dbo.VentaDeclaracionBorrador
                    WHERE VentaId = @venta AND Id = @documento", new SqlParameter("@venta", ventaId),
                    new SqlParameter("@documento", documentoId)).SingleOrDefault();
                tx.Commit();
                return pdf;
            }
        }

        private static Vista CargarCaso(DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, bool bloquear)
        {
            var venta = bloquear
                ? db.GTCLIENTESSERVICIOS.SqlQuery(@"SELECT * FROM dbo.GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
                    WHERE sec = @venta", new SqlParameter("@venta", ventaId)).SingleOrDefault()
                : db.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == ventaId);
            if (venta == null || venta.estado == "ELIMINADO" || venta.estadoEliminado == "SI"
                || venta.estado == "COTIZACION" || venta.estado == VentasFlujoService.EstadoIncompleta)
                return null;

            string estado = db.Database.SqlQuery<string>(@"SELECT EstadoBorradorDeclaracion
                FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @venta AND ISNULL(EsVentaDevoluciones, 0) = 0",
                new SqlParameter("@venta", ventaId)).SingleOrDefault();
            if (string.IsNullOrEmpty(estado))
                return null;

            string servicio = db.GTSERVICIOS.Where(s => s.idServicio == venta.idServicio)
                .Select(s => s.descripcion).SingleOrDefault();
            string categoria = RenovacionesReglas.Categoria(servicio);
            if (categoria != "IVA" && categoria != "RENTA")
                return null;

            int perfil = db.Usuario.Where(u => u.usu_secuencial == usuarioId && u.usu_estado == "A")
                .Select(u => u.tipoUsuario).SingleOrDefault().GetValueOrDefault();
            if (perfil <= 0)
                return null;

            int referencia = venta.idVendedor1.GetValueOrDefault();
            int vendedorId = db.VENDEDOR.Where(v => v.sec == referencia || v.idUsuario == referencia)
                .OrderByDescending(v => v.idUsuario == referencia).ThenBy(v => v.sec)
                .Select(v => v.idUsuario).FirstOrDefault().GetValueOrDefault();
            if (vendedorId <= 0)
                vendedorId = referencia;
            if (!db.Usuario.Any(u => u.usu_secuencial == vendedorId && u.usu_estado == "A"))
                vendedorId = 0;

            bool esAnalisis = perfil == 1
                || (perfil == 4 && venta.asignacionUsuario.GetValueOrDefault() == 0)
                || ((perfil == 4 || perfil == 10) && venta.asignacionUsuario == usuarioId);
            bool enAnalisis = venta.estado == "PROCESADO" && (venta.estadoProceso == 2 || venta.estadoProceso == 6);
            return new Vista
            {
                Venta = venta,
                Categoria = categoria,
                Estado = estado,
                VendedorId = vendedorId,
                PuedeEnviar = esAnalisis && enAnalisis,
                PuedeResponder = enAnalisis && usuarioId == vendedorId,
                PuedeConsultar = esAnalisis || perfil == 7 || perfil == 13 || usuarioId == vendedorId
            };
        }

        private static IEnumerable<int> PeriodosVenta(GTCLIENTESSERVICIOS venta, string categoria)
        {
            int anio, mes, anioHasta, mesHasta;
            if (!int.TryParse(venta.anio, out anio) || anio < 1990 || anio > DateTime.Today.Year + 2)
                yield break;
            if (categoria == "RENTA")
            {
                yield return anio * 100;
                yield break;
            }
            if (!int.TryParse(venta.mes, out mes) || mes < 1 || mes > 14)
                yield break;
            if (!int.TryParse(venta.anioHasta, out anioHasta))
                anioHasta = anio;
            if (!int.TryParse(venta.mesHasta, out mesHasta) || mesHasta == 0)
                mesHasta = mes;
            if (anioHasta < anio || anioHasta > DateTime.Today.Year + 2 || mesHasta < 1 || mesHasta > 14)
                yield break;

            bool semestral = venta.periodicidad == 6 || mes > 12;
            if (semestral)
            {
                mes = mes == 14 || (mes >= 7 && mes <= 12) ? 7 : 1;
                mesHasta = mesHasta == 14 || (mesHasta >= 7 && mesHasta <= 12) ? 7 : 1;
            }
            else if (mesHasta > 12)
                yield break;

            var fin = new DateTime(anioHasta, mesHasta, 1);
            for (var fecha = new DateTime(anio, mes, 1); fecha <= fin; fecha = fecha.AddMonths(semestral ? 6 : 1))
                yield return fecha.Year * 100 + (semestral ? (fecha.Month == 1 ? 13 : 14) : fecha.Month);
        }

        internal static string NombrePeriodo(int periodo)
        {
            int anio = periodo / 100;
            int mes = periodo % 100;
            if (mes == 0) return anio.ToString(CultureInfo.InvariantCulture);
            if (mes == 13 || mes == 14) return (mes == 13 ? "primer semestre " : "segundo semestre ") + anio;
            return CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes) + " " + anio;
        }

        internal static string DescripcionEstado(string estado)
        {
            switch (estado)
            {
                case VentasFlujoService.EstadoPendienteDeBorrador: return "Pendiente de borrador";
                case EstadoEnRevision: return "En revisión con el cliente";
                case EstadoEnCorreccion: return "En corrección";
                case EstadoAplazada: return "Presentación aplazada";
                case EstadoAutorizada: return "Autorizada para presentar";
                default: return string.Empty;
            }
        }
    }
}
