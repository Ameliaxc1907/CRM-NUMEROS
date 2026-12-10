<%@ WebHandler Language="C#" Class="PaisOperacion" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class PaisOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public bool IsReusable { get { return false; } }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null) return Convert.ToString(c.Session["userName"]);
            if (c.Session["usuario"] != null) return Convert.ToString(c.Session["usuario"]);
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated) return c.User.Identity.Name;
        return "Sistema";
    }

    private static string Str(Dictionary<string, object> d, string k, string def = "")
    {
        return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]).Trim() : def;
    }

    private static int IntVal(Dictionary<string, object> d, string k)
    {
        int v = 0;
        if (d != null && d.ContainsKey(k) && d[k] != null) int.TryParse(Convert.ToString(d[k]), out v);
        return v;
    }

    private static decimal DecVal(Dictionary<string, object> d, string k)
    {
        decimal v = 0m;
        if (d != null && d.ContainsKey(k) && d[k] != null)
        {
            string s = Convert.ToString(d[k]).Trim().Replace(",", ".");
            decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v);
        }
        return v;
    }

    private static void EnsureSchema(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalCorresponsalesPais', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalCorresponsalesPais (
                    CorresponsalId    INT IDENTITY(1,1) PRIMARY KEY,
                    Pais              NVARCHAR(80) NOT NULL,
                    NombreProfesional NVARCHAR(150) NOT NULL,
                    FirmaEstudio      NVARCHAR(200) NULL,
                    Especialidad      NVARCHAR(150) NULL,
                    Correo            NVARCHAR(150) NULL,
                    Telefono          NVARCHAR(80) NULL,
                    Notas             NVARCHAR(500) NULL,
                    Activo            BIT NOT NULL DEFAULT 1,
                    FechaRegistro     DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                );
            END
            IF OBJECT_ID('dbo.LegalSeguimientoPais', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalSeguimientoPais (
                    SeguimientoId     INT IDENTITY(1,1) PRIMARY KEY,
                    Pais              NVARCHAR(80) NOT NULL,
                    ExpedienteId      INT NULL,
                    CorresponsalId    INT NULL,
                    AsuntoTitulo      NVARCHAR(250) NOT NULL,
                    ProfesionalACargo NVARCHAR(180) NOT NULL,
                    QueEstaHaciendo   NVARCHAR(300) NOT NULL,
                    Estado            NVARCHAR(50) NOT NULL DEFAULT 'En gestión',
                    UltimoAvance      NVARCHAR(600) NOT NULL,
                    FechaUltimoAvance DATE NOT NULL,
                    FechaComprometida DATE NULL,
                    SiguientePaso     NVARCHAR(300) NOT NULL,
                    UsuarioRegistro   NVARCHAR(120) NOT NULL,
                    FechaRegistro     DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                );
                CREATE INDEX IX_LegalSegPais_Pais ON dbo.LegalSeguimientoPais (Pais);
            END
            IF COL_LENGTH('dbo.LegalSeguimientoPais','DocumentoId') IS NULL
                ALTER TABLE dbo.LegalSeguimientoPais ADD DocumentoId INT NULL;
            IF COL_LENGTH('dbo.LegalSeguimientoPais','DocumentoNombre') IS NULL
                ALTER TABLE dbo.LegalSeguimientoPais ADD DocumentoNombre NVARCHAR(260) NULL;
            UPDATE e
            SET e.PaisId = p.PaisId,
                e.Ambito = CASE WHEN UPPER(p.Nombre) = 'ECUADOR' THEN 'LOCAL' ELSE 'INTERNACIONAL' END
            FROM dbo.LegalExpedientes e
            INNER JOIN (
                SELECT ExpedienteId, Pais, ROW_NUMBER() OVER (PARTITION BY ExpedienteId ORDER BY SeguimientoId DESC) AS rn
                FROM dbo.LegalSeguimientoPais
                WHERE ISNULL(ExpedienteId, 0) > 0
            ) s ON s.ExpedienteId = e.ExpedienteId AND s.rn = 1
            INNER JOIN dbo.LegalPaises p ON UPPER(p.Nombre) = UPPER(s.Pais)
            WHERE e.PaisId <> p.PaisId;
            IF OBJECT_ID('dbo.LegalHonorarios', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalHonorarios (
                    HonorarioId         INT IDENTITY(1,1) PRIMARY KEY,
                    Pais                NVARCHAR(80) NOT NULL,
                    Sociedad            NVARCHAR(180) NOT NULL,
                    ExpedienteId        INT NULL,
                    AsuntoTitulo        NVARCHAR(250) NOT NULL,
                    CorresponsalId      INT NULL,
                    ProfesionalNombre   NVARCHAR(180) NOT NULL,
                    Moneda              NVARCHAR(20) NOT NULL DEFAULT 'USD',
                    HonorarioCotizado   DECIMAL(18,2) NOT NULL DEFAULT 0,
                    HonorarioAprobado   DECIMAL(18,2) NOT NULL DEFAULT 0,
                    AnticiposRealizados DECIMAL(18,2) NOT NULL DEFAULT 0,
                    FacturasRecibidas   DECIMAL(18,2) NOT NULL DEFAULT 0,
                    NumeroFactura       NVARCHAR(100) NULL,
                    Observaciones       NVARCHAR(500) NULL,
                    FechaRegistro       DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                );
                CREATE INDEX IX_LegalHonorarios_Pais ON dbo.LegalHonorarios (Pais);
            END
            IF COL_LENGTH('dbo.LegalPaises','CodigoISO') IS NULL
                ALTER TABLE dbo.LegalPaises ADD CodigoISO NVARCHAR(10) NULL;
            IF COL_LENGTH('dbo.LegalPaises','MonedaDefault') IS NULL
                ALTER TABLE dbo.LegalPaises ADD MonedaDefault NVARCHAR(40) NULL;
            IF COL_LENGTH('dbo.LegalPaises','Activo') IS NULL
                ALTER TABLE dbo.LegalPaises ADD Activo BIT NOT NULL DEFAULT 1;", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static void SincronizarPaisExpediente(SqlConnection con, int expId, string pais)
    {
        if (expId <= 0 || string.IsNullOrWhiteSpace(pais)) return;
        try
        {
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE dbo.LegalExpedientes
                SET PaisId = p.PaisId,
                    Ambito = CASE WHEN UPPER(p.Nombre) = 'ECUADOR' THEN 'LOCAL' ELSE 'INTERNACIONAL' END
                FROM dbo.LegalExpedientes e
                INNER JOIN dbo.LegalPaises p ON UPPER(p.Nombre) = UPPER(@P)
                WHERE e.ExpedienteId = @E", con))
            {
                cmd.Parameters.AddWithValue("@P", pais.Trim());
                cmd.Parameters.AddWithValue("@E", expId);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, string ent, int regId, string det)
    {
        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, @E, @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
            {
                cmd.Parameters.AddWithValue("@U", usr);
                cmd.Parameters.AddWithValue("@A", acc);
                cmd.Parameters.AddWithValue("@E", ent);
                cmd.Parameters.AddWithValue("@R", regId);
                cmd.Parameters.AddWithValue("@D", det ?? "");
                cmd.Parameters.AddWithValue("@I", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer();

        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                EnsureSchema(con);
                DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
                string usr = UsuarioActual(context);

                string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
                if (qAcc == "listar_paises")
                {
                    var listaPaises = new List<object>();
                    using (SqlCommand cmdLp = new SqlCommand(@"
                        SELECT p.PaisId, p.Nombre, ISNULL(p.CodigoISO,'') AS CodigoISO, ISNULL(p.MonedaDefault,'') AS MonedaDefault,
                               ISNULL(p.EsLocal, 0) AS EsLocal, ISNULL(p.Activo, 1) AS Activo,
                               (SELECT COUNT(1) FROM dbo.LegalExpedientes e WHERE e.PaisId = p.PaisId) +
                               (SELECT COUNT(1) FROM dbo.LegalClientes c WHERE c.PaisId = p.PaisId) +
                               (SELECT COUNT(1) FROM dbo.LegalSolicitudes s WHERE s.PaisId = p.PaisId) +
                               (SELECT COUNT(1) FROM dbo.LegalSeguimientoPais sp WHERE UPPER(sp.Pais) = UPPER(p.Nombre)) +
                               (SELECT COUNT(1) FROM dbo.LegalHonorarios h WHERE UPPER(h.Pais) = UPPER(p.Nombre)) +
                               (SELECT COUNT(1) FROM dbo.LegalCorresponsalesPais cp WHERE UPPER(cp.Pais) = UPPER(p.Nombre)) +
                               (SELECT COUNT(1) FROM dbo.LegalContratos ct WHERE UPPER(ISNULL(ct.Pais,'')) = UPPER(p.Nombre)) +
                               (SELECT COUNT(1) FROM dbo.LegalSociedades so WHERE UPPER(ISNULL(so.Pais,'')) = UPPER(p.Nombre)) AS EnUso
                        FROM dbo.LegalPaises p
                        ORDER BY ISNULL(p.Activo, 1) DESC, CASE WHEN UPPER(p.Nombre)='ECUADOR' THEN 0 ELSE 1 END, p.Nombre", con))
                    using (SqlDataReader rlp = cmdLp.ExecuteReader())
                    {
                        while (rlp.Read())
                        {
                            listaPaises.Add(new
                            {
                                id = Convert.ToInt32(rlp["PaisId"]),
                                nombre = Convert.ToString(rlp["Nombre"]),
                                iso = Convert.ToString(rlp["CodigoISO"]),
                                moneda = Convert.ToString(rlp["MonedaDefault"]),
                                esLocal = Convert.ToBoolean(rlp["EsLocal"]),
                                activo = Convert.ToBoolean(rlp["Activo"]),
                                enUso = Convert.ToInt32(rlp["EnUso"])
                            });
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, paises = listaPaises }));
                    return;
                }

                if (qAcc == "listar")
                {
                    var paises = new List<string>();
                    var paisesMonedas = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    using (SqlCommand cmdP = new SqlCommand("SELECT Nombre, ISNULL(MonedaDefault,'') AS MonedaDefault FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY Nombre", con))
                    using (SqlDataReader rp = cmdP.ExecuteReader())
                    {
                        while (rp.Read())
                        {
                            string np = Convert.ToString(rp["Nombre"]);
                            paises.Add(np);
                            string md = Convert.ToString(rp["MonedaDefault"]);
                            if (!string.IsNullOrWhiteSpace(md))
                            {
                                var m = System.Text.RegularExpressions.Regex.Match(md, @"\b([A-Z]{3})\b");
                                if (m.Success) paisesMonedas[np] = m.Groups[1].Value;
                            }
                        }
                    }

                    var expedientes = new List<object>();
                    using (SqlCommand cmdE = new SqlCommand(@"
                        SELECT e.ExpedienteId, e.CodigoIdentificador, e.Titulo, ISNULL(p.Nombre,'Ecuador') AS Pais
                        FROM dbo.LegalExpedientes e
                        LEFT JOIN dbo.LegalPaises p ON e.PaisId = p.PaisId
                        ORDER BY e.ExpedienteId DESC", con))
                    using (SqlDataReader re = cmdE.ExecuteReader())
                    {
                        while (re.Read())
                        {
                            expedientes.Add(new
                            {
                                id = Convert.ToInt32(re["ExpedienteId"]),
                                codigo = Convert.ToString(re["CodigoIdentificador"]),
                                titulo = Convert.ToString(re["Titulo"]),
                                pais = Convert.ToString(re["Pais"])
                            });
                        }
                    }

                    var seguimientos = new List<object>();
                    using (SqlCommand cmdS = new SqlCommand(@"
                        SELECT s.SeguimientoId, s.Pais, ISNULL(s.ExpedienteId,0) AS ExpedienteId, ISNULL(s.CorresponsalId,0) AS CorresponsalId,
                               s.AsuntoTitulo, s.ProfesionalACargo, s.QueEstaHaciendo, s.Estado, s.UltimoAvance,
                               s.FechaUltimoAvance, s.FechaComprometida, s.SiguientePaso,
                               ISNULL(s.DocumentoId,0) AS DocumentoId, ISNULL(s.DocumentoNombre,'') AS DocumentoNombre,
                               ISNULL(e.CodigoIdentificador,'') AS ExpCodigo
                        FROM dbo.LegalSeguimientoPais s
                        LEFT JOIN dbo.LegalExpedientes e ON s.ExpedienteId = e.ExpedienteId
                        ORDER BY CASE WHEN s.Estado = 'Completado' THEN 1 ELSE 0 END, s.FechaUltimoAvance ASC, s.SeguimientoId DESC", con))
                    using (SqlDataReader rs = cmdS.ExecuteReader())
                    {
                        while (rs.Read())
                        {
                            string est = Convert.ToString(rs["Estado"]);
                            DateTime fUlt = Convert.ToDateTime(rs["FechaUltimoAvance"]).Date;
                            int diasSinNov = Math.Max(0, (int)(hoyEc - fUlt).TotalDays);
                            DateTime? fComp = rs["FechaComprometida"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(rs["FechaComprometida"]).Date : null;
                            bool vencidoComp = est != "Completado" && fComp.HasValue && fComp.Value < hoyEc;
                            bool inactivo = est != "Completado" && diasSinNov >= 7;
                            string motivoAlerta = "";
                            if (vencidoComp) motivoAlerta = "Fecha comprometida vencida (" + fComp.Value.ToString("dd/MM/yyyy") + ")";
                            else if (inactivo) motivoAlerta = diasSinNov + " días sin novedades";

                            seguimientos.Add(new
                            {
                                id = Convert.ToInt32(rs["SeguimientoId"]),
                                pais = Convert.ToString(rs["Pais"]),
                                expedienteId = Convert.ToInt32(rs["ExpedienteId"]),
                                expCodigo = Convert.ToString(rs["ExpCodigo"]),
                                corresponsalId = Convert.ToInt32(rs["CorresponsalId"]),
                                asunto = Convert.ToString(rs["AsuntoTitulo"]),
                                profesional = Convert.ToString(rs["ProfesionalACargo"]),
                                queHace = Convert.ToString(rs["QueEstaHaciendo"]),
                                estado = est,
                                ultimoAvance = Convert.ToString(rs["UltimoAvance"]),
                                fechaUltimoAvance = fUlt.ToString("yyyy-MM-dd"),
                                fechaUltimoAvanceFmt = fUlt.ToString("dd/MM/yyyy"),
                                fechaComprometida = fComp.HasValue ? fComp.Value.ToString("yyyy-MM-dd") : "",
                                fechaComprometidaFmt = fComp.HasValue ? fComp.Value.ToString("dd/MM/yyyy") : "Por definir",
                                siguientePaso = Convert.ToString(rs["SiguientePaso"]),
                                documentoId = Convert.ToInt32(rs["DocumentoId"]),
                                documentoNombre = Convert.ToString(rs["DocumentoNombre"]),
                                diasSinNovedad = diasSinNov,
                                alertaInactividad = vencidoComp || inactivo,
                                vencidoComprometida = vencidoComp,
                                alertaMotivo = motivoAlerta
                            });
                        }
                    }

                    var corresponsales = new List<object>();
                    using (SqlCommand cmdC = new SqlCommand(@"
                        SELECT c.CorresponsalId, c.Pais, c.NombreProfesional, ISNULL(c.FirmaEstudio,'') AS FirmaEstudio,
                               ISNULL(c.Especialidad,'') AS Especialidad, ISNULL(c.Correo,'') AS Correo,
                               ISNULL(c.Telefono,'') AS Telefono, ISNULL(c.Notas,'') AS Notas,
                               (SELECT COUNT(*) FROM dbo.LegalSeguimientoPais s WHERE s.CorresponsalId = c.CorresponsalId) AS Trabajos,
                               ISNULL((SELECT SUM(h.HonorarioAprobado) FROM dbo.LegalHonorarios h WHERE h.CorresponsalId = c.CorresponsalId), 0) AS HonorariosAprobados
                        FROM dbo.LegalCorresponsalesPais c
                        WHERE c.Activo = 1
                        ORDER BY c.Pais ASC, c.NombreProfesional ASC", con))
                    using (SqlDataReader rc = cmdC.ExecuteReader())
                    {
                        while (rc.Read())
                        {
                            corresponsales.Add(new
                            {
                                id = Convert.ToInt32(rc["CorresponsalId"]),
                                pais = Convert.ToString(rc["Pais"]),
                                nombre = Convert.ToString(rc["NombreProfesional"]),
                                firma = Convert.ToString(rc["FirmaEstudio"]),
                                especialidad = Convert.ToString(rc["Especialidad"]),
                                correo = Convert.ToString(rc["Correo"]),
                                telefono = Convert.ToString(rc["Telefono"]),
                                notas = Convert.ToString(rc["Notas"]),
                                trabajos = Convert.ToInt32(rc["Trabajos"]),
                                honorariosAprobados = Convert.ToDecimal(rc["HonorariosAprobados"])
                            });
                        }
                    }

                    var honorarios = new List<object>();
                    using (SqlCommand cmdH = new SqlCommand(@"
                        SELECT h.HonorarioId, h.Pais, h.Sociedad, ISNULL(h.ExpedienteId,0) AS ExpedienteId, h.AsuntoTitulo,
                               ISNULL(h.CorresponsalId,0) AS CorresponsalId, h.ProfesionalNombre, h.Moneda,
                               h.HonorarioCotizado, h.HonorarioAprobado, h.AnticiposRealizados, h.FacturasRecibidas,
                               ISNULL(h.NumeroFactura,'') AS NumeroFactura, ISNULL(h.Observaciones,'') AS Observaciones,
                               ISNULL(e.CodigoIdentificador,'') AS ExpCodigo
                        FROM dbo.LegalHonorarios h
                        LEFT JOIN dbo.LegalExpedientes e ON h.ExpedienteId = e.ExpedienteId
                        ORDER BY h.HonorarioId DESC", con))
                    using (SqlDataReader rh = cmdH.ExecuteReader())
                    {
                        while (rh.Read())
                        {
                            decimal cot = Convert.ToDecimal(rh["HonorarioCotizado"]);
                            decimal apr = Convert.ToDecimal(rh["HonorarioAprobado"]);
                            decimal ant = Convert.ToDecimal(rh["AnticiposRealizados"]);
                            decimal fac = Convert.ToDecimal(rh["FacturasRecibidas"]);
                            decimal basePago = fac > 0 ? fac : apr;
                            decimal pendiente = Math.Max(0m, basePago - ant);
                            decimal diffCotFac = fac > 0 ? (fac - cot) : (apr - cot);

                            honorarios.Add(new
                            {
                                id = Convert.ToInt32(rh["HonorarioId"]),
                                pais = Convert.ToString(rh["Pais"]),
                                sociedad = Convert.ToString(rh["Sociedad"]),
                                expedienteId = Convert.ToInt32(rh["ExpedienteId"]),
                                expCodigo = Convert.ToString(rh["ExpCodigo"]),
                                asunto = Convert.ToString(rh["AsuntoTitulo"]),
                                corresponsalId = Convert.ToInt32(rh["CorresponsalId"]),
                                profesional = Convert.ToString(rh["ProfesionalNombre"]),
                                moneda = Convert.ToString(rh["Moneda"]),
                                cotizado = cot,
                                aprobado = apr,
                                anticipos = ant,
                                facturado = fac,
                                pendiente = pendiente,
                                diferencia = diffCotFac,
                                numeroFactura = Convert.ToString(rh["NumeroFactura"]),
                                observaciones = Convert.ToString(rh["Observaciones"])
                            });
                        }
                    }

                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        paises = paises,
                        paisesMonedas = paisesMonedas,
                        expedientes = expedientes,
                        seguimientos = seguimientos,
                        corresponsales = corresponsales,
                        honorarios = honorarios
                    }));
                    return;
                }

                if (context.Request.ContentType != null && context.Request.ContentType.IndexOf("multipart/form-data", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string actM = (context.Request.Form["accion"] ?? "").Trim().ToLowerInvariant();
                    int idM = 0; int.TryParse(context.Request.Form["id"], out idM);
                    int expIdM = 0; int.TryParse(context.Request.Form["expedienteId"], out expIdM);
                    int docIdM = 0; string docNomM = "";
                    HttpPostedFile fEv = context.Request.Files["archivo"];
                    if (fEv != null && fEv.ContentLength > 0)
                    {
                        if (fEv.ContentLength > 15 * 1024 * 1024) throw new InvalidOperationException("El archivo supera el límite de 15 MB.");
                        docNomM = Path.GetFileName(fEv.FileName);
                        string extEv = Path.GetExtension(docNomM ?? "").ToLowerInvariant();
                        if (extEv == ".exe" || extEv == ".bat" || extEv == ".cmd" || extEv == ".ps1" || extEv == ".vbs" || extEv == ".js" || extEv == ".aspx" || extEv == ".ashx" || extEv == ".ascx" || extEv == ".cs" || extEv == ".dll" || extEv == ".php" || extEv == ".html" || extEv == ".htm" || extEv == ".msi" || extEv == ".scr")
                            throw new InvalidOperationException("Tipo de archivo no permitido por seguridad.");
                        byte[] bytes;
                        using (var ms = new MemoryStream()) { fEv.InputStream.CopyTo(ms); bytes = ms.ToArray(); }
                        docNomM = Path.GetFileName(fEv.FileName);
                        using (SqlCommand cmdDoc = new SqlCommand(@"
                            IF OBJECT_ID('dbo.LegalDocumentos','U') IS NOT NULL
                            INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido)
                            OUTPUT INSERTED.DocumentoId
                            VALUES (@E, @N, 'Evidencia Corresponsal', 'v1.0', @S, @B, @C, @D)", con))
                        {
                            cmdDoc.Parameters.AddWithValue("@E", expIdM);
                            cmdDoc.Parameters.AddWithValue("@N", docNomM);
                            cmdDoc.Parameters.AddWithValue("@S", usr);
                            cmdDoc.Parameters.AddWithValue("@B", bytes.LongLength);
                            cmdDoc.Parameters.AddWithValue("@C", fEv.ContentType ?? "application/octet-stream");
                            cmdDoc.Parameters.AddWithValue("@D", bytes);
                            object dObj = cmdDoc.ExecuteScalar();
                            if (dObj != null && dObj != DBNull.Value) docIdM = Convert.ToInt32(dObj);
                        }
                    }

                    if (actM == "guardarseguimiento")
                    {
                        string pais = (context.Request.Form["pais"] ?? "Ecuador").Trim();
                        int corId = 0; int.TryParse(context.Request.Form["corresponsalId"], out corId);
                        string asunto = (context.Request.Form["asunto"] ?? "").Trim();
                        string prof = (context.Request.Form["profesional"] ?? "").Trim();
                        string queHace = (context.Request.Form["queHace"] ?? "").Trim();
                        string est = (context.Request.Form["estado"] ?? "En gestión").Trim();
                        string ult = (context.Request.Form["ultimoAvance"] ?? "").Trim();
                        string sig = (context.Request.Form["siguientePaso"] ?? "").Trim();
                        DateTime fUlt; if (!DateTime.TryParse(context.Request.Form["fechaUltimoAvance"], out fUlt)) fUlt = hoyEc;
                        DateTime fComp; bool hasComp = DateTime.TryParse(context.Request.Form["fechaComprometida"], out fComp);
                        if (string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(prof) || string.IsNullOrWhiteSpace(queHace))
                            throw new InvalidOperationException("Completa el asunto, profesional a cargo y actividad actual.");

                        if (idM > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE dbo.LegalSeguimientoPais
                                SET Pais = @P, ExpedienteId = @E, CorresponsalId = @C, AsuntoTitulo = @A, ProfesionalACargo = @Pr,
                                    QueEstaHaciendo = @Q, Estado = @Es, UltimoAvance = @U, FechaUltimoAvance = @FU,
                                    FechaComprometida = @FC, SiguientePaso = @S,
                                    DocumentoId = COALESCE(NULLIF(@DId,0), DocumentoId),
                                    DocumentoNombre = COALESCE(NULLIF(@DNom,''), DocumentoNombre)
                                WHERE SeguimientoId = @Id", con))
                            {
                                cmd.Parameters.AddWithValue("@P", pais);
                                cmd.Parameters.AddWithValue("@E", expIdM > 0 ? (object)expIdM : DBNull.Value);
                                cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@A", asunto);
                                cmd.Parameters.AddWithValue("@Pr", prof);
                                cmd.Parameters.AddWithValue("@Q", queHace);
                                cmd.Parameters.AddWithValue("@Es", est);
                                cmd.Parameters.AddWithValue("@U", string.IsNullOrEmpty(ult) ? queHace : ult);
                                cmd.Parameters.AddWithValue("@FU", fUlt.Date);
                                cmd.Parameters.AddWithValue("@FC", hasComp ? (object)fComp.Date : DBNull.Value);
                                cmd.Parameters.AddWithValue("@S", string.IsNullOrEmpty(sig) ? "Seguimiento con profesional local" : sig);
                                cmd.Parameters.AddWithValue("@DId", docIdM);
                                cmd.Parameters.AddWithValue("@DNom", docNomM);
                                cmd.Parameters.AddWithValue("@Id", idM);
                                cmd.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(con, context, usr, "EDITAR_SEGUIMIENTO_PAIS", "LegalSeguimientoPais", idM, pais + " · " + asunto);
                        }
                        else
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.LegalSeguimientoPais (Pais, ExpedienteId, CorresponsalId, AsuntoTitulo, ProfesionalACargo, QueEstaHaciendo, Estado, UltimoAvance, FechaUltimoAvance, FechaComprometida, SiguientePaso, DocumentoId, DocumentoNombre, UsuarioRegistro)
                                OUTPUT INSERTED.SeguimientoId
                                VALUES (@P, @E, @C, @A, @Pr, @Q, @Es, @U, @FU, @FC, @S, NULLIF(@DId,0), NULLIF(@DNom,''), @Usr)", con))
                            {
                                cmd.Parameters.AddWithValue("@P", pais);
                                cmd.Parameters.AddWithValue("@E", expIdM > 0 ? (object)expIdM : DBNull.Value);
                                cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@A", asunto);
                                cmd.Parameters.AddWithValue("@Pr", prof);
                                cmd.Parameters.AddWithValue("@Q", queHace);
                                cmd.Parameters.AddWithValue("@Es", est);
                                cmd.Parameters.AddWithValue("@U", string.IsNullOrEmpty(ult) ? queHace : ult);
                                cmd.Parameters.AddWithValue("@FU", fUlt.Date);
                                cmd.Parameters.AddWithValue("@FC", hasComp ? (object)fComp.Date : DBNull.Value);
                                cmd.Parameters.AddWithValue("@S", string.IsNullOrEmpty(sig) ? "Seguimiento con profesional local" : sig);
                                cmd.Parameters.AddWithValue("@DId", docIdM);
                                cmd.Parameters.AddWithValue("@DNom", docNomM);
                                cmd.Parameters.AddWithValue("@Usr", usr);
                                idM = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            RegistrarAuditoria(con, context, usr, "CREAR_SEGUIMIENTO_PAIS", "LegalSeguimientoPais", idM, pais + " · " + asunto);
                        }
                        SincronizarPaisExpediente(con, expIdM, pais);
                        context.Response.Write(js.Serialize(new { success = true, id = idM }));
                        return;
                    }
                }

                string body;
                using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                var data = js.Deserialize<Dictionary<string, object>>(body);
                string accion = Str(data, "accion").ToLowerInvariant();

                if (accion == "guardarseguimiento")
                {
                    int id = IntVal(data, "id");
                    string pais = Str(data, "pais", "Ecuador");
                    int expId = IntVal(data, "expedienteId");
                    int corId = IntVal(data, "corresponsalId");
                    string asunto = Str(data, "asunto");
                    string prof = Str(data, "profesional");
                    string queHace = Str(data, "queHace");
                    string est = Str(data, "estado", "En gestión");
                    string ult = Str(data, "ultimoAvance");
                    string sig = Str(data, "siguientePaso");
                    DateTime fUlt; if (!DateTime.TryParse(Str(data, "fechaUltimoAvance"), out fUlt)) fUlt = hoyEc;
                    DateTime fComp; bool hasComp = DateTime.TryParse(Str(data, "fechaComprometida"), out fComp);
                    if (string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(prof) || string.IsNullOrWhiteSpace(queHace))
                        throw new InvalidOperationException("Completa el asunto, profesional a cargo y actividad actual.");

                    if (id > 0)
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE dbo.LegalSeguimientoPais
                            SET Pais = @P, ExpedienteId = @E, CorresponsalId = @C, AsuntoTitulo = @A, ProfesionalACargo = @Pr,
                                QueEstaHaciendo = @Q, Estado = @Es, UltimoAvance = @U, FechaUltimoAvance = @FU,
                                FechaComprometida = @FC, SiguientePaso = @S
                            WHERE SeguimientoId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@A", asunto);
                            cmd.Parameters.AddWithValue("@Pr", prof);
                            cmd.Parameters.AddWithValue("@Q", queHace);
                            cmd.Parameters.AddWithValue("@Es", est);
                            cmd.Parameters.AddWithValue("@U", string.IsNullOrEmpty(ult) ? queHace : ult);
                            cmd.Parameters.AddWithValue("@FU", fUlt.Date);
                            cmd.Parameters.AddWithValue("@FC", hasComp ? (object)fComp.Date : DBNull.Value);
                            cmd.Parameters.AddWithValue("@S", string.IsNullOrEmpty(sig) ? "Seguimiento con profesional local" : sig);
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        RegistrarAuditoria(con, context, usr, "EDITAR_SEGUIMIENTO_PAIS", "LegalSeguimientoPais", id, pais + " · " + asunto);
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.LegalSeguimientoPais (Pais, ExpedienteId, CorresponsalId, AsuntoTitulo, ProfesionalACargo, QueEstaHaciendo, Estado, UltimoAvance, FechaUltimoAvance, FechaComprometida, SiguientePaso, UsuarioRegistro)
                            OUTPUT INSERTED.SeguimientoId
                            VALUES (@P, @E, @C, @A, @Pr, @Q, @Es, @U, @FU, @FC, @S, @Usr)", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@A", asunto);
                            cmd.Parameters.AddWithValue("@Pr", prof);
                            cmd.Parameters.AddWithValue("@Q", queHace);
                            cmd.Parameters.AddWithValue("@Es", est);
                            cmd.Parameters.AddWithValue("@U", string.IsNullOrEmpty(ult) ? queHace : ult);
                            cmd.Parameters.AddWithValue("@FU", fUlt.Date);
                            cmd.Parameters.AddWithValue("@FC", hasComp ? (object)fComp.Date : DBNull.Value);
                            cmd.Parameters.AddWithValue("@S", string.IsNullOrEmpty(sig) ? "Seguimiento con profesional local" : sig);
                            cmd.Parameters.AddWithValue("@Usr", usr);
                            id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        RegistrarAuditoria(con, context, usr, "CREAR_SEGUIMIENTO_PAIS", "LegalSeguimientoPais", id, pais + " · " + asunto);
                    }
                    SincronizarPaisExpediente(con, expId, pais);
                    context.Response.Write(js.Serialize(new { success = true, id = id }));
                    return;
                }

                if (accion == "registraravance")
                {
                    int id = IntVal(data, "id");
                    string ult = Str(data, "ultimoAvance");
                    string sig = Str(data, "siguientePaso");
                    string que = Str(data, "queHace");
                    string est = Str(data, "estado", "En gestión");
                    DateTime fUlt; if (!DateTime.TryParse(Str(data, "fechaUltimoAvance"), out fUlt)) fUlt = hoyEc;
                    DateTime fComp; bool hasComp = DateTime.TryParse(Str(data, "fechaComprometida"), out fComp);
                    if (id <= 0 || string.IsNullOrWhiteSpace(ult)) throw new InvalidOperationException("Ingresa el detalle del avance.");

                    int expId = 0; string pais = "", asunto = "";
                    using (SqlCommand cmdG = new SqlCommand("SELECT ISNULL(ExpedienteId,0) AS E, Pais, AsuntoTitulo FROM dbo.LegalSeguimientoPais WHERE SeguimientoId = @Id", con))
                    {
                        cmdG.Parameters.AddWithValue("@Id", id);
                        using (SqlDataReader rg = cmdG.ExecuteReader())
                        {
                            if (rg.Read()) { expId = Convert.ToInt32(rg["E"]); pais = Convert.ToString(rg["Pais"]); asunto = Convert.ToString(rg["AsuntoTitulo"]); }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE dbo.LegalSeguimientoPais
                        SET UltimoAvance = @U, FechaUltimoAvance = @FU,
                            QueEstaHaciendo = COALESCE(NULLIF(@Q,''), QueEstaHaciendo),
                            SiguientePaso = COALESCE(NULLIF(@S,''), SiguientePaso),
                            Estado = @Es,
                            FechaComprometida = COALESCE(@FC, FechaComprometida)
                        WHERE SeguimientoId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@U", ult);
                        cmd.Parameters.AddWithValue("@FU", fUlt.Date);
                        cmd.Parameters.AddWithValue("@Q", que);
                        cmd.Parameters.AddWithValue("@S", sig);
                        cmd.Parameters.AddWithValue("@Es", est);
                        cmd.Parameters.AddWithValue("@FC", hasComp ? (object)fComp.Date : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }

                    if (expId > 0)
                    {
                        try
                        {
                            using (SqlCommand cmdB = new SqlCommand(
                                "INSERT INTO dbo.LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro) VALUES (@E, 'GESTION', @D, 0, @U, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))", con))
                            {
                                cmdB.Parameters.AddWithValue("@E", expId);
                                cmdB.Parameters.AddWithValue("@D", "Avance internacional (" + pais + "): " + ult + (string.IsNullOrEmpty(sig) ? "" : " · Siguiente paso: " + sig));
                                cmdB.Parameters.AddWithValue("@U", usr);
                                cmdB.ExecuteNonQuery();
                            }
                        }
                        catch { }
                    }

                    RegistrarAuditoria(con, context, usr, "AVANCE_PAIS", "LegalSeguimientoPais", id, pais + " · " + asunto);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (accion == "eliminarseguimiento")
                {
                    int id = IntVal(data, "id");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalSeguimientoPais WHERE SeguimientoId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (accion == "guardarcorresponsal")
                {
                    int id = IntVal(data, "id");
                    string pais = Str(data, "pais", "Ecuador");
                    string nom = Str(data, "nombre");
                    string firma = Str(data, "firma");
                    string esp = Str(data, "especialidad");
                    string cor = Str(data, "correo");
                    string tel = Str(data, "telefono");
                    string notas = Str(data, "notas");
                    if (string.IsNullOrWhiteSpace(nom) || nom.Length < 3) throw new InvalidOperationException("El nombre del profesional es obligatorio (mín. 3 caracteres).");
                    if (!string.IsNullOrWhiteSpace(cor) && !System.Text.RegularExpressions.Regex.IsMatch(cor, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
                        throw new InvalidOperationException("Ingresa un correo electrónico válido (ej. abogado@estudio.com).");
                    if (!string.IsNullOrWhiteSpace(tel))
                    {
                        string soloDig = System.Text.RegularExpressions.Regex.Replace(tel, @"\D", "");
                        if (!System.Text.RegularExpressions.Regex.IsMatch(tel, @"^[\d\s+\-().]{7,20}$") || soloDig.Length < 7)
                            throw new InvalidOperationException("Ingresa un número de teléfono válido (mín. 7 dígitos, ej. +57 300 123 4567).");
                    }

                    if (id > 0)
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE dbo.LegalCorresponsalesPais
                            SET Pais = @P, NombreProfesional = @N, FirmaEstudio = @F, Especialidad = @E, Correo = @C, Telefono = @T, Notas = @No
                            WHERE CorresponsalId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@N", nom);
                            cmd.Parameters.AddWithValue("@F", firma);
                            cmd.Parameters.AddWithValue("@E", esp);
                            cmd.Parameters.AddWithValue("@C", cor);
                            cmd.Parameters.AddWithValue("@T", tel);
                            cmd.Parameters.AddWithValue("@No", notas);
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.LegalCorresponsalesPais (Pais, NombreProfesional, FirmaEstudio, Especialidad, Correo, Telefono, Notas)
                            OUTPUT INSERTED.CorresponsalId
                            VALUES (@P, @N, @F, @E, @C, @T, @No)", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@N", nom);
                            cmd.Parameters.AddWithValue("@F", firma);
                            cmd.Parameters.AddWithValue("@E", esp);
                            cmd.Parameters.AddWithValue("@C", cor);
                            cmd.Parameters.AddWithValue("@T", tel);
                            cmd.Parameters.AddWithValue("@No", notas);
                            id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    RegistrarAuditoria(con, context, usr, "GUARDAR_CORRESPONSAL", "LegalCorresponsalesPais", id, pais + " · " + nom);
                    context.Response.Write(js.Serialize(new { success = true, id = id }));
                    return;
                }

                if (accion == "eliminarcorresponsal")
                {
                    int id = IntVal(data, "id");
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalCorresponsalesPais SET Activo = 0 WHERE CorresponsalId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (accion == "guardarhonorario")
                {
                    int id = IntVal(data, "id");
                    string pais = Str(data, "pais", "Ecuador");
                    string soc = Str(data, "sociedad");
                    int expId = IntVal(data, "expedienteId");
                    string asunto = Str(data, "asunto");
                    int corId = IntVal(data, "corresponsalId");
                    string prof = Str(data, "profesional");
                    string mon = Str(data, "moneda", "USD");
                    decimal cot = DecVal(data, "cotizado");
                    decimal apr = DecVal(data, "aprobado");
                    decimal ant = DecVal(data, "anticipos");
                    decimal fac = DecVal(data, "facturado");
                    string nFac = Str(data, "numeroFactura");
                    string obs = Str(data, "observaciones");
                    if (string.IsNullOrWhiteSpace(soc) || string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(prof))
                        throw new InvalidOperationException("Completa sociedad, asunto y profesional externo.");
                    if (cot < 0 || apr < 0 || ant < 0 || fac < 0)
                        throw new InvalidOperationException("Los montos de honorarios, anticipos y facturas no pueden ser negativos.");

                    if (id > 0)
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE dbo.LegalHonorarios
                            SET Pais = @P, Sociedad = @Soc, ExpedienteId = @E, AsuntoTitulo = @A, CorresponsalId = @C,
                                ProfesionalNombre = @Pr, Moneda = @M, HonorarioCotizado = @Cot, HonorarioAprobado = @Apr,
                                AnticiposRealizados = @Ant, FacturasRecibidas = @Fac, NumeroFactura = @NF, Observaciones = @Obs
                            WHERE HonorarioId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@Soc", soc);
                            cmd.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@A", asunto);
                            cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@Pr", prof);
                            cmd.Parameters.AddWithValue("@M", mon);
                            cmd.Parameters.AddWithValue("@Cot", cot);
                            cmd.Parameters.AddWithValue("@Apr", apr);
                            cmd.Parameters.AddWithValue("@Ant", ant);
                            cmd.Parameters.AddWithValue("@Fac", fac);
                            cmd.Parameters.AddWithValue("@NF", nFac);
                            cmd.Parameters.AddWithValue("@Obs", obs);
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.LegalHonorarios (Pais, Sociedad, ExpedienteId, AsuntoTitulo, CorresponsalId, ProfesionalNombre, Moneda, HonorarioCotizado, HonorarioAprobado, AnticiposRealizados, FacturasRecibidas, NumeroFactura, Observaciones)
                            OUTPUT INSERTED.HonorarioId
                            VALUES (@P, @Soc, @E, @A, @C, @Pr, @M, @Cot, @Apr, @Ant, @Fac, @NF, @Obs)", con))
                        {
                            cmd.Parameters.AddWithValue("@P", pais);
                            cmd.Parameters.AddWithValue("@Soc", soc);
                            cmd.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@A", asunto);
                            cmd.Parameters.AddWithValue("@C", corId > 0 ? (object)corId : DBNull.Value);
                            cmd.Parameters.AddWithValue("@Pr", prof);
                            cmd.Parameters.AddWithValue("@M", mon);
                            cmd.Parameters.AddWithValue("@Cot", cot);
                            cmd.Parameters.AddWithValue("@Apr", apr);
                            cmd.Parameters.AddWithValue("@Ant", ant);
                            cmd.Parameters.AddWithValue("@Fac", fac);
                            cmd.Parameters.AddWithValue("@NF", nFac);
                            cmd.Parameters.AddWithValue("@Obs", obs);
                            id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                    }
                    RegistrarAuditoria(con, context, usr, "GUARDAR_HONORARIO", "LegalHonorarios", id, pais + " · " + soc + " · " + asunto);
                    context.Response.Write(js.Serialize(new { success = true, id = id }));
                    return;
                }

                if (accion == "eliminarhonorario")
                {
                    int id = IntVal(data, "id");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalHonorarios WHERE HonorarioId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (accion == "guardarpais")
                {
                    int id = IntVal(data, "id");
                    string nombre = Str(data, "nombre");
                    string iso = Str(data, "iso").ToUpperInvariant();
                    string moneda = Str(data, "moneda").ToUpperInvariant();
                    bool activo = true;
                    if (data != null && data.ContainsKey("activo") && data["activo"] != null)
                    {
                        bool b;
                        if (bool.TryParse(Convert.ToString(data["activo"]), out b)) activo = b;
                    }

                    if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 80)
                        throw new InvalidOperationException("Ingresa un nombre de país válido (máximo 80 caracteres).");
                    if (string.IsNullOrWhiteSpace(iso) || !System.Text.RegularExpressions.Regex.IsMatch(iso, @"^[A-Z]{2,3}$"))
                        throw new InvalidOperationException("Ingresa un código ISO válido de 2 o 3 letras (ej. EC, CO, ES).");
                    if (string.IsNullOrWhiteSpace(moneda) || moneda.Length > 40)
                        throw new InvalidOperationException("Ingresa la moneda predeterminada (ej. USD, EUR, COP).");

                    using (SqlCommand cmdDup = new SqlCommand(@"
                        SELECT COUNT(1)
                        FROM dbo.LegalPaises
                        WHERE PaisId <> @Id
                          AND (UPPER(LTRIM(RTRIM(Nombre))) = UPPER(@N)
                               OR (NULLIF(LTRIM(RTRIM(ISNULL(CodigoISO,''))), '') IS NOT NULL AND UPPER(LTRIM(RTRIM(CodigoISO))) = UPPER(@ISO)))", con))
                    {
                        cmdDup.Parameters.AddWithValue("@Id", id);
                        cmdDup.Parameters.AddWithValue("@N", nombre);
                        cmdDup.Parameters.AddWithValue("@ISO", iso);
                        if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Ya existe un país registrado con ese nombre o código ISO.");
                    }

                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        try
                        {
                            if (id > 0)
                            {
                                string nombreAnterior = "";
                                using (SqlCommand cmdOld = new SqlCommand("SELECT Nombre FROM dbo.LegalPaises WHERE PaisId = @Id", con, tx))
                                {
                                    cmdOld.Parameters.AddWithValue("@Id", id);
                                    object o = cmdOld.ExecuteScalar();
                                    if (o == null || o == DBNull.Value)
                                        throw new InvalidOperationException("El país indicado no existe.");
                                    nombreAnterior = Convert.ToString(o).Trim();
                                }

                                using (SqlCommand cmdUpd = new SqlCommand(@"
                                    UPDATE dbo.LegalPaises
                                    SET Nombre = @N, CodigoISO = @ISO, MonedaDefault = @M, Activo = @A
                                    WHERE PaisId = @Id", con, tx))
                                {
                                    cmdUpd.Parameters.AddWithValue("@N", nombre);
                                    cmdUpd.Parameters.AddWithValue("@ISO", iso);
                                    cmdUpd.Parameters.AddWithValue("@M", moneda);
                                    cmdUpd.Parameters.AddWithValue("@A", activo ? 1 : 0);
                                    cmdUpd.Parameters.AddWithValue("@Id", id);
                                    cmdUpd.ExecuteNonQuery();
                                }

                                if (!string.Equals(nombreAnterior, nombre, StringComparison.OrdinalIgnoreCase))
                                {
                                    string sqlRen = @"
                                        UPDATE dbo.LegalSeguimientoPais SET Pais = @N WHERE UPPER(Pais) = UPPER(@Old);
                                        UPDATE dbo.LegalHonorarios SET Pais = @N WHERE UPPER(Pais) = UPPER(@Old);
                                        UPDATE dbo.LegalCorresponsalesPais SET Pais = @N WHERE UPPER(Pais) = UPPER(@Old);
                                        IF OBJECT_ID('dbo.LegalContratos','U') IS NOT NULL AND COL_LENGTH('dbo.LegalContratos','Pais') IS NOT NULL
                                            UPDATE dbo.LegalContratos SET Pais = @N WHERE UPPER(Pais) = UPPER(@Old);
                                        IF OBJECT_ID('dbo.LegalSociedades','U') IS NOT NULL AND COL_LENGTH('dbo.LegalSociedades','Pais') IS NOT NULL
                                            UPDATE dbo.LegalSociedades SET Pais = @N WHERE UPPER(Pais) = UPPER(@Old);";
                                    using (SqlCommand cmdRen = new SqlCommand(sqlRen, con, tx))
                                    {
                                        cmdRen.Parameters.AddWithValue("@N", nombre);
                                        cmdRen.Parameters.AddWithValue("@Old", nombreAnterior);
                                        cmdRen.ExecuteNonQuery();
                                    }
                                }
                            }
                            else
                            {
                                using (SqlCommand cmdIns = new SqlCommand(@"
                                    INSERT INTO dbo.LegalPaises (Nombre, CodigoISO, EsLocal, MonedaDefault, Activo)
                                    OUTPUT INSERTED.PaisId
                                    VALUES (@N, @ISO, CASE WHEN UPPER(@ISO) = 'EC' OR UPPER(@N) = 'ECUADOR' THEN 1 ELSE 0 END, @M, @A)", con, tx))
                                {
                                    cmdIns.Parameters.AddWithValue("@N", nombre);
                                    cmdIns.Parameters.AddWithValue("@ISO", iso);
                                    cmdIns.Parameters.AddWithValue("@M", moneda);
                                    cmdIns.Parameters.AddWithValue("@A", activo ? 1 : 0);
                                    id = Convert.ToInt32(cmdIns.ExecuteScalar());
                                }
                            }
                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }

                    RegistrarAuditoria(con, context, usr, id > 0 ? "GUARDAR_PAIS" : "CREAR_PAIS", "LegalPaises", id, nombre + " (" + iso + " · " + moneda + ")");
                    context.Response.Write(js.Serialize(new { success = true, id = id }));
                    return;
                }

                if (accion == "togglepais")
                {
                    int id = IntVal(data, "id");
                    if (id <= 0) throw new InvalidOperationException("País inválido.");
                    bool nuevoEstado = false;
                    string nombre = "";
                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE dbo.LegalPaises
                        SET Activo = CASE WHEN ISNULL(Activo, 1) = 1 THEN 0 ELSE 1 END
                        OUTPUT INSERTED.Activo, INSERTED.Nombre
                        WHERE PaisId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("No se encontró el país.");
                            nuevoEstado = Convert.ToBoolean(r.GetValue(0));
                            nombre = Convert.ToString(r.GetValue(1));
                        }
                    }
                    RegistrarAuditoria(con, context, usr, nuevoEstado ? "ACTIVAR_PAIS" : "DESACTIVAR_PAIS", "LegalPaises", id, nombre);
                    context.Response.Write(js.Serialize(new { success = true, activo = nuevoEstado }));
                    return;
                }

                if (accion == "eliminarpais")
                {
                    int id = IntVal(data, "id");
                    if (id <= 0) throw new InvalidOperationException("País inválido.");
                    string nombre = "";
                    using (SqlCommand cmdN = new SqlCommand("SELECT Nombre FROM dbo.LegalPaises WHERE PaisId = @Id", con))
                    {
                        cmdN.Parameters.AddWithValue("@Id", id);
                        object o = cmdN.ExecuteScalar();
                        if (o == null || o == DBNull.Value) throw new InvalidOperationException("El país no existe.");
                        nombre = Convert.ToString(o);
                    }
                    using (SqlCommand cmdRef = new SqlCommand(@"
                        SELECT
                            (SELECT COUNT(1) FROM dbo.LegalExpedientes WHERE PaisId = @Id) +
                            (SELECT COUNT(1) FROM dbo.LegalClientes WHERE PaisId = @Id) +
                            (SELECT COUNT(1) FROM dbo.LegalSolicitudes WHERE PaisId = @Id) +
                            (SELECT COUNT(1) FROM dbo.LegalSeguimientoPais WHERE UPPER(Pais) = UPPER(@N)) +
                            (SELECT COUNT(1) FROM dbo.LegalHonorarios WHERE UPPER(Pais) = UPPER(@N)) +
                            (SELECT COUNT(1) FROM dbo.LegalCorresponsalesPais WHERE UPPER(Pais) = UPPER(@N)) +
                            (SELECT COUNT(1) FROM dbo.LegalContratos WHERE UPPER(ISNULL(Pais,'')) = UPPER(@N)) +
                            (SELECT COUNT(1) FROM dbo.LegalSociedades WHERE UPPER(ISNULL(Pais,'')) = UPPER(@N))", con))
                    {
                        cmdRef.Parameters.AddWithValue("@Id", id);
                        cmdRef.Parameters.AddWithValue("@N", nombre);
                        if (Convert.ToInt32(cmdRef.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("No se puede eliminar físicamente un país con registros asociados. Puedes desactivarlo.");
                    }
                    using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.LegalPaises WHERE PaisId = @Id", con))
                    {
                        cmdDel.Parameters.AddWithValue("@Id", id);
                        cmdDel.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usr, "ELIMINAR_PAIS", "LegalPaises", id, nombre);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                throw new InvalidOperationException("Acción no reconocida.");
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "No se pudo completar la acción, inténtalo nuevamente." }));
        }
    }
}
