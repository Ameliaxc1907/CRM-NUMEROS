using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Data.EntityClient;
using System.Reflection;

// Opera únicamente sobre los dos casos ficticios de pruebas_iva_tercera_edad_local.sql.
class IvaTerceraEdadLocalChecks
{
    static Assembly app;
    static string conexion;
    static int g1, g2, c1, c2, usuario, orden1, orden2, documento, pago, checks;
    static object Call(string tipo, string metodo, params object[] argumentos)
    {
        try { return app.GetType(tipo, true).GetMethod(metodo, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public,
            null, Array.ConvertAll(argumentos, a => a.GetType()), null).Invoke(null, argumentos); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
    }
    static object Sql(string consulta, params SqlParameter[] parametros)
    {
        using (var db = new SqlConnection(conexion))
        using (var cmd = new SqlCommand(consulta, db))
        {
            db.Open(); cmd.Parameters.AddRange(parametros); return cmd.ExecuteScalar();
        }
    }
    static int Id(string campo, string codigo)
    {
        return Convert.ToInt32(Sql("SELECT " + campo + " FROM GTCLIENTESSERVICIOS WHERE proceso=@codigo", new SqlParameter("@codigo",codigo)));
    }
    static void Check(bool valor, string nombre)
    {
        if (!valor) throw new Exception("FAIL: " + nombre);
        checks++; Console.WriteLine("PASS: " + nombre);
    }
    static void Estado(int orden, string estado)
    {
        Call("AspxMvc.GestionTributaria.OrdenesDevolucionesService", "ActualizarEstado", orden,estado,usuario);
    }
    static void Bloqueado(int orden, string nombre)
    {
        bool bloqueo=false;
        try { Estado(orden,"PROCESAR"); }
        catch (InvalidOperationException ex) { bloqueo=ex.Message.Contains("pago total"); }
        Check(bloqueo,nombre);
        Check(Convert.ToString(Sql("SELECT Estado FROM GTORDENESDEVOLUCIONES WHERE Id=@id",new SqlParameter("@id",orden)))=="PREANALISIS", "El rechazo no cambia la orden");
    }
    static void ActualizarPago() { Call("AspxMvc.VentasFlujoService","ActualizarEstadoPago",g2); }
    static void ValidarLocal(string cadena)
    {
        var b=new SqlConnectionStringBuilder(cadena);
        if(b.DataSource!="localhost" || b.InitialCatalog!="db_aab800_numerosacesores")
            throw new Exception("Se rechaza cualquier conexión distinta de la base local autorizada.");
    }
    static int Main(string[] args)
    {
        try
        {
            conexion=ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            ValidarLocal(conexion);
            ValidarLocal(new EntityConnectionStringBuilder(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvEntities"].ConnectionString).ProviderConnectionString);
            app=Assembly.LoadFrom(args[0]);
            g1=Id("sec","PRUEBA-IVA-G1-20261008");g2=Id("sec","PRUEBA-IVA-G2-20261008");
            c1=Id("idCliente","PRUEBA-IVA-G1-20261008");c2=Id("idCliente","PRUEBA-IVA-G2-20261008");
            usuario=Convert.ToInt32(Sql("SELECT TOP(1) usu_secuencial FROM Usuario WHERE tipoUsuario=1 AND usu_estado='A' ORDER BY usu_secuencial"));
            Check(g1>0 && g2>0 && c1!=c2,"Dos ventas ficticias independientes");
            int cambios=Convert.ToInt32(Sql(@"SELECT
(SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE (VentaId=@g1 AND Estado<>'PROCESAR') OR (VentaId=@g2 AND Estado<>'PREANALISIS'))
+(SELECT COUNT(*) FROM GTPAGOSERVICIOS WHERE idServicio IN (@g1,@g2))
+(SELECT COUNT(*) FROM CobranzaPago P JOIN CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera
  WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen IN (@g1,@g2));",new SqlParameter("@g1",g1),new SqlParameter("@g2",g2)));
            Check(cambios==0,"Casos sin cambios manuales ni pagos previos: no sobrescribir pruebas del usuario");
            string servicio="AspxMvc.GestionTributaria.OrdenesDevolucionesService";
            Check(Convert.ToInt32(Call(servicio,"ObtenerGrupoTerceraEdad",c1))==1,"Grupo 1 correctamente clasificado");
            Check(Convert.ToInt32(Call(servicio,"ObtenerGrupoTerceraEdad",c2))==2,"Grupo 2 correctamente clasificado");
            Check((bool)Call(servicio,"CrearOrdenDesdeVentaRegistrada",g1,usuario,"PROCESAR"),"Grupo 1 crea orden para procesar sin pago previo");
            Check((bool)Call(servicio,"CrearOrdenDesdeVentaRegistrada",g2,usuario,"PREANALISIS"),"Grupo 2 crea orden de preanálisis sin pago previo");
            orden1=Convert.ToInt32(Sql("SELECT Id FROM GTORDENESDEVOLUCIONES WHERE VentaId=@id",new SqlParameter("@id",g1)));
            orden2=Convert.ToInt32(Sql("SELECT Id FROM GTORDENESDEVOLUCIONES WHERE VentaId=@id",new SqlParameter("@id",g2)));
            Check((bool)Call(servicio,"CrearOrdenDesdeVentaRegistrada",g2,usuario,"PREANALISIS"),"Reintento válido");
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=@id",new SqlParameter("@id",g2)))==1,"No duplica órdenes");
            var consulta=app.GetType(servicio,true).GetMethod("ConsultarOrdenes",BindingFlags.Static|BindingFlags.NonPublic);
            var bandeja=(DataTable)consulta.Invoke(null,new object[]{"","PRUEBA-IVA-G","",0,null,null,0});
            Check(bandeja.Rows.Count==2,"Ambos casos aparecen en la consulta de Órdenes Devoluciones");
            Bloqueado(orden2,"Grupo 2 sin pago no puede procesar");
            documento=Convert.ToInt32(Sql(@"INSERT CobranzaDocumento(IdCliente,OrigenDocumento,IdOrigen,NumeroDocumento,MontoOriginal,SaldoPendiente,UsuarioRegistro)
VALUES(@cliente,'GTCLIENTESSERVICIOS',@venta,'PRUEBA-IVA-CHECK-TEMP',57.50,57.50,@usuario); SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@cliente",c2),new SqlParameter("@venta",g2),new SqlParameter("@usuario",usuario)));
            pago=Convert.ToInt32(Sql(@"INSERT CobranzaPago(IdDocumentoCartera,IdCliente,FechaPago,MontoPagado,MetodoPago,Referencia,Estado,UsuarioRegistro)
VALUES(@documento,@cliente,GETDATE(),10,'PRUEBA_LOCAL','PRUEBA-IVA-CHECK-TEMP','REGISTRADO',@usuario);SELECT CAST(SCOPE_IDENTITY() AS int);",
                new SqlParameter("@documento",documento),new SqlParameter("@cliente",c2),new SqlParameter("@usuario",usuario)));
            ActualizarPago();
            Bloqueado(orden2,"Grupo 2 con pago parcial no puede procesar");
            Sql("UPDATE CobranzaPago SET MontoPagado=57.50 WHERE IdPago=@id",new SqlParameter("@id",pago));
            Sql("UPDATE GTCLIENTESSERVICIOS SET EstadoPago='PENDIENTE' WHERE sec=@id",new SqlParameter("@id",g2));
            Bloqueado(orden2,"Importe completo sin confirmación no habilita procesar");
            ActualizarPago();
            Check(Convert.ToString(Sql("SELECT EstadoPago FROM GTCLIENTESSERVICIOS WHERE sec=@id",new SqlParameter("@id",g2)))=="PAGADA","Confirmación actualiza EstadoPago");
            Check(Convert.ToString(Sql("SELECT Estado FROM GTORDENESDEVOLUCIONES WHERE Id=@id",new SqlParameter("@id",orden2)))=="PREANALISIS","Confirmar pago no cambia automáticamente la orden");
            Estado(orden2,"PROCESAR");
            Check(Convert.ToString(Sql("SELECT Estado FROM GTORDENESDEVOLUCIONES WHERE Id=@id",new SqlParameter("@id",orden2)))=="PROCESAR","Grupo 2 pagado permite procesar manualmente");
            Estado(orden2,"FINALIZADO");
            Check(Convert.ToInt32(Sql("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=@id",new SqlParameter("@id",g2)))==1,"Finalización actualiza venta");
            Estado(orden2,"PREANALISIS");
            Sql("UPDATE CobranzaPago SET Estado='ANULADO' WHERE IdPago=@id",new SqlParameter("@id",pago));ActualizarPago();
            Bloqueado(orden2,"Un pago anulado no habilita procesar");
            Estado(orden1,"FINALIZADO");
            Check(Convert.ToString(Sql("SELECT EstadoPago FROM GTCLIENTESSERVICIOS WHERE sec=@id",new SqlParameter("@id",g1)))=="PENDIENTE","Grupo 1 finaliza manteniendo cobro pendiente");
            object renovacion=Activator.CreateInstance(app.GetType("AspxMvc.GestionTributaria.Renovacion",true));
            var periodo=renovacion.GetType().GetMethod("periodoRenovacionPendiente",BindingFlags.Instance|BindingFlags.NonPublic);
            Check((DateTime)periodo.Invoke(renovacion,new object[]{new DateTime(2026,8,1),1,new DateTime(2026,9,1)})==new DateTime(2026,9,1),"Periodicidad mensual calcula septiembre desde agosto");
            Console.WriteLine("COMPLETADO: "+checks+" comprobaciones locales. Clientes "+c1+"/"+c2+", ventas "+g1+"/"+g2+", órdenes "+orden1+"/"+orden2);
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message); return 1; }
        finally
        {
            if(pago>0) Sql("DELETE CobranzaPago WHERE IdPago=@pago AND Referencia='PRUEBA-IVA-CHECK-TEMP'",new SqlParameter("@pago",pago));
            if(documento>0) Sql("DELETE CobranzaDocumento WHERE IdDocumentoCartera=@id AND NumeroDocumento='PRUEBA-IVA-CHECK-TEMP'",new SqlParameter("@id",documento));
            if(orden1>0 && orden2>0)
            {
                Sql(@"UPDATE GTORDENESDEVOLUCIONES SET Estado=CASE VentaId WHEN @g1 THEN 'PROCESAR' ELSE 'PREANALISIS' END WHERE VentaId IN (@g1,@g2);
UPDATE GTCLIENTESSERVICIOS SET estadoProceso=6,estado='PROCESADO',EstadoPago='PENDIENTE',estadoAprobado='APROBADO',FechaFinalizacionAnalisis=NULL,FechaPagoTotal=NULL
WHERE sec IN (@g1,@g2);",new SqlParameter("@g1",g1),new SqlParameter("@g2",g2));
            }
        }
    }
}
