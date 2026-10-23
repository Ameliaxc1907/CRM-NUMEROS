using System;
using System.Collections.Generic;
using System.Reflection;
using AspxMvc.GestionTributaria;

// Solo funciones reales en memoria y archivos temporales de las suites anteriores.
// Sin SQL ni navegacion. Ejecutar exclusivamente con un ejecutor aprobado por Seguridad.
internal static class Fase7Checks
{
    private static int checks;
    private static void Check(bool ok, string nombre)
    {
        if (!ok) throw new Exception("FALLO: " + nombre);
        checks++;
        Console.WriteLine("OK [MEMORIA] " + nombre);
    }
    private static void Reject(Action action, string nombre)
    {
        try { action(); }
        catch (InvalidOperationException) { Check(true,nombre); return; }
        catch (TargetInvocationException ex)
        {
            if (!(ex.InnerException is InvalidOperationException)) throw;
            Check(true,nombre); return;
        }
        throw new Exception("No se rechazo: " + nombre);
    }
    private static decimal Validar(List<CompensacionCarteraDto> lista, decimal subtotal, out decimal condonado)
    {
        var metodo=typeof(DevolucionLiquidacionService).GetMethod("ValidarCompensaciones",BindingFlags.NonPublic|BindingFlags.Static);
        object[] args={lista,subtotal,0m};
        decimal aplicado=(decimal)metodo.Invoke(null,args);
        condonado=(decimal)args[2];
        return aplicado;
    }
    private static CompensacionCarteraDto Deuda(int id, decimal monto, decimal condonado=0m, string motivo="")
    {
        return new CompensacionCarteraDto {IdDocumentoCartera=id,MontoAplicado=monto,MontoCondonado=condonado,MotivoCondonacion=motivo};
    }
    public static int Main(string[] args)
    {
        if (Fase6Checks.Main(args)!=0) return 1;
        try
        {
            // Tasas sinteticas: no establecen una tarifa comercial o tributaria.
            Check(DevolucionLiquidacionService.CalcularIvaHonorarios(100.10m,5m)==5.00m,"IVA con redondeo nativo: mitad par inferior");
            Check(DevolucionLiquidacionService.CalcularIvaHonorarios(100.30m,5m)==5.02m,"IVA con redondeo nativo: mitad par superior");
            Check(DevolucionLiquidacionService.CalcularIvaHonorarios(100m,0m)==0m,"IVA explicito cero");
            Reject(delegate { DevolucionLiquidacionService.CalcularIvaHonorarios(-1m,5m); },"Base negativa");
            Reject(delegate { DevolucionLiquidacionService.CalcularIvaHonorarios(1.001m,5m); },"Base con mas de dos decimales");
            Reject(delegate { DevolucionLiquidacionService.CalcularIvaHonorarios(10m,100.01m); },"Tasa fuera de rango");
            decimal condonado;
            decimal subtotal=1000m-100m-DevolucionLiquidacionService.CalcularIvaHonorarios(100m,5m);
            Check(Validar(new List<CompensacionCarteraDto>{Deuda(1,200m),Deuda(2,300m)},subtotal,out condonado)==500m
                && condonado==0m,"Lista valida: suma exacta contra disponible despues de IVA");
            Check(Validar(new List<CompensacionCarteraDto>{Deuda(1,subtotal)},subtotal,out condonado)==subtotal,"Compensacion hasta el limite disponible");
            Check(Validar(new List<CompensacionCarteraDto>{Deuda(1,20m,10m,"Revision autorizada")},subtotal,out condonado)==20m
                && condonado==10m,"Aplicacion y condonacion se conservan separadas");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{Deuda(1,subtotal+0.01m)},subtotal,out c); },"Exceso de disponible");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{Deuda(1,1m),Deuda(1,1m)},subtotal,out c); },"Documento duplicado");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{null},subtotal,out c); },"Elemento nulo");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{Deuda(1,1.001m)},subtotal,out c); },"Aplicacion con precision invalida");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{Deuda(1,0m,1m,"no")},subtotal,out c); },"Condonacion sin motivo suficiente");
            Reject(delegate { decimal c; Validar(new List<CompensacionCarteraDto>{Deuda(1,0m)},subtotal,out c); },"Operacion vacia");
            var huella=typeof(DevolucionLiquidacionService).GetMethod("CalcularHuella",BindingFlags.NonPublic|BindingFlags.Static);
            object[] original={1,"NETO_SRI",10m,0m,100m,100m,"","",5m,5m,105m};
            string a=(string)huella.Invoke(null,original);
            for(int i=8;i<=10;i++)
            {
                object[] cambio=(object[])original.Clone(); cambio[i]=(decimal)cambio[i]+1m;
                Check(a!=(string)huella.Invoke(null,cambio),"Huella cambia con componente IVA/total " + i);
            }
            Console.WriteLine("FASE7_MEMORIA_OK: {0}. No prueba transacciones SQL, retenciones persistidas ni UI.",checks);
            return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
