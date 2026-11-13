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
using AspxMvc.Clases;
using AspxMvc.GestionTributaria;
using Nota = AspxMvc.GestionTributaria.NotasNegociacionesService.NotaNegociacionDto;

public static class DevolucionesCobroChecks
{
    static int checks;
    static string connection;
    static readonly BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); checks++; }
    static void Fails(Action action,string message)
    {
        try { action(); } catch(InvalidOperationException) { checks++; return; }
        throw new Exception(message);
    }
    static object Invoke(Type type,string name,params object[] args)
    {
        try { return type.GetMethod(name,hidden).Invoke(null,args); }
        catch(TargetInvocationException ex) { throw ex.InnerException; }
    }
    static object Sql(string sql,string target=null)
    {
        using(var cn=new SqlConnection(target??connection))
        using(var cmd=new SqlCommand(sql,cn)) { cn.Open(); return cmd.ExecuteScalar(); }
    }
    static Nota Ejemplo(int servicio=66,decimal pagado=0)
    {
        return new Nota {ServicioId=servicio,NegociacionConNumeros=true,ValorSolicitado=1000,
            ValorResolucion=900,TotalConIntereses=900,ValorServicio=100,PagosServicio=pagado,
            ValorPendienteNumeros=100,LiquidacionPreparada=true,
            DeudasCartera=new List<DeudaCarteraItem>{new DeudaCarteraItem {Servicio="Deuda previa",Monto=100}}};
    }
    static void Calcular(Nota dto) { Invoke(typeof(NotasNegociacionesService),"CalcularImportesLiquidacion",dto); }
    static void Validar(Nota dto) { Invoke(typeof(NotasNegociacionesService),"ValidarPreparacionLiquidacion",dto); }
    static void Reglas()
    {
        var ventas=typeof(NotasNegociacionesService).Assembly.GetType("AspxMvc.GTVENTAS",true);
        foreach(string condicion in new[]{"1","2","3"})
            Check((bool)Invoke(ventas,"EsContadoAlFinalizar",condicion,true,"DEVOLUCION IVA TERCERA EDAD"),"Una devolucion mantiene anticipo inicial obligatorio.");
        Check(!(bool)Invoke(ventas,"EsContadoAlFinalizar","1",false,"FIRMA ELECTRONICA"),"Se difirio un servicio ajeno a devoluciones.");
        foreach(int servicio in new[]{66,67})
        {
            var dto=Ejemplo(servicio); Calcular(dto); Validar(dto);
            Check(dto.LiquidoATransferir==700 && dto.SaldoServicio==100,"El ejemplo 1000/900/100/100 no produce 700.");
            dto.PagosServicio=20; Calcular(dto); Check(dto.LiquidoATransferir==720,"Se descuenta otra vez un pago previo.");
            dto.PagosServicio=100; Calcular(dto); Check(dto.LiquidoATransferir==800,"Se cobra un servicio ya pagado.");
            dto.ValorSolicitado=5000; Calcular(dto); Check(dto.LiquidoATransferir==800,"Se usa el solicitado como dinero disponible.");
            dto.PagosServicio=0; dto.DeudaCompensada=50; Calcular(dto);
            Check(dto.LiquidoATransferir==650,"No se conserva la compensacion oficial del SRI.");
            dto.ValorPendienteNumeros=1000; Calcular(dto); Fails(()=>Validar(dto),"Se prepara una liquidacion con deducciones superiores al neto SRI.");
        }
        var repetida=Ejemplo(); repetida.DeudasCartera[0].IdDocumentoCartera=11;
        repetida.DeudasCartera.Add(new DeudaCarteraItem{Servicio="Duplicada",IdDocumentoCartera=11,Monto=1});
        Fails(()=>Validar(repetida),"Se repite un documento en las deducciones.");
        Console.WriteLine("OK: importes, pagos previos, solicitado/aprobado, compensacion y deducciones invalidas.");
    }
    static void Schema()
    {
        Sql(@"CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1));
INSERT dbo.Usuario VALUES(1,1,'A'),(14,14,'A'),(2,2,'A');
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,nombreRazonSocial varchar(100),numeroIdentificacion varchar(20),celular varchar(20),telefonoConvencional varchar(20),correo varchar(100));
INSERT dbo.CLIENTES VALUES(1,'CLIENTE PRUEBA','1790000000001','','',''),(2,'OTRO CLIENTE','1790000000002','','','');
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion varchar(100));
INSERT dbo.GTSERVICIOS VALUES(60,'DEVOLUCION IVA DISCAPACITADOS'),(61,'DEVOLUCION IVA TERCERA EDAD'),(66,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS'),(67,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES'),(99,'OTRO SERVICIO');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,NegociacionConNumeros bit,total decimal(18,2),anticipo decimal(18,2),valorReclamo decimal(18,2),EstadoPago varchar(30),proceso varchar(40),estado varchar(30),estadoEliminado varchar(3),condicionesPago varchar(3),aprobacion varchar(60),institucion varchar(40),anio varchar(4),anioHasta varchar(4));
INSERT dbo.GTCLIENTESSERVICIOS VALUES(100,1,66,1,100,0,1000,'PENDIENTE','VENTA-100','PROCESADO','NO','1','NO REQUIERE APROBACION','SRI','2024',NULL),(200,1,99,0,100,0,0,'PENDIENTE','VENTA-200','PROCESADO','NO','1','','','2024',NULL);
CREATE TABLE dbo.AnalisisOportunidadTramite(Id int PRIMARY KEY,VentaId int,ValorSolicitado decimal(18,2),AnioDesde int,AnioHasta int,MesDesde int,MesHasta int);
INSERT dbo.AnalisisOportunidadTramite VALUES(1,100,1000,2024,2024,1,12);
CREATE TABLE dbo.GTSEGUIMIENTOTRAMITES(sec int PRIMARY KEY,idOportunidad int,idCliente int,nombreRazonSocial varchar(100),tramiteNum varchar(30),tipoTramite varchar(100),nroContestacion varchar(40),fechaContestacion datetime,valorAprobado decimal(18,2),valorAprobadoIntereses decimal(18,2),valorDeudaCompensada decimal(18,2),valorDevolucionCompensada decimal(18,2),formaPago varchar(30),numeroNotaCredito varchar(40),fechaAcreditacionFinal datetime,estadoCrm varchar(30),estadoSri varchar(30),activo bit,resolucionValidada bit,observacion nvarchar(max),pdfContestacion varchar(100),fechaActualizacion datetime,fechaIngreso datetime,detalle varchar(100));
INSERT dbo.GTSEGUIMIENTOTRAMITES(sec,idOportunidad,idCliente,nombreRazonSocial,tramiteNum,tipoTramite,nroContestacion,fechaContestacion,valorAprobado,valorAprobadoIntereses,valorDeudaCompensada,valorDevolucionCompensada,formaPago,estadoCrm,estadoSri,activo,resolucionValidada) VALUES(1,1,1,'CLIENTE PRUEBA','TRAMITE-1','DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS','RES-1',GETDATE(),900,900,0,900,'NOTA DE CREDITO','CONTESTACION','CONTESTACION',1,1);
CREATE TABLE dbo.GTORDENESDEVOLUCIONES(Id int PRIMARY KEY,VentaId int,Estado varchar(30));
INSERT dbo.GTORDENESDEVOLUCIONES VALUES(1,100,'PROCESAR');
CREATE TABLE dbo.GTOrdenDevolucionGestion(OrdenId int PRIMARY KEY,Aceptacion varchar(20),Etapa varchar(30));
INSERT dbo.GTOrdenDevolucionGestion VALUES(1,'ACEPTADA','EN_SEGUIMIENTO');
CREATE TABLE dbo.GTCLIENTEGRUPOTERCERAEDAD(ClienteId int,Grupo tinyint);
CREATE TABLE dbo.GTSEGUIMIENTOTRAMITESLOG(sec int IDENTITY,idSeguimiento int,tipo varchar(30),mensaje nvarchar(2000),estadoNuevo varchar(100),detalleTecnico nvarchar(max));
CREATE TABLE dbo.GTLiquidacionDevolucion(Id int PRIMARY KEY,TramiteId int,VentaId int,CodigoEndoso varchar(100),PorcentajePactado decimal(18,2),ValorDescuentoFinanciero decimal(18,2),TotalHonorarios decimal(18,2),Estado varchar(30),AceptadaPorCliente bit);
CREATE TABLE dbo.GTPAGOSERVICIOS(idServicio int,pago decimal(18,2),estado varchar(30));
CREATE TABLE dbo.CobranzaDocumento(IdDocumentoCartera int PRIMARY KEY,IdCliente int,OrigenDocumento varchar(40),IdOrigen int,NumeroDocumento varchar(40),SaldoPendiente decimal(18,2),Activo bit,EstadoCobranza varchar(30));
INSERT dbo.CobranzaDocumento VALUES(10,1,'GTCLIENTESSERVICIOS',100,'VENTA-100',100,0,'PENDIENTE'),(11,1,'GTCLIENTESSERVICIOS',200,'VENTA-200',100,1,'PENDIENTE'),(12,2,'OTRO',300,'OTRA',50,1,'PENDIENTE');
CREATE TABLE dbo.CobranzaPago(IdDocumentoCartera int,IdCliente int,MontoPagado decimal(18,2),Estado varchar(30));");
    }
    static void ExigirCobro(int venta)
    {
        using(var cn=new SqlConnection(connection))
        {
            cn.Open(); using(var tx=cn.BeginTransaction())
                Invoke(typeof(DevolucionLiquidacionService),"ExigirVentaSinRetencion",cn,tx,venta);
        }
    }
    static void Cobros()
    {
        var cartera=new CobranzaDataAccess();
        var disponibilidad=typeof(CobranzaDataAccess).GetMethod("AplicarDisponibilidadOrdenesDevoluciones",BindingFlags.Instance|BindingFlags.NonPublic);
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=61,NegociacionConNumeros=0 WHERE sec=100; INSERT dbo.GTCLIENTEGRUPOTERCERAEDAD VALUES(1,1); UPDATE dbo.CobranzaDocumento SET Activo=1 WHERE IdDocumentoCartera=10");
        disponibilidad.Invoke(cartera,null);
        Check(!Convert.ToBoolean(Sql("SELECT Activo FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera=10")),"Cartera habilita la deuda antes de la acreditacion.");
        Sql("UPDATE dbo.GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=GETDATE() WHERE sec=1");
        disponibilidad.Invoke(cartera,null);
        Check(Convert.ToBoolean(Sql("SELECT Activo FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera=10")),"Tercera Edad Grupo 1 no habilita su saldo despues de la acreditacion.");
        foreach(int servicio in new[]{60,61,66,67})
        {
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio="+servicio+",NegociacionConNumeros=0 WHERE sec=100; UPDATE dbo.GTSEGUIMIENTOTRAMITES SET resolucionValidada=1,fechaAcreditacionFinal=NULL WHERE sec=1");
            Fails(()=>ExigirCobro(100),"Se cobro antes de la acreditacion del SRI.");
            Sql("UPDATE dbo.GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=DATEADD(day,1,GETDATE()) WHERE sec=1");
            Fails(()=>ExigirCobro(100),"Una fecha futura habilito un cobro anticipado.");
            Sql("UPDATE dbo.GTSEGUIMIENTOTRAMITES SET resolucionValidada=0,fechaAcreditacionFinal=GETDATE() WHERE sec=1");
            Fails(()=>ExigirCobro(100),"Una fecha sin resolucion validada habilito el cobro.");
            Sql("UPDATE dbo.GTSEGUIMIENTOTRAMITES SET resolucionValidada=1 WHERE sec=1");
            ExigirCobro(100); checks++;
            if(servicio==66 || servicio==67)
            {
                Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=1 WHERE sec=100");
                Fails(()=>ExigirCobro(100),"La negociacion permitio un cobro separado del servicio.");
            }
        }
        ExigirCobro(200); checks++;
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=66,NegociacionConNumeros=1 WHERE sec=100; UPDATE dbo.GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=NULL WHERE sec=1");
        disponibilidad.Invoke(cartera,null);
        Check(!Convert.ToBoolean(Sql("SELECT Activo FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera=10")),"Cartera permite cobrar una negociacion por separado.");
        Console.WriteLine("OK SQL: cobro directo solo tras acreditacion y sin doble cobro en negociacion.");
    }
    static void Sesion(int perfil)
    {
        var contexto=new HttpContext(new HttpRequest("","http://localhost/",""),new HttpResponse(new StringWriter()));
        SessionStateUtility.AddHttpSessionStateToContext(contexto,new HttpSessionStateContainer("prueba",new SessionStateItemCollection(),new HttpStaticObjectsCollection(),20,true,HttpCookieMode.UseCookies,SessionStateMode.InProc,false));
        contexto.Session["userId"]=perfil; contexto.Session["tipouser"]=perfil; contexto.Session["userName"]="Prueba aislada";
        HttpContext.Current=contexto;
    }
    static void Liquidacion()
    {
        var dto=NotasNegociacionesService.ObtenerDetalle(1);
        Check(dto.ValorSolicitado==1000 && dto.ValorServicio==100 && dto.ValorPendienteNumeros==100 && dto.LiquidoATransferir==700,"El detalle SQL duplica honorarios o no calcula 700.");
        Check(dto.DeudasCartera.Count==1 && dto.DeudasCartera[0].IdDocumentoCartera==11,"El servicio actual se incluye como otra deuda.");
        var lista=NotasNegociacionesService.ListarTramitesLiquidaciones("","PENDIENTES","");
        Check(lista.Rows.Count==1 && Convert.ToDecimal(lista.Rows[0]["LiquidoATransferir"])==700,"La bandeja y el detalle no coinciden.");
        Sesion(14); dto.LiquidacionPreparada=true; dto.Subtotal=9999; dto.ValorServicio=1; dto.Pago1Realizado=900;
        NotasNegociacionesService.GuardarLiquidacionYPagos(dto,14,false);
        var guardado=NotasNegociacionesService.ObtenerDetalle(1);
        Check(guardado.LiquidacionPreparada && guardado.LiquidoATransferir==700 && guardado.Pago1Realizado==0,"Guardar confia en importes o pagos enviados por el formulario.");
        Check(Sql("SELECT fechaAcreditacionFinal FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=1")==DBNull.Value,"Preparar inventa una fecha de acreditacion.");
        Check(Convert.ToString(Sql("SELECT estadoCrm FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=1"))=="CONTESTACION" && Convert.ToBoolean(Sql("SELECT activo FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec=1")),"Preparar finaliza el tramite.");
        Check(Convert.ToDecimal(Sql("SELECT SaldoPendiente FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera=11"))==100 && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.CobranzaPago"))==0,"Preparar liquida deudas o registra pagos reales.");
        guardado.DeudasCartera.Clear(); NotasNegociacionesService.GuardarLiquidacionYPagos(guardado,14,false);
        guardado=NotasNegociacionesService.ObtenerDetalle(1);
        Check(guardado.DeudasCartera.Count==0 && guardado.LiquidoATransferir==800,"Reaparecen deudas retiradas del borrador.");
        guardado.DeudasCartera.Add(new DeudaCarteraItem{IdDocumentoCartera=12,Servicio="Ajena",Monto=10});
        Fails(()=>NotasNegociacionesService.GuardarLiquidacionYPagos(guardado,14,false),"Se descuenta una deuda de otro cliente.");
        guardado.DeudasCartera.Clear(); guardado.DeudasCartera.Add(new DeudaCarteraItem{IdDocumentoCartera=10,Servicio="Servicio actual",Monto=100});
        Fails(()=>NotasNegociacionesService.GuardarLiquidacionYPagos(guardado,14,false),"Se cobra el propio servicio dos veces.");
        Sesion(1); guardado.DeudasCartera.Clear();
        Fails(()=>NotasNegociacionesService.GuardarLiquidacionYPagos(guardado,1,true),"Se implemento un cierre contable que debia quedar pendiente.");
        Sesion(2); bool denegado=false;
        try { NotasNegociacionesService.GuardarLiquidacionYPagos(guardado,2,false); } catch(UnauthorizedAccessException) { denegado=true; }
        Check(denegado,"Un perfil ajeno a Cobranza preparo la liquidacion.");
        HttpContext.Current=null;
        Sql("INSERT dbo.GTPAGOSERVICIOS VALUES(100,20,'ASIGNADO'),(100,70,'ANULADO')");
        guardado=NotasNegociacionesService.ObtenerDetalle(1);
        Check(guardado.PagosServicio==20 && guardado.SaldoServicio==80 && guardado.LiquidoATransferir==820,"Los pagos previos/anulados no se reconocen correctamente.");
        Console.WriteLine("OK SQL: cuadro, permisos, borradores y saldos preservados; Contable sigue pendiente.");
    }
    public static int Main()
    {
        connection=ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var config=new SqlConnectionStringBuilder(connection);
        if(config.DataSource!=@"(localdb)\MSSQLLocalDB" || !Regex.IsMatch(config.InitialCatalog,@"^CodexCobroDev_[a-f0-9]{32}$")) throw new Exception("Solo se permite LocalDB temporal.");
        string database=config.InitialCatalog; config.InitialCatalog="master"; bool created=false;
        try { Reglas(); Sql("CREATE DATABASE ["+database+"]",config.ConnectionString); created=true; Schema(); Cobros(); Liquidacion(); Console.WriteLine(checks+" comprobaciones correctas."); return 0; }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { HttpContext.Current=null; if(created) { SqlConnection.ClearAllPools(); Sql("ALTER DATABASE ["+database+"] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ["+database+"]",config.ConnectionString); } }
    }
}
