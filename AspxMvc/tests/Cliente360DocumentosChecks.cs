using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using OfficeOpenXml;

internal static class Cliente360DocumentosChecks
{
    private static Type servicio;
    private static int checks;
    private static object Call(string nombre, params object[] args)
    {
        try { return servicio.GetMethod(nombre, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
    }
    private static void Check(bool ok, string mensaje)
    {
        if (!ok) throw new Exception(mensaje);
        checks++;
        Console.WriteLine("OK: " + mensaje);
    }
    private static void Rechaza(Action accion, string mensaje)
    {
        bool fallo = false;
        try { accion(); } catch (InvalidOperationException) { fallo = true; }
        Check(fallo, mensaje);
    }
    private static void Sql(string sql)
    {
        using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString))
        using (var cmd = new SqlCommand(sql, cn)) { cn.Open(); cmd.ExecuteNonQuery(); }
    }
    private static DataTable Listar(int cliente, int usuario, int pagina) { return (DataTable)Call("Listar", cliente, usuario, pagina); }

    public static int Main(string[] args)
    {
        try
        {
            string bin = args[0], temporal = args[1];
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
                string ruta = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(ruta) ? Assembly.LoadFrom(ruta) : null;
            };
            var assembly = Assembly.LoadFrom(Path.Combine(bin, "AspxMvc.dll"));
            servicio = assembly.GetType("AspxMvc.GestionTributaria.Cliente360DocumentosService", true);
            Sql(@"
CREATE TABLE CLIENTES(codCliente int PRIMARY KEY,estado varchar(1)); INSERT CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT Usuario VALUES(54,1,'A','Administrador'),(55,1,'I','Inactivo'),(56,5,'A','Comercial');
CREATE TABLE GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100)); INSERT GTSERVICIOS VALUES(67,'IVA naturales');
CREATE TABLE GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso varchar(50),idUser int,asignacionUsuario int,
 estadoProceso int,estado varchar(30),estadoEliminado varchar(5),ContratoArchivoNombre varchar(100),ContratoArchivoRuta varchar(500),FechaContratoCarga datetime,UsuarioContratoCarga int);
INSERT GTCLIENTESSERVICIOS VALUES(101,1,67,'P101',54,54,6,'PROCESADO','NO','contrato.pdf','~/archivosContratos/firmados/contrato.pdf',GETDATE(),54),
 (102,2,67,'P102',54,54,6,'PROCESADO','NO',NULL,NULL,NULL,NULL);
CREATE TABLE Xperticia360Atencion(Id int IDENTITY PRIMARY KEY,ClienteId int,ArchivoNombre varchar(100),ArchivoRuta varchar(500),FechaAtencion datetime,UsuarioId int,TipoAtencion nvarchar(100),Estado varchar(30),Comentario nvarchar(2000));
SET IDENTITY_INSERT Xperticia360Atencion ON;
DECLARE @n int=1; WHILE @n<=31 BEGIN INSERT Xperticia360Atencion(Id,ClienteId,ArchivoNombre,ArchivoRuta,FechaAtencion,UsuarioId,TipoAtencion,Estado,Comentario) VALUES(@n,1,'manual.pdf','~/Uploads/Xperticia360/manual.pdf',GETDATE(),54,'Manual','RESUELTO','Sin venta relacionada'); SET @n+=1; END;
INSERT Xperticia360Atencion(Id,ClienteId,ArchivoNombre,ArchivoRuta,FechaAtencion,UsuarioId,TipoAtencion,Estado,Comentario) VALUES(50,1,'aceptacion.pdf','~/Uploads/Xperticia360/aceptacion.pdf',GETDATE(),54,N'Actividad automática','RESUELTO',N'Autorización firmada - Negociación con Números. Venta #101.'),
 (51,2,'otro.pdf','~/Uploads/Xperticia360/otro.pdf',GETDATE(),54,'Manual','RESUELTO','Otro cliente');
SET IDENTITY_INSERT Xperticia360Atencion OFF;
ALTER TABLE Xperticia360Atencion ADD ArchivoTipo varchar(100),ArchivoTamanoBytes int;
CREATE TABLE GTORDENESDEVOLUCIONES(Id int PRIMARY KEY,VentaId int,FechaActualizacion datetime,ActualizadoPor int,Estado varchar(30));
INSERT GTORDENESDEVOLUCIONES VALUES(201,101,GETDATE(),54,'PROCESAR'),(202,102,GETDATE(),54,'PROCESAR');
CREATE TABLE GTExpedienteDevolucionDocumento(Id int PRIMARY KEY,OrdenId int,TipoDocumento varchar(50),NombreArchivo varchar(100),RutaArchivo varchar(500),FechaCarga datetime,UsuarioCarga int,EstadoDocumento varchar(30),HashSha256 varchar(64));
INSERT GTExpedienteDevolucionDocumento VALUES(11,201,'ANEXO_SUSTENTO','104.pdf','~/Documentos/OrdenesDevoluciones/201/104.pdf',GETDATE(),54,'VALIDADO',NULL),
 (12,202,'ANEXO_SUSTENTO','privado.pdf','~/Documentos/OrdenesDevoluciones/202/privado.pdf',GETDATE(),54,'VALIDADO',NULL);
