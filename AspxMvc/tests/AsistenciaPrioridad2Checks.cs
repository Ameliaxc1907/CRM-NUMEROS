using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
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

namespace AsistenciaPrioridad2Checks
{
    internal sealed class FakeSession : HttpSessionStateBase
    {
        private readonly Dictionary<string, object> _store = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
        public override object this[string name]
        {
            get { return _store.ContainsKey(name) ? _store[name] : null; }
            set { _store[name] = value; }
        }
        public override void Clear() { _store.Clear(); }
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
        private const int TestUserColab = 999911;
        private const int TestUserAdminConHorario = 999912;
        private const int TestUserAdminSinHorario = 999913;
        private const int TestUserEspecial = 999914;
        private const int AdminActor = 999999;

        private static string GetLocalConnString()
        {
            var cs = ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
            var builder = new SqlConnectionStringBuilder(cs.ConnectionString);
            if (!string.Equals(builder.DataSource, "localhost", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("BLOQUEADO: Solo SQL Server local permitido.");
            return cs.ConnectionString;
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("ASSERTION FAILED: " + message);
        }

        private static object GetProp(object obj, string propName)
        {
            var pi = obj.GetType().GetProperty(propName);
            Assert(pi != null, "Falta propiedad " + propName);
            return pi.GetValue(obj);
        }

        private static HomeController CreateController(HttpSessionStateBase session, out FakeHttpContext ctx)
        {
            var ctrl = new HomeController();
            ctx = new FakeHttpContext(session);
            ctrl.ControllerContext = new ControllerContext(ctx, new RouteData(), ctrl);
            return ctrl;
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
                if (hoy.DayOfWeek == DayOfWeek.Saturday)
                    Asistencia_DataAccess.AgregarFechaFinSemanaPermitida(hoy, AdminActor);

                Console.WriteLine("1. Probando seguridad HTTP 401 en ObtenerEstadoAsistenciaHoy y ObtenerAgendaTimbrado...");
                ProbarSeguridadEndpoints();

                Console.WriteLine("2. Probando Escenarios 1-4 (Sin entrada, En jornada, En almuerzo, Reanudada, Finalizada)...");
                ProbarEstadosJornada(connStr, hoy, diaSemana);

                Console.WriteLine("3. Probando Escenarios 5-6 (Horario Regular y Especial)...");
                ProbarHorariosRegularYEspecial(hoy, diaSemana);

                Console.WriteLine("4. Probando Escenario 7 (Vacaciones aprobadas vs pendientes/por horas)...");
                ProbarVacaciones(connStr, hoy, diaSemana);

                Console.WriteLine("5. Probando Escenario 8 (Admin con horario vs sin horario)...");
                ProbarCuentasAdministrativas(diaSemana);

                Console.WriteLine("6. Probando Escenarios 9-10 (Nonce por sesión autenticada / Re-login)...");
                ProbarNonceSesion(diaSemana);

                Console.WriteLine("7. Probando Escenarios 12-13 (Confirmación vía RegistrarMarcacion y concurrencia)...");
                ProbarConfirmacionYConcurrencia(connStr, hoy, diaSemana);

                Console.WriteLine("8. Verificando integración JS/HTML en shells y exclusión en app-loader...");
                ProbarIntegracionShells(projectRoot);

                Console.WriteLine("OK: Todos los escenarios de Prioridad 2 pasaron exitosamente.");
                return 0;
            }
            finally
            {
                LimpiarDatosPrueba(connStr);
            }
        }

        private static void ProbarSeguridadEndpoints()
        {
            foreach (var sess in new HttpSessionStateBase[] { null, new FakeSession() })
            {
                FakeHttpContext ctx;
                var ctrl = CreateController(sess, out ctx);
                var r1 = ctrl.ObtenerEstadoAsistenciaHoy();
                Assert(ctx.Response.StatusCode == 401, "ObtenerEstadoAsistenciaHoy sin sesión debe devolver 401");
                Assert((bool)GetProp(r1.Data, "sessionExpired"), "Debe marcar sessionExpired");

                ctx.Response.StatusCode = 200;
                var r2 = ctrl.ObtenerAgendaTimbrado();
                Assert(ctx.Response.StatusCode == 401, "ObtenerAgendaTimbrado sin sesión debe devolver 401");
                Assert((bool)GetProp(r2.Data, "sessionExpired"), "Debe marcar sessionExpired en ObtenerAgendaTimbrado");
            }
        }

        private static void ProbarEstadosJornada(string connStr, DateTime hoy, int diaSemana)
        {
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserColab, 600m, "REGULAR", AdminActor);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserColab, diaSemana, new TimeSpan(8, 0, 0), new TimeSpan(13, 0, 0), new TimeSpan(14, 0, 0), new TimeSpan(17, 0, 0));

