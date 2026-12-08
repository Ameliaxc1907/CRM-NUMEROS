param([switch]$SkipBuild, [string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Core') {
    $command = '& {' + [IO.File]::ReadAllText($PSCommandPath) + "} -ProjectRoot '" + $ProjectRoot.Replace("'", "''") + "'"
    if ($SkipBuild) { $command += ' -SkipBuild' }
    & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $command
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas SQL de órdenes y Cartera.' }
    return
}
$testId = [Guid]::NewGuid().ToString('N')
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('ordenes_cartera_checks_' + $testId)
$database = 'OrdenesCarteraChecks_' + $testId
$connection = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$database;Integrated Security=True;Encrypt=False;Connect Timeout=15"
try {
    if (!$SkipBuild) {
        & 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe' (Join-Path $ProjectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /p:VisualStudioVersion=18.0 /v:quiet /nologo /clp:ErrorsOnly
        if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del CRM.' }
    }
    New-Item -ItemType Directory -Path $testRoot | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'bin') -Filter '*.dll' | Copy-Item -Destination $testRoot
    $source = @'
using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using AspxMvc.Clases;
using AspxMvc.Datos;

public static class OrdenesCarteraChecks
{
    static string connection;
    static int checks, nextId;
    static readonly Type service = typeof(AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService);
    static readonly BindingFlags hiddenStatic = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly BindingFlags hiddenInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Invoke(Type type, object target, string method, params object[] args)
    {
        try { return type.GetMethods(target == null ? hiddenStatic : hiddenInstance)
            .Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(target, args); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
    }
    static object Sql(string text, string target = null)
    {
        using (var cn = new SqlConnection(target ?? connection))
        using (var cmd = new SqlCommand(text, cn)) { cn.Open(); return cmd.ExecuteScalar(); }
    }
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception("Falló: " + label);
        checks++;
    }
    static void Rechazar(Type tipo, string metodo, string motivo, params object[] argumentos)
    {
        bool rechazado = false;
        try { Invoke(tipo,null,metodo,argumentos); }
        catch (InvalidOperationException ex) { rechazado=ex.Message.Contains(motivo); }
        Check(rechazado,metodo + ": " + motivo);
    }
    static int Seed(int servicio, string etapa, string condicion = "2", bool documento = true)
    {
        int id = ++nextId;
        Sql(@"INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,total,anticipo,condicionesPago,aprobacion,estado,estadoEliminado,estadoProceso,EstadoPago,estadoAprobado,FechaPagoTotal)
                VALUES(" + id + "," + id + "," + servicio + @",100,50,'" + condicion + @"','AUTORIZADO','ACTIVO','NO',0,'PAGADA','PAGADA',GETDATE());
            SET IDENTITY_INSERT dbo.GTORDENESDEVOLUCIONES ON;
            INSERT dbo.GTORDENESDEVOLUCIONES(Id,VentaId,Estado,ValorServicioPropuesto) VALUES(" + id + "," + id + @",'PROCESAR',100);
            SET IDENTITY_INSERT dbo.GTORDENESDEVOLUCIONES OFF;
            INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa,Aceptacion,UsuarioActualiza) VALUES(" + id + ",'" + etapa + @"','ACEPTADA',1);" +
            @"INSERT dbo.AnalisisOportunidadTramite VALUES(" + id + "," + id + @");
              INSERT dbo.GTSEGUIMIENTOTRAMITES VALUES(" + id + @",1,GETDATE());" +
            (documento ? @"INSERT dbo.CobranzaDocumento(IdCliente,OrigenDocumento,IdOrigen,MontoOriginal,SaldoPendiente,Activo)
                VALUES(" + id + ",'GTCLIENTESSERVICIOS'," + id + ",100,0,0);" : ""));
        return id;
    }
    static void Sync(CobranzaDataAccess cartera)
    {
        cartera.SincronizarDocumentos(true);
    }
    static void Balance(int id, decimal saldo, bool activo)
    {
        Check(Convert.ToDecimal(Sql("SELECT SaldoPendiente FROM dbo.CobranzaDocumento WHERE IdOrigen=" + id)) == saldo, "saldo " + id);
        Check(Convert.ToBoolean(Sql("SELECT Activo FROM dbo.CobranzaDocumento WHERE IdOrigen=" + id)) == activo, "disponibilidad " + id);
    }
    static void Schema(string root)
    {
        Sql(@"CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,total decimal(18,2),anticipo decimal(18,2),
            condicionesPago varchar(30),aprobacion varchar(80),estado varchar(80),estadoEliminado varchar(5),estadoProceso int,EstadoPago varchar(30),NegociacionConNumeros bit,
            estadoAprobado varchar(30),FechaPagoTotal datetime,proceso varchar(100),FechaEntrega datetime,FechaVenta datetime,fechaRegistro datetime,
            FechaLimiteCobroComercial datetime,FechaFinalizacionAnalisis datetime,idVendedor1 int,observacionCoordinador varchar(500),
            ContratoFirmado bit DEFAULT 1,ContratoArchivoRuta varchar(200) DEFAULT 'contrato-prueba.pdf',lineaServicio varchar(30) DEFAULT 'TRIBUTARIA',
            asignacionUsuario int,EsVentaDevoluciones bit DEFAULT 1,NumCotizacion varchar(100),anio varchar(4),mes varchar(20),
            anioHasta varchar(4),mesHasta varchar(20),valorReclamo decimal(18,2),TasaDevolucion decimal(18,2),valor decimal(18,2),iva decimal(18,2));
            CREATE TABLE dbo.GTORDENESDEVOLUCIONES(Id int IDENTITY PRIMARY KEY,VentaId int UNIQUE,Estado varchar(30),ValorServicioPropuesto decimal(18,2),
                ValorRecuperable decimal(18,2),FechaActualizacion datetime,ActualizadoPor int,FechaDesde date,FechaHasta date,FechaCreacion datetime,CreadoPor int,
                ValorSaldoFavorEstimado decimal(18,2),OrdenOrigenId int);
            CREATE TABLE dbo.GTOrdenDevolucionGestion(OrdenId int PRIMARY KEY,Etapa varchar(30),Aceptacion varchar(10),UsuarioActualiza int,
                ResponsableAnalisisId int,FechaActualizacion datetime,Departamento varchar(30) DEFAULT 'ANALISIS',Evidencia varchar(500));
            CREATE TABLE dbo.GTOrdenDevolucionHistorial(OrdenId int,Etapa varchar(30),Departamento varchar(30),Aceptacion varchar(10),
                ValorRecuperable decimal(18,2),ValorServicioPropuesto decimal(18,2),Observaciones varchar(2000),Evidencia varchar(500),UsuarioId int);
            CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,usu_nombre varchar(100),tipoUsuario int,usu_estado varchar(1));
            CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,idEjecutivoCuenta int);
            CREATE TABLE dbo.Xperticia360Atencion(ClienteId int,UsuarioId int,FechaAtencion datetime,TipoAtencion nvarchar(50),Estado varchar(30),Comentario nvarchar(2000));
            CREATE TABLE dbo.GTCLIENTEGRUPOTERCERAEDAD(ClienteId int PRIMARY KEY,Grupo int);
            CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion varchar(100));
            INSERT dbo.GTSERVICIOS VALUES(60,'RECLAMO DE IVA NATURALES'),(61,'DEVOLUCION IVA TERCERA EDAD'),(66,'SERVICIO 66'),(67,'SERVICIO 67'),(68,'SERVICIO 68'),(69,'SERVICIO 69');
            CREATE TABLE dbo.CobranzaDocumento(IdDocumentoCartera int IDENTITY PRIMARY KEY,IdCliente int,OrigenDocumento varchar(50),IdOrigen int,
                NumeroDocumento varchar(100),FechaEmision date,FechaVencimiento date,MontoOriginal decimal(18,2),MontoPagado decimal(18,2),
                SaldoPendiente decimal(18,2),EstadoCobranza varchar(30),Activo bit,UsuarioRegistro int,FechaActualizacion datetime,
                ResponsableCobranzaId int,ObservacionGeneral varchar(500));
            CREATE TABLE dbo.CobranzaPago(IdPago int IDENTITY PRIMARY KEY,IdDocumentoCartera int,IdCliente int,MontoPagado decimal(18,2),Estado varchar(30));
            CREATE TABLE dbo.GTPAGOSERVICIOS(idServicio int,pago decimal(18,2),estado varchar(30));
            CREATE TABLE dbo.AnalisisOportunidadTramite(Id int PRIMARY KEY,VentaId int);
            CREATE TABLE dbo.GTSEGUIMIENTOTRAMITES(idOportunidad int,resolucionValidada bit,fechaAcreditacionFinal datetime);
            CREATE TABLE dbo.ComercialSolicitudCobranza(VentaId int,Estado varchar(30));
            CREATE TABLE dbo.CobranzaAcuerdoPago(IdAcuerdo int,IdDocumentoCartera int,Activo bit,Estado varchar(30));
            CREATE TABLE dbo.CobranzaAcuerdoPagoCuota(IdAcuerdo int,PagoRecibido decimal(18,2),MontoCuota decimal(18,2));
            CREATE TABLE dbo.CobranzaPromesaPago(IdDocumentoCartera int,Activo bit,Estado varchar(30));");
        string script = File.ReadAllText(Path.Combine(root, "db/20260819_001_cobranza_numero_proceso.sql"));
        Sql(Regex.Split(script.Substring(script.IndexOf("CREATE OR ALTER PROCEDURE", StringComparison.Ordinal)), @"(?im)^GO\s*$")[0]);
    }
    static void CreacionConTrigger(string root)
    {
        var inserciones = Regex.Matches(File.ReadAllText(Path.Combine(root, "GestionTributaria/OrdenesDevolucionesService.cs")),
            @"INSERT INTO GTORDENESDEVOLUCIONES\s*[^""]+");
        Check(inserciones.Count == 2, "se comprueban ambas rutas de creación de órdenes");
        string script = File.ReadAllText(Path.Combine(root, "db/20261022_004_trigger_validar_duplicado_ordenes.sql"));
        foreach (string batch in Regex.Split(script, @"(?im)^GO\s*$"))
            if (!string.IsNullOrWhiteSpace(batch)) Sql(batch);
        Sql("CREATE TABLE dbo.OrdenTriggerAuditoria(Id int IDENTITY(10000,1),OrdenId int)");
        Sql(@"CREATE TRIGGER dbo.TR_OrdenTriggerAuditoria ON dbo.GTORDENESDEVOLUCIONES AFTER INSERT AS
            BEGIN SET NOCOUNT ON; INSERT dbo.OrdenTriggerAuditoria(OrdenId) SELECT Id FROM inserted; END");
        for (int i = 0; i < inserciones.Count; i++)
        {
            int venta = 100000 + i;
            Sql("INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,anio) VALUES(" + venta + "," + venta + ",69,'2026')");
            using (var cn = new SqlConnection(connection))
            using (var cmd = new SqlCommand(inserciones[i].Value, cn))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                cmd.Parameters.AddWithValue("@estado", "PREANALISIS");
                cmd.Parameters.AddWithValue("@desde", new DateTime(2026,1,1));
                cmd.Parameters.AddWithValue("@hasta", new DateTime(2026,12,31));
                cmd.Parameters.AddWithValue("@usuario", 1);
                cmd.Parameters.AddWithValue("@valorSaldoFavorEstimado", 1500m);
                cmd.Parameters.AddWithValue("@ordenOrigenId", DBNull.Value);
                cn.Open();
                int ordenId = Convert.ToInt32(cmd.ExecuteScalar());
                Check(ordenId > 0 && Convert.ToInt32(Sql("SELECT VentaId FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=" + ordenId)) == venta,
                    "la ruta " + i + " devuelve el ID de su orden con el trigger activo");
                Check(Convert.ToInt32(Sql("SELECT OrdenId FROM dbo.OrdenTriggerAuditoria WHERE Id>=10000 AND OrdenId=" + ordenId)) == ordenId,
                    "la identidad generada por otro trigger no sustituye el ID de la orden");
                int duplicada = venta + 100;
                Sql("INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,anio) VALUES(" + duplicada + "," + venta + ",69,'2026')");
                cmd.Parameters["@venta"].Value = duplicada;
                bool rechazada = false;
                try { cmd.ExecuteScalar(); }
                catch (SqlException ex) { rechazada = ex.Errors.Cast<SqlError>().Any(e => e.Number == 51301); }
                Check(rechazada && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + duplicada)) == 0,
                    "el trigger sigue rechazando duplicados sin guardar la orden");
            }
        }
        Console.WriteLine("Ambas rutas crean la orden con triggers activos y conservan el bloqueo de duplicados.");
    }
    static void AnticipoReclamoConSaldo()
    {
        var cartera = new CobranzaDataAccess();
        int id = Seed(67, "EN_COBRANZA");
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET anticipo=0,estadoProceso=11 WHERE sec=" + id
            + "; UPDATE dbo.GTOrdenDevolucionGestion SET Departamento='COBRANZA' WHERE OrdenId=" + id
            + "; UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PREANALISIS' WHERE Id=" + id
            + "; UPDATE dbo.GTSEGUIMIENTOTRAMITES SET fechaAcreditacionFinal=NULL WHERE idOportunidad=" + id);
        Sync(cartera); Balance(id,100,true);

        Sql("INSERT dbo.CobranzaPago SELECT IdDocumentoCartera,IdCliente,30,'REGISTRADO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + id
            + "; UPDATE dbo.GTCLIENTESSERVICIOS SET estadoProceso=6 WHERE sec=" + id
            + "; UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR' WHERE Id=" + id
            + "; UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='ACEPTADA',Departamento='ANALISIS' WHERE OrdenId=" + id);
        Sync(cartera); Balance(id,70,true);
        var pendientes = cartera.ObtenerDocumentosPendientesPago(id);
        Check(pendientes.Rows.Count == 1 && Convert.ToDecimal(pendientes.Rows[0]["SaldoPendiente"]) == 70,
            "Cobranza puede elegir el saldo después de asignar el anticipo");

        var liquidacion = service.Assembly.GetType("AspxMvc.GestionTributaria.DevolucionLiquidacionService",true);
        using (var cn = new SqlConnection(connection))
        {
            cn.Open();
            using (var tx = cn.BeginTransaction())
                Invoke(liquidacion,null,"ExigirVentaSinRetencion",cn,tx,id);
        }
        foreach (string etapa in new[] {"ORDENES_ACEPTADAS","EN_SEGUIMIENTO"})
        {
            Sql("UPDATE dbo.GTOrdenDevolucionGestion SET Etapa='" + etapa + "' WHERE OrdenId=" + id);
            Sync(cartera); Balance(id,70,true);
        }

        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=1 WHERE sec=" + id);
        Sync(cartera); Balance(id,70,false);
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=0 WHERE sec=" + id
            + "; UPDATE dbo.CobranzaPago SET Estado='ANULADO' WHERE IdCliente=" + id);
        Sync(cartera); Balance(id,100,false);
        Sql("UPDATE dbo.CobranzaPago SET Estado='REGISTRADO' WHERE IdCliente=" + id
            + "; INSERT dbo.CobranzaPago SELECT IdDocumentoCartera,IdCliente,70,'REGISTRADO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + id);
        Sync(cartera); Balance(id,0,false);
        Console.WriteLine("Reclamo de IVA con anticipo: disponibilidad, saldo y validación de cobro correctos.");
    }
    static void Cases()
    {
        var cartera = new CobranzaDataAccess();
        int primerId = nextId + 1;
        foreach (int servicio in new[] {60,61,66,67,68,69})
            foreach (string etapa in new[] {"EN_COBRANZA","ORDENES_ACEPTADAS","EN_SEGUIMIENTO"})
                foreach (string condicion in new[] {"1","2","3"})
                {
                    int id = Seed(servicio, etapa, condicion);
                    if (servicio == 61) Sql("INSERT dbo.GTPAGOSERVICIOS VALUES(" + id + ",50,'REGISTRADO')");
                }
        Sync(cartera);
        for (int id = primerId; id <= nextId; id++) Balance(id, 50, true);

        int anterior = Seed(60, "EN_SEGUIMIENTO", "2", false);
        Sync(cartera); Sync(cartera);
        Balance(anterior, 50, true);
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE IdOrigen=" + anterior)) == 1, "recuperación de cuenta anterior sin duplicados");
        int nueva = Seed(60,"ACEPTADA","2",false);
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            Invoke(service,null,"CrearCarterasAceptadas",db,(int?)nueva,(int?)1);
            Invoke(service,null,"CrearCarterasAceptadas",db,(int?)nueva,(int?)1);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE IdOrigen="+nueva))==1,"cuenta pendiente idempotente, sin cobro anticipado");
            Check(!Convert.ToBoolean(Sql("SELECT Activo FROM dbo.CobranzaDocumento WHERE IdOrigen="+nueva)),"una cuenta en aceptacion no se cobra todavia");
        }

        int grupo1 = Seed(61, "EN_SEGUIMIENTO");
        Sql("INSERT dbo.GTCLIENTEGRUPOTERCERAEDAD VALUES(" + grupo1 + ",1)");
        int rechazado = Seed(60, "RECHAZADA");
        int cancelado = Seed(60, "EN_SEGUIMIENTO"); Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='CANCELAR' WHERE Id=" + cancelado);
        int eliminado = Seed(60, "EN_SEGUIMIENTO"); Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET estadoEliminado='SI' WHERE sec=" + eliminado);
        int cotizacion = Seed(60, "EN_SEGUIMIENTO"); Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET estado='COTIZACION' WHERE sec=" + cotizacion);
        int sinAutorizacion = Seed(60, "ORDENES_ACEPTADAS", "3"); Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET aprobacion='PENDIENTE' WHERE sec=" + sinAutorizacion);
        Sync(cartera);
        Balance(grupo1,50,true);
        foreach (int id in new[] {rechazado,cancelado,eliminado,cotizacion,sinAutorizacion}) Balance(id,50,false);
        int sinCuentaGrupo1 = Seed(61,"ORDENES_ACEPTADAS","2",false);
        Sql("INSERT dbo.GTCLIENTEGRUPOTERCERAEDAD VALUES(" + sinCuentaGrupo1 + ",1)");
        int noConciliada = Seed(60,"ORDENES_ACEPTADAS","2",false);
        Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET ValorServicioPropuesto=120 WHERE Id=" + noConciliada);
        Sync(cartera);
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE IdOrigen=" + sinCuentaGrupo1)) == 1,"Grupo 1 conserva su saldo del servicio despues de la acreditacion");
        Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.CobranzaDocumento WHERE IdOrigen=" + noConciliada)) == 0,"no duplica propuestas pendientes de conciliacion");

        int firmado = Seed(60,"ORDENES_ACEPTADAS");
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET lineaServicio='OTRA' WHERE sec=" + firmado);
        Sync(cartera); Balance(firmado,50,true);
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET ContratoFirmado=0 WHERE sec=" + firmado);
        Sync(cartera); Balance(firmado,50,false);
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET ContratoFirmado=1,ContratoArchivoRuta='' WHERE sec=" + firmado);
        Sync(cartera); Balance(firmado,50,false);

        int ajena = ++nextId;
        Sql("INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,total,anticipo,estado,estadoProceso,EstadoPago) VALUES(" + ajena + "," + ajena + @",60,100,0,'ACTIVO',0,'PAGADA');
            INSERT dbo.CobranzaDocumento(IdCliente,OrigenDocumento,IdOrigen,MontoOriginal,SaldoPendiente,Activo) VALUES(" + ajena + ",'GTCLIENTESSERVICIOS'," + ajena + ",100,37,0)");
        Sync(cartera); Balance(ajena,37,false);
        Check(Convert.ToString(Sql("SELECT EstadoPago FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + ajena)) == "PAGADA","no modifica estado de ventas ajenas al flujo");

        int credito = Seed(60,"EN_SEGUIMIENTO");
        Sql("INSERT dbo.GTPAGOSERVICIOS VALUES(" + credito + ",50,'REGISTRADO')");
        Sync(cartera); Balance(credito,0,false);
        Sql("UPDATE dbo.GTPAGOSERVICIOS SET estado='ANULADO' WHERE idServicio=" + credito);
        Sync(cartera); Balance(credito,50,true);
        Check(Convert.ToString(Sql("SELECT EstadoPago FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + credito)) == "PENDIENTE","anulación de pago anterior reabre saldo de crédito");

        int final = Seed(60, "FINALIZADA");
        Sql("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='FINALIZADO' WHERE Id=" + final + "; UPDATE dbo.GTCLIENTESSERVICIOS SET estadoProceso=1,FechaFinalizacionAnalisis=GETDATE(),FechaLimiteCobroComercial=DATEADD(day,10,GETDATE()) WHERE sec=" + final);
        Sync(cartera); Balance(final,50,true);
        Check(cartera.ObtenerDocumentosPendientesPago(final,true).Rows.Count == 1,"saldo disponible durante plazo comercial");
        Check(cartera.ObtenerDocumentosPendientesPago(final).Rows.Count == 1,"Cobranza gestiona la devolucion ya acreditada");
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET FechaLimiteCobroComercial=DATEADD(day,-1,GETDATE()) WHERE sec=" + final);
        Check(cartera.ObtenerDocumentosPendientesPago(final,true).Rows.Count == 0,"plazo comercial vencido sin solicitud");
        Sql("INSERT dbo.ComercialSolicitudCobranza VALUES(" + final + ",'ENVIADA_COBRANZA')"); Sync(cartera); Balance(final,50,true);
        Sql("UPDATE dbo.ComercialSolicitudCobranza SET Estado='ACEPTADA' WHERE VentaId=" + final); Sync(cartera); Balance(final,50,true);
        Check(cartera.ObtenerDocumentosPendientesPago(final).Rows.Count == 1,"Cobranza puede seleccionar la deuda finalizada con solicitud aceptada");
        Sql("DELETE dbo.ComercialSolicitudCobranza; INSERT dbo.CobranzaAcuerdoPago SELECT 1,IdDocumentoCartera,1,'ACTIVO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + final + "; INSERT dbo.CobranzaAcuerdoPagoCuota VALUES(1,0,50)");
        Sync(cartera); Balance(final,50,true);

        int grupo2 = Seed(61, "EN_SEGUIMIENTO");
        Sql("INSERT dbo.CobranzaPago SELECT IdDocumentoCartera," + grupo2 + ",100,'REGISTRADO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + grupo2);
        Sync(cartera); Balance(grupo2,0,false);
        Sql("UPDATE dbo.CobranzaPago SET Estado='ANULADO' WHERE IdCliente=" + grupo2);
        Sync(cartera); Balance(grupo2,100,true);
        Check(Convert.ToString(Sql("SELECT EstadoPago FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + grupo2)) == "PENDIENTE", "anulación reabre estado de pago");
        Check(Sql("SELECT FechaPagoTotal FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + grupo2) == DBNull.Value, "anulación borra fecha de pago total");
        Sql("INSERT dbo.CobranzaPago SELECT IdDocumentoCartera," + grupo2 + ",100,'REGISTRADO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + grupo2);
        Sync(cartera); Balance(grupo2,0,false);
        Check(Convert.ToString(Sql("SELECT Etapa FROM dbo.GTOrdenDevolucionGestion WHERE OrdenId=" + grupo2)) == "EN_SEGUIMIENTO", "regularizar pagos no reinicia seguimiento");
        Sql("INSERT dbo.CobranzaPago SELECT IdDocumentoCartera," + final + ",50,'REGISTRADO' FROM dbo.CobranzaDocumento WHERE IdOrigen=" + final);
        Sync(cartera); Balance(final,0,false);
        Sql("UPDATE dbo.CobranzaPago SET Estado='ANULADO' WHERE IdCliente=" + final);
        Sync(cartera); Balance(final,50,true);
        Check(Convert.ToString(Sql("SELECT EstadoPago FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + final)) == "PENDIENTE", "anulación posterior a finalización recupera deuda");
    }
    static int Inicial(int servicio = 60, string ruta = "PREANALISIS", int? responsable = null)
    {
        int id = Seed(servicio,"EN_ANALISIS");
        Sql("DELETE dbo.GTOrdenDevolucionGestion WHERE OrdenId=" + id
            + "; UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='" + ruta + "' WHERE Id=" + id
            + "; UPDATE dbo.GTCLIENTESSERVICIOS SET estadoProceso=6,asignacionUsuario=" + (responsable.HasValue ? responsable.Value.ToString() : "NULL") + " WHERE sec=" + id);
        return id;
    }
    static void RutasIniciales()
    {
        var flujo = service.Assembly.GetType("AspxMvc.VentasFlujoService",true);
        foreach (int servicio in new[] {60,61,66,67,68,69})
            foreach (string ruta in new[] {"PREANALISIS","PROCESAR"})
            {
                int id = Inicial(servicio,ruta);
                foreach (string destino in new[] {"COMERCIAL","SERVICIO_CLIENTE","COBRANZA"})
                {
                    bool bloqueada = false;
                    try { Invoke(flujo,null,"DevolverVenta",id,destino,"Intento desde ruta anterior",1,0); }
                    catch (InvalidOperationException ex) { bloqueada=ex.Message.Contains("Gestionar"); }
                    Check(bloqueada,servicio + " / " + ruta + ": no traslada sin gestión a " + destino);
                }
                bool retornoBloqueado = false;
                try { Invoke(flujo,null,"RetornarAlOrigen",id,"Intento de retorno genérico",1); }
                catch (InvalidOperationException ex) { retornoBloqueado=ex.Message.Contains("Gestionar"); }
                Check(retornoBloqueado,"retorno genérico tampoco omite la gestión");
                Check(Convert.ToInt32(Sql("SELECT estadoProceso FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + id)) == 6
                    && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.GTOrdenDevolucionGestion WHERE OrdenId=" + id)) == 0,
                    "rechazo conserva la venta en la bandeja inicial sin crear etapas incompletas");
            }
    }
    static void PermisosIniciales()
    {
        var ordenes = service.Assembly.GetType("AspxMvc.GestionTributaria.OrdenesDevolucionesService",true);
        Sql(@"INSERT dbo.Usuario VALUES(1,'Administrador',1,'A'),(4,'Coordinador de Análisis',4,'A'),(10,'Analista',10,'A'),
            (11,'Otro analista',10,'A'),(7,'Global 7',7,'A'),(13,'Global 13',13,'A'),(2,'Comercial',2,'A'),
            (5,'Servicio al Cliente',5,'A'),(14,'Cobranza',14,'A'),(20,'Analista inactivo',10,'I'),(21,'Administrador inactivo',1,'I');");
        foreach (var caso in new[] {
            new[] {1,11,1},new[] {7,11,1},new[] {13,11,1},new[] {4,0,1},new[] {4,4,1},new[] {10,10,1},
            new[] {4,11,0},new[] {10,11,0},new[] {10,0,0},new[] {2,2,0},new[] {5,5,0},new[] {14,14,0},
            new[] {20,20,0},new[] {21,11,0},new[] {999,0,0},new[] {0,0,0}})
        {
            int actor=caso[0], responsable=caso[1]; bool permitido=caso[2]==1;
            int id=Inicial(60,"PREANALISIS",responsable==0 ? (int?)null : responsable);
            if (permitido)
            {
                Invoke(ordenes,null,"Asignar",id,(int?)11,actor);
                Check(Convert.ToInt32(Sql("SELECT asignacionUsuario FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + id)) == 11,"asignación autorizada para " + actor);
                if (actor==10) Rechazar(ordenes,"ActualizarEstado","perfil o asignación",id,"CANCELAR",actor);
                Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET asignacionUsuario=" + (responsable==0 ? "NULL" : responsable.ToString()) + " WHERE sec=" + id);
                Invoke(ordenes,null,"ActualizarEstado",id,"CANCELAR",actor);
                Check(Convert.ToString(Sql("SELECT Estado FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=" + id)) == "CANCELAR"
                    && Convert.ToInt32(Sql("SELECT estadoProceso FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + id)) == 1,"cancelación autorizada para " + actor);
            }
            else
            {
                Rechazar(ordenes,"Asignar","perfil o asignación",id,(int?)11,actor);
                Rechazar(ordenes,"ActualizarEstado","perfil o asignación",id,"CANCELAR",actor);
                Check(Convert.ToInt32(Sql("SELECT ISNULL(asignacionUsuario,0) FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + id)) == responsable
                    && Convert.ToString(Sql("SELECT Estado FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=" + id)) == "PREANALISIS"
                    && Sql("SELECT ActualizadoPor FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=" + id) == DBNull.Value,"rechazo sin cambios para " + actor);
            }
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Atencion WHERE ClienteId=" + id)) == (permitido ? 2 : 0),"historial solo registra operaciones autorizadas");
        }
        foreach (int servicio in new[] {60,61,66,67,68,69})
        {
            int id=Inicial(servicio,"PREANALISIS",10);
            Rechazar(ordenes,"Asignar","perfil o asignación",id,(int?)11,4);
            Rechazar(ordenes,"ActualizarEstado","perfil o asignación",id,"CANCELAR",4);
        }
        int seleccion=Inicial();
        Rechazar(ordenes,"Asignar","no está disponible",seleccion,(int?)20,1);
        Rechazar(ordenes,"Asignar","no está disponible",seleccion,(int?)999,1);
        Rechazar(ordenes,"Asignar","no está disponible",seleccion,(int?)2,4);
        Invoke(ordenes,null,"Asignar",seleccion,(int?)4,4);
        Invoke(ordenes,null,"Asignar",seleccion,(int?)null,4);
        Check(Sql("SELECT asignacionUsuario FROM dbo.GTCLIENTESSERVICIOS WHERE sec=" + seleccion) == DBNull.Value,"el responsable puede liberar su orden");

        foreach (string cambio in new[] {"estadoProceso=7","estadoProceso=11","estadoEliminado='SI'","estado='COTIZACION'","estado='ELIMINADO'"})
        {
            int id=Inicial(); Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET " + cambio + " WHERE sec=" + id);
            Rechazar(ordenes,"Asignar","activa en Análisis",id,(int?)10,1);
            Rechazar(ordenes,"ActualizarEstado","activa en Análisis",id,"CANCELAR",1);
        }
        int cerrada=Inicial(60,"CANCELAR");
        Rechazar(ordenes,"Asignar","activa en Análisis",cerrada,(int?)10,1);
        Rechazar(ordenes,"ActualizarEstado","activa en Análisis",cerrada,"PREANALISIS",1);
        int sinAnticipo=Inicial();
        Sql("UPDATE dbo.GTCLIENTESSERVICIOS SET condicionesPago='3',aprobacion='PENDIENTE' WHERE sec=" + sinAnticipo);
        Rechazar(ordenes,"Asignar","coordinador comercial",sinAnticipo,(int?)10,1);
        Rechazar(ordenes,"ActualizarEstado","coordinador comercial",sinAnticipo,"CANCELAR",1);

        int gestionada=Inicial(60,"PREANALISIS",10);
        Sql("INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa,Aceptacion,UsuarioActualiza) VALUES(" + gestionada + ",'EN_ANALISIS','ACEPTADA',1)");
        Invoke(ordenes,null,"Asignar",gestionada,(int?)11,10);
        Check(Convert.ToInt32(Sql("SELECT ResponsableAnalisisId FROM dbo.GTOrdenDevolucionGestion WHERE OrdenId=" + gestionada)) == 11
            && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.GTOrdenDevolucionHistorial WHERE OrdenId=" + gestionada)) == 1,"reasignación autorizada conserva gestión e historial");
        Rechazar(ordenes,"ActualizarEstado","gestión en curso",gestionada,"CANCELAR",1);
        Rechazar(ordenes,"ActualizarEstado","CONTESTACIÓN",seleccion,"FINALIZADO",1);
        Rechazar(ordenes,"Asignar","No existe",999999,(int?)10,1);
        Rechazar(ordenes,"ActualizarEstado","No existe",999999,"CANCELAR",1);
    }
    static void PeriodosFiscales()
    {
        var ordenes=service.Assembly.GetType("AspxMvc.GestionTributaria.OrdenesDevolucionesService",true);
        foreach (int anio in new[] {2000,2023,2024,2100})
        {
            int id=Inicial(69);
            Sql("DELETE dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + id
                + "; UPDATE dbo.GTCLIENTESSERVICIOS SET anio='" + anio + "',mes=NULL,anioHasta=NULL,mesHasta=NULL WHERE sec=" + id);
            Check((bool)Invoke(ordenes,null,"CrearOrdenDesdeVentaRegistrada",id,1),"creación de Renta Naturales para año fiscal " + anio);
            Check(Convert.ToDateTime(Sql("SELECT FechaDesde FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + id)) == new DateTime(anio,1,1)
                && Convert.ToDateTime(Sql("SELECT FechaHasta FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + id)) == new DateTime(anio,12,31),
                "la orden abarca enero a diciembre del año fiscal " + anio);
            Check((bool)Invoke(ordenes,null,"CrearOrdenDesdeVentaRegistrada",id,1)
                && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + id)) == 1,"reintento fiscal no duplica la orden");
            nextId=Math.Max(nextId,Convert.ToInt32(Sql("SELECT MAX(Id) FROM dbo.GTORDENESDEVOLUCIONES")));
        }
        int mensual=Inicial(67);
        Sql("DELETE dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + mensual
            + "; UPDATE dbo.GTCLIENTESSERVICIOS SET anio='2022',mes='3',anioHasta='2023',mesHasta='5' WHERE sec=" + mensual);
        Check((bool)Invoke(ordenes,null,"CrearOrdenDesdeVentaRegistrada",mensual,1)
            && Convert.ToDateTime(Sql("SELECT FechaDesde FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + mensual)) == new DateTime(2022,3,1)
            && Convert.ToDateTime(Sql("SELECT FechaHasta FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=" + mensual)) == new DateTime(2023,5,31),
            "otros servicios conservan su rango mensual");
    }
    static void ReceptoresServicioCliente()
    {
        var flujo=service.Assembly.GetType("AspxMvc.VentasFlujoService",true);
        Sql(@"INSERT dbo.Usuario VALUES(8,'Servicio al Cliente 8',8,'A'),(9,'Otro usuario de Servicio al Cliente',5,'A'),
            (25,'Ejecutivo inactivo 5',5,'I'),(28,'Ejecutivo inactivo 8',8,'I');
            INSERT dbo.CLIENTES VALUES(60000,NULL);");
        using (var db=new DB_9AE444_facturacionAvEntities())
        {
            var venta=new GTCLIENTESSERVICIOS {idCliente=60000};
            foreach (int ejecutivo in new[] {5,8,9,25,28,1,2,10,14,999999,0})
            {
                Sql("UPDATE dbo.CLIENTES SET idEjecutivoCuenta=" + ejecutivo + " WHERE codCliente=60000");
                var receptores=(System.Collections.Generic.List<int>)Invoke(flujo,null,"ObtenerReceptoresServicioCliente",db,venta);
                int[] esperados=new[] {5,8,9}.Contains(ejecutivo) ? new[] {ejecutivo} : new[] {5,8,9};
                Check(new System.Collections.Generic.HashSet<int>(receptores).SetEquals(esperados),
                    "destinatarios habilitados con ejecutivo " + ejecutivo);
            }
            Sql("UPDATE dbo.CLIENTES SET idEjecutivoCuenta=NULL WHERE codCliente=60000");
            var sinEjecutivo=(System.Collections.Generic.List<int>)Invoke(flujo,null,"ObtenerReceptoresServicioCliente",db,venta);
            Check(new System.Collections.Generic.HashSet<int>(sinEjecutivo).SetEquals(new[] {5,8,9}),"sin ejecutivo llega al departamento activo");
            venta.idCliente=60001;
            var sinCliente=(System.Collections.Generic.List<int>)Invoke(flujo,null,"ObtenerReceptoresServicioCliente",db,venta);
            Check(new System.Collections.Generic.HashSet<int>(sinCliente).SetEquals(new[] {5,8,9}),"sin ejecutivo disponible conserva el destino departamental");
            venta.idCliente=60000;
            Sql("UPDATE dbo.Usuario SET usu_estado='I' WHERE usu_secuencial IN (5,8,9)");
            var ninguno=(System.Collections.Generic.List<int>)Invoke(flujo,null,"ObtenerReceptoresServicioCliente",db,venta);
            Check(ninguno.Count==0,"un departamento sin usuarios habilitados no produce destinatarios inválidos");
        }
    }
    public static int Main(string[] args)
    {
        connection = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var builder = new SqlConnectionStringBuilder(connection);
        string database = builder.InitialCatalog;
        if (builder.DataSource != @"(localdb)\MSSQLLocalDB" || !Regex.IsMatch(database,@"^OrdenesCarteraChecks_[0-9a-f]{32}$"))
            throw new Exception("Solo se permite una base desechable de pruebas en LocalDB.");
        builder.InitialCatalog = "master";
        bool creada = false;
        try {
            Sql("CREATE DATABASE [" + database + "]",builder.ConnectionString); creada=true;
            Schema(args[0]); AnticipoReclamoConSaldo(); Cases(); RutasIniciales(); PermisosIniciales(); PeriodosFiscales(); ReceptoresServicioCliente(); CreacionConTrigger(args[0]); Console.WriteLine(checks + " comprobaciones SQL correctas; base aislada de LocalDB."); return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally {
            if (creada) {
                SqlConnection.ClearAllPools();
                Sql("ALTER DATABASE [" + database + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + database + "]",builder.ConnectionString);
            }
        }
    }
}
'@
    $source | Set-Content -LiteralPath (Join-Path $testRoot 'Checks.cs') -Encoding UTF8
    $exe = Join-Path $testRoot 'Checks.exe'
    @"
<configuration><configSections><section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework" requirePermission="false" /></configSections><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="$connection" /><add name="DB_9AE444_facturacionAvEntities" providerName="System.Data.EntityClient" connectionString="metadata=res://*/Datos.Model1.csdl|res://*/Datos.Model1.ssdl|res://*/Datos.Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;$connection&quot;" /></connectionStrings><entityFramework><providers><provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" /></providers></entityFramework></configuration>
"@ | Set-Content -LiteralPath "$exe.config" -Encoding UTF8
    & "$env:SystemRoot/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /target:exe "/out:$exe" "/r:$testRoot/AspxMvc.dll" "/r:$testRoot/EntityFramework.dll" /r:System.Data.dll /r:System.Configuration.dll /r:System.Web.dll (Join-Path $testRoot 'Checks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de las comprobaciones.' }
    & $exe $ProjectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Falló una comprobación SQL de Cartera.' }
} finally {
    $resolved = [IO.Path]::GetFullPath($testRoot)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if ($resolved.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $resolved) -eq ('ordenes_cartera_checks_' + $testId)) {
        if (Test-Path -LiteralPath $resolved) { Remove-Item -LiteralPath $resolved -Recurse -Force }
    }
}
