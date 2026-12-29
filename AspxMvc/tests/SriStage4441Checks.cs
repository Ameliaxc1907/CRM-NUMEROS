using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class SriStage4441Checks
{
    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new Exception("ASSERTION FAILED: " + msg);
    }

    public static void Run()
    {
        Assembly asm = typeof(AspxMvc.GestionTributaria.RentaRetencionesRevisionService).Assembly;

        // 1. Verificar ausencia de Thread.Sleep en Ingresos.aspx.cs (ProcesarRetencionesDesdeAgente / IntentarRecuperarRetencionesAgentePendiente)
        string ingresosPath = @"c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\Ingresos.aspx.cs";
        string ingresosSrc = File.ReadAllText(ingresosPath);
        int idxStart = ingresosSrc.IndexOf("IntentarRecuperarRetencionesAgentePendiente", StringComparison.Ordinal);
        int idxEnd = ingresosSrc.IndexOf("private void ProcesarComprobantesDesdeApi", StringComparison.Ordinal);
        Assert(idxStart > 0 && idxEnd > idxStart, "Deben existir los métodos de agente en Ingresos.aspx.cs");
        string block = ingresosSrc.Substring(idxStart, idxEnd - idxStart);
        Assert(!block.Contains("Thread.Sleep"), "ProcesarRetencionesDesdeAgente no debe usar Thread.Sleep");

        // 2. Verificar ClienteId=0 rechazado en SriComprobantesApiClient.EncolarTrabajoAgenteAsync
        Type apiClientType = asm.GetType("AspxMvc.Clases.SriComprobantesApiClient", true);
        MethodInfo encolarMethod = apiClientType.GetMethod("EncolarTrabajoAgenteAsync", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Type peticionType = asm.GetType("AspxMvc.Clases.SriConsultaPeticion", true);
        object peticion = Activator.CreateInstance(peticionType);
        peticionType.GetProperty("Usuario").SetValue(peticion, "1710034065001");
        peticionType.GetProperty("Password").SetValue(peticion, "secret");
        peticionType.GetProperty("TipoComprobante").SetValue(peticion, 6);

        bool threwZeroCli = false;
        try
        {
            var task = (Task)encolarMethod.Invoke(null, new object[]
            {
                0, 10, 0, 1, peticion, new[] { Tuple.Create(2025, 3) }, CancellationToken.None, null, 0, "http://127.0.0.1:9/", "k"
            });
            task.GetAwaiter().GetResult();
        }
        catch (InvalidOperationException ex)
        {
            threwZeroCli = ex.Message.Contains("ClienteId");
        }
        Assert(threwZeroCli, "EncolarTrabajoAgenteAsync debe rechazar ServicioId=0 con ClienteId=0");

        // 3. Verificar persistencia atómica y aislamiento de referencias en RentaRetencionesRevisionService
        Type revType = asm.GetType("AspxMvc.GestionTributaria.RentaRetencionesRevisionService", true);
        Type refType = revType.GetNestedType("ReferenciaTrabajoAgenteRentaDto", BindingFlags.NonPublic | BindingFlags.Public);
        MethodInfo guardarRef = revType.GetMethod("GuardarReferenciaAgenteRenta", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        MethodInfo leerRef = revType.GetMethod("LeerReferenciaAgenteRenta", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        MethodInfo recuperarAsync = revType.GetMethod("IntentarRecuperarTrabajoAgenteAsync", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        string tempRoot = Path.Combine(Path.GetTempPath(), "CrmStage4441_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        try
        {
            object dto = Activator.CreateInstance(refType);
            refType.GetProperty("JobId").SetValue(dto, "job_rec_2025");
            refType.GetProperty("ServicioId").SetValue(dto, 69);
            refType.GetProperty("OrdenId").SetValue(dto, 501);
            refType.GetProperty("ClienteId").SetValue(dto, 77);
            refType.GetProperty("AnioFiscal").SetValue(dto, 2025);
            refType.GetProperty("RucConsulta").SetValue(dto, "1710034065001");
            refType.GetProperty("IdempotencyKey").SetValue(dto, "crm-s69-ord501-c77-202503");
            refType.GetProperty("FechaEncoladoUtc").SetValue(dto, DateTime.UtcNow);
            refType.GetProperty("Sincronizado").SetValue(dto, false);
            guardarRef.Invoke(null, new object[] { tempRoot, dto });

            // Simular reciclaje de IIS: releer desde disco
            object leido = leerRef.Invoke(null, new object[] { tempRoot, 501, 2025 });
            Assert(leido != null && (string)refType.GetProperty("JobId").GetValue(leido) == "job_rec_2025", "Debe persistir y releer referencia");

            // Rechazar asociación cruzada (otro servicio/cliente)
            var mismatchTask = (Task)recuperarAsync.Invoke(null, new object[]
            {
                501, 68, 77, "1710034065001", 2025, tempRoot, CancellationToken.None, "http://127.0.0.1:9/", "k"
            });
            mismatchTask.GetAwaiter().GetResult();
            object mismatchRes = mismatchTask.GetType().GetProperty("Result").GetValue(mismatchTask);
            Assert(!(bool)mismatchRes.GetType().GetProperty("Recuperado").GetValue(mismatchRes), "Debe rechazar recuperación con servicio distinto");

            // Si ya está Sincronizado=true, retorna YaSincronizado sin red
            refType.GetProperty("Sincronizado").SetValue(dto, true);
            guardarRef.Invoke(null, new object[] { tempRoot, dto });
            var yaSyncTask = (Task)recuperarAsync.Invoke(null, new object[]
            {
                501, 69, 77, "1710034065001", 2025, tempRoot, CancellationToken.None, "http://127.0.0.1:9/", "k"
            });
            yaSyncTask.GetAwaiter().GetResult();
            object yaSyncRes = yaSyncTask.GetType().GetProperty("Result").GetValue(yaSyncTask);
            Assert((bool)yaSyncRes.GetType().GetProperty("YaSincronizado").GetValue(yaSyncRes), "Trabajo ya sincronizado no debe re-descargar");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
        }

        Console.WriteLine("ALL CRM STAGE 4.44.1 CHECKS PASSED (100%).");
    }
}
