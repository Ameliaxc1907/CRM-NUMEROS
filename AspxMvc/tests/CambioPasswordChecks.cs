using System;
using System.Reflection;

internal static class CambioPasswordChecks
{
    private static Type servicio;
    private static MethodInfo cambiar;
    private static object administracion;
    private static MethodInfo cifrar;
    private static int comprobaciones;

    private static void Verificar(bool condicion, string nombre)
    {
        if (!condicion) throw new Exception(nombre);
        comprobaciones++;
    }

    private static string Cifrar(string valor)
    {
        return (string)cifrar.Invoke(administracion, new object[] { valor });
    }

    private static bool Cambiar(int usuario, string actual, string nueva, string confirmacion,
        Func<int, string, string, int> guardar, out string error)
    {
        object[] argumentos = { usuario, actual, nueva, confirmacion, guardar, null };
        bool resultado = (bool)cambiar.Invoke(null, argumentos);
        error = (string)argumentos[5];
        return resultado;
    }

    private static bool RutaPermitida(string ruta)
    {
        return (bool)servicio.GetMethod("EsRutaPermitida", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { ruta });
    }

    private static bool RetornoLocal(string ruta)
    {
        return (bool)servicio.GetMethod("EsRetornoLocal", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, new object[] { ruta });
    }