CREATE TABLE GTOrdenDevolucionHistorial(Id int PRIMARY KEY,OrdenId int,Etapa varchar(30),Evidencia varchar(500),Fecha datetime,UsuarioId int);
INSERT GTOrdenDevolucionHistorial VALUES(21,201,'ACEPTADA','~/Documentos/OrdenesDevoluciones/evidencia.pdf',GETDATE(),54);
CREATE TABLE CobranzaDocumento(IdDocumentoCartera int PRIMARY KEY,IdCliente int,OrigenDocumento varchar(50),IdOrigen int);
INSERT CobranzaDocumento VALUES(401,1,'GTCLIENTESSERVICIOS',101);
CREATE TABLE CobranzaPago(IdPago int PRIMARY KEY,IdCliente int,IdDocumentoCartera int,Estado varchar(30));
INSERT CobranzaPago VALUES(501,1,401,'REGISTRADO'),(502,2,401,'REGISTRADO');
CREATE TABLE CobranzaComprobante(IdComprobante int PRIMARY KEY,IdPago int,NombreArchivo varchar(100),RutaArchivo varchar(500),FechaCarga datetime,UsuarioCarga int);
INSERT CobranzaComprobante VALUES(601,501,'pago.pdf','~/archivosCobranza/comprobantes/pago.pdf',GETDATE(),54),
 (602,502,'inconsistente.pdf','~/archivosCobranza/comprobantes/inconsistente.pdf',GETDATE(),54);
