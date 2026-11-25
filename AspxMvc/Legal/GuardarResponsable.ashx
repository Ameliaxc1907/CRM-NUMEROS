<%@ WebHandler Language="C#" Class="GuardarResponsableHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarResponsableHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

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
            if (string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(context.Request.QueryString["accion"], "listar", StringComparison.OrdinalIgnoreCase))
            {
                var lista = new List<string>();
                var detalles = new List<object>();
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT Nombre, ISNULL(Cargo,'') AS Cargo FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string nom = Convert.ToString(r["Nombre"]);
                            string car = Convert.ToString(r["Cargo"]);
                            lista.Add(nom);
                            detalles.Add(new { nombre = nom, cargo = car });
                        }
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, responsables = lista, detalles = detalles }));
                return;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "crear";

            int responsableId = 0;
            if (data != null && data.ContainsKey("responsableId") && data["responsableId"] != null)
                int.TryParse(Convert.ToString(data["responsableId"]), out responsableId);

            string nombre = data != null && data.ContainsKey("nombre") ? Convert.ToString(data["nombre"] ?? "").Trim() : "";
            string cargo = data != null && data.ContainsKey("cargo") ? Convert.ToString(data["cargo"] ?? "").Trim() : "Abogada / Responsable";
            if (string.IsNullOrWhiteSpace(cargo)) cargo = "Abogada / Responsable";
            bool activo = data == null || !data.ContainsKey("activo") || data["activo"] == null || Convert.ToBoolean(data["activo"]);

            if (accion != "eliminar" && accion != "reasignar" && string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre del responsable es obligatorio.");

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "reasignar")
                {
                    int destinoId = 0;
                    if (data != null && data.ContainsKey("destinoId") && data["destinoId"] != null)
                        int.TryParse(Convert.ToString(data["destinoId"]), out destinoId);
                    if (responsableId <= 0 || destinoId <= 0)
                        throw new InvalidOperationException("Selecciona el responsable origen y el responsable destino.");
                    if (responsableId == destinoId)
                        throw new InvalidOperationException("El responsable de destino debe ser distinto al de origen.");

                    string origNom = "", destNom = "";
                    using (var cmdO = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE ResponsableId = @Id", con))
                    {
                        cmdO.Parameters.AddWithValue("@Id", responsableId);
                        object o = cmdO.ExecuteScalar();
                        if (o == null) throw new InvalidOperationException("Responsable origen no encontrado.");
                        origNom = Convert.ToString(o).Trim();
                    }
                    using (var cmdD = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE ResponsableId = @Id AND Activo = 1", con))
                    {
                        cmdD.Parameters.AddWithValue("@Id", destinoId);
                        object d = cmdD.ExecuteScalar();
                        if (d == null) throw new InvalidOperationException("El responsable destino debe estar activo en Configuración Legal.");
                        destNom = Convert.ToString(d).Trim();
                    }

                    string usuarioAct = (context.Session != null && context.Session["userName"] != null)
                        ? Convert.ToString(context.Session["userName"])
                        : ((context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ? context.User.Identity.Name : "Sistema");

                    int cntExp = 0, cntTar = 0, cntSol = 0;
                    using (var tx = con.BeginTransaction())
                    {
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.LegalExpedientes','U') IS NOT NULL
                                UPDATE dbo.LegalExpedientes SET AbogadaResponsable = @Dest
                                WHERE LTRIM(RTRIM(ISNULL(AbogadaResponsable,''))) = @Orig
                                  AND UPPER(ISNULL(Estado,'')) NOT IN ('CERRADO','ARCHIVADO','FINALIZADO');", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Dest", destNom);
                            cmd.Parameters.AddWithValue("@Orig", origNom);
                            cntExp = Math.Max(0, cmd.ExecuteNonQuery());
                        }
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.LegalTareas','U') IS NOT NULL
                                UPDATE dbo.LegalTareas SET Responsable = @Dest
                                WHERE LTRIM(RTRIM(ISNULL(Responsable,''))) = @Orig
                                  AND UPPER(ISNULL(Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA');", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Dest", destNom);
                            cmd.Parameters.AddWithValue("@Orig", origNom);
                            cntTar = Math.Max(0, cmd.ExecuteNonQuery());
                        }
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.LegalSolicitudes','U') IS NOT NULL
                                UPDATE dbo.LegalSolicitudes SET ResponsableAsignado = @Dest
                                WHERE LTRIM(RTRIM(ISNULL(ResponsableAsignado,''))) = @Orig
                                  AND UPPER(ISNULL(Estado,'')) NOT IN ('CERRADA','CANCELADA','CONVERTIDA');", con, tx))
                        {
                            cmd.Parameters.AddWithValue("@Dest", destNom);
                            cmd.Parameters.AddWithValue("@Orig", origNom);
                            cntSol = Math.Max(0, cmd.ExecuteNonQuery());
                        }

                        using (var cmdAud = new SqlCommand(@"
                            IF OBJECT_ID('dbo.LegalAuditoriaReasignaciones','U') IS NULL
                            CREATE TABLE dbo.LegalAuditoriaReasignaciones (
                                AuditoriaId INT IDENTITY(1,1) PRIMARY KEY,
                                OrigenId INT NOT NULL,
                                OrigenNombre NVARCHAR(150) NOT NULL,
                                DestinoId INT NOT NULL,
                                DestinoNombre NVARCHAR(150) NOT NULL,
                                AsuntosTransferidos INT NOT NULL,
                                TareasTransferidas INT NOT NULL,
                                SolicitudesTransferidas INT NOT NULL,
                                UsuarioRegistro NVARCHAR(120) NOT NULL,
                                FechaRegistro DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                            );
                            INSERT INTO dbo.LegalAuditoriaReasignaciones
                            (OrigenId, OrigenNombre, DestinoId, DestinoNombre, AsuntosTransferidos, TareasTransferidas, SolicitudesTransferidas, UsuarioRegistro)
                            VALUES (@OId, @ONom, @DId, @DNom, @Exp, @Tar, @Sol, @Usr);", con, tx))
                        {
                            cmdAud.Parameters.AddWithValue("@OId", responsableId);
                            cmdAud.Parameters.AddWithValue("@ONom", origNom);
                            cmdAud.Parameters.AddWithValue("@DId", destinoId);
                            cmdAud.Parameters.AddWithValue("@DNom", destNom);
                            cmdAud.Parameters.AddWithValue("@Exp", cntExp);
                            cmdAud.Parameters.AddWithValue("@Tar", cntTar);
                            cmdAud.Parameters.AddWithValue("@Sol", cntSol);
                            cmdAud.Parameters.AddWithValue("@Usr", usuarioAct);
                            cmdAud.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }

                    context.Response.Write(js.Serialize(new { success = true, asuntos = cntExp, tareas = cntTar, solicitudes = cntSol, destino = destNom }));
                    return;
                }

                if (accion == "eliminar")
                {
                    if (responsableId <= 0) throw new InvalidOperationException("ResponsableId inválido.");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalResponsables WHERE ResponsableId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", responsableId);
                        if (cmd.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("No se encontró el responsable a eliminar.");
                    }
                    context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId }));
                    return;
                }

                if (accion == "editar")
                {
                    if (responsableId <= 0) throw new InvalidOperationException("ResponsableId inválido.");

                    string nombreAnterior = "";
                    using (SqlCommand cmdOld = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE ResponsableId = @Id", con))
                    {
                        cmdOld.Parameters.AddWithValue("@Id", responsableId);
                        object o = cmdOld.ExecuteScalar();
                        if (o == null) throw new InvalidOperationException("No se encontró el responsable a editar.");
                        nombreAnterior = Convert.ToString(o);
                    }

                    using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalResponsables WHERE UPPER(Nombre) = UPPER(@Nombre) AND ResponsableId <> @Id", con))
                    {
                        cmdDup.Parameters.AddWithValue("@Nombre", nombre);
                        cmdDup.Parameters.AddWithValue("@Id", responsableId);
                        if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Ya existe otro responsable con ese nombre.");
                    }

                    using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalResponsables','FotoBase64') IS NULL ALTER TABLE dbo.LegalResponsables ADD FotoBase64 NVARCHAR(MAX) NULL;", con))
                        cmdCol.ExecuteNonQuery();
                    using (var tx = con.BeginTransaction())
                    {
                        using (SqlCommand cmdUpd = new SqlCommand(
                            "UPDATE dbo.LegalResponsables SET Nombre = @Nombre, Cargo = @Cargo, Activo = @Activo, FotoBase64 = @Foto WHERE ResponsableId = @Id", con, tx))
                        {
                            cmdUpd.Parameters.AddWithValue("@Nombre", nombre);
                            cmdUpd.Parameters.AddWithValue("@Cargo", cargo);
                            cmdUpd.Parameters.AddWithValue("@Activo", activo);
                            string fotoBase64 = data != null && data.ContainsKey("fotoBase64") && data["fotoBase64"] != null ? Convert.ToString(data["fotoBase64"]).Trim() : "";
                            cmdUpd.Parameters.AddWithValue("@Foto", string.IsNullOrEmpty(fotoBase64) ? (object)DBNull.Value : fotoBase64);
                            cmdUpd.Parameters.AddWithValue("@Id", responsableId);
                            cmdUpd.ExecuteNonQuery();
                        }

                        if (!string.Equals(nombreAnterior.Trim(), nombre, StringComparison.Ordinal))
                        {
                            string sqlProp = @"
                                IF OBJECT_ID('dbo.LegalExpedientes','U') IS NOT NULL
                                    UPDATE dbo.LegalExpedientes SET AbogadaResponsable = @Nuevo WHERE LTRIM(RTRIM(ISNULL(AbogadaResponsable,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalSolicitudes','U') IS NOT NULL
                                    UPDATE dbo.LegalSolicitudes SET ResponsableAsignado = @Nuevo WHERE LTRIM(RTRIM(ISNULL(ResponsableAsignado,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalTareas','U') IS NOT NULL
                                    UPDATE dbo.LegalTareas SET Responsable = @Nuevo WHERE LTRIM(RTRIM(ISNULL(Responsable,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalTramitesPublicos','U') IS NOT NULL
                                    UPDATE dbo.LegalTramitesPublicos SET ResponsableInterno = @Nuevo WHERE LTRIM(RTRIM(ISNULL(ResponsableInterno,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalMatrizObligaciones','U') IS NOT NULL
                                BEGIN
                                    UPDATE dbo.LegalMatrizObligaciones SET ProfesionalLocal = @Nuevo WHERE LTRIM(RTRIM(ISNULL(ProfesionalLocal,''))) = @Anterior;
                                    UPDATE dbo.LegalMatrizObligaciones SET ValidadoPor = @Nuevo WHERE LTRIM(RTRIM(ISNULL(ValidadoPor,''))) = @Anterior;
                                END;
                                IF OBJECT_ID('dbo.LegalObligacionAvisos','U') IS NOT NULL
                                    UPDATE dbo.LegalObligacionAvisos SET Destinatario = @Nuevo WHERE LTRIM(RTRIM(ISNULL(Destinatario,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalDocumentosPendientes','U') IS NOT NULL
                                    UPDATE dbo.LegalDocumentosPendientes SET Responsable = @Nuevo WHERE LTRIM(RTRIM(ISNULL(Responsable,''))) = @Anterior;
                                IF OBJECT_ID('dbo.LegalContratos','U') IS NOT NULL
                                BEGIN
                                    UPDATE dbo.LegalContratos SET AbogadaResponsable = @Nuevo WHERE LTRIM(RTRIM(ISNULL(AbogadaResponsable,''))) = @Anterior;
                                    IF COL_LENGTH('dbo.LegalContratos','ResponsableSeguimiento') IS NOT NULL
                                        UPDATE dbo.LegalContratos SET ResponsableSeguimiento = @Nuevo WHERE LTRIM(RTRIM(ISNULL(ResponsableSeguimiento,''))) = @Anterior;
                                END;";
                            using (SqlCommand cmdSync = new SqlCommand(sqlProp, con, tx))
                            {
                                cmdSync.Parameters.AddWithValue("@Nuevo", nombre);
                                cmdSync.Parameters.AddWithValue("@Anterior", nombreAnterior.Trim());
                                cmdSync.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }

                    context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId, nombre = nombre, cargo = cargo, activo = activo }));
                    return;
                }

                // crear
                using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalResponsables WHERE UPPER(Nombre) = UPPER(@Nombre)", con))
                {
                    cmdDup.Parameters.AddWithValue("@Nombre", nombre);
                    if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("Ya existe un responsable con ese nombre.");
                }

                using (SqlCommand cmdIns = new SqlCommand(
                    "INSERT INTO dbo.LegalResponsables (Nombre, Cargo, Activo) VALUES (@Nombre, @Cargo, @Activo); SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Nombre", nombre);
                    cmdIns.Parameters.AddWithValue("@Cargo", cargo);
                    cmdIns.Parameters.AddWithValue("@Activo", activo);
                    responsableId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId, nombre = nombre, cargo = cargo, activo = activo }));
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
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la solicitud." }));
        }
    }

    public bool IsReusable { get { return false; } }
}
