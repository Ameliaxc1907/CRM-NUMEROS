using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.SessionState;
using AspxMvc.Datos;

internal static class Cliente360Checks
{
    private static string connection;
    private static int checks;
    private static readonly Type Activities = typeof(DB_9AE444_facturacionAvEntities).Assembly.GetType("AspxMvc.Cliente360ActividadService", true);

    private static object Call(string method, params object[] args)
    {
        return Activities.GetMethods(BindingFlags.Static | BindingFlags.NonPublic).Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args);
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAIL: " + name);
        checks++; Console.WriteLine("PASS: " + name);
    }

    private static object Sql(string text, params SqlParameter[] parameters)
    {
        using (var cn = new SqlConnection(connection))
        using (var command = new SqlCommand(text, cn))
        {
            command.Parameters.AddRange(parameters); cn.Open(); return command.ExecuteScalar();
        }
    }

    private static int Count(int cliente)
    {
        return Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE ClienteId=@cliente", new SqlParameter("@cliente", cliente)));
    }

    private static void Strings(DB_9AE444_facturacionAvEntities db, object entity)
    {
        var values = db.Entry(entity).CurrentValues;
        foreach (string name in values.PropertyNames)
            if (entity.GetType().GetProperty(name).PropertyType == typeof(string) && values[name] == null) values[name] = "A";
    }

    public static int Run(string isolatedConnection, string projectRoot)
    {
        connection = isolatedConnection;
        var settings = new SqlConnectionStringBuilder(connection);
        if (settings.DataSource != @"(localdb)\MSSQLLocalDB" || !System.Text.RegularExpressions.Regex.IsMatch(settings.InitialCatalog, "^CRM_Revision_Checks_[0-9a-f]{32}$"))
            throw new InvalidOperationException("Estas pruebas requieren una base LocalDB temporal exclusiva.");
        HttpContext.Current = new HttpContext(new HttpRequest("", "http://localhost/cliente360-checks", ""), new HttpResponse(new StringWriter()));
        var session = new HttpSessionStateContainer("cliente360", new SessionStateItemCollection(), new HttpStaticObjectsCollection(),
            20, true, HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        SessionStateUtility.AddHttpSessionStateToContext(HttpContext.Current, session);
        HttpContext.Current.Session["userId"] = 1;
        Sql("INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(1,'Admin de prueba','A',1),(2,'Servicio de prueba','A',5); INSERT GTSERVICIOS(idServicio,descripcion) VALUES(54,'FACTURACION ELECTRONICA');");
        int cliente, otroCliente;
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new CLIENTES { nombreRazonSocial = "Cliente de auditoría", numeroIdentificacion = "0000000001", estado = "A" };
            db.CLIENTES.Add(entity); Strings(db, entity);
            Check(db.SaveChanges() == 1, "Guardar conserva la cantidad de entidades de negocio afectadas");
            cliente = entity.codCliente;
            Check(cliente > 0 && Count(cliente) == 1, "La creación del cliente se registra con su identificador definitivo");
            Check(db.SaveChanges() == 0 && Count(cliente) == 1, "Guardar sin cambios no duplica actividades");
            entity.nombreRazonSocial = "Nombre actualizado";
            db.SaveChanges();
            Check(Count(cliente) == 2, "La edición del cliente se registra automáticamente");
            var other = new CLIENTES { nombreRazonSocial = "Segundo cliente", numeroIdentificacion = "0000000002", estado = "A" };
            db.CLIENTES.Add(other); Strings(db, other); db.SaveChanges(); otroCliente = other.codCliente;
        }
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE ClienteId=@cliente AND UsuarioId=1 AND Estado='RESUELTO'", new SqlParameter("@cliente", cliente))) == Count(cliente),
            "El historial conserva el usuario responsable y el estado automático");
        const string secret = "CREDENCIAL_FICTICIA_NO_PUBLICAR_EN_HISTORIAL";
        int before = Count(cliente), credential;
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new CLIENTEPASSWORD { idCliente = cliente, Institucion = "SRI", NombreUsuario = "prueba", Password = secret };
            db.CLIENTEPASSWORD.Add(entity); Strings(db, entity); db.SaveChanges(); credential = entity.sec;
        }
        Check(Count(cliente) == before + 1 && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE Comentario LIKE @secreto", new SqlParameter("@secreto", "%" + secret + "%"))) == 0,
            "Las credenciales generan actividad sin copiar contraseñas al historial");
        using (var db = new DB_9AE444_facturacionAvEntities()) { db.CLIENTEPASSWORD.Remove(db.CLIENTEPASSWORD.Single(c => c.sec == credential)); db.SaveChanges(); }
        Check(Count(cliente) == before + 2, "La eliminación conserva la relación con el cliente antes de borrar el registro");
        int venta;
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new GTCLIENTESSERVICIOS { idCliente = cliente, idServicio = 54, idUser = 1, estado = "PROCESADO", estadoProceso = 10, estadoEliminado = "NO" };
            db.GTCLIENTESSERVICIOS.Add(entity); Strings(db, entity); db.SaveChanges(); venta = entity.sec;
        }
        before = Count(cliente);
        using (var db = new DB_9AE444_facturacionAvEntities())
        using (var tx = db.Database.BeginTransaction())
        {
            db.GTCLIENTESSERVICIOS.Single(v => v.sec == venta).Detalle = "Cambio que será revertido";
            db.SaveChanges(); tx.Rollback();
        }
        Check(Count(cliente) == before, "Una transacción revertida no deja actividades fantasma");
        bool failed = false;
        try { using (var db = new DB_9AE444_facturacionAvEntities()) { db.CLIENTES.Single(c => c.codCliente == cliente).nombreRazonSocial = new string('X', 4000); db.SaveChanges(); } }
        catch (Exception) { failed = true; }
        Check(failed && Count(cliente) == before, "Un guardado fallido no se registra como completado");
        int contact;
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new GTCONTACTOS { idCliente = cliente, estado = true };
            db.GTCONTACTOS.Add(entity); Strings(db, entity); db.SaveChangesAsync().GetAwaiter().GetResult(); contact = entity.sec;
        }
        Check(Count(cliente) == before + 1, "Los guardados asíncronos también se enlazan automáticamente");
        before = Count(cliente);
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new GTSERVICIODEVREQ { idClientesServicios = venta, idDevolucionRequisitos = 1, estado = true };
            db.GTSERVICIODEVREQ.Add(entity); db.SaveChanges();
        }
        Check(Count(cliente) == before + 1, "Los requisitos resuelven el cliente a través de la venta");
        before = Count(cliente);
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var entity = new GTINICIAL { idCli = cliente, idServicio = 99999 };
            db.GTINICIAL.Add(entity); Strings(db, entity); db.SaveChanges();
        }
        Check(Count(cliente) == before + 1, "Los datos de renta usan el cliente real y no confunden el catálogo de servicios con una venta");
        before = Count(cliente); int otherBefore = Count(otroCliente);
        using (var db = new DB_9AE444_facturacionAvEntities()) { db.GTCLIENTESSERVICIOS.Single(v => v.sec == venta).idCliente = otroCliente; db.SaveChanges(); }
        Check(Count(cliente) == before + 1 && Count(otroCliente) == otherBefore + 1, "Cambiar el cliente de una venta deja trazabilidad en ambos clientes");
        using (var db = new DB_9AE444_facturacionAvEntities()) { db.GTCLIENTESSERVICIOS.Single(v => v.sec == venta).idCliente = cliente; db.SaveChanges(); }
        before = Count(cliente);
        var legacy = new AspxMvc.Clases.sqlMetodos();
        Check(legacy.EjecutarComando("UPDATE GTCONTACTOS SET estado='false' WHERE sec=@id", new[] { new SqlParameter("@id", contact) }) == 1 && Count(cliente) == before + 1,
            "Los comandos SQL antiguos registran los cambios exitosos");
        before = Count(cliente);
        var result = legacy.EjecutarConsulta("UPDATE GTCONTACTOS SET estado='true' WHERE sec=" + contact, null);
        Check(result.Tables.Count == 0 && Count(cliente) == before + 1, "Las consultas antiguas que actualizan datos conservan su contrato y registran la actividad");
        before = Count(cliente);
        legacy.EjecutarComando("UPDATE GTCONTACTOS SET estado='false' WHERE sec=2147483647", null);
        Check(Count(cliente) == before, "Un comando que no modifica filas no crea actividades");
        using (var cn = new SqlConnection(connection))
        {
            cn.Open();
            before = Count(cliente);
            Call("Registrar", cn, null, cliente, 1, "Estado externo de prueba", "Referencia única de prueba", true);
            Call("Registrar", cn, null, cliente, 1, "Estado externo de prueba", "Referencia única de prueba", true);
            Check(Count(cliente) == before + 1, "Repetir una consulta externa idéntica no duplica el evento");
            using (var tx = cn.BeginTransaction()) { Call("RegistrarVenta", cn, tx, venta, 1, "Evento revertido"); tx.Rollback(); }
            Check(Count(cliente) == before + 1, "El registro SQL comparte la transacción de origen");
        }
        before = Count(cliente);
        var message = new MimeKit.MimeMessage { MessageId = "cliente360-prueba@example.invalid", Subject = "Prueba local", Date = DateTimeOffset.Now, Body = new MimeKit.TextPart("plain") { Text = "No se envía ningún correo" } };
        message.From.Add(new MimeKit.MailboxAddress("Prueba", "origen@example.invalid"));
        message.To.Add(new MimeKit.MailboxAddress("Prueba", "destino@example.invalid"));
        Type mail = Activities.Assembly.GetType("AspxMvc.GestionTributaria.ClienteCorreoService", true);
        var prepare = mail.GetMethod("PrepararEnvio", BindingFlags.Static | BindingFlags.NonPublic);
        prepare.Invoke(null, new object[] { 1, venta, "origen@example.invalid", message });
        prepare.Invoke(null, new object[] { 1, venta, "origen@example.invalid", message });
        Check(Count(cliente) == before + 1, "La preparación idempotente del correo se registra una sola vez sin enviarlo");
        var mark = mail.GetMethod("MarcarEnvio", BindingFlags.Static | BindingFlags.NonPublic);
        mark.Invoke(null, new object[] { "origen@example.invalid", message.MessageId, "ENVIADO" });
        mark.Invoke(null, new object[] { "origen@example.invalid", message.MessageId, "ENVIADO" });
        Check(Count(cliente) == before + 2, "El cambio de estado del correo se registra sin duplicar confirmaciones");
        Sql("CREATE TABLE ComercialOportunidad(Id INT PRIMARY KEY,ClienteId INT); CREATE TABLE ServicioClienteSeguimiento(Id INT PRIMARY KEY,ClienteId INT); INSERT ComercialOportunidad VALUES(1," + cliente + "); INSERT ServicioClienteSeguimiento VALUES(1," + otroCliente + ");");
        before = Count(cliente); otherBefore = Count(otroCliente);
        using (var cn = new SqlConnection(connection)) { cn.Open(); Call("RegistrarOportunidad", cn, null, 1, 1, "Actividad comercial de prueba", false); Call("RegistrarOportunidad", cn, null, 1, 1, "Atención de prueba", true); }
        Check(Count(cliente) == before + 1 && Count(otroCliente) == otherBefore + 1, "Comercial y Servicio al Cliente resuelven su propio cliente sin mezclar identificadores");
        Sql("ALTER TABLE dbo.CobranzaPago ADD IdPago INT NULL,IdCliente INT NULL;");
        Sql("INSERT dbo.CobranzaPago(IdPago,IdCliente,IdDocumentoCartera,MontoPagado,Estado) VALUES(1,@cliente,1,12.50,'REGISTRADO')", new SqlParameter("@cliente", cliente));
        before = Count(cliente);
        using (var cn = new SqlConnection(connection))
        {
            cn.Open();
            Call("RegistrarCobranza", cn, null, "CobranzaPago", 1, 1, "CREAR", "Monto: 12.50. Referencia: COMPROBANTE-PRUEBA.");
            Call("RegistrarCobranza", cn, null, "GTCLIENTESSERVICIOS", venta, 1, "CAMBIO_ESTADO", "Nuevo: gestionado.");
        }
        Check(Count(cliente) == before + 2, "Cobranza vincula pagos y cambios de estado de ventas al cliente");
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE ClienteId=@cliente AND Comentario LIKE N'%12.50%COMPROBANTE-PRUEBA%'", new SqlParameter("@cliente", cliente))) == 1,
            "La actividad de cobranza conserva montos y referencias");
        CheckWorker(projectRoot, cliente);
        Console.WriteLine("COMPLETADO: " + checks + " comprobaciones de Cliente 360 en LocalDB aislada.");
        return 0;
    }

    private static void CheckWorker(string projectRoot, int cliente)
    {
        string source = File.ReadAllText(Path.GetFullPath(Path.Combine(projectRoot, "..", "ApiTramites", "CrmWorker", "SeguimientoCrmSqlService.cs")));
        int method = source.IndexOf("private static async Task RegistrarActividad360Async", StringComparison.Ordinal);
        const string startMarker = "const string sql = @\"";
        int start = source.IndexOf(startMarker, method, StringComparison.Ordinal) + startMarker.Length;
        string sql = source.Substring(start, source.IndexOf("\";", start, StringComparison.Ordinal) - start);
        Sql("CREATE TABLE GTSEGUIMIENTOTRAMITES(sec INT PRIMARY KEY,idCliente INT,estadoSri NVARCHAR(100),estadoCrm NVARCHAR(100),nroProvidencia NVARCHAR(100),nroContestacion NVARCHAR(100),valorAprobado DECIMAL(18,2),valorAprobadoIntereses DECIMAL(18,2)); INSERT GTSEGUIMIENTOTRAMITES(sec,idCliente,estadoSri,estadoCrm) VALUES(1," + cliente + ",'NOTIFICADO','EN_SEGUIMIENTO');");
        int before = Count(cliente);
        Sql(sql, new SqlParameter("@seguimiento", 1), new SqlParameter("@accion", "Prueba de worker"), new SqlParameter("@detalle", ""));
        Sql(sql, new SqlParameter("@seguimiento", 1), new SqlParameter("@accion", "Prueba de worker"), new SqlParameter("@detalle", ""));
        Check(Count(cliente) == before + 1, "El SQL real del worker SRI registra el estado una sola vez por resultado");
        Sql("UPDATE GTSEGUIMIENTOTRAMITES SET estadoSri='PROVIDENCIA',nroProvidencia='PRUEBA-001' WHERE sec=1");
        Sql(sql, new SqlParameter("@seguimiento", 1), new SqlParameter("@accion", "Prueba de worker"), new SqlParameter("@detalle", ""));
        Check(Count(cliente) == before + 2, "Una nueva providencia o cambio SRI sí agrega otra actividad");
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE UsuarioId=0 AND Comentario LIKE N'%Prueba de worker%'")) == 2,
            "Las acciones del worker se identifican como Sistema y no se atribuyen a otro usuario");
    }
}
