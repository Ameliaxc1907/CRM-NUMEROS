using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AspxMvc.GestionTributaria;

internal static class ComunicacionResolucionSriChecks
{
    private static string Cadena { get { return ResolucionDefinitivaService.CadenaConexion; } }

    public static void Main(string[] args)
    {
        var viernes = new DateTime(2026, 10, 30);
        var feriados = new HashSet<DateTime> { viernes.AddDays(3), viernes.AddDays(4) };
        Exigir(ComunicacionResolucionSriService.FechaLimite(viernes, feriados) == new DateTime(2026, 11, 6),
            "El vencimiento debe excluir sábado, domingo y los feriados registrados.");
        Exigir(ComunicacionResolucionSriService.RequiereInforme(100, 100, 100) == false, "Aprobación íntegra.");
        Exigir(ComunicacionResolucionSriService.RequiereInforme(100, 100, 60) == true, "Compensación con neto inferior.");
        Exigir(ComunicacionResolucionSriService.RequiereInforme(100, 90, 100) == true, "Intereses no cubren capital no reconocido.");
        Exigir(ComunicacionResolucionSriService.RequiereInforme(100, 0, 0) == true, "Denegación total.");
        Exigir(ComunicacionResolucionSriService.RequiereInforme(100, 100, null) == null, "Neto desconocido.");

        var local = new SqlConnectionStringBuilder(Cadena);
        string basePrueba = local.InitialCatalog;
        Exigir(local.DataSource == @"(localdb)\MSSQLLocalDB" &&
            Regex.IsMatch(basePrueba, "^CodexComunicacionSri_[0-9a-f]{32}$"), "Se requiere una base de pruebas aislada.");
        Exigir(ConfigurationManager.ConnectionStrings["CalendarioLegalConnectionString"].ConnectionString == Cadena,
            "El calendario de pruebas también debe usar la base desechable.");
        local.InitialCatalog = "master";
        Ejecutar(local.ConnectionString, "CREATE DATABASE [" + basePrueba + "];");
        try
        {
            Preparar(args[0]);
            VerificarComunicaciones();
            var fallos = new List<string>();
            VerificarCaso("Reasignación de vendedor", VerificarReasignacion, fallos);
            VerificarCaso("Falla de la mensajería", VerificarFallaMensajeria, fallos);
            VerificarCaso("Identificador ambiguo de vendedor", VerificarVendedorAmbiguo, fallos);
            VerificarCaso("Validación formal y calendario SQL", VerificarValidacionYCalendario, fallos);
            Exigir(fallos.Count == 0, string.Join(Environment.NewLine, fallos));
        }
        finally
        {
            SqlConnection.ClearAllPools();
            Ejecutar(local.ConnectionString, "DROP DATABASE [" + basePrueba + "];");
        }
        Console.WriteLine("COMUNICACIONES_SRI_CHECKS_OK");
    }