            var sess = new FakeSession();
            sess["userId"] = TestUserColab;
            FakeHttpContext ctx;
            var ctrl = CreateController(sess, out ctx);

            // Escenario 1: Sin entrada
            var e1 = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert((string)GetProp(e1, "estado") == "SIN_ENTRADA", "Debe ser SIN_ENTRADA");
            Assert((bool)GetProp(e1, "entradaPendiente"), "Debe pedir entrada");
            Assert((string)GetProp(e1, "siguienteAccion") == "Entrada", "Siguiente acción Entrada");

            // Escenario 2: En jornada
            Asistencia_DataAccess.RegistrarMarcacion(TestUserColab, "Entrada");
            var e2 = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert((string)GetProp(e2, "estado") == "EN_JORNADA", "Debe ser EN_JORNADA");
            Assert(!(bool)GetProp(e2, "entradaPendiente"), "No debe pedir entrada tras marcar");

            // Verificar ObtenerAgendaTimbrado en camelCase
            var agenda = ctrl.ObtenerAgendaTimbrado().Data;
            Assert(!(bool)GetProp(agenda, "error"), "ObtenerAgendaTimbrado sin error");
            var recs = GetProp(agenda, "recordatorios") as System.Collections.IEnumerable;
            Assert(recs != null && recs.Cast<object>().Count() == 4, "Debe listar 4 recordatorios");

            // Escenario 3: En almuerzo y reanudada
            Asistencia_DataAccess.RegistrarMarcacion(TestUserColab, "SalidaAlmuerzo");
            var e3 = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert((string)GetProp(e3, "estado") == "EN_ALMUERZO", "Debe ser EN_ALMUERZO");
            Assert(!(bool)GetProp(e3, "entradaPendiente"), "No debe pedir entrada en almuerzo");

            EjecutarSqlLocal(connStr, "UPDATE dbo.Asistencia_Marcaciones SET HoraSalidaAlmuerzo = DATEADD(MINUTE, -65, HoraSalidaAlmuerzo) WHERE UsuarioId = @U AND Fecha = @F",
                new SqlParameter("@U", TestUserColab), new SqlParameter("@F", hoy));
            Asistencia_DataAccess.RegistrarMarcacion(TestUserColab, "EntradaAlmuerzo");
            var e3b = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert((string)GetProp(e3b, "estado") == "JORNADA_REANUDADA", "Debe ser JORNADA_REANUDADA");
            Assert(!(bool)GetProp(e3b, "entradaPendiente"), "No debe pedir entrada tras reanudar");

            // Escenario 4: Finalizada
            Asistencia_DataAccess.RegistrarMarcacion(TestUserColab, "Salida");
            var e4 = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert((string)GetProp(e4, "estado") == "JORNADA_FINALIZADA", "Debe ser JORNADA_FINALIZADA");
            Assert(!(bool)GetProp(e4, "entradaPendiente"), "No debe pedir entrada tras salida");
        }

