using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

internal static class Cliente360SeguridadChecks
{
    private static Type servicio, autorizacion, entrada, documentos;
    private static int checks;
    private static object Call(Type tipo, string nombre, params object[] args)
    {
        try { return tipo.GetMethod(nombre, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null,args); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
    }
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
        Console.WriteLine("OK: "+message);
    }
    private static Exception Reject<T>(Action action, string message) where T: Exception
    {
        try { action(); }
        catch(T ex) { Check(true,message); return ex; }
        throw new Exception("No rechazo: "+message);
    }
    private static object Sql(string sql)
    {
        string cs=ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        if (!cs.StartsWith("Data Source=(localdb)\\",StringComparison.Ordinal)) throw new Exception("Solo LocalDB.");
        using(var cn=new SqlConnection(cs)) using(var cmd=new SqlCommand(sql,cn)) { cn.Open(); return cmd.ExecuteScalar(); }
    }
    private static int Count(string table) { return Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo."+table)); }
    private static void RejectSql(string sql,int number,string message)
    {
        try { Sql(sql); } catch(SqlException ex) { Check(ex.Number==number,message); return; }
        throw new Exception("SQL no rechazo: "+message);
    }
    private static HttpSessionState Session(int usuario,int perfil=5)
    {
        var ctx=new HttpContext(new HttpRequest("","http://localhost/prueba",""),new HttpResponse(new StringWriter()));
        var container=new HttpSessionStateContainer(Guid.NewGuid().ToString(),new SessionStateItemCollection(),new HttpStaticObjectsCollection(),20,true,HttpCookieMode.UseCookies,SessionStateMode.InProc,false);
        SessionStateUtility.AddHttpSessionStateToContext(ctx,container);
        ctx.Session["userId"]=usuario; ctx.Session["userName"]="Usuario de prueba"; ctx.Session["tipouser"]=perfil;
        return ctx.Session;
    }
    private static object Input(int? venta=101,int? contacto=201,string resumen="Resumen original",string estado="RESUELTO",string acuerdos=null)
    {
        object data=Activator.CreateInstance(entrada);
        var campos=new Dictionary<string,object> { {"VentaId",venta},{"ContactoId",contacto},{"Canal","LLAMADA"},{"Motivo","SERVICIO_TRAMITE"},{"Titulo","Conversacion de prueba"},{"Resumen",resumen},{"Estado",estado},{"Acuerdos",acuerdos} };
        foreach(var campo in campos) entrada.GetProperty(campo.Key).SetValue(data,campo.Value,null);
        return data;
    }
    private static DataRow Read(HttpSessionState session,int cliente,int id) { return (DataRow)Call(servicio,"Obtener",session,cliente,id); }
    private static DataRow Create(HttpSessionState session,int cliente,object data,Guid operation) { return (DataRow)Call(servicio,"Registrar",session,cliente,data,operation); }
    private static DataRow Edit(HttpSessionState session,int cliente,DataRow row,object data,Guid operation,string motivo="Correccion documentada")
    { return (DataRow)Call(servicio,"Corregir",session,cliente,(int)row["AtencionId"],(byte[])row["Version"],data,motivo,operation); }
    private static DataTable Changes(HttpSessionState session,int cliente,int id,int page=0) { return (DataTable)Call(servicio,"Cambios",session,cliente,id,page); }
    private static Dictionary<string,object> Snapshot(object json) { return new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(Convert.ToString(json)); }
    public static int Main(string[] args)
    {
        try
        {
            string project=args[0], bin=Path.Combine(project,"bin");
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=> { string path=Path.Combine(bin,new AssemblyName(e.Name).Name+".dll"); return File.Exists(path)?Assembly.LoadFrom(path):null; };
            var asm=Assembly.LoadFrom(Path.Combine(bin,"AspxMvc.dll"));
            servicio=asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService",true);
            autorizacion=asm.GetType("AspxMvc.GestionTributaria.Cliente360Autorizacion",true);
            entrada=asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos",true);
            documentos=asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentosService",true);
            string migration=File.ReadAllText(Path.Combine(project,"db/20261116_004_cliente360_auditoria.sql"));
            string verify=File.ReadAllText(Path.Combine(project,"db/20261116_005_cliente360_auditoria_verificar.sql"));
            string rollback=File.ReadAllText(Path.Combine(project,"db/20261116_006_cliente360_auditoria_revertir_vacio.sql"));
            RejectSql(migration,51630,"Auditoria sin fase 02 rechazada sin cambios parciales");
            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1)); INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A'),(3,'I');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(1,5,'A','Autor'),(2,8,'A','Lector'),(3,1,'A','Administrador'),(4,5,'I','Inactivo'),(5,7,'A','Perfil siete'),(6,13,'A','Perfil trece');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit); INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100)); INSERT dbo.GTSERVICIOS VALUES(67,'IVA prueba');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso nvarchar(30)); INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1,67,'P101'),(102,2,67,'P102');
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit); INSERT dbo.GTCONTACTOS VALUES(201,1,1),(202,2,1),(203,1,0);
CREATE TABLE dbo.Tarea(tar_secuencial int PRIMARY KEY,usu_secuencial int,usu_asignado int,tar_estado nvarchar(20)); INSERT dbo.Tarea VALUES(501,1,2,'Pendiente'),(502,5,6,'Pendiente');
");
            Sql(File.ReadAllText(Path.Combine(project,"db/20260805_001_xperticia360_atenciones.sql")));
            Sql("INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,TipoAtencion,Estado,Comentario,ArchivoNombre,ArchivoRuta) VALUES(1,0,N'Actividad automática','RESUELTO',N'Evento anterior','manual.pdf','~/Uploads/Xperticia360/manual.pdf'),(2,2,N'Manual','RESUELTO',N'Gestion del segundo cliente','otro.pdf','~/Uploads/Xperticia360/otro.pdf');");
            string legacy=Convert.ToString(Sql("SELECT * FROM dbo.Xperticia360Atencion ORDER BY Id FOR XML RAW"));
            Sql(File.ReadAllText(Path.Combine(project,"db/20261116_001_cliente360_interacciones.sql")));
            Sql(verify); Sql(migration); Sql(migration); Sql(verify);
            Check(Count("Xperticia360InteraccionCambio")==0 && Convert.ToString(Sql("SELECT * FROM dbo.Xperticia360Atencion ORDER BY Id FOR XML RAW"))==legacy,"Instalacion y repeticion conservan el historial sin inventar auditorias");
            Sql(rollback); Sql(rollback);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360InteraccionCambio'"))==0,"Reversion vacia repetible conserva el modelo de fase 02");
            Sql("CREATE TABLE dbo.Xperticia360InteraccionCambio(Id varchar(20));");
            RejectSql(migration,51631,"Instalacion parcial incompatible rechazada");
            Sql("DROP TABLE dbo.Xperticia360InteraccionCambio;"); Sql(migration);
            Sql("DISABLE TRIGGER dbo.TR_Cliente360InteraccionCambio_Inmutable ON dbo.Xperticia360InteraccionCambio;");
            RejectSql(migration,51631,"Proteccion de auditoria deshabilitada requiere revision");
            Sql("ENABLE TRIGGER dbo.TR_Cliente360InteraccionCambio_Inmutable ON dbo.Xperticia360InteraccionCambio;");
            HttpSessionState u1=Session(1),u2=Session(2),admin=Session(3,1);
            Check(entrada.GetProperty("UsuarioId")==null && entrada.GetProperty("ClienteId")==null && entrada.GetProperty("ArchivoRuta")==null,"La entrada no acepta autor, propietario ni rutas desde el formulario");
            Reject<UnauthorizedAccessException>(()=>Create(null,1,Input(),Guid.NewGuid()),"Sesion ausente rechazada sin usuario sustituto");
            var expired=Session(1); expired.Remove("userName");
            Reject<UnauthorizedAccessException>(()=>Create(expired,1,Input(),Guid.NewGuid()),"Sesion incompleta rechazada aunque conserve userId");
            Reject<UnauthorizedAccessException>(()=>Create(Session(4),1,Input(),Guid.NewGuid()),"Usuario inactivo rechazado");
            Reject<UnauthorizedAccessException>(()=>Create(Session(999),1,Input(),Guid.NewGuid()),"Usuario inexistente rechazado");
            Reject<UnauthorizedAccessException>(()=>Create(u1,3,Input(),Guid.NewGuid()),"Cliente inactivo rechazado");
            Reject<UnauthorizedAccessException>(()=>Create(u1,999,Input(),Guid.NewGuid()),"Cliente inexistente rechazado");
            Check(Count("Xperticia360Atencion")==2 && Count("Xperticia360InteraccionCambio")==0,"Intentos sin permiso no escriben atenciones ni auditoria de contenido");
            Guid alta=Guid.NewGuid();
            DataRow original=Create(u1,1,Input(),alta); int id=(int)original["AtencionId"];
            Check((int)original["UsuarioId"]==1 && (int)original["ClienteId"]==1 && Convert.ToString(original["AreaRegistro"])=="Comercial","El servidor determina autor, propietario y procedencia del perfil");
            var history=Changes(u2,1,id);
            Check(history.Rows.Count==1 && Convert.ToString(history.Rows[0]["Accion"])=="ALTA" && (int)history.Rows[0]["ActorId"]==1,"Alta y auditoria confirmadas juntas; otro lector puede consultar notas compartidas");
            Check(Convert.ToString(Snapshot(history.Rows[0]["ValoresDespues"])["Comentario"])=="Resumen original" && history.Rows[0]["ValoresAntes"]==DBNull.Value,"La primera instantanea conserva el original sin anterior inventado");
            Check((int)Read(u2,1,id)["AtencionId"]==id,"Lector de otra area conserva acceso compartido");
            var denied=Reject<UnauthorizedAccessException>(()=>Read(u2,2,id),"Identificador valido bajo cliente diferente no revela la nota");
            var missing=Reject<UnauthorizedAccessException>(()=>Read(u2,1,99999),"Identificador inexistente rechazado");
            Check(denied.Message==missing.Message,"Los errores no permiten distinguir existencia de un registro ajeno");
            Reject<UnauthorizedAccessException>(()=>Changes(admin,2,id),"Administracion tampoco elude el cliente de la nota o sus versiones");
            Reject<UnauthorizedAccessException>(()=>Edit(u2,1,original,Input(resumen:"Cambio ajeno"),Guid.NewGuid()),"Un lector no corrige la conversacion de otro autor");
            Reject<UnauthorizedAccessException>(()=>Edit(Session(5,1),1,original,Input(),Guid.NewGuid()),"Perfil siete no se convierte en administrador por una sesion antigua");
            Reject<UnauthorizedAccessException>(()=>Edit(Session(6,1),1,original,Input(),Guid.NewGuid()),"Perfil trece no se convierte en administrador");
            Reject<UnauthorizedAccessException>(()=>Edit(u1,2,original,Input(),Guid.NewGuid()),"Autor tampoco puede mover una conversacion cambiando el cliente de contexto");
            Reject<UnauthorizedAccessException>(()=>Call(servicio,"Corregir",admin,1,1,new byte[8],Input(),"Intento",Guid.NewGuid()),"Evento automatico o gestion antigua sin extension no se edita como conversacion nueva");
            Check((int)Create(u1,1,Input(),alta)["AtencionId"]==id && Count("Xperticia360InteraccionCambio")==1,"Reintentar un alta devuelve el registro sin duplicar su auditoria");
            Reject<UnauthorizedAccessException>(()=>Create(u2,1,Input(),alta),"Reutilizar la operacion de otro usuario no revela su resultado");
            Reject<UnauthorizedAccessException>(()=>Create(u1,2,Input(102,202),alta),"Reutilizar una operacion en otro cliente no devuelve datos cruzados");
            Reject<UnauthorizedAccessException>(()=>Create(u1,1,Input(102),Guid.NewGuid()),"Venta de otro cliente rechazada en el limite de escritura");
            Reject<UnauthorizedAccessException>(()=>Create(u1,1,Input(contacto:202),Guid.NewGuid()),"Contacto de otro cliente rechazado");
            Reject<UnauthorizedAccessException>(()=>Create(u1,1,Input(contacto:203),Guid.NewGuid()),"Contacto retirado no puede vincularse");
            Reject<InvalidOperationException>(()=>Create(u1,1,Input(),Guid.Empty),"Operacion sin identidad rechazada");
            Reject<InvalidOperationException>(()=>Edit(u1,1,original,Input(),Guid.NewGuid(),"   "),"Correccion sin motivo rechazada");
            DataRow corrected=Edit(u1,1,original,Input(resumen:"Resumen corregido"),Guid.NewGuid());
            Check((int)corrected["UsuarioId"]==1 && corrected["FechaAtencion"].Equals(original["FechaAtencion"]) && corrected["FechaRegistroUtc"].Equals(original["FechaRegistroUtc"]),"La correccion conserva autor y fechas originales");
            history=Changes(u2,1,id); var cambio=history.Rows[0];
            Check(Convert.ToString(Snapshot(cambio["ValoresAntes"])["Comentario"])=="Resumen original" && Convert.ToString(Snapshot(cambio["ValoresDespues"])["Comentario"])=="Resumen corregido" && Convert.ToString(cambio["Motivo"])=="Correccion documentada","Correccion preserva valores anteriores, nuevos y motivo");
            Check(((byte[])cambio["VersionAnterior"]).SequenceEqual((byte[])original["Version"]) && ((byte[])cambio["VersionNueva"]).SequenceEqual((byte[])corrected["Version"]),"La auditoria usa la version final despues de escribir contenido y metadata");
            Reject<InvalidOperationException>(()=>Edit(u1,1,original,Input(resumen:"Version vieja"),Guid.NewGuid()),"Una version obsoleta no sobreescribe otra correccion");
            Guid adminOp=Guid.NewGuid();
            corrected=Edit(admin,1,corrected,Input(resumen:"Correccion administrativa"),adminOp);
            Check((int)corrected["UsuarioId"]==1 && (int)Changes(u1,1,id).Rows[0]["ActorId"]==3,"Administracion corrige conservando el autor y registrando su propia identidad como actor");
            int total=Count("Xperticia360InteraccionCambio");
            Edit(admin,1,corrected,Input(),adminOp);
            Check(Count("Xperticia360InteraccionCambio")==total,"Reintentar una correccion no agrega otra version");
            Sql("UPDATE dbo.Usuario SET tipoUsuario=5 WHERE usu_secuencial=3;");
            Reject<UnauthorizedAccessException>(()=>Edit(admin,1,corrected,Input(),Guid.NewGuid()),"Quitar administracion en la base revoca inmediatamente la correccion ajena");
            Sql("UPDATE dbo.Usuario SET tipoUsuario=1 WHERE usu_secuencial=3; UPDATE dbo.Usuario SET usu_estado='I' WHERE usu_secuencial=2;");
            Reject<UnauthorizedAccessException>(()=>Read(u2,1,id),"Desactivar al usuario revoca lectura aunque la sesion siga abierta");
            Reject<UnauthorizedAccessException>(()=>Changes(u2,1,id),"La revocacion tambien impide leer instantaneas anteriores");
            Sql("UPDATE dbo.Usuario SET usu_estado='A' WHERE usu_secuencial=2; UPDATE dbo.CLIENTES SET estado='I' WHERE codCliente=1;");
            Reject<UnauthorizedAccessException>(()=>Read(admin,1,id),"La baja del cliente se revalida incluso para administracion");
            Sql("UPDATE dbo.CLIENTES SET estado='A' WHERE codCliente=1;");
            corrected=Edit(u1,1,corrected,Input(estado:"EN_SEGUIMIENTO",acuerdos:"Llamar el lunes"),Guid.NewGuid());
            corrected=Edit(u1,1,corrected,Input(estado:"RESUELTO"),Guid.NewGuid());
            Check(corrected["Acuerdos"]==DBNull.Value && Convert.ToString(corrected["Estado"])=="RESUELTO","Resolver seguimiento y retirar su acuerdo se confirma de forma atomica");
            Check((int)Create(u2,2,Input(102,202),Guid.NewGuid())["ClienteId"]==2,"El segundo cliente admite sus propias conversaciones y relaciones");
            Check(Create(u2,1,Input(null,null),Guid.NewGuid())["VentaId"]==DBNull.Value,"Conversacion general no inventa una venta");
            var futura=Input(); entrada.GetProperty("FechaConversacion").SetValue(futura,DateTimeOffset.UtcNow.AddDays(1),null);
            Reject<InvalidOperationException>(()=>Create(u1,1,futura,Guid.NewGuid()),"Conversacion futura rechazada antes de escribir");
            var larga=Input(); entrada.GetProperty("Titulo").SetValue(larga,new string('x',121),null);
            Reject<InvalidOperationException>(()=>Create(u1,1,larga,Guid.NewGuid()),"Los limites no truncan contenido silenciosamente");
            // Un fallo real en la auditoria debe revertir tanto el alta como la correccion.
            Sql("CREATE TRIGGER dbo.TR_PruebaFalloAudit ON dbo.Xperticia360InteraccionCambio AFTER INSERT AS THROW 51999,N'SECRETO_PRUEBA C:\\privado\\ruta.sql',1;");
            int notesBefore=Count("Xperticia360Atencion"),changesBefore=Count("Xperticia360InteraccionCambio");
            var log=new StringWriter(); var listener=new TextWriterTraceListener(log); Trace.Listeners.Add(listener);
            var failure=Reject<InvalidOperationException>(()=>Create(u1,1,Input(),Guid.NewGuid()),"Fallo de auditoria impide confirmar el alta");
            Reject<InvalidOperationException>(()=>Edit(u1,1,corrected,Input(resumen:"Cambio que debe revertirse"),Guid.NewGuid()),"Fallo de auditoria tambien revierte la correccion");
            Trace.Flush(); Trace.Listeners.Remove(listener); listener.Dispose();
            Check(Count("Xperticia360Atencion")==notesBefore && Count("Xperticia360InteraccionCambio")==changesBefore && ((byte[])Read(u1,1,id)["Version"]).SequenceEqual((byte[])corrected["Version"]),"Sin atenciones huerfanas, versiones parciales ni auditorias incompletas");
            Check(failure.GetType().Name=="Cliente360PersistenciaException" && !failure.ToString().Contains("SECRETO_PRUEBA") && !log.ToString().Contains("SECRETO_PRUEBA") && !log.ToString().Contains("Resumen"),"Error de persistencia clasificado sin exponer contenido, SQL ni rutas privadas");
            Sql("DROP TRIGGER dbo.TR_PruebaFalloAudit;");
            RejectSql("UPDATE dbo.Xperticia360InteraccionCambio SET FechaUtc=DATEADD(SECOND,1,FechaUtc)",51632,"No se reemplaza una auditoria anterior");
            RejectSql("DELETE dbo.Xperticia360InteraccionCambio",51632,"No se borra el historial");
            RejectSql(rollback,51633,"Reversion con auditoria conserva los datos");
            Sql(migration);
            Check(Count("Xperticia360InteraccionCambio")==changesBefore,"Repetir la migracion con auditoria no cambia el historial");
            for(int i=0;i<26;i++) corrected=Edit(u1,1,corrected,Input(resumen:"Revision "+i),Guid.NewGuid());
            Check(Changes(u2,1,id).Rows.Count==25 && Changes(u2,1,id,1).Rows.Count>0,"El historial autorizado se pagina en SQL a 25 cambios");
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idCliente=2 WHERE sec=101; UPDATE dbo.GTCONTACTOS SET idCliente=2 WHERE sec=201;");
            corrected=Edit(u1,1,corrected,Input(resumen:"Referencia historica conservada"),Guid.NewGuid());
            Check((int)corrected["ClienteId"]==1 && (int)corrected["VentaId"]==101 && !corrected.Table.Columns.Contains("Servicio"),"Referencia reasignada conserva su historia sin revelar datos actuales de otro cliente");
            Reject<UnauthorizedAccessException>(()=>Create(u1,1,Input(),Guid.NewGuid()),"Reasignar un padre impide volver a vincularlo desde el cliente anterior");
            var doc=(DataRow)Call(autorizacion,"ObtenerDocumento",u1,1,"GESTION",1L);
            Check(Convert.ToString(doc["Nombre"])=="manual.pdf","La consulta documental reutiliza el catalogo original");
            Reject<InvalidOperationException>(()=>Call(autorizacion,"ObtenerDocumento",u1,1,"GESTION",2L),"Un ID documental del segundo cliente no se abre en el primero");
            Reject<InvalidOperationException>(()=>Call(autorizacion,"ObtenerDocumento",u1,1,"../../Web.config",1L),"Una ruta no se acepta como origen documental");
            Reject<UnauthorizedAccessException>(()=>Call(autorizacion,"ObtenerDocumento",Session(4),1,"GESTION",1L),"Usuario inactivo tampoco consulta documentos mediante el nuevo limite");
            Sql(@"CREATE TABLE dbo.GTLiquidacionDevolucion(Id int PRIMARY KEY,VentaId int,Estado varchar(30)); INSERT dbo.GTLiquidacionDevolucion VALUES(801,102,'PENDIENTE');
CREATE TABLE dbo.GTLiquidacionDevolucionDocumento(Id int PRIMARY KEY,LiquidacionId int,TipoDocumento varchar(50),NombreArchivo nvarchar(100),RutaArchivo nvarchar(500),FechaRegistro datetime,UsuarioRegistro int,HashSha256 varchar(64));
INSERT dbo.GTLiquidacionDevolucionDocumento VALUES(901,801,'RESOLUCION','reservado.pdf','~/App_Data/LiquidacionesDevolucion/reservado.pdf',GETDATE(),3,NULL);");
            Check(!((DataTable)Call(documentos,"Listar",2,1,0)).AsEnumerable().Any(r=>Convert.ToString(r["Origen"])=="LIQUIDACION"),"El listado conserva las restricciones del repositorio de liquidaciones");
            Reject<InvalidOperationException>(()=>Call(autorizacion,"ObtenerDocumento",u1,2,"LIQUIDACION",901L),"El visor aplica la misma restriccion documental que el listado");
            Check(Convert.ToString(((DataRow)Call(autorizacion,"ObtenerDocumento",admin,2,"LIQUIDACION",901L))["Nombre"])=="reservado.pdf","Un perfil autorizado conserva la consulta del documento original");
            var sinSesion=new HttpContext(new HttpRequest("","http://localhost/GestionTributaria/Cliente360Documento.ashx","t=alterado"),new HttpResponse(new StringWriter()));
            ((IHttpHandler)Activator.CreateInstance(asm.GetType("AspxMvc.GestionTributaria.Cliente360Documento",true))).ProcessRequest(sinSesion);
            Check(sinSesion.Response.StatusCode==401,"El handler real devuelve 401 antes de procesar un enlace sin sesion");
            var incompleta=new HttpContext(new HttpRequest("","http://localhost/GestionTributaria/Cliente360Documento.ashx","t=alterado"),new HttpResponse(new StringWriter()));
            SessionStateUtility.AddHttpSessionStateToContext(incompleta,new HttpSessionStateContainer(Guid.NewGuid().ToString(),new SessionStateItemCollection(),new HttpStaticObjectsCollection(),20,true,HttpCookieMode.UseCookies,SessionStateMode.InProc,false));
            incompleta.Session["userId"]=1;
            ((IHttpHandler)Activator.CreateInstance(asm.GetType("AspxMvc.GestionTributaria.Cliente360Documento",true))).ProcessRequest(incompleta);
            Check(incompleta.Response.StatusCode==401,"El handler real no acepta una sesion incompleta con solo userId");
            string url=(string)Call(documentos,"CrearEnlace",1,1,"GESTION",1L,""); string token=url.Substring(url.IndexOf("?t=",StringComparison.Ordinal)+3);
            Reject<InvalidOperationException>(()=>Call(documentos,"LeerEnlace",token,2),"URL documental no se puede reutilizar desde otra sesion");
            Reject<InvalidOperationException>(()=>Call(documentos,"LeerEnlace",token.Substring(0,token.Length-4)+"AAAA",1),"URL documental manipulada rechazada");
            Call(autorizacion,"ExigirTarea",u1,1,501); Call(autorizacion,"ExigirTarea",u2,1,501); Call(autorizacion,"ExigirTarea",admin,1,502);
            Check(true,"Creador, responsable y administracion conservan acceso legitimo a la tarea");
            Reject<UnauthorizedAccessException>(()=>Call(autorizacion,"ExigirTarea",u1,1,502),"Acceso a Cliente 360 no concede agendas ajenas");
            Reject<UnauthorizedAccessException>(()=>Call(autorizacion,"ExigirTarea",admin,1,999),"Administrador tampoco puede vincular tareas inexistentes");
            Call(autorizacion,"ExigirResponsable",u1,1,6);
            Check(true,"Se permite asignacion futura a un responsable activo de otra area");
            Reject<UnauthorizedAccessException>(()=>Call(autorizacion,"ExigirResponsable",u1,1,4),"Responsable inactivo rechazado");
            Reject<UnauthorizedAccessException>(()=>Call(autorizacion,"ExigirResponsable",u1,1,999),"Responsable inexistente rechazado");
            // Dos confirmaciones concurrentes de una misma operacion mantienen una sola alta.
            Guid concurrent=Guid.NewGuid();
            var a=Task.Run(()=>Create(Session(1),1,Input(null,null),concurrent));
            var b=Task.Run(()=>Create(Session(1),1,Input(null,null),concurrent));
            Task.WaitAll(a,b);
            Check((int)a.Result["AtencionId"]==(int)b.Result["AtencionId"] && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360InteraccionCambio WHERE OperacionId='"+concurrent+"'"))==1,"Confirmaciones concurrentes no duplican interaccion ni auditoria");
            Console.WriteLine("Verificaciones completadas: "+checks);
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
