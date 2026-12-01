<%@ WebHandler Language="C#" Class="ThemisIaHandler" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class ThemisIaHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        if (context.Session == null || context.Session["usu"] == null)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada. Recarga la página." }));
            return;
        }

        string usuario = Convert.ToString(context.Session["usu"]);
        string op = (context.Request["op"] ?? "catalogos").Trim().ToLowerInvariant();

        try
        {
            using (var con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (op == "catalogos")
                {
                    context.Response.Write(js.Serialize(ObtenerCatalogos(con)));
                    return;
                }

                if (op == "toggle_privacidad")
                {
                    string tipo = (context.Request["tipo"] ?? "").Trim().ToUpperInvariant();
                    int id = ParseInt(context.Request["id"]);
                    bool hab = (context.Request["habilitada"] ?? "1") == "1" || string.Equals(context.Request["habilitada"], "true", StringComparison.OrdinalIgnoreCase);
                    if (id <= 0) throw new InvalidOperationException("Registro inválido.");

                    string sql = (tipo == "CONTRATO")
                        ? "UPDATE dbo.LegalContratos SET IaHabilitada = @H WHERE ContratoId = @Id"
                        : "UPDATE dbo.LegalExpedientes SET IaHabilitada = @H WHERE ExpedienteId = @Id";
                    using (var cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@H", hab);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, hab ? "IA_HABILITAR" : "IA_BLOQUEAR", tipo, id, "Candado privacidad IA");
                    context.Response.Write(js.Serialize(new { success = true, habilitada = hab }));
                    return;
                }

                if (op == "aprobar")
                {
                    int analisisId = ParseInt(context.Request["analisisId"]);
                    string obs = (context.Request["observacion"] ?? "").Trim();
                    if (analisisId <= 0) throw new InvalidOperationException("Análisis inválido.");

                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_IaAnalisis
                        SET EstadoRevision = 'APROBADO_ABOGADA',
                            AprobadoPor = @U,
                            FechaAprobacion = GETDATE(),
                            ObservacionAbogada = @Obs
                        WHERE AnalisisId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.Parameters.AddWithValue("@Obs", string.IsNullOrEmpty(obs) ? (object)DBNull.Value : obs);
                        cmd.Parameters.AddWithValue("@Id", analisisId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró el análisis.");
                    }
                    RegistrarAuditoria(con, context, usuario, "IA_APROBAR", "Legal_IaAnalisis", analisisId, obs);
                    context.Response.Write(js.Serialize(new { success = true, aprobadoPor = usuario, fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm") }));
                    return;
                }

                if (op == "crear_tarea")
                {
                    int expId = ParseInt(context.Request["expedienteId"]);
                    string titulo = (context.Request["titulo"] ?? "").Trim();
                    string resp = (context.Request["responsable"] ?? "Por asignar").Trim();
                    string fechaTxt = (context.Request["fecha"] ?? "").Trim();
                    string cita = (context.Request["cita"] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("Título obligatorio.");

                    DateTime fLim;
                    object limVal = DateTime.TryParse(fechaTxt, out fLim) ? (object)fLim.Date : DBNull.Value;
                    string codExp = "";
                    if (expId > 0)
                    {
                        using (var cmdC = new SqlCommand("SELECT ISNULL(CodigoIdentificador,'') FROM dbo.LegalExpedientes WHERE ExpedienteId=@E", con))
                        {
                            cmdC.Parameters.AddWithValue("@E", expId);
                            object oc = cmdC.ExecuteScalar();
                            if (oc != null && oc != DBNull.Value) codExp = Convert.ToString(oc);
                        }
                    }

                    int newId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.LegalTareas
                            (ExpedienteId, Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, UsuarioRegistro)
                        VALUES
                            (@Exp, @Tit, @Desc, @Resp, 'NORMAL', 'PENDIENTE', 0, @Lim, @Usr);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdIns.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Tit", titulo);
                        cmdIns.Parameters.AddWithValue("@Desc", string.IsNullOrEmpty(cita) ? "Generada desde Themis IA (revisada)" : "Fuente Themis IA: " + cita);
                        cmdIns.Parameters.AddWithValue("@Resp", resp);
                        cmdIns.Parameters.AddWithValue("@Lim", limVal);
                        cmdIns.Parameters.AddWithValue("@Usr", usuario);
                        newId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }
                    NotionSyncService.SincronizarTareaAsync(newId, codExp, titulo, "PENDIENTE", resp, limVal is DateTime ? (DateTime?)limVal : null);
                    RegistrarAuditoria(con, context, usuario, "IA_CREAR_TAREA", "LegalTareas", newId, titulo);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = newId }));
                    return;
                }

                if (op == "analizar")
                {
                    int expId = ParseInt(context.Request["expedienteId"]);
                    int ctrId = ParseInt(context.Request["contratoId"]);
                    int verId1 = ParseInt(context.Request["versionId1"]);
                    int verId2 = ParseInt(context.Request["versionId2"]);
                    int bibId = ParseInt(context.Request["bibliotecaId"]);
                    string modo = (context.Request["modo"] ?? "REVISAR_CONTRATO").Trim().ToUpperInvariant();
                    string instruccion = (context.Request["instruccion"] ?? "").Trim();
                    string textoManual = (context.Request["textoExtra"] ?? "").Trim();

                    // Validar candados de privacidad
                    if (expId > 0)
                    {
                        using (var cmdP = new SqlCommand("SELECT ISNULL(IaHabilitada,1) FROM dbo.LegalExpedientes WHERE ExpedienteId=@Id", con))
                        {
                            cmdP.Parameters.AddWithValue("@Id", expId);
                            object v = cmdP.ExecuteScalar();
                            if (v != null && v != DBNull.Value && !Convert.ToBoolean(v))
                                throw new InvalidOperationException("El uso de IA está bloqueado por privacidad en este expediente.");
                        }
                    }
                    if (ctrId > 0)
                    {
                        using (var cmdP = new SqlCommand("SELECT ISNULL(IaHabilitada,1) FROM dbo.LegalContratos WHERE ContratoId=@Id", con))
                        {
                            cmdP.Parameters.AddWithValue("@Id", ctrId);
                            object v = cmdP.ExecuteScalar();
                            if (v != null && v != DBNull.Value && !Convert.ToBoolean(v))
                                throw new InvalidOperationException("El uso de IA está bloqueado por privacidad en este contrato.");
                        }
                    }

                    string tituloContexto = "Consulta Themis IA";
                    var sbCtx = new StringBuilder();

                    if (expId > 0)
                        AgregarContextoExpediente(con, expId, sbCtx, ref tituloContexto);

                    if (ctrId > 0)
                        AgregarContextoContrato(con, ctrId, verId1, verId2, sbCtx, ref tituloContexto);

                    if (bibId > 0)
                        AgregarContextoBiblioteca(con, bibId, sbCtx, ref tituloContexto);
                    else if (modo == "BORRADOR_BIBLIOTECA")
                        AgregarTopBiblioteca(con, sbCtx);

                    if (context.Request.Files != null && context.Request.Files.Count > 0)
                    {
                        HttpPostedFile f = context.Request.Files[0];
                        if (f != null && f.ContentLength > 0)
                        {
                            byte[] bytes = new byte[f.ContentLength];
                            f.InputStream.Read(bytes, 0, f.ContentLength);
                            string txtFile = LegalAiService.ExtraerTextoArchivo(bytes, f.FileName);
                            sbCtx.AppendLine("=== ARCHIVO ADJUNTO: " + f.FileName + " ===");
                            sbCtx.AppendLine(string.IsNullOrWhiteSpace(txtFile)
                                ? "(Archivo binario/PDF sin texto extraíble directamente; indica si falta texto legible.)"
                                : txtFile);
                            if (tituloContexto == "Consulta Themis IA") tituloContexto = f.FileName;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(textoManual))
                    {
                        sbCtx.AppendLine("=== TEXTO / CLÁUSULA PROPORCIONADA POR ABOGADA ===");
                        sbCtx.AppendLine(textoManual);
                    }

                    string jsonResp = LegalAiService.ConsultarOpenAiJsonAsync(modo, sbCtx.ToString(), instruccion).GetAwaiter().GetResult();

                    int analisisId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.Legal_IaAnalisis
                            (ExpedienteId, ContratoId, VersionId, ModoAnalisis, TituloContexto, PromptUsuario, RespuestaJson, ModeloUsado, EstadoRevision, UsuarioSolicita)
                        VALUES
                            (@Exp, @Ctr, @Ver, @Modo, @Tit, @Prompt, @Resp, @Mod, 'PENDIENTE_REVISION', @Usr);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdIns.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Ctr", ctrId > 0 ? (object)ctrId : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Ver", verId1 > 0 ? (object)verId1 : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Modo", modo);
                        cmdIns.Parameters.AddWithValue("@Tit", tituloContexto);
                        cmdIns.Parameters.AddWithValue("@Prompt", string.IsNullOrEmpty(instruccion) ? (object)DBNull.Value : instruccion);
                        cmdIns.Parameters.AddWithValue("@Resp", jsonResp);
                        cmdIns.Parameters.AddWithValue("@Mod", LegalAiService.ObtenerModeloConfigurado());
                        cmdIns.Parameters.AddWithValue("@Usr", usuario);
                        analisisId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }

                    RegistrarAuditoria(con, context, usuario, "IA_ANALISIS_" + modo, "Legal_IaAnalisis", analisisId, tituloContexto);

                    object parsed = null;
                    try { parsed = js.DeserializeObject(jsonResp); } catch { }
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        analisisId = analisisId,
                        tituloContexto = tituloContexto,
                        modelo = LegalAiService.ObtenerModeloConfigurado(),
                        estadoRevision = "PENDIENTE_REVISION",
                        resultado = parsed ?? jsonResp
                    }));
                    return;
                }

                throw new InvalidOperationException("Operación no soportada.");
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Error en Themis IA: " + ex.Message }));
        }
    }

    private static object ObtenerCatalogos(SqlConnection con)
    {
        var expedientes = new List<object>();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 150 e.ExpedienteId, ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(e.Materia,''),
                   ISNULL(p.Nombre,'Ecuador'), ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''), ISNULL(e.IaHabilitada,1)
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId
            ORDER BY e.ExpedienteId DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                expedientes.Add(new
                {
                    id = r.GetInt32(0),
                    codigo = r.GetString(1),
                    titulo = r.GetString(2),
                    materia = r.GetString(3),
                    pais = r.GetString(4),
                    estado = r.GetString(5),
                    responsable = r.GetString(6),
                    iaHabilitada = r.GetBoolean(7)
                });
            }
        }

        var versionesPorCtr = new Dictionary<int, List<object>>();
        using (var cmdV = new SqlCommand(@"
            SELECT VersionId, ContratoId, ISNULL(NumeroVersion,''), ISNULL(NombreArchivo,''), FechaSubida
            FROM dbo.LegalContratoVersiones ORDER BY VersionId DESC", con))
        using (var rv = cmdV.ExecuteReader())
        {
            while (rv.Read())
            {
                int cId = rv.GetInt32(1);
                if (!versionesPorCtr.ContainsKey(cId)) versionesPorCtr[cId] = new List<object>();
                versionesPorCtr[cId].Add(new
                {
                    versionId = rv.GetInt32(0),
                    numero = rv.GetString(2),
                    archivo = rv.GetString(3),
                    fecha = rv.IsDBNull(4) ? "" : rv.GetDateTime(4).ToString("dd/MM/yyyy")
                });
            }
        }

        var contratos = new List<object>();
        using (var cmdC = new SqlCommand(@"
            SELECT TOP 150 ContratoId, ISNULL(Codigo,''), ISNULL(Titulo,''), ISNULL(EtapaActual,''), ISNULL(IaHabilitada,1)
            FROM dbo.LegalContratos ORDER BY ContratoId DESC", con))
        using (var rc = cmdC.ExecuteReader())
        {
            while (rc.Read())
            {
                int cId = rc.GetInt32(0);
                contratos.Add(new
                {
                    id = cId,
                    codigo = rc.GetString(1),
                    titulo = rc.GetString(2),
                    etapa = rc.GetString(3),
                    iaHabilitada = rc.GetBoolean(4),
                    versiones = versionesPorCtr.ContainsKey(cId) ? versionesPorCtr[cId] : new List<object>()
                });
            }
        }

        var biblioteca = new List<object>();
        using (var cmdB = new SqlCommand(@"
            SELECT TOP 100 DocumentoId, ISNULL(Pais,''), ISNULL(Categoria,''), ISNULL(Titulo,''), ISNULL(FuenteDetalle,'')
            FROM dbo.LegalBibliotecaDocumentos ORDER BY DocumentoId DESC", con))
        using (var rb = cmdB.ExecuteReader())
        {
            while (rb.Read())
            {
                biblioteca.Add(new
                {
                    id = rb.GetInt32(0),
                    pais = rb.GetString(1),
                    categoria = rb.GetString(2),
                    titulo = rb.GetString(3),
                    fuente = rb.GetString(4)
                });
            }
        }

        var historial = new List<object>();
        using (var cmdH = new SqlCommand(@"
            SELECT TOP 25 AnalisisId, ISNULL(ExpedienteId,0), ISNULL(ContratoId,0), ModoAnalisis, ISNULL(TituloContexto,''),
                   ISNULL(PromptUsuario,''), RespuestaJson, ISNULL(ModeloUsado,''), EstadoRevision, ISNULL(AprobadoPor,''),
                   FechaAprobacion, FechaCreacion
            FROM dbo.Legal_IaAnalisis ORDER BY AnalisisId DESC", con))
        using (var rh = cmdH.ExecuteReader())
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            while (rh.Read())
            {
                object parsed = null;
                try { parsed = js.DeserializeObject(rh.GetString(6)); } catch { }
                historial.Add(new
                {
                    analisisId = rh.GetInt32(0),
                    expedienteId = rh.GetInt32(1),
                    contratoId = rh.GetInt32(2),
                    modo = rh.GetString(3),
                    tituloContexto = rh.GetString(4),
                    prompt = rh.GetString(5),
                    resultado = parsed ?? rh.GetString(6),
                    modelo = rh.GetString(7),
                    estadoRevision = rh.GetString(8),
                    aprobadoPor = rh.GetString(9),
                    fechaAprobacion = rh.IsDBNull(10) ? "" : rh.GetDateTime(10).ToString("dd/MM/yyyy HH:mm"),
                    fechaCreacion = rh.GetDateTime(11).ToString("dd/MM/yyyy HH:mm")
                });
            }
        }

        return new
        {
            success = true,
            apiKeyConfigurada = LegalAiService.TieneApiKeyConfigurada(),
            modelo = LegalAiService.ObtenerModeloConfigurado(),
            expedientes = expedientes,
            contratos = contratos,
            biblioteca = biblioteca,
            historial = historial
        };
    }

    private static void AgregarContextoExpediente(SqlConnection con, int expId, StringBuilder sb, ref string tituloCtx)
    {
        using (var cmd = new SqlCommand(@"
            SELECT e.CodigoIdentificador, e.Titulo, ISNULL(e.Materia,''), ISNULL(p.Nombre,'Ecuador'),
                   ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''), ISNULL(e.EntidadJudicatura,''),
                   ISNULL(e.NumeroProceso,''), e.FechaCierre
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId
            WHERE e.ExpedienteId = @Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    tituloCtx = r.GetString(0) + " · " + r.GetString(1);
                    sb.AppendLine("=== EXPEDIENTE ===");
                    sb.AppendLine("Código: " + r.GetString(0));
                    sb.AppendLine("Título: " + r.GetString(1));
                    sb.AppendLine("Materia: " + r.GetString(2) + " | País: " + r.GetString(3) + " | Estado: " + r.GetString(4));
                    sb.AppendLine("Responsable: " + r.GetString(5) + " | Entidad: " + r.GetString(6) + " | Proceso: " + r.GetString(7));
                    if (!r.IsDBNull(8)) sb.AppendLine("Fecha cierre/vencimiento: " + r.GetDateTime(8).ToString("yyyy-MM-dd"));
                }
            }
        }

        using (var cmdB = new SqlCommand("SELECT TOP 10 FechaRegistro, ISNULL(Detalle,'') FROM dbo.LegalBitacora WHERE ExpedienteId=@Id ORDER BY BitacoraId DESC", con))
        {
            cmdB.Parameters.AddWithValue("@Id", expId);
            using (var rb = cmdB.ExecuteReader())
            {
                sb.AppendLine("--- Bitácora reciente ---");
                while (rb.Read())
                    sb.AppendLine((rb.IsDBNull(0) ? "" : rb.GetDateTime(0).ToString("yyyy-MM-dd")) + ": " + rb.GetString(1));
            }
        }

        using (var cmdD = new SqlCommand("SELECT TOP 5 NombreArchivo, ContentType, Contenido FROM dbo.LegalDocumentos WHERE ExpedienteId=@Id ORDER BY DocumentoId DESC", con))
        {
            cmdD.Parameters.AddWithValue("@Id", expId);
            using (var rd = cmdD.ExecuteReader())
            {
                while (rd.Read())
                {
                    string nom = rd.IsDBNull(0) ? "Documento" : rd.GetString(0);
                    byte[] bytes = rd.IsDBNull(2) ? null : (byte[])rd[2];
                    string txt = LegalAiService.ExtraerTextoArchivo(bytes, nom);
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        sb.AppendLine("--- Documento del expediente: " + nom + " ---");
                        sb.AppendLine(txt);
                    }
                }
            }
        }
    }

    private static void AgregarContextoContrato(SqlConnection con, int ctrId, int verId1, int verId2, StringBuilder sb, ref string tituloCtx)
    {
        using (var cmd = new SqlCommand("SELECT Codigo, Titulo, ISNULL(EtapaActual,'') FROM dbo.LegalContratos WHERE ContratoId=@Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", ctrId);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    tituloCtx = r.GetString(0) + " · " + r.GetString(1);
                    sb.AppendLine("=== CONTRATO ===");
                    sb.AppendLine("Código: " + r.GetString(0) + " | Título: " + r.GetString(1) + " | Etapa: " + r.GetString(2));
                }
            }
        }

        if (verId1 <= 0)
        {
            using (var cmdTop = new SqlCommand("SELECT TOP 1 VersionId FROM dbo.LegalContratoVersiones WHERE ContratoId=@C ORDER BY VersionId DESC", con))
            {
                cmdTop.Parameters.AddWithValue("@C", ctrId);
                object o = cmdTop.ExecuteScalar();
                if (o != null && o != DBNull.Value) verId1 = Convert.ToInt32(o);
            }
        }

        if (verId1 > 0) AgregarTextoVersion(con, verId1, "VERSIÓN PRINCIPAL / ACTUAL", sb);
        if (verId2 > 0 && verId2 != verId1) AgregarTextoVersion(con, verId2, "VERSIÓN ANTERIOR / COMPARADA", sb);
    }

    private static void AgregarTextoVersion(SqlConnection con, int verId, string etiqueta, StringBuilder sb)
    {
        using (var cmd = new SqlCommand("SELECT NumeroVersion, NombreArchivo, ISNULL(TextoComparar,''), Contenido FROM dbo.LegalContratoVersiones WHERE VersionId=@V", con))
        {
            cmd.Parameters.AddWithValue("@V", verId);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    string num = r.IsDBNull(0) ? "" : r.GetString(0);
                    string nom = r.IsDBNull(1) ? "" : r.GetString(1);
                    string txt = r.GetString(2);
                    if (string.IsNullOrWhiteSpace(txt) && !r.IsDBNull(3))
                        txt = LegalAiService.ExtraerTextoArchivo((byte[])r[3], nom);

                    sb.AppendLine("=== " + etiqueta + " (" + num + " · " + nom + ") ===");
                    sb.AppendLine(string.IsNullOrWhiteSpace(txt) ? "(Sin texto extraíble en esta versión)" : txt);
                }
            }
        }
    }

    private static void AgregarContextoBiblioteca(SqlConnection con, int bibId, StringBuilder sb, ref string tituloCtx)
    {
        using (var cmd = new SqlCommand(@"
            SELECT Titulo, ISNULL(Pais,''), ISNULL(Categoria,''), ISNULL(Resumen,''), ISNULL(FuenteDetalle,''), RegistroOficialFecha
            FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId=@Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", bibId);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    if (tituloCtx == "Consulta Themis IA") tituloCtx = r.GetString(0);
                    sb.AppendLine("=== MODELO / NORMA DE BIBLIOTECA JURÍDICA ===");
                    sb.AppendLine("Título: " + r.GetString(0) + " | País: " + r.GetString(1) + " | Categoría: " + r.GetString(2));
                    sb.AppendLine("Fuente: " + r.GetString(4) + (r.IsDBNull(5) ? "" : " | Fecha corte: " + r.GetDateTime(5).ToString("yyyy-MM-dd")));
                    sb.AppendLine("Contenido/Resumen: " + r.GetString(3));
                }
            }
        }
    }

    private static void AgregarTopBiblioteca(SqlConnection con, StringBuilder sb)
    {
        using (var cmd = new SqlCommand("SELECT TOP 8 Titulo, ISNULL(Pais,''), ISNULL(Categoria,''), ISNULL(Resumen,''), ISNULL(FuenteDetalle,'') FROM dbo.LegalBibliotecaDocumentos ORDER BY DocumentoId DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            sb.AppendLine("=== BIBLIOTECA JURÍDICA DISPONIBLE ===");
            while (r.Read())
                sb.AppendLine("- [" + r.GetString(1) + " · " + r.GetString(2) + "] " + r.GetString(0) + " (Fuente: " + r.GetString(4) + "): " + r.GetString(3));
        }
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, string entidad, int regId, string detalle)
    {
        try
        {
            string ip = ctx != null && ctx.Request != null ? (ctx.Request.UserHostAddress ?? "") : "";
            using (var cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) " +
                "VALUES (@U, 'LEGAL', @A, @E, @R, @D, @IP, DATEADD(hour,-5,GETUTCDATE()))", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@E", entidad);
                cmd.Parameters.AddWithValue("@R", regId);
                cmd.Parameters.AddWithValue("@D", string.IsNullOrEmpty(detalle) ? (object)DBNull.Value : (detalle.Length > 300 ? detalle.Substring(0, 300) : detalle));
                cmd.Parameters.AddWithValue("@IP", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static int ParseInt(string s)
    {
        int n;
        return int.TryParse((s ?? "").Trim(), out n) ? n : 0;
    }

    public bool IsReusable { get { return false; } }
}
