using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;
using AspxMvc.Clases;
using AspxMvc.Controllers;
using AspxMvc.rrhh;

namespace AsistenciaPrioridad1Checks
{
    internal sealed class FakeSession : HttpSessionStateBase
    {
        private readonly Dictionary<string, object> _store = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        public override object this[string name]
        {
            get { return _store.ContainsKey(name) ? _store[name] : null; }
            set { _store[name] = value; }
        }
    }

    internal sealed class FakeResponse : HttpResponseBase
    {
        public override int StatusCode { get; set; }
        public override bool TrySkipIisCustomErrors { get; set; }
    }

    internal sealed class FakeHttpContext : HttpContextBase
    {
        private readonly HttpSessionStateBase _session;
        private readonly HttpResponseBase _response = new FakeResponse { StatusCode = 200 };
        public FakeHttpContext(HttpSessionStateBase session) { _session = session; }
        public override HttpSessionStateBase Session { get { return _session; } }
        public override HttpResponseBase Response { get { return _response; } }
    }

    internal static class Program
    {
        private const int TestUserA = 999901;
        private const int TestUserB = 999902;
        private const int TestUserC = 999903;
        private const int AdminTestUser = 999999;

        private static string GetLocalConnString()
        {
            var cs = ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
            if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                throw new InvalidOperationException("Falta TFacturacionConnectionString1 en config de prueba.");

            var builder = new SqlConnectionStringBuilder(cs.ConnectionString);
            if (!string.Equals(builder.DataSource, "localhost", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(builder.DataSource, "(local)", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(builder.DataSource, ".", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("BLOQUEADO: Las pruebas solo pueden ejecutarse contra SQL Server local, nunca contra: " + builder.DataSource);
            }
            return cs.ConnectionString;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException("ASSERTION FAILED: " + message);
        }

        private static void AssertThrowsInvalidOperation(Action action, string context)
        {
            try
            {
                action();
            }
            catch (InvalidOperationException)
            {
                return;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Se esperaba InvalidOperationException en [" + context + "] pero lanzó " + ex.GetType().Name + ": " + ex.Message);
            }
            throw new InvalidOperationException("Se esperaba rechazo (InvalidOperationException) en [" + context + "] pero la operación fue permitida.");
        }

        private static int Main(string[] args)
        {
            string projectRoot = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
            string connStr = GetLocalConnString();
            DateTime hoy = Asistencia_DataAccess.ObtenerHoyEcuador();
            int diaSemana = hoy.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)hoy.DayOfWeek;

            try
            {
                LimpiarDatosPrueba(connStr);

                Console.WriteLine("1. Probando seguridad de sesiones y atributos en HomeController...");
                ProbarSeguridadHomeController();

                Console.WriteLine("2. Probando máquina de estados de las 4 marcaciones...");
                ProbarMaquinaEstados(connStr, hoy, diaSemana);

                Console.WriteLine("3. Probando concurrencia en las 4 marcaciones...");
                ProbarConcurrencia(connStr, hoy, diaSemana);

                Console.WriteLine("4. Probando horarios regulares, especiales y entrada temprana...");
                ProbarHorarios(connStr, hoy, diaSemana);

                Console.WriteLine("5. Probando trazabilidad de novedades y cálculo de multas...");
                ProbarNovedadesYMultas(connStr);

                Console.WriteLine("6. Verificando desactivación de monitor de inactividad en UI...");
                ProbarDesactivacionInactividad(projectRoot);

                Console.WriteLine("OK: Todas las pruebas de Prioridad 1 pasaron exitosamente en BD local aislada.");
                return 0;
            }
            finally
            {
                LimpiarDatosPrueba(connStr);
            }
        }

        private static void ProbarSeguridadHomeController()
        {
            // Verificar atributos de seguridad en HomeController
            var tipoController = typeof(HomeController);
            var obtenerAttr = tipoController.GetMethod("ObtenerMarcacionesHoy").GetCustomAttributes(true);
            Assert(obtenerAttr.Any(a => a.GetType().Name == "AsistenciaSessionAuthorizeAttribute"), "ObtenerMarcacionesHoy debe tener AsistenciaSessionAuthorize");

            foreach (var postName in new[] { "RegistrarMarcacion", "SolicitarPermiso", "ReportarAusencia", "RegistrarInactividad" })
            {
                var method = tipoController.GetMethod(postName);
                var attrs = method.GetCustomAttributes(true);
                Assert(attrs.Any(a => a.GetType().Name == "AsistenciaSessionAuthorizeAttribute"), postName + " debe tener AsistenciaSessionAuthorize");
                Assert(attrs.Any(a => a is ValidateAntiForgeryTokenAttribute), postName + " debe tener ValidateAntiForgeryToken");
            }

            // Simular petición sin sesión (Session == null y Session["userId"] == null)
            foreach (var sessionObj in new HttpSessionStateBase[] { null, new FakeSession() })
            {
                var controller = new HomeController();
                var httpCtx = new FakeHttpContext(sessionObj);
                controller.ControllerContext = new ControllerContext(httpCtx, new RouteData(), controller);

                var res1 = controller.ObtenerMarcacionesHoy();
                Assert(httpCtx.Response.StatusCode == 401, "ObtenerMarcacionesHoy sin sesión debe retornar 401");
                AssertJsonFlag(res1, "sessionExpired", true);

                httpCtx.Response.StatusCode = 200;
                var res2 = controller.RegistrarMarcacion("Entrada", null);
                Assert(httpCtx.Response.StatusCode == 401, "RegistrarMarcacion sin sesión debe retornar 401");
                AssertJsonFlag(res2, "sessionExpired", true);

                httpCtx.Response.StatusCode = 200;
                var res3 = controller.SolicitarPermiso("Cita", "2026-12-31", "09:00", 30, "Motivo");
                Assert(httpCtx.Response.StatusCode == 401, "SolicitarPermiso sin sesión debe retornar 401");

                httpCtx.Response.StatusCode = 200;
                var res4 = controller.ReportarAusencia("Visita", "2026-12-31", "09:00", "10:00", "Motivo", "Cliente", null);
                Assert(httpCtx.Response.StatusCode == 401, "ReportarAusencia sin sesión debe retornar 401");

                httpCtx.Response.StatusCode = 200;
                var res5 = controller.RegistrarInactividad("REUNION", 15);
                Assert(httpCtx.Response.StatusCode == 401, "RegistrarInactividad sin sesión debe retornar 401");
            }
        }

        private static void AssertJsonFlag(JsonResult result, string prop, bool expected)
        {
            Assert(result != null && result.Data != null, "JsonResult nulo");
            var pi = result.Data.GetType().GetProperty(prop);
            Assert(pi != null, "Falta propiedad JSON " + prop);
            Assert(Convert.ToBoolean(pi.GetValue(result.Data)) == expected, "Valor inesperado para " + prop);
        }

        private static void ProbarMaquinaEstados(string connStr, DateTime hoy, int diaSemana)
        {
            // Configurar usuario A con horario con almuerzo (08:00 - 13:00 - 14:00 - 17:00) y habilitar hoy si es fin de semana
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "REGULAR", AdminTestUser);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserA, diaSemana, new TimeSpan(8, 0, 0), new TimeSpan(13, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(17, 0, 0));
            HabilitarFinSemanaSiAplica(connStr, hoy);

            // Transiciones inválidas antes de entrada
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Salida"), "Salida sin Entrada");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "SalidaAlmuerzo"), "SalidaAlmuerzo sin Entrada");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "EntradaAlmuerzo"), "EntradaAlmuerzo sin SalidaAlmuerzo");

            // Entrada válida + rechazo de segunda entrada
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Entrada normal");
            var marcaInicial = Asistencia_DataAccess.ObtenerMarcacionesHoy(TestUserA);
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Segunda Entrada");
            var marcaDespues = Asistencia_DataAccess.ObtenerMarcacionesHoy(TestUserA);
            Assert(Equals(marcaInicial["entradaReal"], marcaDespues["entradaReal"]), "No debe sobrescribir HoraEntradaReal");

            // Regreso almuerzo sin salida almuerzo
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "EntradaAlmuerzo"), "Regreso sin SalidaAlmuerzo");

