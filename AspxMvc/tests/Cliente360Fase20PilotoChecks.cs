using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase20PilotoChecks
{
    private static int checks;

    private static object Call(Type t, string nombre, params object[] args)
    {
        foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (m.Name == nombre && m.GetParameters().Length == args.Length)
            {
                try { return m.Invoke(null, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }
        }
        throw new MissingMethodException(t.Name, nombre);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
        Console.WriteLine("OK: " + message);
    }

    private static void ExecSql(string cs, string sql)
    {
        var batches = Regex.Split(sql, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            foreach (var b in batches)
            {
                if (string.IsNullOrWhiteSpace(b)) continue;
                using (var cmd = new SqlCommand(b, cn)) cmd.ExecuteNonQuery();
            }
        }
    }

    private static HttpSessionState NewSession(int usuarioId, int tipoUsuario, string nombre)
    {
        var req = new HttpRequest("", "http://localhost/", "");
        var res = new HttpResponse(new StringWriter());
        var ctx = new HttpContext(req, res);
        var container = new HttpSessionStateContainer("s-" + Guid.NewGuid().ToString("N"),
            new SessionStateItemCollection(), new HttpStaticObjectsCollection(), 20, true,
            HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        SessionStateUtility.AddHttpSessionStateToContext(ctx, container);
        ctx.Session["userId"] = usuarioId;
        ctx.Session["userName"] = nombre;
        ctx.Session["tipouser"] = tipoUsuario;
        return ctx.Session;
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        var sInter = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService", true);
        var sTareas = asm.GetType("AspxMvc.GestionTributaria.Cliente360TareasService", true);
        var sAlertas = asm.GetType("AspxMvc.GestionTributaria.Cliente360AlertasService", true);
        var sPrefs = asm.GetType("AspxMvc.GestionTributaria.Cliente360PreferenciasService", true);
        var sEtiq = asm.GetType("AspxMvc.GestionTributaria.Cliente360EtiquetasService", true);
        var sResumen = asm.GetType("AspxMvc.GestionTributaria.Cliente360ResumenService", true);
        var tEntrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

        ExecSql(cs, @"
CREATE TABLE dbo.CLIENTES (codCliente int NOT NULL PRIMARY KEY, estado varchar(1) NOT NULL);
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, tipoUsuario int NOT NULL, usu_estado varchar(1) NOT NULL, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.USUARIOTIPO (sec int IDENTITY(1,1) NOT NULL PRIMARY KEY, idTipoUsuario int NOT NULL, descripcion nvarchar(120) NULL, estado bit NOT NULL);
CREATE TABLE dbo.GTSERVICIOS (idServicio int NOT NULL PRIMARY KEY, descripcion nvarchar(200) NULL);
CREATE TABLE dbo.GTCLIENTESSERVICIOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, idServicio int NULL, proceso varchar(50) NULL);
CREATE TABLE dbo.GTCONTACTOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, estado bit NOT NULL);
CREATE TABLE dbo.Tarea (
    tar_secuencial int IDENTITY(1,1) NOT NULL PRIMARY KEY, tar_asunto nvarchar(500), tar_descripcion nvarchar(max),
    tar_inicio datetime, tar_fin datetime, usu_secuencial int, usu_asignado int,
    tar_alerta_enviada bit DEFAULT(0), tar_estado nvarchar(20), tar_proxima_alerta datetime
);
CREATE TABLE dbo.Xperticia360Atencion (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, ClienteId int NOT NULL, UsuarioId int NOT NULL,
    FechaAtencion datetime NOT NULL, TipoAtencion varchar(50) NOT NULL, Estado nvarchar(30) NULL,
    Comentario nvarchar(2000) NOT NULL, ArchivoNombre nvarchar(255) NULL, ArchivoRuta nvarchar(500) NULL,
    ArchivoTipo nvarchar(120) NULL, ArchivoTamanoBytes int NULL
);
INSERT dbo.USUARIOTIPO(idTipoUsuario,descripcion,estado) VALUES(1,N'ADMINISTRADOR',1),(5,N'COMERCIAL',1);
INSERT dbo.Usuario(usu_secuencial,tipoUsuario,usu_estado,usu_nombre) VALUES
(10,5,'A',N'Asesor Piloto'),(20,5,'A',N'Responsable Piloto'),(30,1,'A',N'Supervisor Piloto');
INSERT dbo.CLIENTES(codCliente,estado) VALUES(1,'A'),(9001,'A');
INSERT dbo.GTSERVICIOS(idServicio,descripcion) VALUES(1,N'Devolución IVA');
INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso) VALUES(501,9001,1,'PILOTO-501');
INSERT dbo.GTCONTACTOS(sec,idCliente,estado) VALUES(601,9001,1);
");
        foreach (string sqlFile in new[] {
            "20261116_001_cliente360_interacciones.sql",
            "20261116_004_cliente360_auditoria.sql",
            "20261116_007_cliente360_interaccion_documentos.sql",
            "20261116_010_cliente360_interaccion_tareas.sql",
            "20261116_013_cliente360_tarea_cambios.sql",
            "20261116_016_cliente360_preferencias.sql",
            "20261116_019_cliente360_alertas_manuales.sql",
            "20261116_022_cliente360_etiquetas.sql",
            "20261116_025_cliente360_notas_enriquecidas.sql"
        })
            ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", sqlFile)));

        var sAsesor = NewSession(10, 5, "Asesor Piloto");
        var sResp = NewSession(20, 5, "Responsable Piloto");
        var sSupervisor = NewSession(30, 1, "Supervisor Piloto");

        // 1. Recorrido Asesor: nota enriquecida + etiqueta + tarea + alerta + preferencia
        object e1 = Activator.CreateInstance(tEntrada);
        tEntrada.GetProperty("VentaId").SetValue(e1, 501);
        tEntrada.GetProperty("ContactoId").SetValue(e1, 601);
        tEntrada.GetProperty("Canal").SetValue(e1, "WHATSAPP");
        tEntrada.GetProperty("Motivo").SetValue(e1, "DOCUMENTOS");
        tEntrada.GetProperty("Titulo").SetValue(e1, "Piloto recepción documentos");
        tEntrada.GetProperty("Resumen").SetValue(e1, "");
        tEntrada.GetProperty("ResumenHtml").SetValue(e1, "<h4>Revisión inicial</h4><ul><li>RUC validado</li></ul>");
        tEntrada.GetProperty("Acuerdos").SetValue(e1, "Revisar anexo antes de mañana");
        tEntrada.GetProperty("Estado").SetValue(e1, "EN_SEGUIMIENTO");

        DataRow inter = (DataRow)Call(sInter, "RegistrarConDocumentos", sAsesor, 9001, e1, Guid.NewGuid(), null, null);
        int atencionId = (int)inter["AtencionId"];
        Call(sEtiq, "AsignarAInteraccion", sAsesor, 9001, atencionId, new List<int> { 1, 2 });
        Call(sTareas, "CrearDesdeInteraccion", sAsesor, 9001, atencionId, "Validar anexo piloto", "Revisión", 20, DateTime.Now, DateTime.Now.AddDays(1), Guid.NewGuid());
        DataRow al = (DataRow)Call(sAlertas, "CrearManual", sAsesor, 9001, (int?)atencionId, (int?)null, "Revisar plazo", "Vence mañana", "ALTA", 20, (DateTime?)DateTime.Today.AddDays(1));
        int alertaId = Convert.ToInt32(al["Id"]);
        Call(sPrefs, "Registrar", sAsesor, 9001, (int?)601, "WHATSAPP", "Lunes a Viernes", "09:00-12:00", "Sin observaciones", "Conversación", "Contacto", DateTime.Today, (string)null);
        Check(atencionId > 0 && alertaId > 0, "Piloto Asesor: registra interacción enriquecida, etiquetas, tarea, alerta y preferencia");

        // 2. Recorrido Responsable: atiende y resuelve alerta asignada
        Call(sAlertas, "CambiarEstado", sResp, 9001, alertaId, "ATENDIDA", "En revisión por responsable");
        DataRow alRes = (DataRow)Call(sAlertas, "CambiarEstado", sResp, 9001, alertaId, "RESUELTA", "Anexo validado");
        Check(Convert.ToString(alRes["Estado"]) == "RESUELTA", "Piloto Responsable: atiende y resuelve alerta con explicación");

        // 3. Recorrido Supervisor: crea etiqueta de catálogo, corrige nota con motivo auditable y verifica indicadores
        DataRow etSup = (DataRow)Call(sEtiq, "CrearEtiquetaCatalogo", sSupervisor, "Piloto Aprobado");
        Check(Convert.ToInt32(etSup["Id"]) > 0, "Piloto Supervisor: administra catálogo de etiquetas");

        tEntrada.GetProperty("Titulo").SetValue(e1, "Piloto documentos validados");
        tEntrada.GetProperty("ResumenHtml").SetValue(e1, "<h4>Revisión completada</h4><p>Aprobado</p>");
        Call(sInter, "Corregir", sSupervisor, 9001, atencionId, (byte[])inter["Version"], e1, "Cierre de revisión supervisada", Guid.NewGuid());
        DataTable cambios = (DataTable)Call(sInter, "Cambios", sSupervisor, 9001, atencionId, 0);
        Check(cambios.Rows.Count == 2, "Piloto Supervisor: corrige interacción y conserva historial completo");

        object ind = Call(sResumen, "ObtenerIndicadores", 9001, 0);
        int conv = (int)ind.GetType().GetProperty("Conversaciones").GetValue(ind, null);
        int vig = (int)ind.GetType().GetProperty("CompromisosVigentes").GetValue(ind, null);
        int alAb = (int)ind.GetType().GetProperty("AlertasManualesAbiertas").GetValue(ind, null);
        int pref = (int)ind.GetType().GetProperty("PreferenciasActivas").GetValue(ind, null);
        Check(conv == 1 && vig == 1 && alAb == 0 && pref == 1, "Piloto Resumen: indicadores finales 100% coherentes (1 conv, 1 tarea vigente, 0 alertas abiertas, 1 preferencia)");

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
