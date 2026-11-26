using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.UI.WebControls;
using AspxMvc.GestionTributaria;
using OfficeOpenXml;

public static class ArrastreFlujoChecks
{
    private static void RutasUi()
    {
        var pagina = new AspxMvc.GestionTributaria.OrdenesDevoluciones();
        var tipo = pagina.GetType();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        tipo.GetProperty("UsuarioActual",flags).SetValue(pagina,54,null);
        tipo.GetField("perfilActual",flags).SetValue(pagina,1);
        var datos = new DataTable();
        foreach (string nombre in new[] {"Estado","EtapaGestion"}) datos.Columns.Add(nombre,typeof(string));
        foreach (string nombre in new[] {"estadoProceso","asignacionUsuario","ServicioId","VentaId"}) datos.Columns.Add(nombre,typeof(int));
        datos.Rows.Add("PREANALISIS","",6,DBNull.Value,66,2230);
        foreach (int servicio in new[] {66,67})
            foreach (string estado in new[] {"PREANALISIS","PROCESAR"})
            {
                datos.Rows[0]["ServicioId"]=servicio; datos.Rows[0]["Estado"]=estado;
                var fila = new GridViewRow(0,0,DataControlRowType.DataRow,DataControlRowState.Normal);
                fila.DataItem=datos.DefaultView[0];
                var celda=new TableCell(); fila.Cells.Add(celda);
                var pre=new LinkButton {ID="btnGestionarOrden"}; celda.Controls.Add(pre);
                var tramite=new Panel {ID="pnlGestionProcesar"}; celda.Controls.Add(tramite);
                var flujo=new HyperLink {ID="lnkFlujoArrastre"}; celda.Controls.Add(flujo);
                tipo.GetMethod("gvOrdenes_RowDataBound",flags).Invoke(pagina,new object[]{null,new GridViewRowEventArgs(fila)});
                Check(pre.Visible==(estado=="PREANALISIS") && !tramite.Visible && flujo.Visible==(estado=="PROCESAR"),
                    servicio+": las acciones iniciales confunden Preanalisis, Flujo y Tramite SRI.");
                Check(flujo.NavigateUrl=="~/GestionTributaria/PrincipalFlujo.aspx?servicio=2230","El acceso a Flujo pierde la venta seleccionada.");
            }
        Console.WriteLine("OK UI: Preanalisis gestiona la orden y Procesar abre Flujo en Empresas y Naturales.");
    }
    private static void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
    private static void Fails(Action action, string message)
    {
        try { action(); } catch (InvalidOperationException) { return; }
        throw new Exception(message);
    }
    private static object Sql(string sql)
    {
        using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString))
        using (var cmd = new SqlCommand(sql, cn)) { cn.Open(); return cmd.ExecuteScalar(); }
    }
    private static bool EnFlujo(int ventaId = 2230)
    {
        var regla = (string)typeof(OrdenesDevolucionesGestionService).GetField("VentaArrastreEnFlujoSql", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
        return Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS V WHERE V.sec=" + ventaId + " AND " + regla)) == 1;
    }
    private static void RutasRetenciones()
    {
        var ruta = typeof(OrdenesDevolucionesGestionService).Assembly.GetType("AspxMvc.GestionTributaria.AvisosRevisionService")
            .GetMethod("RutaGestion", BindingFlags.Static | BindingFlags.NonPublic);
        Check((string)ruta.Invoke(null,new object[]{6,6,true,"ACEPTADA","DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS",2230})
            == "~/GestionTributaria/PrincipalFlujo.aspx?servicio=2230", "La alerta de aceptacion no dirige a Flujo.");
        foreach (int servicio in new[] {66,67})
        {
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=" + servicio + " WHERE sec=2230");
            foreach (string estado in new[] {"PREANALISIS","PROCESAR","CANCELAR","FINALIZADO"})
            {
                Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='" + estado + "' WHERE Id=31; DELETE dbo.GTOrdenDevolucionGestion;");
                Check(EnFlujo() == (estado == "PROCESAR"), servicio + ": ruta inicial incorrecta para " + estado);
                foreach (string etapa in new[] {"EN_ANALISIS","PENDIENTE_ACEPTACION","RECHAZADA","ACEPTADA","EN_COBRANZA","ORDENES_ACEPTADAS","EN_SEGUIMIENTO","FINALIZADA"})
                    foreach (string area in new[] {"ANALISIS","COMERCIAL","SERVICIO_CLIENTE","COBRANZA"})
                    {
                        Sql("DELETE dbo.GTOrdenDevolucionGestion; INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa,Departamento) VALUES(31,'" + etapa + "','" + area + "')");
                        Check(EnFlujo() == (estado == "PROCESAR" && etapa == "ACEPTADA" && area == "ANALISIS"), servicio + ": entrada indebida a Flujo desde " + estado + "/" + etapa + "/" + area);
                    }
            }
        }
        Sql("DELETE dbo.GTOrdenDevolucionGestion; UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR' WHERE Id=31");
        Sql("INSERT dbo.GTCLIENTESSERVICIOS(sec,idServicio) VALUES(2231,53)");
        Check(EnFlujo(2231),"Las ventas sin orden dejaron de aparecer en Flujo.");
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=60 WHERE sec=2230");
        Check(!EnFlujo(),"Otro servicio de devolucion cambio su ruta a Flujo.");
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=67 WHERE sec=2230");
        Console.WriteLine("OK rutas: Empresas y Naturales, preanalisis, aceptacion, rechazo, cierre y seguimiento.");
    }
    private static void RutasReclamoRenta()
    {
        foreach (int servicio in new[] {68,69})
        {
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=" + servicio + ",condicionesPago='2' WHERE sec=2230");
            Check(!EnFlujo(), "Un Reclamo de Renta sin gestión entró a Flujo.");
            Sql("INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa,Departamento,Aceptacion) VALUES(31,'EN_COBRANZA','COBRANZA','ACEPTADA')");
            Check(!EnFlujo(), "Un Reclamo de Renta aún en Cobranza entró a Flujo.");
            Sql("UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='ACEPTADA',Departamento='ANALISIS' WHERE OrdenId=31");
            Check(EnFlujo(), "El análisis de Reclamo de Renta con anticipo no aparece en Flujo.");
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET condicionesPago='1' WHERE sec=2230");
            Check(!EnFlujo(), "El Reclamo de Renta al contado cambió de ruta.");
            Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET condicionesPago='2' WHERE sec=2230");
            Sql("UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='ORDENES_ACEPTADAS' WHERE OrdenId=31");
            Check(!EnFlujo(), "El Reclamo de Renta completado permaneció en Flujo.");
            Sql("DELETE dbo.GTOrdenDevolucionGestion WHERE OrdenId=31");
        }
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET idServicio=67,condicionesPago=NULL WHERE sec=2230");
        Console.WriteLine("OK rutas de Reclamo de Renta: Cobranza, Flujo y Órdenes Aceptadas.");
    }

    private static ArrastrePeriodoDto Periodo()
    {
        return new ArrastrePeriodoDto { Anio=2024, Mes=1, NombrePeriodo="Enero 2024", Dec499=1575m, Dec564=465m,
            Dec601=1110m, Dec606=2000m, Dec609=110m, Dec617=2110m, RucContribuyente="1799999999001",
            DetalleCasillasJson="{\"421\":1575,\"499\":1575,\"564\":465,\"606\":2000,\"609\":110,\"617\":2110}",
            ArchivoOrigen="104_prueba.xlsx", RazonSocialContribuyente="PRUEBA AISLADA" };
    }
    private static ArrastreComprobanteDto Fuente(string tipo, decimal valor)
    {
        return new ArrastreComprobanteDto { RucEmisor="1790012345001", RazonSocialEmisor="PRUEBA AISLADA",
            EstablecimientoRetencion="001", PuntoEmisionRetencion="001", SecuencialRetencion="000000101",
            FechaEmisionRetencion=new DateTime(2024,1,15), FechaPagoEfectiva=new DateTime(2024,1,15),
            PeriodoFiscalAnio=2024, PeriodoFiscalMes=1, ValorRetenidoTotal=valor,
            EsElectronico=tipo=="XML", ClaveAccesoSRI=tipo=="XML" ? new string('1',49) : null,
            ExisteEnXml=tipo=="XML", ExisteEnLevantamientoSri=tipo=="SRI", ExisteEnPdf=tipo=="PDF", OrigenDato=tipo };
    }
    private static CalculoCadenaResultado Calcular(ArrastreIvaRepository repo)
    {
        var p=repo.ObtenerPeriodos(31);
        return new ArrastreIvaCalculatorService().ProcesarCadena(p,repo.ObtenerComprobantes(31),repo.ObtenerMayores(31),
            repo.ObtenerConciliaciones(31),p[0].Dec605,p[0].Dec606,true,new DateTime(2026,11,11));
    }
    private static void Pure()
    {
        var p=Periodo();
        var original=typeof(ArrastrePeriodoDto).GetProperties().Where(x=>x.Name.StartsWith("Dec")).ToDictionary(x=>x.Name,x=>x.GetValue(p,null));
        var c=Fuente("XML",45m);
        ArrastreIvaConciliacionService.IncorporarFuente(c,c);
        ArrastreIvaConciliacionService.IncorporarFuente(c,Fuente("SRI",45m));
        ArrastreIvaConciliacionService.IncorporarFuente(c,Fuente("PDF",45m));
        c.EstadoAuditoria="APROBADO";
        var mayores=new List<ArrastreCuentaMayorDto>();
        foreach(string tipo in new[]{TipoMayorContable.IvaVentas,TipoMayorContable.IvaCompras,TipoMayorContable.RetencionesIva})
            mayores.Add(new ArrastreCuentaMayorDto {Anio=2024,Mes=1,TipoMayor=tipo,Creditos=45m,SaldoFinal=45m});
        var feb=new ArrastrePeriodoDto {Anio=2024,Mes=2,Dec499=1650m,Dec564=480m,Dec606=2100m,Dec609=120m};
        var result=new ArrastreIvaCalculatorService().ProcesarCadena(new List<ArrastrePeriodoDto>{p,feb},
            new List<ArrastreComprobanteDto>{c},mayores,new List<ArrastreConciliacionPeriodoDto>(),0m,2000m,true,new DateTime(2026,11,11));
        foreach(var pair in original) Check(object.Equals(pair.Value,typeof(ArrastrePeriodoDto).GetProperty(pair.Key).GetValue(p,null)),"El calculo altero "+pair.Key);
        Check(p.SaldoProxRetencionesAjustado==515m && feb.SaldoAnteriorRetencionesAjustado==515m,"El arrastre auditado no conserva su propia apertura.");
        Check(p.SaldoProxRetencionesReal==935m && feb.Dec606==2100m,"El escenario real o el declarado se contaminaron.");
        Check(result.Resumen.SaldoTributarioDeclaradoFinCadena==feb.Dec617,"El resumen perdio el saldo declarado.");
        Check(!new ArrastreComprobanteDto().ExisteEnXml,"Se invento una fuente XML.");
        Check(new ArrastrePeriodoDto {Anio=2024,Mes=1}.NombrePeriodo.Contains("2024"),"Se perdio el nombre del mes al leer SQL.");
        Check(c.FuentesRegistradas=="SRI + XML + PDF","Las fuentes no se acumularon.");
        ArrastreIvaConciliacionService.IncorporarFuente(c,Fuente("PDF",45m));
        Check(c.EsAprobado,"Recargar la misma evidencia retiro una aprobacion.");
        ArrastreIvaConciliacionService.IncorporarFuente(c,Fuente("SRI",40m));
        Check(!c.EsAprobado && c.ValorRetenidoTotal==45m && c.DiferenciaValorSriVsXml==5m,"No detecto un cambio de valor por fuente.");
        Fails(()=>ArrastreIvaConciliacionService.ValidarAprobacion(c,null),"Aprobo una diferencia sin motivo.");
        Fails(()=>ArrastreIvaConciliacionService.ValidarAprobacion(Fuente("SRI",45m),"revisado"),"Aprobo un listado sin respaldo.");
        var dup=Fuente("XML",45m);dup.ClaveAccesoSRI=new string('2',49);
        ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(new List<ArrastreComprobanteDto>{c,dup});
        Fails(()=>ArrastreIvaConciliacionService.ValidarAprobacion(c,"revisado"),"Aprobo un duplicado con una justificacion.");
        dup.EstadoAuditoria="RECHAZADO";
        ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(new List<ArrastreComprobanteDto>{c,dup});
        Check(c.EstadoConciliacion==EstadoConciliacionComprobante.DiferenciaValor,"El rechazo no resolvio la duplicidad.");
        var con=new ArrastreConsolidacionDto {ServicioId=67,RucContribuyente="1799999999001",CantidadComprobantesAprobados=1};
        ArrastreIvaConsolidacionService.EvaluarConsistenciaYBloqueos(con,new List<ArrastreComprobanteDto>{c},result.Periodos,result.Conciliaciones);
        Check(con.EstadoValidacionCierre=="BLOQUEADO","Permitio cerrar con diferencias sin justificar.");
        byte[] bytes=new ArrastreIvaExportService().GenerarReporteConsolidadoExcel(con,result.Periodos,new List<ArrastreComprobanteDto>{c},result,result.Conciliaciones);
        using(var book=new ExcelPackage(new MemoryStream(bytes)))
        {
            Check(Convert.ToDecimal(book.Workbook.Worksheets["1_Ingreso"].Cells[4,12].Value)==2110m,"El Excel cambio el 617 declarado.");
            Check(Convert.ToDecimal(book.Workbook.Worksheets["7_Calculo_Real"].Cells[4,7].Value)==935m,"El Excel no coincide con el calculo real.");
        }
        Console.WriteLine("OK: originales, arrastre independiente, fuentes, aprobaciones, duplicados y exportacion.");
    }
    private static void SqlChecks()
    {
        RutasRetenciones();
        RutasReclamoRenta();
        var repo=new ArrastreIvaRepository();
        repo.GuardarPeriodos(31,new List<ArrastrePeriodoDto>{Periodo()},54);
        var original=repo.ObtenerPeriodos(31).Single();
        Check(original.DetalleCasillasJson==Periodo().DetalleCasillasJson && original.ArchivoOrigen=="104_prueba.xlsx","No persistio el original del 104.");
        int id=repo.IncorporarComprobante(31,Fuente("XML",45m),54);
        repo.IncorporarComprobante(31,Fuente("SRI",45m),54);
        repo.IncorporarComprobante(31,Fuente("PDF",45m),54);
        var c=new ArrastreIvaRepository().ObtenerComprobantePorId(31,id);
        Check(c.ExisteEnXml && c.ExisteEnPdf && c.ExisteEnLevantamientoSri && c.ValorRetenidoPdf==45m,"Se perdieron fuentes al consultar SQL.");
        Check(repo.ObtenerComprobantes(31).Count==1,"Duplico la retencion al incorporar otra fuente.");
        Check(repo.AprobarComprobante(31,id,54),"No guardo la aprobacion.");
        Check(!repo.ActualizarComprobante(31,c,54,c.EstadoAuditoria,c.MovimientoCotejoId),"Una carga desactualizada sobrescribio una decision del asesor.");
        Check(repo.ObtenerComprobantePorId(31,id).EsAprobado,"La carga desactualizada retiro la aprobacion.");
        repo.IncorporarComprobante(31,Fuente("PDF",45m),54);
        Check(repo.ObtenerComprobantePorId(31,id).EsAprobado,"Una recarga identica retiro la aprobacion persistida.");
        repo.IncorporarComprobante(31,Fuente("PDF",40m),54);
        Check(!repo.ObtenerComprobantePorId(31,id).EsAprobado,"No retiro la aprobacion ante nueva evidencia diferente.");
        Fails(()=>repo.AprobarComprobante(31,id,54),"SQL aprobo una diferencia sin justificar.");
        var revisionAnterior=repo.ObtenerComprobantePorId(31,id);
        repo.IncorporarComprobante(31,Fuente("PDF",39m),54);
        var cambiar=typeof(ArrastreIvaRepository).GetMethod("CambiarAprobacion",BindingFlags.Static|BindingFlags.NonPublic);
        Check(!(bool)cambiar.Invoke(null,new object[]{revisionAnterior,54,"APROBADO","Revision anterior."}),"Una revision desactualizada aprobo evidencia que cambio.");
        Check(!repo.ObtenerComprobantePorId(31,id).EsAprobado,"La proteccion de concurrencia modifico la aprobacion.");
        repo.IncorporarComprobante(31,Fuente("PDF",40m),54);
        repo.JustificarDiferenciaConciliacion(31,id,54,"Diferencia sintetica revisada en prueba aislada.");
        Check(repo.ObtenerComprobantePorId(31,id).ConciliacionValidadaManualmente,"No persistio la justificacion del cotejo.");
        repo.AprobarComprobante(31,id,54,"Soporte revisado en prueba aislada.");
        repo.IncorporarComprobante(31,Fuente("PDF",40m),54);
        Check(repo.ObtenerComprobantePorId(31,id).EsAprobado,"Se perdio una aprobacion justificada al recargar sin cambios.");
        bool falloFuente=false;
        try { repo.IncorporarComprobante(31,Fuente("PDF",41m),999999); }
        catch(ApplicationException) { falloFuente=true; }
        var conservado=repo.ObtenerComprobantePorId(31,id);
        Check(falloFuente && conservado.EsAprobado && conservado.ValorRetenidoPdf==40m,"Una falla de auditoria dejo cambios parciales de fuente o aprobacion.");
        var conflicto=Fuente("XML",45m);conflicto.ClaveAccesoSRI=new string('2',49);
        Fails(()=>repo.IncorporarComprobante(31,conflicto,54),"Fusiono claves de acceso diferentes.");
        Fails(()=>repo.AprobarComprobante(31,id,55,"prueba"),"Un usuario comercial aprobo un comprobante.");
        var result=Calcular(repo);
        var per=result.Conciliaciones.Single();
        Check(per.TieneDiferenciasSinResolver,"El caso de prueba deberia tener diferencias.");
        repo.RegistrarValidacionAsesor(31,2024,1,"Diferencias revisadas en prueba aislada.",true,54,per);
        Check(!Calcular(new ArrastreIvaRepository()).Conciliaciones.Single().TieneDiferenciasSinResolver,"La justificacion del periodo no sobrevivio a otra lectura.");
        var mod=repo.ObtenerPeriodos(31).Single();mod.Dec609=111m;
        repo.GuardarPeriodos(31,new List<ArrastrePeriodoDto>{mod},54);
        Check(Calcular(repo).Conciliaciones.Single().TieneDiferenciasSinResolver,"Conservo una validacion de datos que cambiaron.");
        repo.GuardarSaldoInicialManual(31,2500m,54);
        result=Calcular(repo);
        Check(result.Periodos[0].SaldoAnteriorRetencionesAjustado==2500m && result.Periodos[0].Dec606==2000m,"El saldo manual altero el declarado o no persistio.");
        repo.RegistrarValidacionAsesor(31,2024,1,"Revision final del escenario aislado.",true,54,result.Conciliaciones.Single());
        Fails(()=>repo.CerrarExpediente(31,2230,54,"prueba","hash","BLOQUEADO",new List<string>(),new List<string>{"pendiente"}),"El repositorio ignoro un bloqueo de cierre.");
        Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PREANALISIS' WHERE Id=31");
        Fails(()=>repo.CerrarExpediente(31,2230,54,"prueba","hash","LISTO_PARA_GENERAR",new List<string>(),new List<string>()),"El preanalisis cerro el arrastre sin aceptacion.");
        Check(!repo.ObtenerCierreExpediente(31,2230).EsCerrado,"Un cierre rechazado dejo movimientos persistidos.");
        Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR' WHERE Id=31");
        Check(repo.CerrarExpediente(31,2230,54,"Cierre aislado.","hash","LISTO_PARA_GENERAR",new List<string>(),new List<string>()),"No guardo el cierre aislado.");
        Check(!EnFlujo() && Convert.ToString(Sql("SELECT Etapa FROM dbo.GTOrdenDevolucionGestion WHERE OrdenId=31"))=="ORDENES_ACEPTADAS","El cierre no retorno a la parte 3 de Ordenes Devoluciones.");
        Console.WriteLine("OK SQL aislado: persistencia, idempotencia, permisos y revision invalidada cuando cambian las fuentes.");
    }
    private static void ColdRead()
    {
        var repo=new ArrastreIvaRepository();
        var c=repo.ObtenerComprobantes(31).Single();
        Check(c.FuentesRegistradas=="SRI + XML + PDF" && c.EsAprobado && c.ConciliacionValidadaManualmente,"Se perdio evidencia o revision al reiniciar el proceso.");
        Check(!Calcular(repo).Conciliaciones.Single().TieneDiferenciasSinResolver,"La validacion del periodo dependia de memoria.");
        Check(repo.ObtenerCierreExpediente(31,2230).EsCerrado,"El cierre no persistio en SQL.");
        Check(repo.ReabrirExpediente(31,2230,54,"Reapertura aislada."),"No guardo la reapertura.");
        Check(EnFlujo(),"La reapertura no regreso a Flujo.");
        Check(repo.CerrarExpediente(31,2230,54,"Segundo cierre.","hash","LISTO_PARA_GENERAR",new List<string>(),new List<string>()),"No cerro una orden aceptada despues de reabrir.");
        Sql("UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='EN_SEGUIMIENTO' WHERE OrdenId=31");
        Fails(()=>repo.ReabrirExpediente(31,2230,54,"Reapertura tardia."),"La reapertura retiro una orden enviada a Seguimiento.");
        Console.WriteLine("OK SQL: fuentes y justificaciones disponibles desde un proceso nuevo.");
    }
    private static void LegacyRead()
    {
        var repo=new ArrastreIvaRepository();
        Check(repo.ObtenerConciliaciones(31).Count==0,"La estructura anterior simulo revisiones persistidas.");
        Fails(()=>repo.GuardarPeriodos(31,new List<ArrastrePeriodoDto>{Periodo()},54),"Guardo sin la migracion requerida.");
        Check(repo.ObtenerPeriodos(31).Count==0,"Una escritura rechazada dejo datos ficticios en cache.");
        Console.WriteLine("OK SQL: lectura compatible y escritura bloqueada sin cambios en una estructura anterior.");
    }
    public static int Main(string[] args)
    {
        string bin=Path.Combine(args[0],"bin");
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,e)=> {
            string file=Path.Combine(bin,new AssemblyName(e.Name).Name+".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        try
        {
            if(args.Length>1 && args[1]=="legacy") LegacyRead();
            else if(args.Length>1 && args[1]=="cold") ColdRead();
            else { Pure(); RutasUi(); if(args.Length>1 && args[1]=="sql") SqlChecks(); }
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