CREATE TABLE CobranzaPagoValidacion(IdValidacion int PRIMARY KEY,IdCliente int,IdDocumentoCartera int,NombreArchivo varchar(100),RutaArchivo varchar(500),FechaRegistro datetime,UsuarioRegistro int,Estado varchar(30));
INSERT CobranzaPagoValidacion VALUES(1001,1,401,'pago-validar.pdf','~/archivosCobranza/comprobantes/pago-validar.pdf',GETDATE(),54,'STAND_BY');
CREATE TABLE GTLiquidacionDevolucion(Id int PRIMARY KEY,VentaId int,Estado varchar(30)); INSERT GTLiquidacionDevolucion VALUES(701,101,'ACEPTADA');
CREATE TABLE GTLiquidacionDevolucionDocumento(Id int PRIMARY KEY,LiquidacionId int,TipoDocumento varchar(50),NombreArchivo varchar(100),RutaArchivo varchar(500),FechaRegistro datetime,UsuarioRegistro int,HashSha256 varchar(64));
INSERT GTLiquidacionDevolucionDocumento VALUES(801,701,'ACEPTACION_FIRMADA','aceptacion.pdf','~/App_Data/LiquidacionesDevolucion/701/aceptacion.pdf',GETDATE(),54,NULL);
CREATE TABLE FacturacionElectronicaGestion(IdGestion int PRIMARY KEY,VentaId int,EvidenciaNombre varchar(100),EvidenciaRuta varchar(500),FechaActualizacion datetime,ResponsableId int,Estado varchar(30));
INSERT FacturacionElectronicaGestion VALUES(901,101,'evidencia.pdf','~/App_Data/FacturacionElectronicaEvidencias/evidencia.pdf',GETDATE(),54,'FINALIZADO');
CREATE TABLE VentaPaqueteFacturacion(VentaId int PRIMARY KEY,NombrePdf varchar(100),DocumentoPdf varbinary(max),FechaActualizacion datetime,ActualizadoPor int);
INSERT VentaPaqueteFacturacion VALUES(101,'paquete.pdf',0x25504446,GETDATE(),54);
CREATE TABLE GTArrastreIvaPeriodo(OrdenId int); INSERT GTArrastreIvaPeriodo VALUES(201),(201);
CREATE TABLE ComercialOportunidad(Id int PRIMARY KEY,ClienteId int); INSERT ComercialOportunidad VALUES(1201,1),(1202,2);
CREATE TABLE GTCrmInteracciones(Id int PRIMARY KEY,IdOportunidad int,ArchivosAdjuntos nvarchar(1000),FechaRegistro datetime,IdUsuario int,EstadoEnvio varchar(30));
INSERT GTCrmInteracciones VALUES(1101,1201,'/DocumentosCRM/Correos/1.pdf|/DocumentosCRM/Correos/2.pdf',GETDATE(),54,'ENVIADO');
CREATE TABLE ServicioClienteSeguimiento(Id int PRIMARY KEY,ClienteId int); INSERT ServicioClienteSeguimiento VALUES(1301,1);
CREATE TABLE ServicioClienteInteracciones(Id int PRIMARY KEY,IdSeguimiento int,ArchivosAdjuntos nvarchar(1000),FechaRegistro datetime,IdUsuario int,EstadoEnvio varchar(30));
INSERT ServicioClienteInteracciones VALUES(1401,1301,'/DocumentosCRM/Correos/3.pdf',GETDATE(),54,'RECIBIDO');
");
            if (args.Length > 2)
            {
                Sql("CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);");
                Sql(File.ReadAllText(args[2]));
            }
            var primera = Listar(1,54,0);
            var segunda = Listar(1,54,1);
            Check(primera.Rows.Count==25 && segunda.Rows.Count==18, "Paginación SQL completa de 43 registros, sin carga masiva");
            var todos=primera.AsEnumerable().Concat(segunda.AsEnumerable()).ToArray();
            Check(todos.Select(r => r["Origen"]+":"+r["DocumentoId"]).Distinct().Count()==43, "Sin registros repetidos entre páginas");
            Check(todos.Select(r => Convert.ToString(r["Origen"])).Distinct().Count()==12, "Los doce repositorios documentales se consultan juntos");
            Check(todos.All(r => Convert.ToInt32(r["TotalRegistros"])==43), "Total de auditoría consistente en ambas páginas");
            var carta=(DataRow)Call("Obtener",1,54,"GESTION",50L);
            Check(Convert.ToInt32(carta["VentaId"])==101, "La autorización existente conserva su vínculo con la venta");
            var manual=(DataRow)Call("Obtener",1,54,"GESTION",1L);
            Check(manual["VentaId"]==DBNull.Value, "Una gestión del cliente no se atribuye a una venta inventada");
            Rechaza(()=>Call("Obtener",1,54,"EXPEDIENTE",12L), "Se rechaza un documento de otro cliente");
            Rechaza(()=>Call("Obtener",2,54,"COBRANZA",602L), "No se acepta un pago con propietario de cartera inconsistente");
            Check(Listar(1,55,0).Rows.Count==0, "Un usuario inactivo no obtiene documentos");
            Rechaza(()=>Call("Obtener",1,56,"LIQUIDACION",801L), "Se conservan las restricciones de liquidaciones");
            Check(Listar(2,54,0).Rows.Count==2, "El segundo cliente solo ve su gestión y su propio expediente");
            Sql("UPDATE GTCLIENTESSERVICIOS SET idCliente=2 WHERE sec=101");
            Rechaza(()=>Call("Obtener",1,54,"EXPEDIENTE",11L), "La apertura revalida el propietario actual del documento");
            Sql("UPDATE GTCLIENTESSERVICIOS SET idCliente=1 WHERE sec=101");

            string url=(string)Call("CrearEnlace",1,54,"EXPEDIENTE",11L,"");
            string token=url.Substring(url.IndexOf("?t=",StringComparison.Ordinal)+3);
            string[] datos=(string[])Call("LeerEnlace",token,54);
            Check(datos[0]=="1" && datos[1]=="EXPEDIENTE" && datos[2]=="11", "El enlace protegido conserva la identidad documental");
            Rechaza(()=>Call("LeerEnlace",token,56), "El enlace no se reutiliza desde otra sesión de usuario");
            char[] alterado=token.ToCharArray(); alterado[token.Length/2]=alterado[token.Length/2]=='A'?'B':'A';
            Rechaza(()=>Call("LeerEnlace",new string(alterado),54), "Se rechaza un token alterado");
            Check(((string)Call("ResolverRuta","~/Uploads/Xperticia360/doc.pdf",temporal)).StartsWith(temporal), "Se resuelven rutas documentales dentro del repositorio");
            foreach(string ruta in new[]{"~/Web.config","https://example.com/doc.pdf","C:/Windows/win.ini","~/Uploads/Xperticia360/../../Web.config","~/Documentos/OrdenesDevoluciones/../../../Web.config"})
                Rechaza(()=>Call("ResolverRuta",ruta,temporal), "Ruta rechazada: "+ruta);
            Sql("DROP TABLE ServicioClienteInteracciones; DROP TABLE GTCrmInteracciones; DROP TABLE GTLiquidacionDevolucionDocumento;");
            Check(Listar(1,54,0).Rows.Count==25, "Las instalaciones sin módulos opcionales siguen funcionando");
            ProbarVistas(assembly,temporal);
            ProbarOriginales(assembly,temporal);
            Console.WriteLine("Verificaciones completadas: "+checks);
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void ProbarVistas(Assembly assembly,string temporal)
    {
        var vista=assembly.GetType("AspxMvc.GestionTributaria.Cliente360Documento").GetMethod("CrearVista",BindingFlags.Static|BindingFlags.NonPublic);
        string excel=Path.Combine(temporal,"lectura.xlsx");
        using(var libro=new ExcelPackage()) { libro.Workbook.Worksheets.Add("Prueba").Cells[1,1].Value="<script>alert(1)</script>"; libro.SaveAs(new FileInfo(excel)); }
        byte[] original=File.ReadAllBytes(excel);
        string html=(string)vista.Invoke(null,new object[]{excel,".xlsx","ARRASTRE","lectura.xlsx","/visor?t=prueba"});
        Check(html.Contains("&lt;script&gt;") && !html.Contains("<script>"), "Excel se previsualiza con contenido escapado");
        Check(original.SequenceEqual(File.ReadAllBytes(excel)), "Previsualizar Excel no modifica el archivo original");
        string docx=Path.Combine(temporal,"lectura.docx");
        using(var zip=ZipFile.Open(docx,ZipArchiveMode.Create))
        using(var writer=new StreamWriter(zip.CreateEntry("word/document.xml").Open(),Encoding.UTF8))
            writer.Write("<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'><w:body><w:p><w:r><w:t>&lt;script&gt;Prueba&lt;/script&gt;</w:t></w:r></w:p></w:body></w:document>");
        html=(string)vista.Invoke(null,new object[]{docx,".docx","ARRASTRE","lectura.docx","/visor?t=prueba"});
        Check(html.Contains("&lt;script&gt;") && !html.Contains("<script>"), "Word se previsualiza con contenido escapado");
    }

    private static void ProbarOriginales(Assembly assembly,string temporal)
    {
        var metodo=assembly.GetType("AspxMvc.GestionTributaria.ArrastreIvaFuentesDocumentales").GetMethod("Guardar",BindingFlags.Static|BindingFlags.NonPublic);
        Action<int,List<KeyValuePair<string,byte[]>>> guardar=(venta,archivos)=> {
            try { metodo.Invoke(null,new object[]{201,venta,54,archivos,temporal}); }
            catch(TargetInvocationException ex) { throw ex.InnerException; }
        };
        var fuentes=new List<KeyValuePair<string,byte[]>> { new KeyValuePair<string,byte[]>("declaracion104.pdf",Encoding.ASCII.GetBytes("%PDF-1.4\noriginal de prueba")) };
        guardar(101,fuentes);
        var registro=Listar(1,54,0).AsEnumerable().Single(r=>Convert.ToString(r["Tipo"])=="Formulario 104 original");
        Check(Convert.ToInt32(registro["VentaId"])==101 && Convert.ToString(registro["Hash"]).Length==64, "El original 104 queda auditado con cliente, venta y huella SHA256");
        string ruta=(string)Call("ResolverRuta",Convert.ToString(registro["Ruta"]),temporal);
        Check(File.ReadAllBytes(ruta).SequenceEqual(fuentes[0].Value), "Se conserva exactamente el archivo 104 subido");
        int total=Convert.ToInt32(registro["TotalRegistros"]);
        guardar(101,fuentes);
        Check(Convert.ToInt32(Listar(1,54,0).Rows[0]["TotalRegistros"])==total, "Confirmar dos veces no duplica el original ni su auditoría");
        Rechaza(()=>guardar(102,fuentes), "No se archiva un original en una orden de otra venta");
        var fallo=new List<KeyValuePair<string,byte[]>> {
            new KeyValuePair<string,byte[]>("otra104.pdf",Encoding.ASCII.GetBytes("%PDF-1.4\nsegundo original")),
            new KeyValuePair<string,byte[]>("invalido.exe",new byte[]{1}) };
        Rechaza(()=>guardar(101,fallo), "Un lote con archivo inválido revierte su registro documental");
        Check(Directory.GetFiles(Path.GetDirectoryName(ruta)).Length==1 && Convert.ToInt32(Listar(1,54,0).Rows[0]["TotalRegistros"])==total,
            "El fallo retira solo los archivos nuevos y conserva el original confirmado");
    }
}