    private static void Preparar(string migracion)
    {
        Ejecutar(Cadena, @"
CREATE TABLE dbo.GTSEGUIMIENTOTRAMITES(sec int PRIMARY KEY, idOportunidad int, nroContestacion nvarchar(150), tramiteNum nvarchar(80),
 resolucionValidada bit, valorSolicitado decimal(18,2), valorAprobado decimal(18,2), valorAprobadoIntereses decimal(18,2),
 valorDeudaCompensada decimal(18,2), valorDevolucionCompensada decimal(18,2));
CREATE TABLE dbo.AnalisisOportunidadTramite(Id int, VentaId int, ValorSolicitado decimal(18,2));
CREATE TABLE dbo.GTANALISISTRAMITES(sec int, idVenta int, contestacionNum nvarchar(100), tramiteNum nvarchar(80),
 checkContestacion bit, valorSolicitado decimal(18,2), valorAprobaado decimal(18,2), valorAprobadoInt decimal(18,2));
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY, idCliente int, idServicio int, idServicioTipo int, idVendedor1 int);
CREATE TABLE dbo.CLIENTES(codCliente int, nombreRazonSocial nvarchar(100), tipo_cliente nvarchar(1));
CREATE TABLE dbo.GTSERVICIOS(idServicio int, descripcion nvarchar(100), devolucion bit);
CREATE TABLE dbo.VENDEDOR(sec int, idUsuario int);
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY, usu_nombre nvarchar(100), usu_estado char(1), tipoUsuario int);
CREATE TABLE dbo.GTORDENESDEVOLUCIONES(Id int PRIMARY KEY, VentaId int, Estado varchar(25), CreadoPor int, ActualizadoPor int,
 FechaActualizacion datetime, ValorRecuperable decimal(18,2), ValorServicioPropuesto decimal(18,2));
CREATE TABLE dbo.Mensajes(MensajeID int IDENTITY PRIMARY KEY, RemitenteID int, DestinatarioID int,
 Mensaje nvarchar(max), FechaEnvio datetime, Leido bit, origen varchar(50), estado varchar(50), idServicio int);
INSERT dbo.CLIENTES VALUES(1,N'Empresa','2'),(2,N'Persona','1');
INSERT dbo.GTSERVICIOS VALUES(66,N'Devolución IVA',1),(190,N'Servicio ajeno',0);
INSERT dbo.Usuario VALUES(1,N'Analista','A',1),(10,N'Vendedor','A',2),(11,N'Otro vendedor','A',2),(12,N'Inactivo','I',2);
INSERT dbo.VENDEDOR VALUES(20,10),(21,12);
INSERT dbo.GTCLIENTESSERVICIOS VALUES(1,1,66,3,20),(2,1,66,3,21),(3,2,66,3,20),(4,1,190,1,20),(5,1,66,3,20);
INSERT dbo.AnalisisOportunidadTramite VALUES(1,1,100),(2,2,100),(3,3,100),(4,4,100),(5,5,100);
INSERT dbo.GTSEGUIMIENTOTRAMITES VALUES(1,1,'RES-1','TRM-1',1,100,90,100,0,100),
 (2,2,'RES-2','TRM-2',1,100,100,100,0,100),(3,3,'RES-3','TRM-3',1,100,100,100,0,100),
 (4,4,'RES-4','TRM-4',1,100,100,100,0,100),(5,5,'RES-5','TRM-5',0,100,NULL,NULL,NULL,NULL);
INSERT dbo.GTANALISISTRAMITES VALUES(101,1,'RES-1','TRM-1',1,100,85,85),(102,1,'RES-DEN','TRM-2',1,120,0,0);
ALTER TABLE dbo.GTSEGUIMIENTOTRAMITES ADD fechaContestacion datetime, formaPago varchar(30), numeroNotaCredito nvarchar(100),
 fechaResolucionFirme datetime, formaPagoManual bit, activo bit NOT NULL DEFAULT 1, estadoCrm varchar(30),
 estadoSri varchar(30), fechaActualizacion datetime, fechaAcreditacionFinal datetime, pdfContestacion nvarchar(255);
ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD NegociacionConNumeros bit, estadoEliminado varchar(3), estado varchar(50),
 estadoProceso int, FechaFinalizacionAnalisis datetime;
ALTER TABLE dbo.AnalisisOportunidadTramite ADD Estado varchar(40), FechaActualizacion datetime;
CREATE TABLE dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento int,tipo varchar(40),estadoAnterior varchar(40),estadoNuevo varchar(40),mensaje nvarchar(1500));
CREATE TABLE dbo.GTOrdenDevolucionGestion(OrdenId int,Etapa varchar(25),Departamento varchar(20),Aceptacion varchar(10),
 UsuarioActualiza int,FechaActualizacion datetime);
CREATE TABLE dbo.GTOrdenDevolucionHistorial(OrdenId int,Etapa varchar(25),Departamento varchar(20),Aceptacion varchar(10),
 ValorRecuperable decimal(18,2),ValorServicioPropuesto decimal(18,2),Observaciones nvarchar(1500),UsuarioId int);