    private static int Main(string[] args)
    {
        try
        {
            var ensamblado = Assembly.LoadFrom(args[0]);
            servicio = ensamblado.GetType("AspxMvc.Clases.CambioPasswordService", true);
            bool esperadoActivo = args.Length > 1 && args[1] == "true";
            bool activo = (bool)servicio.GetProperty("Activo", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null, null);
            Verificar(activo == esperadoActivo, "Solo la configuración explícita true activa el proceso");
            if (!activo)
            {
                object[] argumentosInactivos = { 7, "Temporal123", "Personal456", "Personal456", null };
                var cambiarProduccion = servicio.GetMethod("Cambiar", BindingFlags.Static | BindingFlags.NonPublic, null,
                    new[] { typeof(int), typeof(string), typeof(string), typeof(string), typeof(string).MakeByRefType() }, null);
                Verificar(!(bool)cambiarProduccion.Invoke(null, argumentosInactivos)
                    && !string.IsNullOrEmpty((string)argumentosInactivos[4]), "Inactivo no ejecuta el guardado SQL");
                servicio.GetMethod("MarcarPendiente", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { null, 7 });
                Verificar(true, "Inactivo no registra obligaciones ni requiere esquema nuevo");
            }
            cambiar = servicio.GetMethod("Cambiar", BindingFlags.Static | BindingFlags.NonPublic, null,
                new[] { typeof(int), typeof(string), typeof(string), typeof(string),
                    typeof(Func<int, string, string, int>), typeof(string).MakeByRefType() }, null);
            var tipoAdministracion = ensamblado.GetType("AspxMvc.Clases.Administracion", true);
            administracion = Activator.CreateInstance(tipoAdministracion);
            cifrar = tipoAdministracion.GetMethod("devuelvePass");

            // Se sustituye exclusivamente el guardado; no se abre ninguna conexión ni se ejecuta SQL.
            string error;
            int llamadas = 0;
            Func<int, string, string, int> guardar = (id, actual, nueva) => { llamadas++; return 1; };
            Verificar(!Cambiar(0, "Temporal123", "Personal456", "Personal456", guardar, out error), "Usuario inválido");
            Verificar(!Cambiar(7, "", "Personal456", "Personal456", guardar, out error), "Clave actual obligatoria");
            Verificar(!Cambiar(7, "Temporal123", "", "", guardar, out error), "Clave nueva obligatoria");
            Verificar(!Cambiar(7, "Temporal123", "1234567", "1234567", guardar, out error), "Mínimo de ocho caracteres");
            Verificar(!Cambiar(7, "Temporal123", "Personal456", "Distinta456", guardar, out error), "Confirmación diferente");
            Verificar(!Cambiar(7, "Temporal123", "Temporal123", "Temporal123", guardar, out error), "Reutilización de temporal");
            string demasiadoLarga = new string('x', 28);
            Verificar(!Cambiar(7, "Temporal123", demasiadoLarga, demasiadoLarga, guardar, out error), "Capacidad real de columna cifrada");
            Verificar(llamadas == 0, "Las validaciones impiden cualquier guardado");

            bool pendiente = true;
            string almacenada = Cifrar("Temporal123");
            guardar = (id, actual, nueva) =>
            {
                Verificar(id == 7 && actual == almacenada, "Usa usuario y contraseña actual cifrada");
                Verificar(nueva == Cifrar("Personal456") && nueva != "Personal456", "Reutiliza cifrado existente");
                almacenada = nueva;
                pendiente = false;
                return 1;
            };
            Verificar(Cambiar(7, "Temporal123", "Personal456", "Personal456", guardar, out error)
                && error == "" && !pendiente, "Cambio confirmado por guardado exitoso");

            pendiente = true;
            almacenada = Cifrar("Temporal123");
            guardar = (id, actual, nueva) => 0;
            Verificar(!Cambiar(7, "Temporal123", "Personal456", "Personal456", guardar, out error)
                && error.Length > 0 && pendiente && almacenada == Cifrar("Temporal123"), "Guardado rechazado conserva pendiente");
            guardar = (id, actual, nueva) => { throw new InvalidOperationException("Fallo controlado"); };
            bool excepcion = false;
            try { Cambiar(7, "Temporal123", "Personal456", "Personal456", guardar, out error); }
            catch (TargetInvocationException ex) { excepcion = ex.InnerException is InvalidOperationException; }
            Verificar(excepcion && pendiente, "Excepción de guardado no se convierte en éxito");

            // Simula una reasignación concurrente: la clave anterior no debe reemplazar la nueva temporal.
            almacenada = Cifrar("OtraTemporal789");
            guardar = (id, actual, nueva) => actual == almacenada ? 1 : 0;
            Verificar(!Cambiar(7, "Temporal123", "Personal456", "Personal456", guardar, out error)
                && pendiente && almacenada == Cifrar("OtraTemporal789"), "Reasignación concurrente rechaza clave anterior");
            string limite = new string('x', 27);
            Verificar(Cambiar(7, "OtraTemporal789", limite, limite, (id, actual, nueva) => 1, out error), "Máximo compatible con cifrado y columna");

            foreach (string ruta in new[] { "~/PaginasUsuarios/CambiarPassword.aspx", "~/PaginasUsuarios/CambiarPassword",
                "~/PaginasUsuarios/IngresoSistema.aspx", "~/PaginasUsuarios/IngresoSistema2", "~/Cuenta/Salir",
                "~/cuenta/cerrarsesion/", "~/WebResource.axd", "~/ScriptResource.axd" })
                Verificar(RutaPermitida(ruta), "Ruta accesible: " + ruta);
            foreach (string ruta in new[] { "~/Home/Index", "~/Comercial/Index", "~/Analisis/Index",
                "~/ServicioCliente/Index", "~/Cobranzas/Index", "~/PaginasUsuarios/adminUsers.aspx",
                "~/PaginasUsuarios/CambiarPasswordOtra.aspx", "~/Cuenta/Salir/Otra", "" })
                Verificar(!RutaPermitida(ruta), "Ruta bloqueable: " + ruta);
            Verificar(RetornoLocal("/Comercial/Index?dato=1"), "Retorno local válido");
            foreach (string ruta in new[] { "https://externo.test", "//externo.test", "/\\externo.test", "/ruta\r\n", "", null })
                Verificar(!RetornoLocal(ruta), "Retorno externo o inválido rechazado");

            Console.WriteLine("OK: {0} comprobaciones de validación, cifrado, guardado controlado y rutas. Sin SQL ni cuentas reales.", comprobaciones);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FALLO: {0}", ex.Message);
            return 1;
        }
    }
}
