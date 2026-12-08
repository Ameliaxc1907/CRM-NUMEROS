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

public class ThemisIaHandler : IHttpHandler, IReadOnlySessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        object sesUsu = (context.Session != null)
            ? (context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"])
            : null;
        if (sesUsu == null)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada. Recarga la página." }));
            return;
        }

        string usuario = Convert.ToString(sesUsu).Trim();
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

                if (op == "estado_pendiente")
                {
                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    int ultimoId = ParseInt(context.Request["ultimoId"]);
                    using (var cmdP = new SqlCommand(@"
                        SELECT TOP 1 AnalisisId, ISNULL(TituloContexto,''), RespuestaJson, ISNULL(ChatId,'')
                        FROM dbo.Legal_IaAnalisis
                        WHERE AnalisisId > @UltimoId AND (@ChatId = '' OR ChatId = @ChatId)
                        ORDER BY AnalisisId DESC", con))
                    {
                        cmdP.Parameters.AddWithValue("@UltimoId", ultimoId);
                        cmdP.Parameters.AddWithValue("@ChatId", chatId);
                        using (var rp = cmdP.ExecuteReader())
                        {
                            if (rp.Read())
                            {
                                string preview = "";
                                try
                                {
                                    var obj = js.DeserializeObject(rp.GetString(2)) as Dictionary<string, object>;
                                    if (obj != null && obj.ContainsKey("resumenEjecutivo"))
                                        preview = Convert.ToString(obj["resumenEjecutivo"] ?? "").Trim();
                                }
                                catch { }
                                if (preview.Length > 110) preview = preview.Substring(0, 110) + "…";
                                context.Response.Write(js.Serialize(new
                                {
                                    success = true,
                                    listo = true,
                                    analisisId = rp.GetInt32(0),
                                    titulo = rp.GetString(1),
                                    resumenPreview = preview,
                                    chatId = rp.GetString(3)
                                }));
                                return;
                            }
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, listo = false }));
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

                    DateTime ahoraEc = DateTime.UtcNow.AddHours(-5);
                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_IaAnalisis
                        SET EstadoRevision = 'APROBADO_ABOGADA',
                            AprobadoPor = @U,
                            FechaAprobacion = @Fec,
                            ObservacionAbogada = @Obs
                        WHERE AnalisisId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.Parameters.AddWithValue("@Fec", ahoraEc);
                        cmd.Parameters.AddWithValue("@Obs", string.IsNullOrEmpty(obs) ? (object)DBNull.Value : obs);
                        cmd.Parameters.AddWithValue("@Id", analisisId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró el análisis.");
                    }
                    RegistrarAuditoria(con, context, usuario, "IA_APROBAR", "Legal_IaAnalisis", analisisId, obs);
                    context.Response.Write(js.Serialize(new { success = true, aprobadoPor = usuario, fecha = ahoraEc.ToString("dd/MM/yyyy HH:mm") }));
                    return;
                }

                if (op == "renombrar_chat")
                {
                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    string nuevoTitulo = (context.Request["titulo"] ?? "").Trim();
                    if (string.IsNullOrEmpty(chatId) || string.IsNullOrEmpty(nuevoTitulo))
                        throw new InvalidOperationException("Chat o título inválido.");
                    if (nuevoTitulo.Length > 240) nuevoTitulo = nuevoTitulo.Substring(0, 240);

                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_IaAnalisis
                        SET TituloContexto = @Tit
                        WHERE ChatId = @Cid OR ('msg_' + CAST(AnalisisId AS NVARCHAR(20))) = @Cid", con))
                    {
                        cmd.Parameters.AddWithValue("@Tit", nuevoTitulo);
                        cmd.Parameters.AddWithValue("@Cid", chatId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "IA_RENOMBRAR_CHAT", "Legal_IaAnalisis", 0, chatId + " -> " + nuevoTitulo);
                    context.Response.Write(js.Serialize(new { success = true, titulo = nuevoTitulo }));
                    return;
                }

                if (op == "eliminar_chat")
                {
                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    if (string.IsNullOrEmpty(chatId)) throw new InvalidOperationException("Chat inválido.");

                    using (var cmd = new SqlCommand(@"
                        DELETE FROM dbo.Legal_IaAnalisis
                        WHERE ChatId = @Cid OR ('msg_' + CAST(AnalisisId AS NVARCHAR(20))) = @Cid", con))
                    {
                        cmd.Parameters.AddWithValue("@Cid", chatId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "IA_ELIMINAR_CHAT", "Legal_IaAnalisis", 0, chatId);
                    context.Response.Write(js.Serialize(new { success = true }));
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

                if (op == "crear_evento")
                {
                    int expId = ParseInt(context.Request["expedienteId"]);
                    string titulo = (context.Request["titulo"] ?? "").Trim();
                    string fechaTxt = (context.Request["fecha"] ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("Título obligatorio.");

                    DateTime fEv;
                    if (!DateTime.TryParse(fechaTxt, out fEv)) fEv = DateTime.UtcNow.AddHours(-5).Date.AddDays(1);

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

                    int defTit = 1, defSup = 2;
                    using (var cmdDef = new SqlCommand("SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con))
                    using (var rd = cmdDef.ExecuteReader())
                    {
                        if (rd.Read()) { defTit = rd.GetInt32(0); defSup = rd.GetInt32(1); }
                    }

                    int evId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.Legal_CalendarioEventos
                            (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento,
                             HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada,
                             IdResponsableTitular, IdResponsableSuplente, Modalidad, EstadoEvento)
                        VALUES
                            (@CodExp, @Tit, 'VENCIMIENTO', 'EC', 'America/Guayaquil', @Fec,
                             9, 10, '09:00', '10:00', 0, @TitId, @SupId, 'PRESENCIAL', 'PENDIENTE');
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdIns.Parameters.AddWithValue("@CodExp", string.IsNullOrEmpty(codExp) ? (object)DBNull.Value : codExp);
                        cmdIns.Parameters.AddWithValue("@Tit", titulo);
                        cmdIns.Parameters.AddWithValue("@Fec", fEv.Date);
                        cmdIns.Parameters.AddWithValue("@TitId", defTit);
                        cmdIns.Parameters.AddWithValue("@SupId", defSup);
                        evId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }
                    NotionSyncService.SincronizarEventoAsync(evId, "VENCIMIENTO", codExp, titulo, "PENDIENTE", "", fEv.Date, "09:00", "");
                    RegistrarAuditoria(con, context, usuario, "IA_CREAR_EVENTO", "Legal_CalendarioEventos", evId, titulo);
                    context.Response.Write(js.Serialize(new { success = true, eventoId = evId, fecha = fEv.ToString("dd/MM/yyyy") }));
                    return;
                }

                if (op == "aplicar_accion")
                {
                    string tipo = (context.Request["tipo"] ?? "").Trim().ToUpperInvariant();
                    string codigo = (context.Request["codigo"] ?? "").Trim();
                    string titulo = (context.Request["titulo"] ?? "").Trim();
                    string estado = (context.Request["estado"] ?? "").Trim();
                    string responsable = (context.Request["responsable"] ?? "").Trim();
                    string fechaTxt = (context.Request["fecha"] ?? "").Trim();
                    DateTime fParsed = DateTime.MinValue;
                    bool hasFecha = false;
                    if (!string.IsNullOrWhiteSpace(fechaTxt))
                    {
                        if (!DateTime.TryParse(fechaTxt, out fParsed) || fParsed.Year < 2020 || fParsed.Year > 2050)
                            throw new InvalidOperationException("La fecha '" + fechaTxt + "' no es válida. Usa una fecha real en formato AAAA-MM-DD (año entre 2020 y 2050).");
                        if ((tipo == "CREAR_TAREA" || tipo == "CREAR_EVENTO") && fParsed.Date < DateTime.UtcNow.AddHours(-5).Date)
                            throw new InvalidOperationException("La fecha '" + fParsed.ToString("dd/MM/yyyy") + "' ya pasó. Indica una fecha igual o posterior a hoy.");
                        hasFecha = true;
                    }

                    if (tipo == "ACTUALIZAR_ASUNTO")
                    {
                        if (string.IsNullOrEmpty(codigo)) throw new InvalidOperationException("Código de expediente obligatorio.");
                        int expId = 0;
                        string curTit = "", curEst = "", curResp = "";
                        DateTime? curFec = null;
                        using (var cmdGet = new SqlCommand(@"
                            SELECT TOP 1 ExpedienteId, Titulo, ISNULL(Estado,'ACTIVO'), ISNULL(AbogadaResponsable,''), FechaCierre, ISNULL(IaHabilitada,1)
                            FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador)=@C", con))
                        {
                            cmdGet.Parameters.AddWithValue("@C", codigo.ToUpperInvariant());
                            using (var r = cmdGet.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró el expediente " + codigo);
                                if (!r.GetBoolean(5)) throw new InvalidOperationException("El expediente está protegido contra cambios de IA.");
                                expId = r.GetInt32(0);
                                curTit = r.GetString(1);
                                curEst = r.GetString(2);
                                curResp = r.GetString(3);
                                curFec = r.IsDBNull(4) ? (DateTime?)null : r.GetDateTime(4);
                            }
                        }

                        string newTit = string.IsNullOrWhiteSpace(titulo) ? curTit : titulo;
                        string newEst = string.IsNullOrWhiteSpace(estado) ? curEst : estado.ToUpperInvariant();
                        string newResp = string.IsNullOrWhiteSpace(responsable) ? curResp : responsable;
                        DateTime? newFec = hasFecha ? fParsed.Date : curFec;

                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.LegalExpedientes
                            SET Titulo=@T, Estado=@E, AbogadaResponsable=@R, FechaCierre=@F
                            WHERE ExpedienteId=@Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@T", newTit);
                            cmdUpd.Parameters.AddWithValue("@E", newEst);
                            cmdUpd.Parameters.AddWithValue("@R", newResp);
                            cmdUpd.Parameters.AddWithValue("@F", newFec.HasValue ? (object)newFec.Value : DBNull.Value);
                            cmdUpd.Parameters.AddWithValue("@Id", expId);
                            cmdUpd.ExecuteNonQuery();
                        }
                        NotionSyncService.SincronizarAsuntoAsync(expId, codigo.ToUpperInvariant(), newTit, newEst, newResp, newFec);
                        RegistrarAuditoria(con, context, usuario, "IA_ACTUALIZAR_ASUNTO", "LegalExpedientes", expId, codigo);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Expediente " + codigo + " actualizado." }));
                        return;
                    }

                    if (tipo == "ACTUALIZAR_TAREA")
                    {
                        int tId = 0;
                        var mT = System.Text.RegularExpressions.Regex.Match(codigo, @"\d+");
                        if (mT.Success) int.TryParse(mT.Value, out tId);
                        if (tId <= 0) throw new InvalidOperationException("Identificador de tarea inválido.");

                        string curTit = "", curEst = "", curResp = "", codExp = "";
                        DateTime? curLim = null;
                        using (var cmdGet = new SqlCommand(@"
                            SELECT t.Titulo, ISNULL(t.Estado,'PENDIENTE'), ISNULL(t.Responsable,''), t.FechaLimite, ISNULL(e.CodigoIdentificador,'')
                            FROM dbo.LegalTareas t LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId=t.ExpedienteId
                            WHERE t.TareaId=@Id", con))
                        {
                            cmdGet.Parameters.AddWithValue("@Id", tId);
                            using (var r = cmdGet.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró la tarea #" + tId);
                                curTit = r.GetString(0);
                                curEst = r.GetString(1);
                                curResp = r.GetString(2);
                                curLim = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
                                codExp = r.GetString(4);
                            }
                        }

                        string newTit = string.IsNullOrWhiteSpace(titulo) ? curTit : titulo;
                        string newEst = string.IsNullOrWhiteSpace(estado) ? curEst : estado.ToUpperInvariant().Replace(" ", "_");
                        string newResp = string.IsNullOrWhiteSpace(responsable) ? curResp : responsable;
                        DateTime? newLim = hasFecha ? fParsed.Date : curLim;

                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.LegalTareas
                            SET Titulo=@T, Estado=@E, Responsable=@R, FechaLimite=@F,
                                PorcentajeAvance = CASE WHEN @E='COMPLETADA' THEN 100 ELSE PorcentajeAvance END
                            WHERE TareaId=@Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@T", newTit);
                            cmdUpd.Parameters.AddWithValue("@E", newEst);
                            cmdUpd.Parameters.AddWithValue("@R", newResp);
                            cmdUpd.Parameters.AddWithValue("@F", newLim.HasValue ? (object)newLim.Value : DBNull.Value);
                            cmdUpd.Parameters.AddWithValue("@Id", tId);
                            cmdUpd.ExecuteNonQuery();
                        }
                        NotionSyncService.SincronizarTareaAsync(tId, codExp, newTit, newEst, newResp, newLim);
                        RegistrarAuditoria(con, context, usuario, "IA_ACTUALIZAR_TAREA", "LegalTareas", tId, newTit);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Tarea #" + tId + " actualizada." }));
                        return;
                    }

                    if (tipo == "ACTUALIZAR_EVENTO")
                    {
                        int evId = 0;
                        var mE = System.Text.RegularExpressions.Regex.Match(codigo, @"\d+");
                        if (mE.Success) int.TryParse(mE.Value, out evId);
                        if (evId <= 0) throw new InvalidOperationException("Identificador de evento inválido.");

                        string curTit = "", curEst = "", curTipo = "REUNION", curCod = "", curHora = "", curEnl = "";
                        DateTime curFec = DateTime.Today;
                        using (var cmdGet = new SqlCommand(@"
                            SELECT Titulo, ISNULL(EstadoEvento,'PENDIENTE'), ISNULL(TipoActuacion,'REUNION'), ISNULL(CodigoExpediente,''), FechaEvento, ISNULL(HoraInicioTexto,''), ISNULL(EnlaceODireccion,'')
                            FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id", con))
                        {
                            cmdGet.Parameters.AddWithValue("@Id", evId);
                            using (var r = cmdGet.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró el evento #" + evId);
                                curTit = r.GetString(0);
                                curEst = r.GetString(1);
                                curTipo = r.GetString(2);
                                curCod = r.GetString(3);
                                curFec = r.GetDateTime(4);
                                curHora = r.GetString(5);
                                curEnl = r.GetString(6);
                            }
                        }

                        string newTit = string.IsNullOrWhiteSpace(titulo) ? curTit : titulo;
                        string newEst = string.IsNullOrWhiteSpace(estado) ? curEst : estado.ToUpperInvariant();
                        DateTime newFec = hasFecha ? fParsed.Date : curFec;

                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Legal_CalendarioEventos
                            SET Titulo=@T, EstadoEvento=@E, FechaEvento=@F
                            WHERE IdEvento=@Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@T", newTit);
                            cmdUpd.Parameters.AddWithValue("@E", newEst);
                            cmdUpd.Parameters.AddWithValue("@F", newFec);
                            cmdUpd.Parameters.AddWithValue("@Id", evId);
                            cmdUpd.ExecuteNonQuery();
                        }
                        NotionSyncService.SincronizarEventoAsync(evId, curTipo, curCod, newTit, newEst, "", newFec, curHora, curEnl);
                        RegistrarAuditoria(con, context, usuario, "IA_ACTUALIZAR_EVENTO", "Legal_CalendarioEventos", evId, newTit);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Evento #" + evId + " actualizado." }));
                        return;
                    }

                    if (tipo == "ACTUALIZAR_CONTRATO")
                    {
                        if (string.IsNullOrEmpty(codigo)) throw new InvalidOperationException("Código de contrato obligatorio.");
                        int ctrId = 0;
                        string curTit = "", curResp = "";
                        DateTime? curVenc = null;
                        using (var cmdGet = new SqlCommand(@"
                            SELECT TOP 1 ContratoId, Titulo, ISNULL(ResponsableSeguimiento,''), FechaVencimiento, ISNULL(IaHabilitada,1)
                            FROM dbo.LegalContratos WHERE UPPER(CodigoContrato)=@C", con))
                        {
                            cmdGet.Parameters.AddWithValue("@C", codigo.ToUpperInvariant());
                            using (var r = cmdGet.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró el contrato " + codigo);
                                if (!r.GetBoolean(4)) throw new InvalidOperationException("El contrato está protegido contra cambios de IA.");
                                ctrId = r.GetInt32(0);
                                curTit = r.GetString(1);
                                curResp = r.GetString(2);
                                curVenc = r.IsDBNull(3) ? (DateTime?)null : r.GetDateTime(3);
                            }
                        }

                        string newTit = string.IsNullOrWhiteSpace(titulo) ? curTit : titulo;
                        string newResp = string.IsNullOrWhiteSpace(responsable) ? curResp : responsable;
                        DateTime? newVenc = hasFecha ? fParsed.Date : curVenc;

                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.LegalContratos
                            SET Titulo=@T, ResponsableSeguimiento=@R, FechaVencimiento=@F
                            WHERE ContratoId=@Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@T", newTit);
                            cmdUpd.Parameters.AddWithValue("@R", newResp);
                            cmdUpd.Parameters.AddWithValue("@F", newVenc.HasValue ? (object)newVenc.Value : DBNull.Value);
                            cmdUpd.Parameters.AddWithValue("@Id", ctrId);
                            cmdUpd.ExecuteNonQuery();
                        }
                        RegistrarAuditoria(con, context, usuario, "IA_ACTUALIZAR_CONTRATO", "LegalContratos", ctrId, codigo);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Contrato " + codigo + " actualizado." }));
                        return;
                    }

                    if (tipo == "CREAR_TAREA")
                    {
                        if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("Título obligatorio.");
                        int expId = 0;
                        string codExp = "";
                        if (!string.IsNullOrEmpty(codigo))
                        {
                            using (var cmdE = new SqlCommand("SELECT TOP 1 ExpedienteId, CodigoIdentificador FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador)=@C", con))
                            {
                                cmdE.Parameters.AddWithValue("@C", codigo.ToUpperInvariant());
                                using (var re = cmdE.ExecuteReader()) { if (re.Read()) { expId = re.GetInt32(0); codExp = re.GetString(1); } }
                            }
                        }
                        string respFinal = string.IsNullOrWhiteSpace(responsable) ? "Por asignar" : responsable;
                        int newId;
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.LegalTareas (ExpedienteId, Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, UsuarioRegistro)
                            VALUES (@Exp, @Tit, 'Creada desde Themis IA', @Resp, 'NORMAL', 'PENDIENTE', 0, @Lim, @Usr);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                        {
                            cmdIns.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@Tit", titulo);
                            cmdIns.Parameters.AddWithValue("@Resp", respFinal);
                            cmdIns.Parameters.AddWithValue("@Lim", hasFecha ? (object)fParsed.Date : DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@Usr", usuario);
                            newId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }
                        NotionSyncService.SincronizarTareaAsync(newId, codExp, titulo, "PENDIENTE", respFinal, hasFecha ? (DateTime?)fParsed.Date : null);
                        RegistrarAuditoria(con, context, usuario, "IA_CREAR_TAREA", "LegalTareas", newId, titulo);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Tarea #" + newId + " creada." }));
                        return;
                    }

                    if (tipo == "CREAR_EVENTO")
                    {
                        if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("Título obligatorio.");
                        DateTime fEv = hasFecha ? fParsed.Date : DateTime.UtcNow.AddHours(-5).Date.AddDays(1);
                        int hIni = (hasFecha && (fParsed.Hour > 0 || fParsed.Minute > 0)) ? fParsed.Hour : 9;
                        int hFin = Math.Min(23, hIni + 1);
                        string hIniTxt = (hasFecha && (fParsed.Hour > 0 || fParsed.Minute > 0)) ? fParsed.ToString("HH:mm") : "09:00";
                        string hFinTxt = hFin.ToString("00") + ":" + ((hasFecha && (fParsed.Hour > 0 || fParsed.Minute > 0)) ? fParsed.ToString("mm") : "00");
                        int defTit = 1, defSup = 2;
                        using (var cmdDef = new SqlCommand("SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con))
                        using (var rd = cmdDef.ExecuteReader()) { if (rd.Read()) { defTit = rd.GetInt32(0); defSup = rd.GetInt32(1); } }
                        int evId;
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Legal_CalendarioEventos (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente, Modalidad, EstadoEvento)
                            VALUES (@Cod, @Tit, 'REUNION', 'EC', 'America/Guayaquil', @Fec, @HIni, @HFin, @HIniTxt, @HFinTxt, 0, @TitId, @SupId, 'VIRTUAL', 'PENDIENTE');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                        {
                            cmdIns.Parameters.AddWithValue("@Cod", string.IsNullOrEmpty(codigo) ? (object)DBNull.Value : codigo);
                            cmdIns.Parameters.AddWithValue("@Tit", titulo);
                            cmdIns.Parameters.AddWithValue("@Fec", fEv);
                            cmdIns.Parameters.AddWithValue("@HIni", hIni);
                            cmdIns.Parameters.AddWithValue("@HFin", hFin);
                            cmdIns.Parameters.AddWithValue("@HIniTxt", hIniTxt);
                            cmdIns.Parameters.AddWithValue("@HFinTxt", hFinTxt);
                            cmdIns.Parameters.AddWithValue("@TitId", defTit);
                            cmdIns.Parameters.AddWithValue("@SupId", defSup);
                            evId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }
                        NotionSyncService.SincronizarEventoAsync(evId, "REUNION", codigo, titulo, "PENDIENTE", "", fEv, hIniTxt, "");
                        RegistrarAuditoria(con, context, usuario, "IA_CREAR_EVENTO", "Legal_CalendarioEventos", evId, titulo);
                        context.Response.Write(js.Serialize(new { success = true, mensaje = "Evento #" + evId + " creado para el " + fEv.ToString("dd/MM/yyyy") + " " + hIniTxt + "." }));
                        return;
                    }

                    if (tipo == "SINCRONIZAR_NOTION")
                    {
                        if (string.IsNullOrEmpty(codigo)) throw new InvalidOperationException("Código de expediente, tarea o evento obligatorio.");
                        string codUp = codigo.ToUpperInvariant();
                        if (codUp.StartsWith("EXP-"))
                        {
                            using (var cmd = new SqlCommand("SELECT TOP 1 ExpedienteId, CodigoIdentificador, Titulo, ISNULL(Estado,'ACTIVO'), ISNULL(AbogadaResponsable,''), FechaCierre FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador)=@C", con))
                            {
                                cmd.Parameters.AddWithValue("@C", codUp);
                                using (var r = cmd.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("No se encontró el expediente " + codigo);
                                    NotionSyncService.SincronizarAsuntoAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5));
                                }
                            }
                            RegistrarAuditoria(con, context, usuario, "IA_SYNC_NOTION", "LegalExpedientes", 0, codUp);
                            context.Response.Write(js.Serialize(new { success = true, mensaje = "Expediente " + codUp + " enviado a Notion." }));
                            return;
                        }
                        if (codUp.StartsWith("TR-"))
                        {
                            int tId = 0;
                            var mT = System.Text.RegularExpressions.Regex.Match(codUp, @"\d+");
                            if (mT.Success) int.TryParse(mT.Value, out tId);
                            using (var cmd = new SqlCommand("SELECT t.TareaId, ISNULL(e.CodigoIdentificador,''), t.Titulo, ISNULL(t.Estado,'PENDIENTE'), ISNULL(t.Responsable,''), t.FechaLimite FROM dbo.LegalTareas t LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId=t.ExpedienteId WHERE t.TareaId=@Id", con))
                            {
                                cmd.Parameters.AddWithValue("@Id", tId);
                                using (var r = cmd.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("No se encontró la tarea " + codigo);
                                    NotionSyncService.SincronizarTareaAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5));
                                }
                            }
                            RegistrarAuditoria(con, context, usuario, "IA_SYNC_NOTION", "LegalTareas", tId, codUp);
                            context.Response.Write(js.Serialize(new { success = true, mensaje = "Tarea " + codUp + " enviada a Notion." }));
                            return;
                        }
                        if (codUp.StartsWith("EV-"))
                        {
                            int evId = 0;
                            var mE = System.Text.RegularExpressions.Regex.Match(codUp, @"\d+");
                            if (mE.Success) int.TryParse(mE.Value, out evId);
                            using (var cmd = new SqlCommand("SELECT IdEvento, ISNULL(TipoActuacion,'REUNION'), ISNULL(CodigoExpediente,''), Titulo, ISNULL(EstadoEvento,'PENDIENTE'), FechaEvento, ISNULL(HoraInicioTexto,''), ISNULL(EnlaceODireccion,'') FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id", con))
                            {
                                cmd.Parameters.AddWithValue("@Id", evId);
                                using (var r = cmd.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("No se encontró el evento " + codigo);
                                    NotionSyncService.SincronizarEventoAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), "", r.GetDateTime(5), r.GetString(6), r.GetString(7));
                                }
                            }
                            RegistrarAuditoria(con, context, usuario, "IA_SYNC_NOTION", "Legal_CalendarioEventos", evId, codUp);
                            context.Response.Write(js.Serialize(new { success = true, mensaje = "Evento " + codUp + " enviado a Notion." }));
                            return;
                        }
                        throw new InvalidOperationException("Solo puedes sincronizar con Notion expedientes (EXP-), tareas (TR-) o eventos (EV-).");
                    }

                    throw new InvalidOperationException("Acción no permitida por seguridad (" + tipo + ").");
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

                    if (ctrId == 0 && !string.IsNullOrWhiteSpace(instruccion))
                        ctrId = AutoDetectarContrato(con, instruccion);
                    if (expId == 0 && !string.IsNullOrWhiteSpace(instruccion))
                        expId = AutoDetectarExpediente(con, instruccion);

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
                    AgregarResumenGlobalLegal(con, sbCtx);

                    if (!string.IsNullOrWhiteSpace(instruccion) && instruccion.ToLowerInvariant().Contains("notion"))
                    {
                        try
                        {
                            var tNot = NotionSyncService.ObtenerResumenNotionParaIaAsync();
                            if (tNot.Wait(3500)) sbCtx.AppendLine(tNot.Result);
                        }
                        catch { }
                    }

                    if (expId > 0)
                        AgregarContextoExpediente(con, expId, sbCtx, ref tituloContexto);

                    if (ctrId > 0)
                        AgregarContextoContrato(con, ctrId, verId1, verId2, sbCtx, ref tituloContexto);

                    if (bibId > 0)
                        AgregarContextoBiblioteca(con, bibId, sbCtx, ref tituloContexto);
                    else if (modo == "BORRADOR_BIBLIOTECA")
                        AgregarTopBiblioteca(con, sbCtx);

                    var adjuntosBinarios = new List<LegalAiService.AdjuntoBinario>();
                    if (context.Request.Files != null && context.Request.Files.Count > 0)
                    {
                        HttpPostedFile f = context.Request.Files[0];
                        if (f != null && f.ContentLength > 0)
                        {
                            byte[] bytes = new byte[f.ContentLength];
                            f.InputStream.Read(bytes, 0, f.ContentLength);
                            string ext = System.IO.Path.GetExtension(f.FileName ?? "").ToLowerInvariant();
                            if (ext == ".pdf" || ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp")
                            {
                                if (bytes.Length <= 12 * 1024 * 1024)
                                {
                                    string mime = ext == ".pdf" ? "application/pdf" : ("image/" + (ext == ".jpg" ? "jpeg" : ext.TrimStart('.')));
                                    adjuntosBinarios.Add(new LegalAiService.AdjuntoBinario
                                    {
                                        Nombre = f.FileName,
                                        MimeType = mime,
                                        Base64 = Convert.ToBase64String(bytes)
                                    });
                                    sbCtx.AppendLine("=== ARCHIVO VISUAL / PDF ADJUNTO: " + f.FileName + " ===");
                                }
                            }
                            else
                            {
                                string txtFile = LegalAiService.ExtraerTextoArchivo(bytes, f.FileName);
                                sbCtx.AppendLine("=== ARCHIVO ADJUNTO: " + f.FileName + " ===");
                                sbCtx.AppendLine(string.IsNullOrWhiteSpace(txtFile)
                                    ? "(Archivo sin texto extraíble directamente.)"
                                    : txtFile);
                            }
                            if (tituloContexto == "Consulta Themis IA") tituloContexto = f.FileName;
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(textoManual))
                    {
                        sbCtx.AppendLine("=== TEXTO / CLÁUSULA PROPORCIONADA POR ABOGADA ===");
                        sbCtx.AppendLine(textoManual);
                    }

                    string ctxFinal = sbCtx.ToString();
                    string instFinal = instruccion;
                    bool ocultarPii = (context.Request["ocultarPii"] ?? "1") == "1" || string.Equals(context.Request["ocultarPii"], "true", StringComparison.OrdinalIgnoreCase);
                    if (ocultarPii)
                    {
                        ctxFinal = System.Text.RegularExpressions.Regex.Replace(ctxFinal, @"\b\d{10,13}\b", "[ID-PROTEGIDO]");
                        ctxFinal = System.Text.RegularExpressions.Regex.Replace(ctxFinal, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", "[CORREO-PROTEGIDO]");
                        instFinal = System.Text.RegularExpressions.Regex.Replace(instFinal, @"\b\d{10,13}\b", "[ID-PROTEGIDO]");
                    }

                    var historialChat = new List<Dictionary<string, string>>();
                    string histJson = (context.Request["historialChat"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(histJson))
                    {
                        try
                        {
                            var arr = js.Deserialize<List<Dictionary<string, string>>>(histJson);
                            if (arr != null) historialChat = arr;
                        }
                        catch { }
                    }

                    bool usarWeb = (context.Request["usarWeb"] ?? "0") == "1" || string.Equals(context.Request["usarWeb"], "true", StringComparison.OrdinalIgnoreCase);
                    string modoReal = modo;
                    if (ctrId == 0 && expId == 0 && bibId == 0 && adjuntosBinarios.Count == 0 && (context.Request.Files == null || context.Request.Files.Count == 0) && EsCharlaBreve(instFinal))
                        modoReal = "CHAT_CONVERSACIONAL";

                    string jsonResp = LegalAiService.ConsultarOpenAiJsonAsync(modoReal, ctxFinal, instFinal, historialChat, adjuntosBinarios, usarWeb).GetAwaiter().GetResult();
                    jsonResp = ValidarYSanitizarAccionThemis(jsonResp, js);

                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    if (string.IsNullOrEmpty(chatId))
                        chatId = Guid.NewGuid().ToString("N").Substring(0, 12);

                    DateTime ahoraEc = DateTime.UtcNow.AddHours(-5);
                    int analisisId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.Legal_IaAnalisis
                            (ChatId, ExpedienteId, ContratoId, VersionId, ModoAnalisis, TituloContexto, PromptUsuario, RespuestaJson, ModeloUsado, EstadoRevision, UsuarioSolicita, FechaCreacion)
                        VALUES
                            (@ChatId, @Exp, @Ctr, @Ver, @Modo, @Tit, @Prompt, @Resp, @Mod, 'PENDIENTE_REVISION', @Usr, @Fec);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdIns.Parameters.AddWithValue("@ChatId", chatId);
                        cmdIns.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Ctr", ctrId > 0 ? (object)ctrId : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Ver", verId1 > 0 ? (object)verId1 : DBNull.Value);
                        cmdIns.Parameters.AddWithValue("@Modo", modo);
                        cmdIns.Parameters.AddWithValue("@Tit", tituloContexto);
                        cmdIns.Parameters.AddWithValue("@Prompt", string.IsNullOrEmpty(instruccion) ? (object)DBNull.Value : instruccion);
                        cmdIns.Parameters.AddWithValue("@Resp", jsonResp);
                        cmdIns.Parameters.AddWithValue("@Mod", LegalAiService.ObtenerModeloConfigurado());
                        cmdIns.Parameters.AddWithValue("@Usr", usuario);
                        cmdIns.Parameters.AddWithValue("@Fec", ahoraEc);
                        analisisId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }

                    RegistrarAuditoria(con, context, usuario, "IA_ANALISIS_" + modo, "Legal_IaAnalisis", analisisId, tituloContexto);

                    object parsed = null;
                    try { parsed = js.DeserializeObject(jsonResp); } catch { }
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        chatId = chatId,
                        analisisId = analisisId,
                        tituloContexto = tituloContexto,
                        modelo = LegalAiService.ObtenerModeloConfigurado(),
                        estadoRevision = "PENDIENTE_REVISION",
                        fechaCreacion = ahoraEc.ToString("dd/MM/yyyy HH:mm"),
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
            SELECT TOP 150 ContratoId, ISNULL(CodigoContrato,''), ISNULL(Titulo,''), ISNULL(EtapaActual,''), ISNULL(IaHabilitada,1)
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
            SELECT TOP 80 AnalisisId, ISNULL(ExpedienteId,0), ISNULL(ContratoId,0), ModoAnalisis, ISNULL(TituloContexto,''),
                   ISNULL(PromptUsuario,''), RespuestaJson, ISNULL(ModeloUsado,''), EstadoRevision, ISNULL(AprobadoPor,''),
                   FechaAprobacion, FechaCreacion, ISNULL(ChatId, 'msg_' + CAST(AnalisisId AS NVARCHAR(20)))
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
                    fechaCreacion = rh.GetDateTime(11).ToString("dd/MM/yyyy HH:mm"),
                    chatId = rh.GetString(12)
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

    private static bool EsCharlaBreve(string texto)
    {
        string low = (texto ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(low) || low.Length > 45) return false;
        string[] palabras = { "hola", "buenos dias", "buenos días", "buenas tardes", "buenas noches", "ok", "gracias", "muchas gracias", "listo", "perfecto", "entendido", "genial", "vale", "chau", "adios", "adiós" };
        foreach (string p in palabras)
            if (low == p || low.StartsWith(p + ",") || low.StartsWith(p + " ") || low.EndsWith(" " + p)) return true;
        return false;
    }

    private static int AutoDetectarContrato(SqlConnection con, string texto)
    {
        var mCod = System.Text.RegularExpressions.Regex.Match(texto, @"CTR-[A-Z0-9-]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (mCod.Success)
        {
            using (var cmd = new SqlCommand("SELECT TOP 1 ContratoId FROM dbo.LegalContratos WHERE UPPER(CodigoContrato)=@C", con))
            {
                cmd.Parameters.AddWithValue("@C", mCod.Value.ToUpperInvariant());
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
            }
        }
        var mNum = System.Text.RegularExpressions.Regex.Match(texto, @"contrato\s*(?:n[uú]mero|nro|#)?\s*(\d+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (mNum.Success)
        {
            int n;
            if (int.TryParse(mNum.Groups[1].Value, out n) && n > 0)
            {
                using (var cmd = new SqlCommand("SELECT TOP 1 ContratoId FROM dbo.LegalContratos WHERE ContratoId=@Id OR CodigoContrato LIKE @Pat", con))
                {
                    cmd.Parameters.AddWithValue("@Id", n);
                    cmd.Parameters.AddWithValue("@Pat", "%-" + n.ToString("000"));
                    object o = cmd.ExecuteScalar();
                    if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
                }
            }
        }
        if (texto.ToLowerInvariant().Contains("contrato"))
        {
            using (var cmd = new SqlCommand("SELECT ContratoId, ISNULL(Titulo,'') FROM dbo.LegalContratos ORDER BY ContratoId DESC", con))
            using (var r = cmd.ExecuteReader())
            {
                string low = texto.ToLowerInvariant();
                while (r.Read())
                {
                    string tit = r.GetString(1).Trim().ToLowerInvariant();
                    if (tit.Length >= 4 && low.Contains(tit)) return r.GetInt32(0);
                }
            }
        }
        return 0;
    }

    private static int AutoDetectarExpediente(SqlConnection con, string texto)
    {
        var mCod = System.Text.RegularExpressions.Regex.Match(texto, @"EXP-[A-Z0-9-]+", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (mCod.Success)
        {
            using (var cmd = new SqlCommand("SELECT TOP 1 ExpedienteId FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador)=@C", con))
            {
                cmd.Parameters.AddWithValue("@C", mCod.Value.ToUpperInvariant());
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
            }
        }
        return 0;
    }

    private static void AgregarResumenGlobalLegal(SqlConnection con, StringBuilder sb)
    {
        DateTime ahoraEc = DateTime.UtcNow.AddHours(-5);
        sb.AppendLine("=== RESUMEN EN VIVO DEL ÁREA LEGAL (HORA ECUADOR: " + ahoraEc.ToString("yyyy-MM-dd HH:mm") + ") ===");
        using (var cmdC = new SqlCommand("SELECT TOP 20 ContratoId, ISNULL(CodigoContrato,''), ISNULL(Titulo,''), ISNULL(EtapaActual,''), FechaVencimiento, ISNULL(ValidacionFirma,''), ISNULL(IaHabilitada,1) FROM dbo.LegalContratos ORDER BY ContratoId DESC", con))
        using (var rc = cmdC.ExecuteReader())
        {
            sb.AppendLine("Contratos:");
            while (rc.Read())
            {
                string venc = rc.IsDBNull(4) ? "Sin vencimiento" : rc.GetDateTime(4).ToString("yyyy-MM-dd");
                string val = rc.GetString(5);
                sb.AppendLine("- #" + rc.GetInt32(0) + " [" + rc.GetString(1) + "] " + rc.GetString(2) + " | Etapa: " + rc.GetString(3) + " | Vence: " + venc + (string.IsNullOrEmpty(val) ? "" : " | Firma/Aprob: " + val) + (rc.GetBoolean(6) ? "" : " | IA BLOQUEADA"));
            }
        }
        using (var cmdE = new SqlCommand("SELECT TOP 20 e.CodigoIdentificador, e.Titulo, ISNULL(e.Estado,''), ISNULL(p.Nombre,'Ecuador'), ISNULL(e.AbogadaResponsable,''), e.FechaCierre FROM dbo.LegalExpedientes e LEFT JOIN dbo.LegalPaises p ON p.PaisId=e.PaisId ORDER BY e.ExpedienteId DESC", con))
        using (var re = cmdE.ExecuteReader())
        {
            sb.AppendLine("Expedientes:");
            while (re.Read())
                sb.AppendLine("- [" + re.GetString(0) + "] " + re.GetString(1) + " | " + re.GetString(3) + " | Estado: " + re.GetString(2) + " | Resp: " + re.GetString(4) + (re.IsDBNull(5) ? "" : " | Cierre: " + re.GetDateTime(5).ToString("yyyy-MM-dd")));
        }
        using (var cmdT = new SqlCommand("SELECT TOP 15 TareaId, Titulo, ISNULL(Estado,''), ISNULL(Responsable,''), FechaLimite FROM dbo.LegalTareas WHERE Estado <> 'COMPLETADA' ORDER BY TareaId DESC", con))
        using (var rt = cmdT.ExecuteReader())
        {
            sb.AppendLine("Tareas abiertas:");
            while (rt.Read())
                sb.AppendLine("- [TR-" + rt.GetInt32(0) + "] " + rt.GetString(1) + " (" + rt.GetString(2) + ", Resp: " + rt.GetString(3) + (rt.IsDBNull(4) ? "" : ", Vence: " + rt.GetDateTime(4).ToString("yyyy-MM-dd")) + ")");
        }
        using (var cmdEv = new SqlCommand("SELECT TOP 10 IdEvento, Titulo, ISNULL(TipoActuacion,''), FechaEvento, ISNULL(HoraInicioTexto,'') FROM dbo.Legal_CalendarioEventos WHERE EstadoEvento='PENDIENTE' ORDER BY FechaEvento ASC", con))
        using (var rev = cmdEv.ExecuteReader())
        {
            sb.AppendLine("Próximos eventos:");
            while (rev.Read())
                sb.AppendLine("- [EV-" + rev.GetInt32(0) + "] " + rev.GetString(1) + " (" + rev.GetString(2) + " · " + rev.GetDateTime(3).ToString("yyyy-MM-dd") + " " + rev.GetString(4) + ")");
        }
        using (var cmdR = new SqlCommand("SELECT TOP 20 Nombre, ISNULL(Cargo,'') FROM dbo.LegalResponsables WHERE ISNULL(Activo,1)=1 ORDER BY Nombre", con))
        using (var rr = cmdR.ExecuteReader())
        {
            var lstR = new List<string>();
            while (rr.Read()) lstR.Add(rr.GetString(0) + (string.IsNullOrEmpty(rr.GetString(1)) ? "" : " (" + rr.GetString(1) + ")"));
            if (lstR.Count > 0) sb.AppendLine("Abogadas/Responsables disponibles: " + string.Join(", ", lstR));
        }
        using (var cmdCl = new SqlCommand("SELECT TOP 20 NombreRazonSocial, ISNULL(TipoCliente,'') FROM dbo.LegalClientes WHERE ISNULL(Activo,1)=1 ORDER BY ClienteId DESC", con))
        using (var rcl = cmdCl.ExecuteReader())
        {
            var lstC = new List<string>();
            while (rcl.Read()) lstC.Add(rcl.GetString(0));
            if (lstC.Count > 0) sb.AppendLine("Clientes activos (solo nombres, sin datos personales): " + string.Join(", ", lstC));
        }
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

        using (var cmdB = new SqlCommand("SELECT TOP 10 FechaRegistro, ISNULL(Descripcion,'') FROM dbo.LegalBitacora WHERE ExpedienteId=@Id ORDER BY BitacoraId DESC", con))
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
        using (var cmd = new SqlCommand("SELECT ISNULL(CodigoContrato,''), ISNULL(Titulo,''), ISNULL(EtapaActual,'') FROM dbo.LegalContratos WHERE ContratoId=@Id", con))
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

    private static string ValidarYSanitizarAccionThemis(string jsonResp, JavaScriptSerializer js)
    {
        if (string.IsNullOrWhiteSpace(jsonResp)) return jsonResp;
        try
        {
            var root = js.Deserialize<Dictionary<string, object>>(jsonResp);
            if (root == null || !root.ContainsKey("accionPropuesta") || root["accionPropuesta"] == null)
                return jsonResp;

            var acc = root["accionPropuesta"] as Dictionary<string, object>;
            if (acc == null) return jsonResp;
            string tipo = acc.ContainsKey("tipo") ? Convert.ToString(acc["tipo"] ?? "").Trim().ToUpperInvariant() : "";
            var campos = acc.ContainsKey("campos") ? acc["campos"] as Dictionary<string, object> : null;
            string fechaTxt = (campos != null && campos.ContainsKey("fecha") && campos["fecha"] != null)
                ? Convert.ToString(campos["fecha"]).Trim() : "";

            if (!string.IsNullOrEmpty(fechaTxt))
            {
                DateTime f;
                DateTime hoy = DateTime.UtcNow.AddHours(-5).Date;
                bool valida = DateTime.TryParse(fechaTxt, out f) && f.Year >= 2020 && f.Year <= 2050;
                bool pasada = valida && (tipo == "CREAR_TAREA" || tipo == "CREAR_EVENTO") && f.Date < hoy;
                if (!valida || pasada)
                {
                    root["accionPropuesta"] = null;
                    string motivo = !valida
                        ? ("La fecha indicada (`" + fechaTxt + "`) no es válida (el año debe tener 4 dígitos reales, por ejemplo `" + hoy.ToString("yyyy-MM-dd") + "`).")
                        : ("La fecha indicada (`" + f.ToString("dd/MM/yyyy") + "`) ya pasó; para crear la tarea o reunión necesito una fecha igual o posterior a hoy (`" + hoy.ToString("yyyy-MM-dd") + "`).");
                    root["resumenEjecutivo"] = motivo + "\n\nPor favor indícame la fecha correcta para continuar.";
                    return js.Serialize(root);
                }
            }
        }
        catch { }
        return jsonResp;
    }

    public bool IsReusable { get { return false; } }
}