CREATE TABLE dbo.GTLiquidacionDevolucion(Id int PRIMARY KEY, TramiteId int, OrdenId int);
CREATE TABLE dbo.Legal_FeriadosPais(CodigoPais char(2),FechaFeriado date,Activo bit);
");
        string directorio = Path.GetDirectoryName(migracion);
        Aplicar(Path.Combine(directorio, "20261023_004_resolucion_financiera_documentos_liquidacion.sql"));
        Aplicar(Path.Combine(directorio, "20261029_002_cierre_manual_reclamos.sql"));
        Aplicar(migracion);
        Aplicar(migracion);
    }

    private static void Aplicar(string archivo)
    {
        foreach (string batch in Regex.Split(File.ReadAllText(archivo), @"(?im)^GO\s*$"))
            if (!string.IsNullOrWhiteSpace(batch)) Ejecutar(Cadena, batch);
    }

    private static void VerificarComunicaciones()
    {
        Exigir(ComunicacionResolucionSriService.Listar(1, true, "", null, 0).Rows.Count == 4,
            "Excluir personas, servicios ajenos y duplicados entre flujos.");
        ExigirRechazo(() => ComunicacionResolucionSriService.ExigirFechaEmision(1, false, "RES-1", null),
            "Una resolución nueva de empresa requiere fecha de emisión.");
        ComunicacionResolucionSriService.ExigirFechaEmision(3, false, "RES-3", null);
        var fallos = new ConcurrentQueue<Exception>();
        Parallel.For(0, 6, i =>
        {
            try { Gestion(1, "RES-1", "aviso"); }
            catch (Exception ex) { fallos.Enqueue(ex); }
        });
        Exigir(fallos.IsEmpty, "El reintento concurrente produjo un error.");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE DestinatarioID=10 AND estado='RESULTADO';")) == 1,
            "Enviar un solo resultado al vendedor de la venta.");

        Gestion(2, "RES-2", "aviso");
        Gestion(5, "RES-5", "aviso");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes;")) == 1,
            "Los resultados sin vendedor activo o sin validar deben quedar pendientes.");

        var emision = new DateTime(2026, 10, 30);
        Gestion(1, "RES-1", "datos", emision);
        ComunicacionResolucionSriService.ExigirFechaEmision(1, false, "RES-1", null);
        ComunicacionResolucionSriService.ExigirFechaEmision(1, true, "RES-1", null);
        Gestion(1, "RES-1", "informe", motivos: "Comprobantes observados en la resolución.");
        Gestion(1, "RES-1", "informe", motivos: "El reintento no debe sustituir lo emitido.");
        var fila = ComunicacionResolucionSriService.Cargar(10, false, 1, "RES-1", false);
        Exigir(((string)fila["Informe"]).Contains("Comprobantes observados") && !fila.IsNull("FechaAvisoInforme"),
            "El informe emitido debe conservar el detalle original y su aviso.");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE estado='INFORME';")) == 1,
            "El informe no debe enviarse dos veces.");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE Mensaje LIKE '%Comprobantes observados%';")) == 0,
            "El informe debe consultarse en el expediente con control de acceso.");

        ExigirRechazo(() => ComunicacionResolucionSriService.Cargar(11, false, 1, "RES-1", false),
            "Otro vendedor pudo abrir el expediente.");
        ExigirRechazo(() => ComunicacionResolucionSriService.Gestionar(1, "RES-1", 11, "cliente", null, null, null, null),
            "Otro vendedor pudo registrar la comunicación al cliente.");
        ComunicacionResolucionSriService.Gestionar(1, "RES-1", 10, "cliente", null, null, null, null);
        Exigir(!ComunicacionResolucionSriService.Cargar(10, false, 1, "RES-1", false).IsNull("FechaAvisoCliente"),
            "El vendedor asignado debe poder registrar la comunicación al cliente.");

        ComunicacionResolucionSriService.NotificarRegistro(102, true, 1, emision);
        Gestion(1, "RES-DEN", "datos", emision, 0, 0);
        Gestion(1, "RES-DEN", "informe", motivos: "Denegación por los motivos documentados.");
        Exigir(!ComunicacionResolucionSriService.Cargar(10, false, 1, "RES-DEN", false).IsNull("FechaAvisoInforme"),
            "La denegación total del flujo anterior debe emitir y compartir el informe.");
    }

    private static void Gestion(int venta, string numero, string accion, DateTime? emision = null,
        decimal? compensacion = null, decimal? neto = null, string motivos = null)
    {
        ComunicacionResolucionSriService.Gestionar(venta, numero, 1, accion, emision, compensacion, neto, motivos);
    }

    private static void VerificarCaso(string nombre, Action verificar, List<string> fallos)
    {
        try
        {
            verificar();
            Console.WriteLine("OK " + nombre);
        }
        catch (Exception ex) { fallos.Add(nombre + " - " + ex.Message); }
    }

    private static void VerificarReasignacion()
    {
        Ejecutar(Cadena, "UPDATE dbo.GTCLIENTESSERVICIOS SET idVendedor1=11 WHERE sec=1;");
        var fila = ComunicacionResolucionSriService.Cargar(11, false, 1, "RES-DEN", false);
        Exigir(fila.IsNull("FechaAvisoResultado") && fila.IsNull("FechaAvisoInforme"),
            "Los avisos del vendedor anterior se muestran como enviados al nuevo.");
        ExigirRechazo(() => ComunicacionResolucionSriService.Gestionar(1, "RES-DEN", 11, "cliente", null, null, null, null),
            "El vendedor nuevo pudo registrar el contacto antes de recibir los avisos.");
        Gestion(1, "RES-DEN", "aviso");
        Gestion(1, "RES-DEN", "aviso");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE DestinatarioID=11 AND idServicio=1;")) == 2,
            "El vendedor nuevo debe recibir el resultado y el informe una vez.");
    }

    private static void VerificarFallaMensajeria()
    {
        var emision = DateTime.UtcNow.AddHours(-5).Date.AddDays(-8);
        Ejecutar(Cadena, @"
UPDATE dbo.GTCLIENTESSERVICIOS SET idVendedor1=20 WHERE sec=2;
UPDATE dbo.GTSEGUIMIENTOTRAMITES SET valorAprobado=80,valorAprobadoIntereses=80,valorDevolucionCompensada=80 WHERE sec=2;
ALTER TABLE dbo.Mensajes ADD CONSTRAINT SinAvisosVentaDos CHECK (idServicio<>2);");
        try
        {
            ComunicacionResolucionSriService.NotificarRegistro(2, false, 1, emision);
            var fila = ComunicacionResolucionSriService.Cargar(1, true, 2, "RES-2", false);
            Exigir(fila.Field<DateTime?>("FechaEmision") == emision && fila.IsNull("FechaAvisoResultado"),
                "Falló el aviso y se perdió la fecha de emisión de la resolución.");
            try { Gestion(2, "RES-2", "informe", motivos: "Capital parcialmente reconocido."); }
            catch (SqlException) { }
            fila = ComunicacionResolucionSriService.Cargar(1, true, 2, "RES-2", false);
            Exigir(!fila.IsNull("Informe") && fila.IsNull("FechaAvisoInforme"),
                "Falló el aviso y se perdió el informe emitido.");
        }
        finally
        {
            Ejecutar(Cadena, "ALTER TABLE dbo.Mensajes DROP CONSTRAINT SinAvisosVentaDos;");
        }
        Gestion(2, "RES-2", "aviso");
        Gestion(2, "RES-2", "aviso");
        Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE idServicio=2;")) == 2,
            "La recuperación debe compartir el resultado y el informe conservados una vez.");
    }

    private static void VerificarVendedorAmbiguo()
    {
        Ejecutar(Cadena, @"
INSERT dbo.Usuario VALUES(20,N'Otro usuario con el mismo número','A',2);
INSERT dbo.VENDEDOR VALUES(33,20);
UPDATE dbo.GTCLIENTESSERVICIOS SET idVendedor1=20 WHERE sec=1;");
        try
        {
            Gestion(1, "RES-DEN", "aviso");
            var fila = ComunicacionResolucionSriService.Cargar(1, true, 1, "RES-DEN", false);
            Exigir(fila.IsNull("VendedorId") && (string)fila["Vendedor"] == "Asignación ambigua",
                "El expediente debe indicar que falta aclarar la asignación.");
            Exigir(Convert.ToInt32(Ejecutar(Cadena, "SELECT COUNT(*) FROM dbo.Mensajes WHERE DestinatarioID=20;")) == 0,
                "El aviso fue enviado a un usuario distinto que comparte el número del registro de vendedor.");
        }
        finally
        {
            Ejecutar(Cadena, "DELETE dbo.VENDEDOR WHERE sec=33; DELETE dbo.Usuario WHERE usu_secuencial=20;");
        }
    }

    private static void VerificarValidacionYCalendario()
    {
        var emision = new DateTime(2026, 10, 30);
        Ejecutar(Cadena, @"
INSERT dbo.Legal_FeriadosPais VALUES
 ('EC','20261102',1),('EC','20261103',1),('EC','20261104',0),('PE','20261105',1);
UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=0 WHERE sec=5;
INSERT dbo.GTORDENESDEVOLUCIONES(Id,VentaId,Estado,CreadoPor) VALUES(1,5,'PROCESAR',1);
INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa) VALUES(1,'EN_SEGUIMIENTO');");
        ResolucionDefinitivaService.RegistrarResolucionDefinitiva(
            5, "RES-5", emision.AddDays(7), 100, 100, 0, 100, "BANCO", null, 1);
        ComunicacionResolucionSriService.NotificarRegistro(5, false, 1, emision);
        var fila = ComunicacionResolucionSriService.Cargar(10, false, 5, "RES-5");
        Exigir((bool)fila["Confirmada"] && !fila.IsNull("FechaAvisoResultado") && (string)fila["EstadoInforme"] == "No requerido",
            "La aprobación total confirmada formalmente envía el resultado sin informe.");
        Exigir((DateTime)fila["Vence"] == new DateTime(2026, 11, 6),
            "El plazo debe usar emisión y feriados ecuatorianos activos de SQL.");
        ExigirRechazo(() => Gestion(5, "RES-5", "informe", motivos: "Caso sin diferencia."),
            "La aprobación íntegra no debe permitir emitir informe de diferencias.");
        Ejecutar(Cadena, "UPDATE dbo.GTComunicacionResolucionSri SET FechaAvisoResultado='20261106 23:59:59.900' WHERE VentaId=5;");
        Exigir((string)ComunicacionResolucionSriService.Cargar(10, false, 5, "RES-5")["EstadoPlazo"] == "Cumplido en plazo",
            "El tercer día hábil es inclusivo hasta el final del día.");
        Ejecutar(Cadena, "UPDATE dbo.GTComunicacionResolucionSri SET FechaAvisoResultado='20261107 00:00:00' WHERE VentaId=5;");
        Exigir((string)ComunicacionResolucionSriService.Cargar(10, false, 5, "RES-5")["EstadoPlazo"] == "Cumplido fuera de plazo",
            "Un aviso después del tercer día hábil debe constar fuera de plazo.");
        ComunicacionResolucionSriService.Gestionar(5, "RES-5", 10, "cliente", null, null, null, null);
        Ejecutar(Cadena, "DROP TABLE dbo.Legal_FeriadosPais;");
        fila = ComunicacionResolucionSriService.Cargar(10, false, 5, "RES-5");
        Exigir(fila.IsNull("Vence") && (string)fila["EstadoPlazo"] == "Calendario de feriados no disponible" && !fila.IsNull("FechaAvisoCliente"),
            "Sin calendario disponible el expediente sigue accesible y no muestra un plazo incorrecto.");
    }

    private static object Ejecutar(string cadena, string sql)
    {
        using (var cn = new SqlConnection(cadena))
        using (var cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            return cmd.ExecuteScalar();
        }
    }

    private static void Exigir(bool condicion, string mensaje)
    {
        if (!condicion) throw new Exception(mensaje);
    }

    private static void ExigirRechazo(Action accion, string mensaje)
    {
        try { accion(); }
        catch (InvalidOperationException) { return; }
        throw new Exception(mensaje);
    }
}
