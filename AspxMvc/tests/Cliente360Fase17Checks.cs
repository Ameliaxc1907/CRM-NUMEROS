using System;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase17Checks
{
    private static Type servicioResumen;
    private static int checks;

    private static object Call(Type t, string nombre, params object[] args)
    {
        foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (m.Name == nombre && m.GetParameters().Length == args.Length)
            {
                try { return m.Invoke(null, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }
        }
        throw new MissingMethodException(t.Name, nombre);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
        Console.WriteLine("OK: " + message);
    }

    private static void ExecSql(string cs, string sql)
    {
        var batches = Regex.Split(sql, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            foreach (var b in batches)
            {
                if (string.IsNullOrWhiteSpace(b)) continue;
                using (var cmd = new SqlCommand(b, cn)) cmd.ExecuteNonQuery();
            }
        }
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        servicioResumen = asm.GetType("AspxMvc.GestionTributaria.Cliente360ResumenService", true);

        ExecSql(cs, @"
CREATE TABLE dbo.CLIENTES (codCliente int NOT NULL PRIMARY KEY, estado varchar(1) NOT NULL);
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, tipoUsuario int NOT NULL, usu_estado varchar(1) NOT NULL, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.USUARIOTIPO (sec int IDENTITY(1,1) NOT NULL PRIMARY KEY, idTipoUsuario int NOT NULL, descripcion nvarchar(120) NULL, estado bit NOT NULL);
CREATE TABLE dbo.GTCLIENTESSERVICIOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL);
CREATE TABLE dbo.GTCONTACTOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, estado bit NOT NULL);
CREATE TABLE dbo.Tarea (tar_secuencial int IDENTITY(1,1) NOT NULL PRIMARY KEY, tar_asunto nvarchar(500), tar_estado varchar(30), tar_fin datetime, tar_completada bit NULL);
CREATE TABLE dbo.Xperticia360Atencion (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, ClienteId int NOT NULL, UsuarioId int NOT NULL,
    FechaAtencion datetime NOT NULL, TipoAtencion varchar(50) NOT NULL, Estado nvarchar(30) NULL,
    Comentario nvarchar(2000) NOT NULL, ArchivoNombre nvarchar(255) NULL, ArchivoRuta nvarchar(500) NULL,
    ArchivoTipo nvarchar(120) NULL, ArchivoTamanoBytes int NULL
);
CREATE TABLE dbo.ComercialOportunidad (Id int NOT NULL PRIMARY KEY, ClienteId int NOT NULL);
CREATE TABLE dbo.GTCrmInteracciones (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, IdOportunidad int NOT NULL, IdUsuario int NULL,
    TipoInteraccion varchar(50) NULL, Destinatario nvarchar(200) NULL, Asunto nvarchar(300) NULL,
    Mensaje nvarchar(max) NULL, EstadoEnvio varchar(50) NULL, ArchivosAdjuntos nvarchar(500) NULL,
    FechaRegistro datetime NOT NULL DEFAULT(GETDATE())
);
INSERT dbo.USUARIOTIPO(idTipoUsuario,descripcion,estado) VALUES(1,N'ADMINISTRADOR',1);
INSERT dbo.Usuario(usu_secuencial,tipoUsuario,usu_estado,usu_nombre) VALUES(7,1,'A',N'Admin');
INSERT dbo.CLIENTES(codCliente,estado) VALUES(10,'A'),(20,'A');
INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente) VALUES(101,10);
INSERT dbo.GTCONTACTOS(sec,idCliente,estado) VALUES(201,10,1);
");
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_001_cliente360_interacciones.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_007_cliente360_interaccion_documentos.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_010_cliente360_interaccion_tareas.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_016_cliente360_preferencias.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_019_cliente360_alertas_manuales.sql")));

        ExecSql(cs, @"
-- 1 interacción humana + 1 evento automático sistema + 1 evento documental + 1 eco CRM duplicado (cliente 10)
INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario) VALUES
(10,7,GETDATE(),N'Interacción',N'EN_SEGUIMIENTO',N'Llamada con el cliente'),
(10,0,GETDATE(),N'Actividad automática',N'RESUELTO',N'Venta iniciada en módulo comercial'),
(10,0,GETDATE(),N'Actividad automática',N'RESUELTO',N'Documento 104 cargado'),
(10,7,GETDATE(),N'Interacción registrada: EMAIL (ENVIADO)',N'RESUELTO',N'Oportunidad #101.'),
(20,7,GETDATE(),N'Interacción',N'EN_SEGUIMIENTO',N'Cliente 20 aislado');

INSERT dbo.Xperticia360Interaccion(AtencionId,ClienteId,VentaId,ContactoId,Canal,Motivo,Titulo,Acuerdos,FechaConversacionUtc,OperacionId)
VALUES(1,10,101,201,'CORREO','DOCUMENTOS',N'Seguimiento',N'Enviar respaldo',SYSUTCDATETIME(),NEWID());

-- Múltiples documentos vinculados a la misma interacción (no debe multiplicar conteos)
INSERT dbo.Xperticia360InteraccionDocumento(AtencionId,ClienteId,Origen,DocumentoId,UsuarioId)
VALUES(1,10,'VENTA',1,7),(1,10,'VENTA',2,7);

-- Comunicación CRM real
INSERT dbo.ComercialOportunidad(Id,ClienteId) VALUES(101,10),(102,20);
INSERT dbo.GTCrmInteracciones(IdOportunidad,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio)
VALUES(101,7,'EMAIL',N'c10@test.local',N'Propuesta',N'Enviada',N'ENVIADO'),(102,7,'EMAIL',N'c20@test.local',N'Otro',N'No',N'ENVIADO');

-- 1 tarea vigente + 1 tarea vencida
INSERT dbo.Tarea(tar_asunto,tar_estado,tar_fin,tar_completada) VALUES
(N'Vigente','PENDIENTE',DATEADD(day,2,GETDATE()),0),
(N'Vencida','EN_PROGRESO',DATEADD(day,-2,GETDATE()),0);
INSERT dbo.Xperticia360InteraccionTarea(AtencionId,ClienteId,TareaId,UsuarioId,OperacionId)
VALUES(1,10,1,7,NEWID()),(1,10,2,7,NEWID());

-- 1 alerta manual abierta + 1 resuelta
INSERT dbo.Xperticia360AlertaManual(ClienteId,AtencionId,Titulo,Motivo,Prioridad,ResponsableId,FechaObjetivo,Estado,UsuarioRegistroId)
VALUES
(10,1,N'Alerta abierta',N'Detalle','ALTA',7,GETDATE(),'ABIERTA',7),
(10,1,N'Alerta resuelta',N'Detalle','BAJA',7,GETDATE(),'RESUELTA',7);

-- 1 preferencia vigente
INSERT dbo.Xperticia360Preferencia(ClienteId,ContactoId,CanalPreferido,FranjaHoraria,Procedencia,ConfirmadoPor,FechaConfirmacion,Estado,UsuarioRegistroId)
VALUES(10,201,'WHATSAPP',N'Mañanas',N'Llamada',N'Cliente',SYSUTCDATETIME(),'VIGENTE',7);
");

        object ind = Call(servicioResumen, "ObtenerIndicadores", 10, 0);
        Type tInd = ind.GetType();
        int conv = (int)tInd.GetProperty("Conversaciones").GetValue(ind, null);
        int sist = (int)tInd.GetProperty("EventosAutomaticos").GetValue(ind, null);
        int doc = (int)tInd.GetProperty("EventosDocumentales").GetValue(ind, null);
        int vig = (int)tInd.GetProperty("CompromisosVigentes").GetValue(ind, null);
        int venc = (int)tInd.GetProperty("CompromisosVencidos").GetValue(ind, null);
        int alMan = (int)tInd.GetProperty("AlertasManualesAbiertas").GetValue(ind, null);
        int prefs = (int)tInd.GetProperty("PreferenciasActivas").GetValue(ind, null);

        Check(conv == 2, "Conversaciones = 2 (1 humana + 1 CRM, sin duplicar eco ni multiplicar por documentos)");
        Check(sist == 1, "EventosAutomaticos = 1 (distingue evento técnico de conversación)");
        Check(doc == 1, "EventosDocumentales = 1");
        Check(vig == 1 && venc == 1, "CompromisosVigentes = 1 y CompromisosVencidos = 1");
        Check(alMan == 1, "AlertasManualesAbiertas = 1 (excluye resueltas)");
        Check(prefs == 1, "PreferenciasActivas = 1");

        // Seguridad contra formula injection en hojas de cálculo
        Check((string)Call(servicioResumen, "SanearCeldaHojaCalculo", "=CMD|' /C calc'!A0") == "'=CMD|' /C calc'!A0", "Neutraliza fórmula iniciada con =");
        Check((string)Call(servicioResumen, "SanearCeldaHojaCalculo", "+SUM(A1:A2)") == "'+SUM(A1:A2)", "Neutraliza fórmula iniciada con +");
        Check((string)Call(servicioResumen, "SanearCeldaHojaCalculo", "@SUM(1,1)") == "'@SUM(1,1)", "Neutraliza fórmula iniciada con @");
        Check((string)Call(servicioResumen, "SanearCeldaHojaCalculo", "Texto normal") == "Texto normal", "Mantiene intacto texto normal");

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