            // Salida a almuerzo válida + rechazo de segunda salida a almuerzo + rechazo de salida de jornada sin regreso
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "SalidaAlmuerzo"), "SalidaAlmuerzo");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "SalidaAlmuerzo"), "Segunda SalidaAlmuerzo");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Salida"), "Salida sin regreso de almuerzo");

            // Retroceder HoraSalidaAlmuerzo 65 min en BD local para cumplir duración mínima de almuerzo (60 min)
            EjecutarSqlLocal(connStr, "UPDATE dbo.Asistencia_Marcaciones SET HoraSalidaAlmuerzo = DATEADD(MINUTE, -65, HoraSalidaAlmuerzo) WHERE UsuarioId = @U AND Fecha = @F",
                new SqlParameter("@U", TestUserA), new SqlParameter("@F", hoy));

            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "EntradaAlmuerzo"), "EntradaAlmuerzo tras cumplir almuerzo");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "EntradaAlmuerzo"), "Segundo EntradaAlmuerzo");

            // Salida válida + rechazo de segunda salida y operaciones posteriores
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Salida"), "Salida tras regreso");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Salida"), "Segunda Salida");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Entrada tras Salida");

            // Usuario B: horario continuo SIN almuerzo (permite Salida directa tras Entrada)
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserB, 500m, "REGULAR", AdminTestUser);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserB, diaSemana, new TimeSpan(8, 0, 0), null, null, new TimeSpan(16, 0, 0));
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserB, "Entrada"), "Entrada usuario sin almuerzo");
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserB, "Salida"), "Salida directa sin almuerzo");
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserB, "SalidaAlmuerzo"), "SalidaAlmuerzo tras Salida");
        }

        private static void ProbarConcurrencia(string connStr, DateTime hoy, int diaSemana)
        {
            LimpiarMarcacionesUsuario(connStr, TestUserC);
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserC, 600m, "REGULAR", AdminTestUser);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserC, diaSemana, new TimeSpan(8, 0, 0), new TimeSpan(13, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(17, 0, 0));

            EjecutarParalelo("Entrada", 6);
            int filas = ContarMarcaciones(connStr, TestUserC, hoy);
            Assert(filas == 1, "Debe existir exactamente 1 fila en Asistencia_Marcaciones tras Entrada concurrente, actual: " + filas);

            EjecutarParalelo("SalidaAlmuerzo", 6);
            EjecutarSqlLocal(connStr, "UPDATE dbo.Asistencia_Marcaciones SET HoraSalidaAlmuerzo = DATEADD(MINUTE, -65, HoraSalidaAlmuerzo) WHERE UsuarioId = @U AND Fecha = @F",
                new SqlParameter("@U", TestUserC), new SqlParameter("@F", hoy));
            EjecutarParalelo("EntradaAlmuerzo", 6);
            EjecutarParalelo("Salida", 6);
        }

        private static void EjecutarParalelo(string tipoMarcacion, int hilos)
        {
            var barrier = new Barrier(hilos);
            int exitos = 0;
            int rechazos = 0;
            var tareas = Enumerable.Range(0, hilos).Select(_ => Task.Run(() =>
            {
                barrier.SignalAndWait();
                try
                {
                    if (Asistencia_DataAccess.RegistrarMarcacion(TestUserC, tipoMarcacion))
                        Interlocked.Increment(ref exitos);
                }
                catch (InvalidOperationException)
                {
                    Interlocked.Increment(ref rechazos);
                }
            })).ToArray();

            Task.WaitAll(tareas);
            Assert(exitos == 1 && rechazos == hilos - 1,
                "Concurrencia para " + tipoMarcacion + ": exitos=" + exitos + ", rechazos=" + rechazos);
        }

        private static void ProbarHorarios(string connStr, DateTime hoy, int diaSemana)
        {
            LimpiarMarcacionesUsuario(connStr, TestUserA);

            // Horario ESPECIAL sin fecha habilitada hoy -> debe rechazar
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "ESPECIAL", AdminTestUser);
            EjecutarSqlLocal(connStr, "DELETE FROM dbo.Asistencia_HorarioEspecialCalendario WHERE UsuarioId = @U", new SqlParameter("@U", TestUserA));
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Especial sin fecha habilitada");

            // Habilitar hoy con EsLaborable = 0 -> debe rechazar
            Asistencia_DataAccess.AgregarFechaHorarioEspecial(TestUserA, hoy, AdminTestUser);
            EjecutarSqlLocal(connStr, "UPDATE dbo.Asistencia_HorarioEspecialCalendario SET EsLaborable = 0 WHERE UsuarioId = @U AND Fecha = @F",
                new SqlParameter("@U", TestUserA), new SqlParameter("@F", hoy));
            AssertThrowsInvalidOperation(() => Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Especial con EsLaborable = 0");

            // Habilitar hoy con EsLaborable = 1 -> debe permitir incluso si hoy fuera fin de semana
            EjecutarSqlLocal(connStr, "UPDATE dbo.Asistencia_HorarioEspecialCalendario SET EsLaborable = 1 WHERE UsuarioId = @U AND Fecha = @F",
                new SqlParameter("@U", TestUserA), new SqlParameter("@F", hoy));
            Assert(Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada"), "Especial con EsLaborable = 1");

            // Verificar reglas REGULAR en fin de semana (sábado/domingo sin autorizar vs sábado autorizado vs ESPECIAL en sábado/domingo) via EsDiaLaborableUsuario
            var esDiaMethod = typeof(Asistencia_DataAccess).GetMethod("EsDiaLaborableUsuario", BindingFlags.Static | BindingFlags.NonPublic);
            DateTime sabado = new DateTime(2026, 12, 26);
            DateTime domingo = new DateTime(2026, 12, 27);
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "REGULAR", AdminTestUser);
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                object[] argsSab = { TestUserA, sabado, conn, null, null };
                Assert(!(bool)esDiaMethod.Invoke(null, argsSab), "Regular sábado no habilitado debe ser no laborable");
                object[] argsDom = { TestUserA, domingo, conn, null, null };
                Assert(!(bool)esDiaMethod.Invoke(null, argsDom), "Regular domingo debe ser no laborable");

                // Sábado habilitado en FechasFinSemanaPermitidas -> debe permitir Regular
                Asistencia_DataAccess.AgregarFechaFinSemanaPermitida(sabado, AdminTestUser);
                try
                {
                    object[] argsSabAuth = { TestUserA, sabado, conn, null, null };
                    Assert((bool)esDiaMethod.Invoke(null, argsSabAuth), "Regular sábado habilitado debe ser laborable");
                }
                finally
                {
                    EjecutarSqlLocal(connStr, "DELETE FROM dbo.Asistencia_FechasFinSemanaPermitidas WHERE Fecha = @F", new SqlParameter("@F", sabado));
                }

                // Horario ESPECIAL en sábado y domingo autorizados en Asistencia_HorarioEspecialCalendario
                Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "ESPECIAL", AdminTestUser);
                Asistencia_DataAccess.AgregarFechaHorarioEspecial(TestUserA, sabado, AdminTestUser);
                Asistencia_DataAccess.AgregarFechaHorarioEspecial(TestUserA, domingo, AdminTestUser);
                object[] argsEspSab = { TestUserA, sabado, conn, null, null };
                object[] argsEspDom = { TestUserA, domingo, conn, null, null };
                Assert((bool)esDiaMethod.Invoke(null, argsEspSab), "Especial sábado autorizado debe ser laborable");
                Assert((bool)esDiaMethod.Invoke(null, argsEspDom), "Especial domingo autorizado debe ser laborable");
            }

            // Entrada temprana: ajustar horario adelante de la hora actual de Ecuador
            LimpiarMarcacionesUsuario(connStr, TestUserA);
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "REGULAR", AdminTestUser);
            DateTime ahoraEc = Asistencia_DataAccess.ObtenerAhoraEcuador();
            TimeSpan horaFutura = ahoraEc.TimeOfDay.Add(TimeSpan.FromHours(1));
            if (horaFutura < new TimeSpan(23, 50, 0))
            {
                Asistencia_DataAccess.GuardarHorarioUsuario(TestUserA, diaSemana, horaFutura, null, null, new TimeSpan(23, 55, 0));
                Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada");
                var mSinTemprano = Asistencia_DataAccess.ObtenerMarcacionesHoy(TestUserA);
                Assert(Equals(mSinTemprano["entrada"], hoy.Add(horaFutura).ToString("HH:mm")), "Sin entrada temprana debe ajustar HoraEntrada a programada");

                LimpiarMarcacionesUsuario(connStr, TestUserA);
                Asistencia_DataAccess.AgregarFechaEntradaTemprana(TestUserA, hoy, AdminTestUser);
                Asistencia_DataAccess.RegistrarMarcacion(TestUserA, "Entrada");
                var mConTemprano = Asistencia_DataAccess.ObtenerMarcacionesHoy(TestUserA);
                Assert(Equals(mConTemprano["entrada"], mConTemprano["entradaReal"]), "Con entrada temprana autorizada debe conservar hora real");
            }
        }

        private static void ProbarNovedadesYMultas(string connStr)
        {
            const string motivoOriginal = "Cita médica de control verificada";
            const string comentarioAdmin = "Aprobado con soporte médico";
            Asistencia_DataAccess.SolicitarPermiso(TestUserA, "PERMISO_HORA", "Cita Médica",
                Asistencia_DataAccess.ObtenerAhoraEcuador(), Asistencia_DataAccess.ObtenerAhoraEcuador().AddMinutes(30),
                motivoOriginal, 30);

            int novedadId = 0;
            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand("SELECT TOP 1 IdNovedad FROM dbo.Asistencia_Novedades WHERE UsuarioId = @U ORDER BY IdNovedad DESC", conn))
            {
                cmd.Parameters.AddWithValue("@U", TestUserA);
                conn.Open();
                novedadId = Convert.ToInt32(cmd.ExecuteScalar());
            }

            Assert(Asistencia_DataAccess.ProcesarSolicitud(novedadId, "APROBADO", AdminTestUser, 20, comentarioAdmin), "ProcesarSolicitud");
            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand("SELECT Observacion, ComentarioRevision, FechaRevision, Estado, MinutosAprobados, DiferenciaMinutos FROM dbo.Asistencia_Novedades WHERE IdNovedad = @Id", conn))
            {
                cmd.Parameters.AddWithValue("@Id", novedadId);
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    Assert(rd.Read(), "Debe existir la novedad");
                    Assert(Convert.ToString(rd["Observacion"]) == motivoOriginal, "Observacion original NO debe sobrescribirse");
                    Assert(Convert.ToString(rd["ComentarioRevision"]) == comentarioAdmin, "ComentarioRevision debe guardarse");
                    Assert(rd["FechaRevision"] != DBNull.Value, "FechaRevision debe guardarse");
                    Assert(Convert.ToString(rd["Estado"]) == "APROBADO", "Estado debe ser APROBADO");
                    Assert(Convert.ToInt32(rd["MinutosAprobados"]) == 20, "MinutosAprobados = 20");
                    Assert(Convert.ToInt32(rd["DiferenciaMinutos"]) == 10, "DiferenciaMinutos = 10");
                }
            }

            // Verificar fórmula matemática de CalcularMultaPorMinutos (sueldo=600, porcentaje=10%, 30 min -> 0.13)
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserA, 600m, "REGULAR", AdminTestUser);
            string porcentajeOriginal = Asistencia_DataAccess.ObtenerParametroGlobal("PorcentajeDescuentoAtraso");
            try
            {
                Asistencia_DataAccess.GuardarParametroGlobal("PorcentajeDescuentoAtraso", "10.00", AdminTestUser);
                var page = new AsistenciaAdmin();
                var method = typeof(AsistenciaAdmin).GetMethod("CalcularMultaPorMinutos", BindingFlags.Instance | BindingFlags.NonPublic);
                decimal multa = (decimal)method.Invoke(page, new object[] { TestUserA, 30 });
                decimal esperada = Math.Round(30 * (600m / 14400m) * 0.10m, 2, MidpointRounding.AwayFromZero);
                Assert(multa == esperada && multa == 0.13m, "Multa esperada 0.13, obtenida: " + multa);
            }
            finally
            {
                if (!string.IsNullOrEmpty(porcentajeOriginal))
                    Asistencia_DataAccess.GuardarParametroGlobal("PorcentajeDescuentoAtraso", porcentajeOriginal, AdminTestUser);
            }
        }

        private static void ProbarDesactivacionInactividad(string projectRoot)
        {
            string comercial = File.ReadAllText(Path.Combine(projectRoot, "Views", "Comercial", "Index.cshtml"));
            Assert(comercial.Contains("const INACTIVITY_MONITOR_ENABLED = false;"), "Comercial/Index.cshtml debe desactivar INACTIVITY_MONITOR_ENABLED");
            string fnComercial = comercial.Substring(comercial.IndexOf("function registrarAusenciaAutomatica()", StringComparison.Ordinal))
                .Split(new[] { "// --- FUNCIONES" }, StringSplitOptions.None)[0];
            Assert(!fnComercial.Contains("RegistrarInactividad") && !fnComercial.Contains("$.ajax"),
                "registrarAusenciaAutomatica en Comercial no debe invocar RegistrarInactividad");

            string siteMaster = File.ReadAllText(Path.Combine(projectRoot, "Site.Master"));
            string fnMaster = siteMaster.Substring(siteMaster.IndexOf("function registrarAusenciaAutomatica()", StringComparison.Ordinal))
                .Split(new[] { "// --- CHAT" }, StringSplitOptions.None)[0];
            Assert(!fnMaster.Contains("RegistrarInactividad") && !fnMaster.Contains("$.ajax"),
                "registrarAusenciaAutomatica en Site.Master no debe invocar RegistrarInactividad");
        }

        private static void HabilitarFinSemanaSiAplica(string connStr, DateTime hoy)
        {
            if (hoy.DayOfWeek == DayOfWeek.Saturday)
                Asistencia_DataAccess.AgregarFechaFinSemanaPermitida(hoy, AdminTestUser);
        }

        private static int ContarMarcaciones(string connStr, int usuarioId, DateTime fecha)
        {
            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Asistencia_Marcaciones WHERE UsuarioId = @U AND Fecha = @F", conn))
            {
                cmd.Parameters.AddWithValue("@U", usuarioId);
                cmd.Parameters.AddWithValue("@F", fecha.Date);
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static void LimpiarMarcacionesUsuario(string connStr, int usuarioId)
        {
            EjecutarSqlLocal(connStr, "DELETE FROM dbo.Asistencia_Marcaciones WHERE UsuarioId = @U", new SqlParameter("@U", usuarioId));
        }

        private static void EjecutarSqlLocal(string connStr, string sql, params SqlParameter[] parameters)
        {
            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }

        private static void LimpiarDatosPrueba(string connStr)
        {
            EjecutarSqlLocal(connStr, @"
                DELETE FROM dbo.Asistencia_Marcaciones WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_Horarios WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_ConfiguracionUsuario WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_HorarioEspecialCalendario WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_FechasEntradaTemprana WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_Novedades WHERE UsuarioId IN (999901, 999902, 999903);
                DELETE FROM dbo.Asistencia_Auditoria WHERE UsuarioId IN (999901, 999902, 999903) OR AprobadorId = 999999;");
        }
    }
}
