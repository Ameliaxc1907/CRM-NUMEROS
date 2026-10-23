using System;
using System.IO;
using System.Reflection;
using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AspxMvc.GestionTributaria;

internal static class Fase6Checks
{
    private static int locales, estaticas;
    public static int Main(string[] args)
    {
        if (args.Length != 1) return 1;
        string root=Path.GetFullPath(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e) {
            string file=Path.Combine(root,"bin",new AssemblyName(e.Name).Name+".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        try { return Run(root); }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
    private static void Check(bool ok,string nombre,bool estatica=false)
    {
        if (!ok) throw new Exception("FALLO: "+nombre);
        if (estatica) estaticas++; else locales++;
        Console.WriteLine("OK [{0}] {1}",estatica ? "ESTATICA" : "LOCAL",nombre);
    }
    private static void Rechazar(Action action,string nombre)
    {
        try { action(); } catch (InvalidOperationException) { Check(true,nombre); return; }
        throw new Exception("No se rechazo: "+nombre);
    }
    private static int Run(string root)
    {
        if (Fase5Checks.Main(new[] {root}) != 0) return 1;
        VerificarCorrecciones(root);
        Check(DevolucionLiquidacionService.CalcularHonorarios(10000m,15m,0m)==1500m,"Calculo de tarifa introducida, sin fijarla como regla comercial");
        Check(DevolucionLiquidacionService.CalcularHonorarios(100.05m,10m,0m)==10.01m,"Redondeo financiero AwayFromZero");
        Check(DevolucionLiquidacionService.CalcularHonorarios(1000m,10m,250m)==0m,"Descuento con piso cero");
        Rechazar(delegate { DevolucionLiquidacionService.CalcularHonorarios(100m,101m,0m); },"Porcentaje fuera de rango");
        Rechazar(delegate { DevolucionLiquidacionService.CalcularHonorarios(100m,10m,-1m); },"Descuento negativo");
        Rechazar(delegate { DevolucionLiquidacionService.CalcularHonorarios(100.001m,10m,0m); },"Precision monetaria");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarLiquidacion(10m,11m,100m,""); },"Ajuste sin motivo");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarLiquidacion(10m,101m,100m,"Motivo suficientemente largo"); },"Honorarios superiores al neto");
        DevolucionLiquidacionService.ValidarLiquidacion(10m,9m,100m,"Descuento autorizado por cliente");
        Check(true,"Ajuste justificado");
        Check(DevolucionLiquidacionService.ObtenerMontoBase("TOTAL_CON_INTERESES",100m,110m,90m)==110m,"No duplicar capital en total con intereses");
        Rechazar(delegate { DevolucionLiquidacionService.ObtenerMontoBase("OTRA",100m,110m,90m); },"Base desconocida");
        var resolucion=new ResolucionDefinitivaService.ResolucionFinanciera {TramiteId=1,OrdenId=2,VentaId=3};
        DevolucionLiquidacionService.ValidarIdentificadores(1,2,3,resolucion); Check(true,"Identificadores correspondientes");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarIdentificadores(9,2,3,resolucion); },"Tramite cruzado");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarIdentificadores(1,9,3,resolucion); },"Orden cruzada");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarIdentificadores(1,2,9,resolucion); },"Venta cruzada");
        foreach (int perfil in new[] {1,4,7,10,13}) Check(DevolucionLiquidacionService.PuedeLiquidar(perfil,1,true),"Perfil autorizado "+perfil);
        foreach (int perfil in new[] {0,2,3,5,8,14,99}) Check(!DevolucionLiquidacionService.PuedeLiquidar(perfil,1,true),"Perfil sin permiso "+perfil);
        Check(!DevolucionLiquidacionService.PuedeLiquidar(1,0,true) && !DevolucionLiquidacionService.PuedeLiquidar(1,1,false),"Identidad inexistente o inactiva");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarRequisitosAceptacion("PAGADA",true,true,false,true); },"No volver de PAGADA a ACEPTADA");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarRequisitosAceptacion("PENDIENTE",true,false,false,true); },"Aceptacion sin firma");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarRequisitosAceptacion("PENDIENTE",false,true,false,true); },"Aceptacion sin hoja");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarRequisitosAceptacion("PENDIENTE",true,true,true,false); },"NCD sin endoso verificado");
        DevolucionLiquidacionService.ValidarRequisitosAceptacion("PENDIENTE",true,true,true,true); Check(true,"Requisitos completos de NCD");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarRespaldoCompleto(true,false,false,true); },"Bloquear Cobranza sin firma");
        Rechazar(delegate { LiquidacionDocumentoService.ValidarRevisionHumana(false); },"No inferir verificacion humana");
        LiquidacionDocumentoService.ValidarVinculoDocumento(1,1,"ACEPTACION_FIRMADA","ACEPTACION_FIRMADA","HASH","HASH",5,5,true);
        Check(true,"Firma vinculada a su hoja y liquidacion");
        Rechazar(delegate { LiquidacionDocumentoService.ValidarVinculoDocumento(2,1,"ACEPTACION_FIRMADA","ACEPTACION_FIRMADA","HASH","HASH",5,5,true); },"Documento de otra liquidacion");
        Rechazar(delegate { LiquidacionDocumentoService.ValidarVinculoDocumento(1,1,"ACEPTACION_FIRMADA","ACEPTACION_FIRMADA","HASH","HASH",4,5,true); },"Firma de hoja anterior");
        Rechazar(delegate { LiquidacionDocumentoService.ValidarVinculoDocumento(1,1,"ACEPTACION_FIRMADA","ACEPTACION_FIRMADA","ANTERIOR","HASH",5,5,true); },"Documento de valores anteriores");
        Rechazar(delegate { LiquidacionDocumentoService.ValidarVinculoDocumento(1,1,"EVIDENCIA_ENDOSO","ACEPTACION_FIRMADA","HASH","HASH",5,5,true); },"Tipo documental cruzado");
        MethodInfo huella=typeof(DevolucionLiquidacionService).GetMethod("CalcularHuella",BindingFlags.Static|BindingFlags.NonPublic);
        string a=(string)huella.Invoke(null,new object[] {1,"CAPITAL_APROBADO",15m,0m,1500m,1500m,"","",5m,75m,1575m});
        string b=(string)huella.Invoke(null,new object[] {1,"CAPITAL_APROBADO",15.00m,0.00m,1500.00m,1500.00m,"","",5.00m,75.00m,1575.00m});
        string c=(string)huella.Invoke(null,new object[] {1,"CAPITAL_APROBADO",16m,0m,1600m,1600m,"","",5m,80m,1680m});
        Check(a==b && a!=c,"Huella estable ante escala decimal y distinta cuando cambian valores");
        string service=File.ReadAllText(Path.Combine(root,"GestionTributaria","DevolucionLiquidacionService.cs"));
        string docs=File.ReadAllText(Path.Combine(root,"GestionTributaria","LiquidacionDocumentoService.cs"));
        string sql=File.ReadAllText(Path.Combine(root,"db","20261023_004_resolucion_financiera_documentos_liquidacion.sql"));
        Check(service.Contains("decimal calculados = CalcularHonorarios(montoBase") && service.Contains("ObtenerResolucionFinanciera(cn, tx"),"Calculo desde instantanea en el servicio",true);
        Check(!service.Contains("Clave = 'PORCENTAJE_HONORARIO_DEFAULT'") && service.Contains("v.TasaDevolucion"),"No tomar la semilla del 15 % como tarifa aprobada",true);
        Check(service.Contains("WHERE Id=@id AND Estado='PENDIENTE'") && service.Contains("ValidarDocumentos(cn, tx, fila, true)"),"Aceptacion condicionada y con respaldos",true);
        Check(service.Contains("ExigirAceptacionValida(cn, tx, liquidacionId, usuario, true)") && service.Contains("ExigirAceptacionValida(cn, tx, liquidacionId, usuario);"),"Guardas en las rutas existentes de avance",true);
        Check(docs.Contains("FileMode.CreateNew") && docs.Contains("App_Data/LiquidacionesDevolucion") && docs.Contains("commitIniciado"),"Repositorio privado y archivo conservado ante Commit incierto",true);
        Check(docs.Contains("CalcularHashSha256(contenido)") && docs.Contains("hojaEsperada"),"Integridad y asociacion de firma a hoja vigente",true);
        Check(sql.Contains("FOREIGN KEY (Id,AceptacionFirmadaDocumentoId)") && sql.Contains("FOREIGN KEY (LiquidacionId,DocumentoHojaId)"),"Vinculos documentales de la misma liquidacion en DDL",true);
        Check(!System.Text.RegularExpressions.Regex.IsMatch(sql,@"(?im)^\s*(UPDATE|INSERT|MERGE|DELETE)\b"),"Migracion sin completar datos historicos",true);
        Console.WriteLine("FASE6: {0} comprobaciones locales y {1} estaticas OK; archivos temporales de prueba, sin BD, documentos de negocio ni UI.",locales,estaticas);
        return 0;
    }

    private static object DocumentoInterno(string metodo, params object[] argumentos)
    {
        try { return typeof(DevolucionDocumentalService).GetMethod(metodo, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, argumentos); }
        catch (TargetInvocationException ex)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    private static void VerificarCorrecciones(string root)
    {
        DevolucionLiquidacionService.ValidarClienteDocumentoCartera(11,11);
        Check(true,"Deuda del mismo cliente admitida por la regla de pertenencia");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarClienteDocumentoCartera(11,12); },"Deuda de otro cliente rechazada");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarClienteDocumentoCartera(0,11); },"Liquidacion sin cliente rechazada");
        Rechazar(delegate { DevolucionLiquidacionService.ValidarClienteDocumentoCartera(11,0); },"Deuda sin propietario rechazada");

        string temporal=Path.GetFullPath(Path.GetTempPath());
        string carpeta=Path.GetFullPath(Path.Combine(temporal,"crm_documentos_checks_"+Guid.NewGuid().ToString("N")));
        if (!carpeta.StartsWith(temporal,StringComparison.OrdinalIgnoreCase)) throw new Exception("Ruta temporal no valida");
        Directory.CreateDirectory(carpeta);
        try
        {
            byte[] contenido=Encoding.ASCII.GetBytes("%PDF-1.4\nDocumento sintetico de prueba\n%%EOF");
            string hash=DevolucionDocumentalService.CalcularHashSha256(contenido);
            var rutas=new ConcurrentBag<string>();
            Parallel.For(0,24,delegate(int i) {
                string nombre=(string)DocumentoInterno("NombreArchivoUnico","F701","prueba.pdf");
                string ruta=Path.Combine(carpeta,nombre);
                DocumentoInterno("EscribirArchivoNuevo",ruta,contenido);
                rutas.Add(ruta);
            });
            Check(rutas.Distinct().Count()==24 && rutas.All(p=>DevolucionDocumentalService.VerificarConsistenciaArchivo(p,hash)),
                "24 creaciones paralelas mediante los helpers reales, sin colisiones ni alteracion de bytes");

            string compartido=Path.Combine(carpeta,"colision.pdf");
            int ganadores=0;
            Parallel.For(0,12,delegate(int i) {
                try { DocumentoInterno("EscribirArchivoNuevo",compartido,contenido); Interlocked.Increment(ref ganadores); }
                catch (IOException) { }
            });
            Check(ganadores==1 && DevolucionDocumentalService.VerificarConsistenciaArchivo(compartido,hash),
                "CreateNew admite un solo creador ante una colision simultanea");
            DocumentoInterno("EliminarArchivoCreado",compartido,false,new InvalidOperationException("Fallo simulado de insercion"));
            Check(DevolucionDocumentalService.VerificarConsistenciaArchivo(compartido,hash),"La limpieza no elimina un archivo ajeno a la operacion");

            string fallido=Path.Combine(carpeta,"insercion_fallida.pdf");
            DocumentoInterno("EscribirArchivoNuevo",fallido,contenido);
            DocumentoInterno("EliminarArchivoCreado",fallido,true,new InvalidOperationException("Fallo simulado de insercion"));
            Check(!File.Exists(fallido) && File.Exists(compartido),"Limpieza del archivo nuevo tras fallo simulado; conserva los anteriores");
            Check(!DevolucionDocumentalService.VerificarConsistenciaArchivo(compartido,new string('0',64)),"Hash incorrecto rechazado");
            File.WriteAllBytes(compartido,Encoding.ASCII.GetBytes("%PDF-1.4\nContenido alterado de prueba"));
            Check(!DevolucionDocumentalService.VerificarConsistenciaArchivo(compartido,hash),"Archivo alterado rechazado");
            File.Delete(compartido);
            Check(!DevolucionDocumentalService.VerificarConsistenciaArchivo(compartido,hash),"Archivo ausente rechazado");
            Check(!DevolucionDocumentalService.VerificarConsistenciaArchivo(rutas.First(),""),"Respaldo sin hash rechazado");
            string virtualAusente="~/Documentos/OrdenesDevoluciones/1/F701/"+Guid.NewGuid().ToString("N")+".pdf";
            Rechazar(delegate { DocumentoInterno("ExigirRespaldoDocumento",1,"F701",virtualAusente,hash); },"Compuerta rechaza respaldo ausente");
            Rechazar(delegate { DocumentoInterno("ExigirRespaldoDocumento",2,"F701",virtualAusente,hash); },"Compuerta rechaza ruta de otra orden");
            Rechazar(delegate { DocumentoInterno("ExigirRespaldoDocumento",1,"F701","~/Documentos/OrdenesDevoluciones/1/F701/../../otra.pdf",hash); },"Compuerta rechaza escape de carpeta");
        }
        finally { Directory.Delete(carpeta,true); }

        string cartera=File.ReadAllText(Path.Combine(root,"GestionTributaria","DevolucionLiquidacionService.cs"));
        int inicio=cartera.IndexOf("public static void AplicarCompensacionCartera(");
        cartera=cartera.Substring(inicio,cartera.IndexOf("public static void RegistrarFacturaHonorarios(",inicio)-inicio);
        Check(cartera.IndexOf("cn.BeginTransaction()")<cartera.IndexOf("ExigirAceptacionValida(cn, tx")
            && cartera.IndexOf("ObtenerClienteLiquidacion(cn, tx, liquidacion)")<cartera.IndexOf("WITH (UPDLOCK, ROWLOCK)"),
            "Comprobaciones de cartera y pertenencia dentro de la transaccion con bloqueos; concurrencia SQL aun pendiente",true);
        string nativo=File.ReadAllText(Path.Combine(root,"Clases","CobranzaDataAccess.cs"));
        Check(cartera.Contains("ValidarClienteDocumentoCartera(idCliente,") && cartera.Contains("AND IdCliente = @idCliente")
            && cartera.Contains("RegistrarPago(cn, tx,") && nativo.Contains("AND IdCliente=@IdCliente"),
            "Pertenencia validada antes del pago; actualizaciones de condonacion y pago nativo restringidas al cliente",true);
        string documental=File.ReadAllText(Path.Combine(root,"GestionTributaria","DevolucionDocumentalService.cs"));
        Check(System.Text.RegularExpressions.Regex.Matches(documental,"ObtenerEstadoDocumento\\(cn, tx, documentoId, ordenId, true\\)").Count==2
            && documental.Contains("resultado.Faltantes.AddRange(erroresArchivo)"),"Firma, validacion y requisitos iniciales exigen integridad",true);
        string gestion=File.ReadAllText(Path.Combine(root,"GestionTributaria","OrdenesDevolucionesGestionService.cs"));
        Check(gestion.Contains("TieneComprobanteSriValidado(cn, sqlTx, orden.Id)"),"Pase a Seguimiento exige comprobante integro en su transaccion",true);
        Check(documental.Contains("if (commitIntentado)") && documental.Contains("EliminarArchivoCreado(rutaFisicaArchivo, archivoCreadoPorOperacion, ex)"),
            "Guardado conserva archivo ante commit incierto y limita la limpieza a su propia creacion",true);
    }
}