        private static void ProbarHorariosRegularYEspecial(DateTime hoy, int diaSemana)
        {
            // Escenario 6: Horario especial sin día habilitado -> NO_LABORABLE
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserEspecial, 600m, "ESPECIAL", AdminActor);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserEspecial, diaSemana, new TimeSpan(9, 0, 0), null, null, new TimeSpan(18, 0, 0));

            var estadoSinFecha = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserEspecial);
            Assert(estadoSinFecha.Estado == "NO_LABORABLE", "Especial sin fecha hoy debe ser NO_LABORABLE");
            Assert(!estadoSinFecha.EntradaPendiente, "Especial sin fecha hoy no debe pedir entrada");

            // Habilitar hoy -> SIN_ENTRADA + EntradaPendiente
            Asistencia_DataAccess.AgregarFechaHorarioEspecial(TestUserEspecial, hoy, AdminActor);
            var estadoConFecha = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserEspecial);
            Assert(estadoConFecha.Estado == "SIN_ENTRADA", "Especial habilitado hoy debe ser SIN_ENTRADA");
            Assert(estadoConFecha.EntradaPendiente, "Especial habilitado hoy debe pedir entrada");
        }

        private static void ProbarVacaciones(string connStr, DateTime hoy, int diaSemana)
        {
            // Limpiar marcaciones de TestUserColab para hoy
            EjecutarSqlLocal(connStr, "DELETE FROM dbo.Asistencia_Marcaciones WHERE UsuarioId = @U", new SqlParameter("@U", TestUserColab));

            // Vacación PENDIENTE o EsPorHoras = 1 no debe bloquear
            EjecutarSqlLocal(connStr, @"
                INSERT INTO dbo.Administrativo_Vacaciones (UsuarioId, Fecha, FechaInicio, FechaRetorno, DiasSolicitados, EstadoSolicitud, EsPorHoras, AutorizadoSinSaldo, RegistradoPorId, FechaRegistro)
                VALUES (@U, @F, @F, @F, 1, 'PENDIENTE', 0, 0, @A, GETDATE())",
                new SqlParameter("@U", TestUserColab), new SqlParameter("@F", hoy), new SqlParameter("@A", AdminActor));
            var estadoPend = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserColab);
            Assert(estadoPend.EntradaPendiente && !estadoPend.EnVacaciones, "Vacación PENDIENTE no debe marcar EnVacaciones");

            // Vacación APROBADA por horas tampoco cubre todo el día
            EjecutarSqlLocal(connStr, "UPDATE dbo.Administrativo_Vacaciones SET EstadoSolicitud = 'APROBADA', EsPorHoras = 1 WHERE UsuarioId = @U",
                new SqlParameter("@U", TestUserColab));
            var estadoHoras = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserColab);
            Assert(estadoHoras.EntradaPendiente && !estadoHoras.EnVacaciones, "Vacación por horas no debe bloquear entrada");

            // Vacación APROBADA día completo -> NO_LABORABLE y EntradaPendiente = false
            EjecutarSqlLocal(connStr, "UPDATE dbo.Administrativo_Vacaciones SET EstadoSolicitud = 'APROBADA', EsPorHoras = 0 WHERE UsuarioId = @U",
                new SqlParameter("@U", TestUserColab));
            var estadoVac = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserColab);
            Assert(estadoVac.EnVacaciones, "Debe detectar EnVacaciones = true");
            Assert(estadoVac.Estado == "NO_LABORABLE", "Vacación aprobada debe dar estado NO_LABORABLE");
            Assert(!estadoVac.EntradaPendiente, "Vacación aprobada no debe solicitar entrada");
        }

        private static void ProbarCuentasAdministrativas(int diaSemana)
        {
            Asistencia_DataAccess.GuardarConfiguracionUsuario(TestUserAdminConHorario, 900m, "REGULAR", AdminActor);
            Asistencia_DataAccess.GuardarHorarioUsuario(TestUserAdminConHorario, diaSemana, new TimeSpan(8, 30, 0), null, null, new TimeSpan(17, 30, 0));

            var conHorario = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserAdminConHorario);
            Assert(conHorario.TieneHorario && conHorario.EntradaPendiente, "Admin con horario configurado debe evaluar entrada pendiente");

            var sinHorario = Asistencia_DataAccess.ObtenerEstadoAsistenciaHoy(TestUserAdminSinHorario);
            Assert(!sinHorario.TieneHorario && !sinHorario.CorrespondeTrabajar && !sinHorario.EntradaPendiente,
                "Admin sin horario configurado NO debe tener obligación inventada");
        }

        private static void ProbarNonceSesion(int diaSemana)
        {
            var sess = new FakeSession();
            sess["userId"] = TestUserAdminConHorario;
            FakeHttpContext ctx;
            var ctrl = CreateController(sess, out ctx);

            string nonce1 = (string)GetProp(ctrl.ObtenerEstadoAsistenciaHoy().Data, "sesionAlertaId");
            string nonce2 = (string)GetProp(ctrl.ObtenerEstadoAsistenciaHoy().Data, "sesionAlertaId");
            Assert(!string.IsNullOrWhiteSpace(nonce1) && nonce1 == nonce2, "Misma sesión debe conservar sesionAlertaId");

            // Simular cierre de sesión y nuevo inicio de sesión
            sess.Clear();
            sess["userId"] = TestUserAdminConHorario;
            string nonceNuevoLogin = (string)GetProp(ctrl.ObtenerEstadoAsistenciaHoy().Data, "sesionAlertaId");
            Assert(!string.IsNullOrWhiteSpace(nonceNuevoLogin) && nonceNuevoLogin != nonce1,
                "Nueva sesión tras cerrar sesión debe generar nuevo sesionAlertaId");
        }

        private static void ProbarConfirmacionYConcurrencia(string connStr, DateTime hoy, int diaSemana)
        {
            EjecutarSqlLocal(connStr, "DELETE FROM dbo.Asistencia_Marcaciones WHERE UsuarioId = @U", new SqlParameter("@U", TestUserAdminConHorario));
            var sess = new FakeSession();
            sess["userId"] = TestUserAdminConHorario;
            FakeHttpContext ctx;
            var ctrl = CreateController(sess, out ctx);

            // Escenario 12 y 13: Confirmación concurrente desde alerta
            var barrier = new Barrier(4);
            int exitos = 0;
            var tasks = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
            {
                FakeHttpContext c;
                var s = new FakeSession();
                s["userId"] = TestUserAdminConHorario;
                var localCtrl = CreateController(s, out c);
                barrier.SignalAndWait();
                var res = localCtrl.RegistrarMarcacion("Entrada", null);
                if ((bool)GetProp(res.Data, "success")) Interlocked.Increment(ref exitos);
            })).ToArray();
            Task.WaitAll(tasks);
            Assert(exitos == 1, "Doble confirmación concurrente debe registrar exactamente 1 entrada, exitos=" + exitos);

            var postEstado = ctrl.ObtenerEstadoAsistenciaHoy().Data;
            Assert(!(bool)GetProp(postEstado, "entradaPendiente"), "Tras confirmar entrada, entradaPendiente debe ser false");
            Assert((string)GetProp(postEstado, "estado") == "EN_JORNADA", "Tras confirmar entrada, estado debe ser EN_JORNADA");
        }

        private static void ProbarIntegracionShells(string projectRoot)
        {
            string appLoader = File.ReadAllText(Path.Combine(projectRoot, "Scripts", "app-loader.js"));
            Assert(appLoader.Contains("obtenerestadoasistenciahoy") && appLoader.Contains("obteneragendatimbrado"),
                "app-loader.js debe excluir ambos endpoints");

            string alertaJs = File.ReadAllText(Path.Combine(projectRoot, "Scripts", "asistencia-alerta-inicio.js"));
            Assert(alertaJs.Contains("showConsultError") && alertaJs.Contains("Timbrar entrada ahora") && alertaJs.Contains("Recordarme después"),
                "asistencia-alerta-inicio.js debe manejar errores de consulta y acciones requeridas");
            Assert(!alertaJs.Contains("alert(") && !alertaJs.Contains("confirm("),
                "asistencia-alerta-inicio.js no debe usar alert/confirm nativos");

            foreach (var rel in new[] { @"Views\Comercial\Index.cshtml", @"Views\Home\Index.cshtml", "Site.Master" })
            {
                string content = File.ReadAllText(Path.Combine(projectRoot, rel));
                Assert(content.Contains("asistencia-alerta-inicio.js") && content.Contains("ObtenerEstadoAsistenciaHoy"),
                    rel + " debe integrar asistencia-alerta-inicio.js y ObtenerEstadoAsistenciaHoy");
                Assert(content.Contains("sweetalert2@11"), rel + " debe incluir sweetalert2@11");
            }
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
                DELETE FROM dbo.Asistencia_Marcaciones WHERE UsuarioId IN (999911, 999912, 999913, 999914);
                DELETE FROM dbo.Asistencia_Horarios WHERE UsuarioId IN (999911, 999912, 999913, 999914);
                DELETE FROM dbo.Asistencia_ConfiguracionUsuario WHERE UsuarioId IN (999911, 999912, 999913, 999914);
                DELETE FROM dbo.Asistencia_HorarioEspecialCalendario WHERE UsuarioId IN (999911, 999912, 999913, 999914);
                DELETE FROM dbo.Administrativo_Vacaciones WHERE UsuarioId IN (999911, 999912, 999913, 999914);
                DELETE FROM dbo.Asistencia_Auditoria WHERE UsuarioId IN (999911, 999912, 999913, 999914) OR AprobadorId = 999999;");
        }
    }
}
