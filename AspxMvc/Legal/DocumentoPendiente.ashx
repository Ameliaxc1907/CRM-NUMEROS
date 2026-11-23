<%@ WebHandler Language="C#" Class="DocumentoPendiente" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class DocumentoPendiente : IHttpHandler, IRequiresSessionState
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

    private static void AsegurarTabla(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalDocumentosPendientes', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalDocumentosPendientes (
                    PendienteId         INT IDENTITY(1,1) PRIMARY KEY,
                    AsuntoId            INT NOT NULL,
                    DocumentoRequerido  NVARCHAR(250) NOT NULL,
                    TerceroTipo         NVARCHAR(60) NOT NULL,
                    TerceroNombre       NVARCHAR(200) NOT NULL,
                    FechaSolicitud      DATE NOT NULL,
                    FechaInsistir       DATE NOT NULL,
                    Responsable         NVARCHAR(150) NOT NULL,
                    Estado              NVARCHAR(40) NOT NULL DEFAULT 'Pendiente',
                    DocumentoRecibidoId INT NULL,
                    FechaRecepcion      DATETIME NULL,
                    UltimaInsistencia   DATETIME NULL,
                    Observaciones       NVARCHAR(500) NULL,
                    FechaRegistro       DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                );
                CREATE INDEX IX_LegalDocPend_AsuntoId ON dbo.LegalDocumentosPendientes (AsuntoId);
            END
            UPDATE dbo.LegalDocumentosPendientes SET AsuntoId = 7 WHERE ISNULL(AsuntoId, 0) = 0;", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static void RegistrarBitacoraYAuditoria(SqlConnection con, HttpContext ctx, int asuntoId, string usuario, string accionAud, int regId, string descBit)
    {
        try
        {
            using (SqlCommand cmdB = new SqlCommand(
                "INSERT INTO dbo.LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro) VALUES (@E, 'DOCUMENTO', @D, 0, @U, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))", con))
            {
                cmdB.Parameters.AddWithValue("@E", asuntoId);
                cmdB.Parameters.AddWithValue("@D", descBit);
                cmdB.Parameters.AddWithValue("@U", usuario);
                cmdB.ExecuteNonQuery();
            }
        }
        catch { }

        try
        {
            string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
            using (SqlCommand cmdA = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, 'LegalDocumentosPendientes', @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
            {
                cmdA.Parameters.AddWithValue("@U", usuario);
                cmdA.Parameters.AddWithValue("@A", accionAud);
                cmdA.Parameters.AddWithValue("@R", regId);
                cmdA.Parameters.AddWithValue("@D", descBit);
                cmdA.Parameters.AddWithValue("@I", ip);
                cmdA.ExecuteNonQuery();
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
                AsegurarTabla(con);
                DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
                string usr = UsuarioActual(context);

                string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
                if (qAcc == "listar")
                {
                    int asuntoId = 0; int.TryParse(context.Request.QueryString["asuntoId"], out asuntoId);
                    var items = new List<object>();
                    if (asuntoId <= 0)
                    {
                        context.Response.Write(js.Serialize(new { success = true, items = items }));
                        return;
                    }
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT PendienteId, AsuntoId, DocumentoRequerido, TerceroTipo, TerceroNombre,
                               FechaSolicitud, FechaInsistir, Responsable, Estado, DocumentoRecibidoId,
                               FechaRecepcion, UltimaInsistencia, ISNULL(Observaciones,'') AS Observaciones
                        FROM dbo.LegalDocumentosPendientes
                        WHERE AsuntoId = @A
                        ORDER BY CASE WHEN Estado = 'Recibido' THEN 1 ELSE 0 END, FechaInsistir ASC, PendienteId DESC", con))
                    {
                        cmd.Parameters.AddWithValue("@A", asuntoId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                string est = Convert.ToString(r["Estado"]);
                                DateTime fIns = Convert.ToDateTime(r["FechaInsistir"]).Date;
                                string semaforo = "PENDIENTE";
                                if (est == "Recibido") semaforo = "VERDE";
                                else if (fIns <= hoyEc) { semaforo = "ROJO"; est = "Vencido para insistir"; }
                                else if (fIns <= hoyEc.AddDays(2)) semaforo = "AMBAR";

                                items.Add(new
                                {
                                    id = Convert.ToInt32(r["PendienteId"]),
                                    asuntoId = Convert.ToInt32(r["AsuntoId"]),
                                    documento = Convert.ToString(r["DocumentoRequerido"]),
                                    terceroTipo = Convert.ToString(r["TerceroTipo"]),
                                    terceroNombre = Convert.ToString(r["TerceroNombre"]),
                                    fechaSolicitud = Convert.ToDateTime(r["FechaSolicitud"]).ToString("dd/MM/yyyy"),
                                    fechaInsistir = fIns.ToString("yyyy-MM-dd"),
                                    fechaInsistirFmt = fIns.ToString("dd/MM/yyyy"),
                                    responsable = Convert.ToString(r["Responsable"]),
                                    estado = est,
                                    semaforo = semaforo,
                                    documentoRecibidoId = r["DocumentoRecibidoId"] != DBNull.Value ? Convert.ToInt32(r["DocumentoRecibidoId"]) : 0,
                                    fechaRecepcion = r["FechaRecepcion"] != DBNull.Value ? Convert.ToDateTime(r["FechaRecepcion"]).ToString("dd/MM/yyyy HH:mm") : "",
                                    ultimaInsistencia = r["UltimaInsistencia"] != DBNull.Value ? Convert.ToDateTime(r["UltimaInsistencia"]).ToString("dd/MM/yyyy HH:mm") : "",
                                    observaciones = Convert.ToString(r["Observaciones"])
                                });
                            }
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, items = items }));
                    return;
                }

                if (qAcc == "insistirhoy")
                {
                    var items = new List<object>();
                    using (SqlCommand cmd = new SqlCommand(@"
                        SELECT p.PendienteId, p.AsuntoId, p.DocumentoRequerido, p.TerceroTipo, p.TerceroNombre,
                               p.FechaInsistir, p.Responsable,
                               ISNULL(e.CodigoIdentificador, 'EXP-' + CAST(p.AsuntoId AS VARCHAR(20))) AS Codigo,
                               ISNULL(e.Titulo, '') AS AsuntoTitulo
                        FROM dbo.LegalDocumentosPendientes p
                        LEFT JOIN dbo.LegalExpedientes e ON p.AsuntoId = e.ExpedienteId
                        WHERE p.Estado <> 'Recibido' AND p.FechaInsistir <= DATEADD(day, 2, @Hoy)
                        ORDER BY p.FechaInsistir ASC, p.PendienteId DESC", con))
                    {
                        cmd.Parameters.AddWithValue("@Hoy", hoyEc);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                DateTime fIns = Convert.ToDateTime(r["FechaInsistir"]).Date;
                                items.Add(new
                                {
                                    id = Convert.ToInt32(r["PendienteId"]),
                                    asuntoId = Convert.ToInt32(r["AsuntoId"]),
                                    codigo = Convert.ToString(r["Codigo"]),
                                    asuntoTitulo = Convert.ToString(r["AsuntoTitulo"]),
                                    documento = Convert.ToString(r["DocumentoRequerido"]),
                                    tercero = Convert.ToString(r["TerceroTipo"]) + ": " + Convert.ToString(r["TerceroNombre"]),
                                    fechaInsistir = fIns.ToString("dd/MM/yyyy"),
                                    vencido = fIns <= hoyEc,
                                    responsable = Convert.ToString(r["Responsable"])
                                });
                            }
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, items = items }));
                    return;
                }

                if (context.Request.ContentType != null && context.Request.ContentType.IndexOf("multipart/form-data", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    int pendId = 0; int.TryParse(context.Request.Form["pendienteId"], out pendId);
                    int asuntoId = 0; int.TryParse(context.Request.Form["asuntoId"], out asuntoId);
                    if (pendId <= 0 || asuntoId <= 0) throw new InvalidOperationException("Registro inválido.");

                    HttpPostedFile f = context.Request.Files["archivo"];
                    if (f == null || f.ContentLength <= 0) throw new InvalidOperationException("Adjunta el documento recibido.");
                    if (f.ContentLength > 15 * 1024 * 1024) throw new InvalidOperationException("El archivo supera el límite de 15 MB.");
                    string nomArch = Path.GetFileName(f.FileName);
                    string extArch = Path.GetExtension(nomArch ?? "").ToLowerInvariant();
                    if (extArch == ".exe" || extArch == ".bat" || extArch == ".cmd" || extArch == ".ps1" || extArch == ".vbs" || extArch == ".js" || extArch == ".aspx" || extArch == ".ashx" || extArch == ".ascx" || extArch == ".cs" || extArch == ".dll" || extArch == ".php" || extArch == ".html" || extArch == ".htm" || extArch == ".msi" || extArch == ".scr")
                        throw new InvalidOperationException("Tipo de archivo no permitido por seguridad.");
                    byte[] bytes;
                    using (var ms = new MemoryStream()) { f.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                    int docIdNew;
                    using (SqlCommand cmdDoc = new SqlCommand(
                        "INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, TipoDocumento, Version, SubidoPor, TamanoBytes, ContentType, Contenido) OUTPUT INSERTED.DocumentoId VALUES (@E, @N, 'Papel Recibido de Tercero', 'v1.0', @S, @B, @C, @D)", con))
                    {
                        cmdDoc.Parameters.AddWithValue("@E", asuntoId);
                        cmdDoc.Parameters.AddWithValue("@N", nomArch);
                        cmdDoc.Parameters.AddWithValue("@S", usr);
                        cmdDoc.Parameters.AddWithValue("@B", bytes.LongLength);
                        cmdDoc.Parameters.AddWithValue("@C", f.ContentType ?? "application/octet-stream");
                        cmdDoc.Parameters.AddWithValue("@D", bytes);
                        docIdNew = Convert.ToInt32(cmdDoc.ExecuteScalar());
                    }

                    string docReq = "";
                    using (SqlCommand cmdGet = new SqlCommand("SELECT DocumentoRequerido FROM dbo.LegalDocumentosPendientes WHERE PendienteId = @Id", con))
                    {
                        cmdGet.Parameters.AddWithValue("@Id", pendId);
                        docReq = Convert.ToString(cmdGet.ExecuteScalar() ?? nomArch);
                    }

                    using (SqlCommand cmdUpd = new SqlCommand(
                        "UPDATE dbo.LegalDocumentosPendientes SET Estado = 'Recibido', DocumentoRecibidoId = @DocId, FechaRecepcion = DATEADD(hour, -5, GETUTCDATE()) WHERE PendienteId = @Id AND AsuntoId = @A", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@DocId", docIdNew);
                        cmdUpd.Parameters.AddWithValue("@Id", pendId);
                        cmdUpd.Parameters.AddWithValue("@A", asuntoId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    RegistrarBitacoraYAuditoria(con, context, asuntoId, usr, "RECIBIR_PAPEL_TERCERO", pendId, "Documento recibido de tercero: " + docReq + " (" + nomArch + ")");
                    context.Response.Write(js.Serialize(new { success = true, documentoId = docIdNew }));
                    return;
                }

                string body;
                using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                var data = js.Deserialize<Dictionary<string, object>>(body);
                string accion = Str(data, "accion").ToLowerInvariant();
                int asuntoIdJ = 0; int.TryParse(Str(data, "asuntoId"), out asuntoIdJ);

                if (accion == "crear")
                {
                    if (asuntoIdJ <= 0) throw new InvalidOperationException("Asunto inválido.");
                    string docReq = Str(data, "documentoRequerido");
                    string terTipo = Str(data, "terceroTipo", "Cliente");
                    string terNom = Str(data, "terceroNombre");
                    string resp = Str(data, "responsable", usr);
                    string obs = Str(data, "observaciones");
                    DateTime fSol, fIns;
                    if (!DateTime.TryParse(Str(data, "fechaSolicitud"), out fSol)) fSol = hoyEc;
                    if (!DateTime.TryParse(Str(data, "fechaInsistir"), out fIns)) throw new InvalidOperationException("Ingresa la fecha para insistir.");
                    if (string.IsNullOrWhiteSpace(docReq) || string.IsNullOrWhiteSpace(terNom))
                        throw new InvalidOperationException("Completa el documento requerido y el nombre del tercero.");

                    int newId;
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.LegalDocumentosPendientes (AsuntoId, DocumentoRequerido, TerceroTipo, TerceroNombre, FechaSolicitud, FechaInsistir, Responsable, Estado, Observaciones)
                        OUTPUT INSERTED.PendienteId
                        VALUES (@A, @Doc, @TT, @TN, @FS, @FI, @R, 'Pendiente', @Obs)", con))
                    {
                        cmd.Parameters.AddWithValue("@A", asuntoIdJ);
                        cmd.Parameters.AddWithValue("@Doc", docReq);
                        cmd.Parameters.AddWithValue("@TT", terTipo);
                        cmd.Parameters.AddWithValue("@TN", terNom);
                        cmd.Parameters.AddWithValue("@FS", fSol.Date);
                        cmd.Parameters.AddWithValue("@FI", fIns.Date);
                        cmd.Parameters.AddWithValue("@R", resp);
                        cmd.Parameters.AddWithValue("@Obs", obs);
                        newId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    bool crearRec = data != null && data.ContainsKey("crearRecordatorio") && Convert.ToBoolean(data["crearRecordatorio"]);
                    if (crearRec)
                    {
                        try
                        {
                            using (SqlCommand cmdT = new SqlCommand(@"
                                IF OBJECT_ID('dbo.LegalTareas','U') IS NOT NULL
                                INSERT INTO dbo.LegalTareas (ExpedienteId, Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, SiguienteAccion, UsuarioRegistro)
                                VALUES (@E, @T, @D, @R, 'ALTA', 'PENDIENTE', 0, @F, N'Insistir entrega de documento a tercero', @U)", con))
                            {
                                cmdT.Parameters.AddWithValue("@E", asuntoIdJ);
                                cmdT.Parameters.AddWithValue("@T", "Insistir papel: " + docReq);
                                cmdT.Parameters.AddWithValue("@D", terTipo + ": " + terNom + (string.IsNullOrEmpty(obs) ? "" : (" · " + obs)));
                                cmdT.Parameters.AddWithValue("@R", resp);
                                cmdT.Parameters.AddWithValue("@F", fIns.Date);
                                cmdT.Parameters.AddWithValue("@U", usr);
                                cmdT.ExecuteNonQuery();
                            }
                        }
                        catch { }
                    }

                    RegistrarBitacoraYAuditoria(con, context, asuntoIdJ, usr, "SOLICITAR_PAPEL_TERCERO", newId, "Papel solicitado a " + terTipo + " (" + terNom + "): " + docReq + " · Insistir: " + fIns.ToString("dd/MM/yyyy"));
                    context.Response.Write(js.Serialize(new { success = true, pendienteId = newId }));
                    return;
                }

                if (accion == "insistir")
                {
                    int pendId = 0; int.TryParse(Str(data, "pendienteId"), out pendId);
                    DateTime nuevaFecha;
                    if (pendId <= 0 || asuntoIdJ <= 0) throw new InvalidOperationException("Registro inválido.");
                    if (!DateTime.TryParse(Str(data, "nuevaFechaInsistir"), out nuevaFecha))
                        throw new InvalidOperationException("Ingresa la nueva fecha para volver a insistir.");
                    string nota = Str(data, "nota");

                    string docReq = "";
                    using (SqlCommand cmdGet = new SqlCommand("SELECT DocumentoRequerido + ' (' + TerceroTipo + ': ' + TerceroNombre + ')' FROM dbo.LegalDocumentosPendientes WHERE PendienteId = @Id", con))
                    {
                        cmdGet.Parameters.AddWithValue("@Id", pendId);
                        docReq = Convert.ToString(cmdGet.ExecuteScalar() ?? "Documento");
                    }

                    using (SqlCommand cmdU = new SqlCommand(
                        "UPDATE dbo.LegalDocumentosPendientes SET FechaInsistir = @F, Estado = 'Pendiente', UltimaInsistencia = DATEADD(hour, -5, GETUTCDATE()) WHERE PendienteId = @Id AND AsuntoId = @A", con))
                    {
                        cmdU.Parameters.AddWithValue("@F", nuevaFecha.Date);
                        cmdU.Parameters.AddWithValue("@Id", pendId);
                        cmdU.Parameters.AddWithValue("@A", asuntoIdJ);
                        cmdU.ExecuteNonQuery();
                    }

                    string detBit = "Insistencia registrada para " + docReq + " · Próxima insistencia: " + nuevaFecha.ToString("dd/MM/yyyy") + (string.IsNullOrEmpty(nota) ? "" : (" · " + nota));
                    RegistrarBitacoraYAuditoria(con, context, asuntoIdJ, usr, "INSISTIR_PAPEL_TERCERO", pendId, detBit);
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
