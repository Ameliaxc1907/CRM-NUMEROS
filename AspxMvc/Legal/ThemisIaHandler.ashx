<%@ WebHandler Language="C#" Class="ThemisIaHandler" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class ThemisIaHandler : IHttpHandler, IReadOnlySessionState
{
    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.TrySkipIisCustomErrors = true;
        context.Response.SuppressFormsAuthenticationRedirect = true;
        context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        context.Response.Cache.SetNoStore();
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        object sesUsu = (context.Session != null)
            ? (context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"])
            : null;
        string usuario = Convert.ToString(sesUsu).Trim();
        if (string.IsNullOrWhiteSpace(usuario))
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada. Recarga la página." }));
            return;
        }

        string op = (context.Request["op"] ?? "catalogos").Trim().ToLowerInvariant();
        if (op != "catalogos" && op != "estado_pendiente" && context.Request.HttpMethod != "POST")
        {
            context.Response.StatusCode = 405;
            return;
        }

        try
        {
            if (!ThemisPoliticaHerramientas.TieneRol(context.User, "RolAcceso", false))
                throw new UnauthorizedAccessException("Tu cuenta no tiene acceso a Themis IA.");
            bool lectura = op == "catalogos" || op == "estado_pendiente" || op == "analizar";
            if (!lectura)
            {
                if (!ValidarConfirmacion(context, usuario))
                    throw new UnauthorizedAccessException("Confirma la operación desde Themis IA.");
                if (op != "renombrar_chat" && op != "eliminar_chat" &&
                    !ThemisPoliticaHerramientas.TieneRol(context.User, "RolOperaciones", false))
                    throw new UnauthorizedAccessException("La operación requiere un rol autorizado por la administración del CRM.");
            }

            string seccion = (context.Request["seccion"] ?? "configuracion").Trim().ToLowerInvariant();
            if (op == "catalogos" && seccion == "configuracion")
            {
                string confirmacion = HttpServerUtility.UrlTokenEncode(MachineKey.Protect(
                    Encoding.UTF8.GetBytes(context.Session.SessionID + "\n" + usuario), "Legal.Themis.Confirmacion"));
                context.Response.Write(js.Serialize(new
                {
                    success = true,
                    modelo = LegalAiService.ObtenerModeloConfigurado(),
                    proveedores = ThemisOrquestadorIa.ListarProveedores(),
                    apiKeyConfigurada = LegalAiService.TieneApiKeyConfigurada(),
                    webAutomatica = ThemisPoliticaHerramientas.WebHabilitada,
                    confirmacion = confirmacion
                }));
                return;
            }

            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();

                if (op == "catalogos")
                {
                    context.Response.Write(js.Serialize(ObtenerCatalogos(con, usuario, seccion)));
                    return;
                }

                if (op == "estado_pendiente")
                {
                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    int ultimoId = ParseInt(context.Request["ultimoId"]);
                    using (var cmdP = new SqlCommand(@"
                        SELECT TOP 1 AnalisisId, ISNULL(TituloContexto,''), RespuestaJson, ISNULL(ChatId,'')
                        FROM dbo.Legal_IaAnalisis
                        WHERE UsuarioSolicita = @U AND AnalisisId > @UltimoId AND (@ChatId = '' OR ChatId = @ChatId)
                        ORDER BY AnalisisId DESC", con))
                    {
                        cmdP.Parameters.AddWithValue("@UltimoId", ultimoId);
                        cmdP.Parameters.AddWithValue("@ChatId", chatId);
                        cmdP.Parameters.AddWithValue("@U", usuario);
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
                    if (tipo != "CONTRATO" && tipo != "EXPEDIENTE")
                        throw new InvalidOperationException("Tipo de registro inválido.");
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
                    var analisis = LeerResultadoPropio(con, js, analisisId, usuario);
                    object requiereRevision;
                    if (!analisis.TryGetValue("requiereRevision", out requiereRevision) || !object.Equals(requiereRevision, true))
                        throw new InvalidOperationException("Este resultado no requiere aprobación.");

                    DateTime ahoraEc = DateTime.UtcNow.AddHours(-5);
                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_IaAnalisis
                        SET EstadoRevision = 'APROBADO_ABOGADA',
                            AprobadoPor = @U,
                            FechaAprobacion = @Fec,
                            ObservacionAbogada = @Obs
                        WHERE AnalisisId = @Id AND UsuarioSolicita = @U AND EstadoRevision = 'PENDIENTE_REVISION'", con))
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
                        WHERE UsuarioSolicita = @U AND (ChatId = @Cid OR ('msg_' + CAST(AnalisisId AS NVARCHAR(20))) = @Cid)", con))
                    {
                        cmd.Parameters.AddWithValue("@Tit", nuevoTitulo);
                        cmd.Parameters.AddWithValue("@Cid", chatId);
                        cmd.Parameters.AddWithValue("@U", usuario);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la consulta.");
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
                        WHERE UsuarioSolicita = @U AND (ChatId = @Cid OR ('msg_' + CAST(AnalisisId AS NVARCHAR(20))) = @Cid)", con))
                    {
                        cmd.Parameters.AddWithValue("@Cid", chatId);
                        cmd.Parameters.AddWithValue("@U", usuario);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la consulta.");
                    }
                    RegistrarAuditoria(con, context, usuario, "IA_ELIMINAR_CHAT", "Legal_IaAnalisis", 0, chatId);
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (op == "crear_tarea")
                {
                    int expId;
                    var obligacion = LeerObligacionPropia(con, js, context.Request, usuario, out expId);
                    string titulo = Texto(obligacion, "obligacion");
                    string resp = Texto(obligacion, "responsable");
                    if (resp.Length == 0) resp = "Por asignar";
                    string fechaTxt = Texto(obligacion, "fecha");
                    string cita = Texto(obligacion, "cita");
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
                    int expId;
                    var obligacion = LeerObligacionPropia(con, js, context.Request, usuario, out expId);
                    string titulo = Texto(obligacion, "obligacion");
                    string fechaTxt = Texto(obligacion, "fecha");
                    if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("Título obligatorio.");

                    DateTime fEv;
                    if (!FechaIsoValida(fechaTxt, out fEv) || fEv.Date < DateTime.UtcNow.AddHours(-5).Date)
                        throw new InvalidOperationException("La obligación necesita una fecha exacta y vigente (AAAA-MM-DD) para agendarse.");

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

                if (op == "crear_eventos_lote")
                {
                    int analisisIdLote = ParseInt(context.Request["analisisId"]);
                    var resLote = LeerResultadoPropio(con, js, analisisIdLote, usuario);
                    var obls = Campo(resLote, "fechasYObligaciones") as System.Collections.IList;
                    if (!object.Equals(Campo(resLote, "permiteObligaciones"), true) || obls == null || obls.Count == 0)
                        throw new InvalidOperationException("No hay fechas disponibles para agendar en lote.");
                    int expIdL = (int)resLote["expedienteConfirmado"];
                    string codExpL = "";
                    if (expIdL > 0)
                    {
                        using (var cmdC = new SqlCommand("SELECT ISNULL(CodigoIdentificador,'') FROM dbo.LegalExpedientes WHERE ExpedienteId=@E", con))
                        {
                            cmdC.Parameters.AddWithValue("@E", expIdL);
                            object oc = cmdC.ExecuteScalar();
                            if (oc != null && oc != DBNull.Value) codExpL = Convert.ToString(oc);
                        }
                    }
                    int defTit = 1, defSup = 2;
                    using (var cmdDef = new SqlCommand("SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con))
                    using (var rd = cmdDef.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            if (!rd.IsDBNull(0)) defTit = rd.GetInt32(0);
                            if (!rd.IsDBNull(1)) defSup = rd.GetInt32(1);
                        }
                    }
                    int creados = 0, omitidos = 0;
                    DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
                    foreach (object oItem in obls)
                    {
                        var ob = oItem as Dictionary<string, object>;
                        if (ob == null) { omitidos++; continue; }
                        string tit = Texto(ob, "obligacion");
                        string fTxt = Texto(ob, "fecha");
                        DateTime fEv;
                        if (string.IsNullOrWhiteSpace(tit) || !FechaIsoValida(fTxt, out fEv) || fEv.Date < hoyEc)
                        {
                            omitidos++;
                            continue;
                        }
                        int evId;
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Legal_CalendarioEventos
                                (TipoActuacion, CodigoExpediente, Titulo, FechaEvento, HoraInicio, HoraFin, Modalidad,
                                 IdResponsableTitular, IdResponsableSuplente, Estado, DiasAnticipacion, NotificarCorreo,
                                 NotificarSistema, Prioridad, Activo, FechaCreacion)
                            VALUES
                                ('VENCIMIENTO', @CodExp, @Tit, @Fec, '09:00', '10:00', 'NINGUNA',
                                 @TitId, @SupId, 'PENDIENTE', 3, 1, 1, 'ALTA', 1, GETDATE());
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                        {
                            cmdIns.Parameters.AddWithValue("@CodExp", string.IsNullOrEmpty(codExpL) ? (object)DBNull.Value : codExpL);
                            cmdIns.Parameters.AddWithValue("@Tit", tit);
                            cmdIns.Parameters.AddWithValue("@Fec", fEv.Date);
                            cmdIns.Parameters.AddWithValue("@TitId", defTit);
                            cmdIns.Parameters.AddWithValue("@SupId", defSup);
                            evId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }
                        NotionSyncService.SincronizarEventoAsync(evId, "VENCIMIENTO", codExpL, tit, "PENDIENTE", "", fEv.Date, "09:00", "");
                        creados++;
                    }
                    if (creados > 0)
                        RegistrarAuditoria(con, context, usuario, "IA_CREAR_EVENTOS_LOTE", "Legal_IaAnalisis", analisisIdLote, creados + " eventos agendados");
                    context.Response.Write(js.Serialize(new { success = true, creados = creados, omitidos = omitidos }));
                    return;
                }

                if (op == "crear_evento_manual")
                {
                    string titulo = (context.Request["titulo"] ?? "").Trim();
                    string fechaTxt = (context.Request["fecha"] ?? "").Trim();
                    string tipoAct = (context.Request["tipoActuacion"] ?? "VENCIMIENTO").Trim().ToUpperInvariant();
                    int expId = ParseInt(context.Request["expedienteId"]);
                    if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("El título del evento es obligatorio.");
                    DateTime fEv;
                    if (!FechaIsoValida(fechaTxt, out fEv))
                        throw new InvalidOperationException("La fecha debe tener formato válido (AAAA-MM-DD).");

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
                            (@CodExp, @Tit, @Tipo, 'EC', 'America/Guayaquil', @Fec,
                             9, 10, '09:00', '10:00', 0, @TitId, @SupId, 'PRESENCIAL', 'PENDIENTE');
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdIns.Parameters.AddWithValue("@CodExp", string.IsNullOrEmpty(codExp) ? (object)DBNull.Value : codExp);
                        cmdIns.Parameters.AddWithValue("@Tit", titulo);
                        cmdIns.Parameters.AddWithValue("@Tipo", string.IsNullOrEmpty(tipoAct) ? "VENCIMIENTO" : tipoAct);
                        cmdIns.Parameters.AddWithValue("@Fec", fEv.Date);
                        cmdIns.Parameters.AddWithValue("@TitId", defTit);
                        cmdIns.Parameters.AddWithValue("@SupId", defSup);
                        evId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }
                    NotionSyncService.SincronizarEventoAsync(evId, tipoAct, codExp, titulo, "PENDIENTE", "", fEv.Date, "09:00", "");
                    RegistrarAuditoria(con, context, usuario, "IA_CREAR_EVENTO", "Legal_CalendarioEventos", evId, titulo);
                    context.Response.Write(js.Serialize(new { success = true, eventoId = evId, fecha = fEv.ToString("dd/MM/yyyy") }));
                    return;
                }

                if (op == "rechazar_accion")
                {
                    int analisisId = ParseInt(context.Request["analisisId"]);
                    var resultado = LeerResultadoPropio(con, js, analisisId, usuario);
                    if (!object.Equals(Campo(resultado, "accionValidada"), true))
                        throw new InvalidOperationException("No existe una propuesta activa para rechazar.");
                    string estEj = Texto(resultado, "estadoEjecucion");
                    if (estEj == "EJECUTADA")
                        throw new InvalidOperationException("La propuesta ya fue aplicada y no puede rechazarse.");
                    if (estEj == "RECHAZADA")
                        throw new InvalidOperationException("Esta propuesta ya fue rechazada.");

                    MarcarEstadoPropuesta(con, js, analisisId, usuario, resultado, "RECHAZADA");
                    RegistrarAuditoria(con, context, usuario, "IA_RECHAZAR_ACCION", "Legal_IaAnalisis", analisisId, "Propuesta rechazada");
                    context.Response.Write(js.Serialize(new { success = true, mensaje = "Propuesta rechazada y registrada en auditoría." }));
                    return;
                }

                if (op == "aplicar_accion")
                {
                    int analisisIdAcc = ParseInt(context.Request["analisisId"]);
                    var resultado = LeerResultadoPropio(con, js, analisisIdAcc, usuario);
                    string estEj = Texto(resultado, "estadoEjecucion");
                    if (estEj == "EJECUTADA")
                        throw new InvalidOperationException("Esta propuesta ya fue aplicada anteriormente. No se permiten ejecuciones duplicadas.");
                    if (estEj == "RECHAZADA")
                        throw new InvalidOperationException("Esta propuesta fue rechazada. Solicita una nueva.");
                    object fecPropObj;
                    if (resultado.TryGetValue("fechaCreacionRegistro", out fecPropObj) && fecPropObj is DateTime)
                    {
                        if ((DateTime.UtcNow.AddHours(-5) - (DateTime)fecPropObj).TotalHours > 24)
                            throw new InvalidOperationException("La propuesta ha expirado (vigencia máxima de 24 horas). Solicita una nueva.");
                    }
                    var propuesta = Campo(resultado, "accionPropuesta") as Dictionary<string, object>;
                    if (!object.Equals(Campo(resultado, "accionValidada"), true) || !EsAccionValida(propuesta))
                        throw new InvalidOperationException("La propuesta no está disponible. Solicita una nueva.");
                    var camposPropuesta = Campo(propuesta, "campos") as Dictionary<string, object>;
                    string tipo = Texto(propuesta, "tipo");
                    string codigo = Texto(propuesta, "codigo").ToUpperInvariant();
                    string titulo = Texto(camposPropuesta, "titulo");
                    string estado = Texto(camposPropuesta, "estado");
                    string responsable = Texto(camposPropuesta, "responsable");
                    string fechaTxt = Texto(camposPropuesta, "fecha");
                    if (codigo.StartsWith("EXP-", StringComparison.Ordinal))
                        ValidarPrivacidad(con, AutoDetectarExpediente(con, codigo), 0);
                    DateTime fParsed = DateTime.MinValue;
                    bool hasFecha = false;
                    if (!string.IsNullOrWhiteSpace(fechaTxt))
                    {
                        if (!FechaIsoValida(fechaTxt, out fParsed))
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Expediente " + codigo + " actualizado.");
                        return;
                    }

                    if (tipo == "ENVIAR_CORREO")
                    {
                        string dest = Texto(camposPropuesta, "destinatario");
                        string asu = Texto(camposPropuesta, "asunto");
                        if (string.IsNullOrWhiteSpace(asu)) asu = Texto(camposPropuesta, "titulo");
                        if (string.IsNullOrWhiteSpace(asu)) asu = "Comunicación Área Legal";
                        string cue = Texto(camposPropuesta, "cuerpo");
                        if (string.IsNullOrWhiteSpace(cue)) cue = Texto(propuesta, "cambioPropuesto");
                        if (string.IsNullOrWhiteSpace(cue)) cue = Texto(propuesta, "resumen");
                        string errMail;
                        if (!NotionSyncService.EnviarCorreoOAuthUsuario(con, usuario, dest, asu, cue, out errMail))
                            throw new InvalidOperationException(errMail);
                        RegistrarAuditoria(con, context, usuario, "IA_ENVIAR_CORREO", "LegalCuentasOAuth", analisisIdAcc, dest + " | " + asu);
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Correo enviado a " + dest + ".");
                        return;
                    }

                    if (tipo == "ELIMINAR_TAREA")
                    {
                        int tId = 0;
                        var mT = System.Text.RegularExpressions.Regex.Match(codigo, @"(\d+)\s*$");
                        if (!mT.Success) mT = System.Text.RegularExpressions.Regex.Match(codigo, @"\d+");
                        if (mT.Success) int.TryParse(mT.Groups[mT.Groups.Count > 1 ? 1 : 0].Value, out tId);
                        if (tId <= 0) throw new InvalidOperationException("Identificador de tarea inválido.");

                        string titDel = "", notionId = "";
                        using (var cmdGet = new SqlCommand("SELECT Titulo, ISNULL(NotionPageId,'') FROM dbo.LegalTareas WHERE TareaId=@Id", con))
                        {
                            cmdGet.Parameters.AddWithValue("@Id", tId);
                            using (var r = cmdGet.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró la tarea #" + tId);
                                titDel = r.GetString(0);
                                notionId = r.GetString(1);
                            }
                        }
                        using (var cmdDel = new SqlCommand("DELETE FROM dbo.LegalTareas WHERE TareaId=@Id", con))
                        {
                            cmdDel.Parameters.AddWithValue("@Id", tId);
                            cmdDel.ExecuteNonQuery();
                        }
                        if (!string.IsNullOrEmpty(notionId))
                            NotionSyncService.MarcarEliminadaEnNotion(con, notionId);
                        RegistrarAuditoria(con, context, usuario, "IA_ELIMINAR_TAREA", "LegalTareas", tId, titDel);
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Tarea #" + tId + " eliminada.");
                        return;
                    }

                    if (tipo == "ELIMINAR_EVENTO")
                    {
                        int evId = 0;
                        var mE = System.Text.RegularExpressions.Regex.Match(codigo, @"(\d+)\s*$");
                        if (!mE.Success) mE = System.Text.RegularExpressions.Regex.Match(codigo, @"\d+");
                        if (mE.Success) int.TryParse(mE.Groups[mE.Groups.Count > 1 ? 1 : 0].Value, out evId);
                        if (evId <= 0) throw new InvalidOperationException("Identificador de evento inválido.");

                        string titEv = "";
                        using (var cmdGet = new SqlCommand("SELECT Titulo FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id", con))
                        {
                            cmdGet.Parameters.AddWithValue("@Id", evId);
                            object oTit = cmdGet.ExecuteScalar();
                            if (oTit == null || oTit == DBNull.Value) throw new InvalidOperationException("No se encontró el evento #" + evId);
                            titEv = Convert.ToString(oTit);
                        }
                        using (var cmdDel = new SqlCommand("DELETE FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id", con))
                        {
                            cmdDel.Parameters.AddWithValue("@Id", evId);
                            cmdDel.ExecuteNonQuery();
                        }
                        RegistrarAuditoria(con, context, usuario, "IA_ELIMINAR_EVENTO", "Legal_CalendarioEventos", evId, titEv);
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Evento #" + evId + " eliminado.");
                        return;
                    }

                    if (tipo == "ACTUALIZAR_TAREA")
                    {
                        int tId = 0;
                        var mT = System.Text.RegularExpressions.Regex.Match(codigo, @"(\d+)\s*$");
                        if (!mT.Success) mT = System.Text.RegularExpressions.Regex.Match(codigo, @"\d+");
                        if (mT.Success) int.TryParse(mT.Groups[mT.Groups.Count > 1 ? 1 : 0].Value, out tId);
                        if (tId <= 0) throw new InvalidOperationException("Identificador de tarea inválido.");

                        string curTit = "", curEst = "", curResp = "", codExp = "";
                        DateTime? curLim = null;
                        using (var cmdGet = new SqlCommand(@"
                            SELECT t.Titulo, ISNULL(t.Estado,'PENDIENTE'), ISNULL(t.Responsable,''), t.FechaLimite, ISNULL(e.CodigoIdentificador,'')
                            FROM dbo.LegalTareas t LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId=t.ExpedienteId
                            WHERE t.TareaId=@Id AND ISNULL(e.IaHabilitada,1)=1", con))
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Tarea #" + tId + " actualizada.");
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
                            FROM dbo.Legal_CalendarioEventos ev WHERE IdEvento=@Id AND NOT EXISTS (SELECT 1 FROM dbo.LegalExpedientes e WHERE e.CodigoIdentificador=ev.CodigoExpediente AND e.IaHabilitada=0)", con))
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Evento #" + evId + " actualizado.");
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Contrato " + codigo + " actualizado.");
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Tarea #" + newId + " creada.");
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
                        ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Evento #" + evId + " creado para el " + fEv.ToString("dd/MM/yyyy") + " " + hIniTxt + ".");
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
                            ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Expediente " + codUp + " enviado a Notion.");
                            return;
                        }
                        if (codUp.StartsWith("TR-"))
                        {
                            int tId = 0;
                            var mT = System.Text.RegularExpressions.Regex.Match(codUp, @"\d+");
                            if (mT.Success) int.TryParse(mT.Value, out tId);
                            using (var cmd = new SqlCommand("SELECT t.TareaId, ISNULL(e.CodigoIdentificador,''), t.Titulo, ISNULL(t.Estado,'PENDIENTE'), ISNULL(t.Responsable,''), t.FechaLimite FROM dbo.LegalTareas t LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId=t.ExpedienteId WHERE t.TareaId=@Id AND ISNULL(e.IaHabilitada,1)=1", con))
                            {
                                cmd.Parameters.AddWithValue("@Id", tId);
                                using (var r = cmd.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("No se encontró la tarea " + codigo);
                                    NotionSyncService.SincronizarTareaAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.IsDBNull(5) ? (DateTime?)null : r.GetDateTime(5));
                                }
                            }
                            RegistrarAuditoria(con, context, usuario, "IA_SYNC_NOTION", "LegalTareas", tId, codUp);
                            ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Tarea " + codUp + " enviada a Notion.");
                            return;
                        }
                        if (codUp.StartsWith("EV-"))
                        {
                            int evId = 0;
                            var mE = System.Text.RegularExpressions.Regex.Match(codUp, @"\d+");
                            if (mE.Success) int.TryParse(mE.Value, out evId);
                            using (var cmd = new SqlCommand("SELECT IdEvento, ISNULL(TipoActuacion,'REUNION'), ISNULL(CodigoExpediente,''), Titulo, ISNULL(EstadoEvento,'PENDIENTE'), FechaEvento, ISNULL(HoraInicioTexto,''), ISNULL(EnlaceODireccion,'') FROM dbo.Legal_CalendarioEventos ev WHERE IdEvento=@Id AND NOT EXISTS (SELECT 1 FROM dbo.LegalExpedientes e WHERE e.CodigoIdentificador=ev.CodigoExpediente AND e.IaHabilitada=0)", con))
                            {
                                cmd.Parameters.AddWithValue("@Id", evId);
                                using (var r = cmd.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("No se encontró el evento " + codigo);
                                    NotionSyncService.SincronizarEventoAsync(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), "", r.GetDateTime(5), r.GetString(6), r.GetString(7));
                                }
                            }
                            RegistrarAuditoria(con, context, usuario, "IA_SYNC_NOTION", "Legal_CalendarioEventos", evId, codUp);
                            ResponderAccionAplicada(con, js, context, analisisIdAcc, usuario, resultado, "Evento " + codUp + " enviado a Notion.");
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
                    string chatId = (context.Request["chatId"] ?? "").Trim();
                    if (chatId.Length > 32) throw new InvalidOperationException("Consulta inválida.");
                    if (modo != "REVISAR_CONTRATO" && modo != "COMPARAR_VERSIONES" &&
                        modo != "EXTRAER_FECHAS" && modo != "RESUMIR" && modo != "BORRADOR_BIBLIOTECA")
                        throw new InvalidOperationException("Modo de consulta inválido.");
                    bool numeroAislado = Regex.IsMatch(instruccion, @"^(?:\d[\d\s.,-]*|\d{3,}[a-zA-Z]{2,})$") &&
                        textoManual.Length == 0 && context.Request.Files.Count == 0;
                    if (numeroAislado) ctrId = expId = bibId = verId1 = verId2 = 0;

                    int contratoMencionado = AutoDetectarContrato(con, instruccion);
                    int expedienteMencionado = AutoDetectarExpediente(con, instruccion);
                    if ((ctrId > 0 && contratoMencionado > 0 && ctrId != contratoMencionado) ||
                        (expId > 0 && expedienteMencionado > 0 && expId != expedienteMencionado))
                        throw new InvalidOperationException("El código indicado y el registro seleccionado son diferentes.");
                    if (ctrId == 0) ctrId = contratoMencionado;
                    if (expId == 0) expId = expedienteMencionado;

                    bool comparar = modo == "COMPARAR_VERSIONES";
                    if (comparar && (ctrId <= 0 || verId1 <= 0 || verId2 <= 0 || verId1 == verId2))
                        throw new InvalidOperationException("Selecciona un contrato y dos versiones distintas para comparar.");
                    if (comparar && (expId > 0 || bibId > 0 || textoManual.Length > 0 || context.Request.Files.Count > 0))
                        throw new InvalidOperationException("La comparación usa solo las dos versiones seleccionadas. Retira el contexto adicional.");
                    if (!comparar) verId2 = 0;
                    ValidarPrivacidad(con, expId, ctrId);
                    if (ctrId <= 0 && (verId1 > 0 || verId2 > 0))
                        throw new InvalidOperationException("Selecciona el contrato de las versiones indicadas.");

                    string tituloContexto = "Consulta Themis IA";
                    var sbCtx = new StringBuilder();

                    bool pideNotion = Regex.IsMatch(instruccion, @"\bnotion\b", RegexOptions.IgnoreCase);
                    bool soloNotion = pideNotion && !Regex.IsMatch(instruccion, @"\b(crm|sistema|local|comparar|sincroniz\w*)\b", RegexOptions.IgnoreCase);

                    bool ocultarPii = (context.Request["ocultarPii"] ?? "1") == "1" || string.Equals(context.Request["ocultarPii"], "true", StringComparison.OrdinalIgnoreCase);
                    var historialParaCtx = LeerHistorialPropio(con, js, chatId, usuario, expId, ctrId, true, ocultarPii);

                    if (comparar)
                        AgregarContextoContrato(con, ctrId, verId1, verId2, comparar, sbCtx, ref tituloContexto);
                    else
                    {
                        if (expId > 0) AgregarContextoExpediente(con, expId, sbCtx, ref tituloContexto);
                        if (ctrId > 0) AgregarContextoContrato(con, ctrId, verId1, verId2, false, sbCtx, ref tituloContexto);
                        if (bibId > 0) AgregarContextoBiblioteca(con, bibId, sbCtx, ref tituloContexto);
                        else if (modo == "BORRADOR_BIBLIOTECA" && Regex.IsMatch(instruccion, @"\b(biblioteca|normativa|criterios)\b", RegexOptions.IgnoreCase))
                            AgregarTopBiblioteca(con, sbCtx);

                        if (!numeroAislado)
                        {
                            string histUserTxt = string.Join(" ", historialParaCtx
                                .Where(h => h != null && h.ContainsKey("role") && h["role"] == "user" && h.ContainsKey("content"))
                                .Select(h => h["content"] ?? ""));
                            bool esCreacionNueva = Regex.IsMatch(instruccion + " " + histUserTxt, @"\b(crea\w*|nuev[ao]s?|agreg\w*|agend\w*|registr\w*|creat\w*|new|add\w*|schedul\w*|novo|nova)\b", RegexOptions.IgnoreCase)
                                && Regex.IsMatch(instruccion + " " + histUserTxt, @"\b(tareas?|eventos?|reuni[oó]n|calendario|notion|tasks?|events?|meetings?|calendar|tarefas?)\b", RegexOptions.IgnoreCase)
                                && !Regex.IsMatch(instruccion, @"\b(?:TR|EV|EXP|CTR)-(?:\d{4}-)?\d+\b", RegexOptions.IgnoreCase);
                            if (!esCreacionNueva)
                            {
                                if (!soloNotion)
                                {
                                    string ctxAutonomo = ThemisConsultasService.ConstruirContextoAutonomo(con, usuario, instruccion, historialParaCtx, ref tituloContexto);
                                    if (!string.IsNullOrEmpty(ctxAutonomo)) sbCtx.AppendLine(ctxAutonomo);
                                }
                                if (pideNotion)
                                {
                                    string ctxNotion = NotionSyncService.ConsultarContextoNotionUsuario(con, usuario);
                                    if (!string.IsNullOrEmpty(ctxNotion)) sbCtx.AppendLine(ctxNotion);
                                    if (ctxNotion.Contains("no ha conectado aún su cuenta personal"))
                                    {
                                        try
                                        {
                                            var tNot = NotionSyncService.ObtenerResumenNotionParaIaAsync();
                                            if (tNot.Wait(3500)) sbCtx.AppendLine(tNot.Result);
                                        }
                                        catch { }
                                    }
                                    sbCtx.AppendLine("INSTRUCCIÓN DE FUENTE NOTION: Responde únicamente con los registros reales listados en la sección de Notion. Si la cuenta no está conectada o no tiene registros, indícalo claramente y NO muestres tareas o reuniones locales del CRM como si fueran de Notion.");
                                }
                                if (!soloNotion && Regex.IsMatch(instruccion, @"\b(google|calendar|calendario|agenda|outlook|reuni[oó]n|reuniones|eventos?|pendientes?|meetings?|events?|schedule)\b", RegexOptions.IgnoreCase))
                                {
                                    string ctxCalExt = NotionSyncService.ConsultarContextoCalendarioExternoUsuario(con, usuario);
                                    if (!string.IsNullOrEmpty(ctxCalExt)) sbCtx.AppendLine(ctxCalExt);
                                }
                                if (Regex.IsMatch(instruccion, @"\b(correos?|emails?|mails?|gmail|outlook|bandeja|inbox)\b", RegexOptions.IgnoreCase))
                                {
                                    string ctxMail = NotionSyncService.ConsultarCorreosUsuario(con, usuario);
                                    if (!string.IsNullOrEmpty(ctxMail)) sbCtx.AppendLine(ctxMail);
                                }
                            }
                            if (Regex.IsMatch(instruccion, @"\b(notion|google|gmail|outlook|microsoft|365|teams|zoom|calendar|correo)\b", RegexOptions.IgnoreCase))
                                sbCtx.AppendLine(ThemisConsultasService.ConstruirResumenIntegracionesUsuario(con, usuario));
                        }
                    }

                    var adjuntosBinarios = new List<LegalAiService.AdjuntoBinario>();
                    var bloqueadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ".iso", ".exe", ".bat", ".cmd", ".msi", ".dll", ".ps1", ".sh", ".vbs",
                        ".js", ".scr", ".dmg", ".img", ".bin", ".sys", ".com", ".jar", ".apk", ".7z", ".rar"
                    };
                    if (context.Request.Files != null && context.Request.Files.Count > 0)
                    {
                        var nombresSubidos = new List<string>();
                        for (int fi = 0; fi < context.Request.Files.Count; fi++)
                        {
                            HttpPostedFile f = context.Request.Files[fi];
                            if (f == null || f.ContentLength <= 0) continue;
                            string ext = System.IO.Path.GetExtension(f.FileName ?? "").ToLowerInvariant();
                            if (bloqueadas.Contains(ext))
                                throw new InvalidOperationException("Tipo de archivo no permitido por seguridad (" + ext + ").");

                            byte[] bytes = new byte[f.ContentLength];
                            f.InputStream.Read(bytes, 0, f.ContentLength);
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
                                    ? "(Archivo recibido sin texto extraíble directamente.)"
                                    : txtFile);
                            }
                            nombresSubidos.Add(f.FileName);
                        }
                        if (tituloContexto == "Consulta Themis IA" && nombresSubidos.Count > 0)
                            tituloContexto = nombresSubidos.Count == 1 ? nombresSubidos[0] : (nombresSubidos[0] + " (+" + (nombresSubidos.Count - 1) + ")");
                    }

                    if (!string.IsNullOrWhiteSpace(textoManual))
                    {
                        sbCtx.AppendLine("=== TEXTO / CLÁUSULA PROPORCIONADA POR ABOGADA ===");
                        sbCtx.AppendLine(textoManual);
                    }

                    bool tieneDocumento = expId > 0 || ctrId > 0 || bibId > 0 ||
                        adjuntosBinarios.Count > 0 || (context.Request.Files != null && context.Request.Files.Count > 0) ||
                        textoManual.Length > 0 ||
                        (modo == "BORRADOR_BIBLIOTECA" && !pideNotion && sbCtx.Length > 0);
                    bool pideRiesgos = Regex.IsMatch(instruccion, @"\b(riesgos?|incumplimientos?|inconsistencias?|cl[aá]usulas? faltantes?)\b", RegexOptions.IgnoreCase);
                    bool consultaFechas = modo == "EXTRAER_FECHAS" ||
                        Regex.IsMatch(instruccion, @"\b(vencimientos?|fechas?|plazos?)\b", RegexOptions.IgnoreCase);
                    bool pideRevision = tieneDocumento && (comparar || pideRiesgos || (!consultaFechas && (instruccion.Length == 0 ||
                        Regex.IsMatch(instruccion, @"\b(revis\w*|analiz\w*|compar\w*|borrador|redact\w*|prop[oó]n\w*)\b", RegexOptions.IgnoreCase))));
                    string ctxHistReciente = string.Join(" ", historialParaCtx
                        .Skip(Math.Max(0, historialParaCtx.Count - 4))
                        .Select(h => (h != null && h.ContainsKey("content")) ? (h["content"] ?? "") : ""));
                    string textoIntencion = instruccion + " " + ctxHistReciente;
                    bool negado = Regex.IsMatch(instruccion, @"\b(?:no\s+(?:quiero\s+que\s+)?|sin\s+|don'?t\s+|do\s+not\s+)(?:cre[ae]\w*|agend\w*|registr\w*|actualiz\w*|modific\w*|cambi\w*|edit\w*|elimin\w*|borr\w*|quit\w*|sincroniz\w*|agreg\w*|creat\w*|add\w*|updat\w*|delet\w*|remov\w*|send\w*|schedul\w*)\b", RegexOptions.IgnoreCase);
                    bool tieneVerboAcc = Regex.IsMatch(textoIntencion, @"\b(crea\w*|agend\w*|registr\w*|actualiz\w*|modific\w*|cambi\w*|edit\w*|reprogram\w*|pospon\w*|ajust\w*|asign\w*|reasign\w*|elimin\w*|borr\w*|quit\w*|sincroniz\w*|agreg\w*|incorpor\w*|pasa\w*|muev\w*|mov\w*|envi\w*|mand\w*|conv\w*|creat\w*|add\w*|schedul\w*|updat\w*|chang\w*|delet\w*|remov\w*|send\w*|convert\w*|sync\w*)\b", RegexOptions.IgnoreCase);
                    bool tieneObjAcc = Regex.IsMatch(textoIntencion, @"\b(tareas?|eventos?|reuni[oó]n|calendario|asuntos?|expedientes?|contratos?|notion|correos?|emails?|mails?|gmail|outlook|tasks?|events?|meetings?|calendar|cases?|contracts?|tarefas?|tr-\d+|exp-\d+|ctr-\d+)\b", RegexOptions.IgnoreCase) ||
                        Regex.IsMatch(instruccion, @"\b(?:TR|EXP|CTR)-(?:\d{4}-)?\d+\b", RegexOptions.IgnoreCase);
                    bool pideAccion = !comparar && !negado && tieneVerboAcc && tieneObjAcc;
                    string ctxFinal = ocultarPii ? OcultarDatos(sbCtx.ToString()) : sbCtx.ToString();
                    string instFinal = ocultarPii ? OcultarDatos(instruccion) : instruccion;
                    var historialChat = (!tieneDocumento && !pideNotion && !pideAccion)
                        ? historialParaCtx
                        : LeerHistorialPropio(con, js, chatId, usuario, expId, ctrId, false, ocultarPii);

                    string proveedorReq = (context.Request["proveedor"] ?? "openai").Trim().ToLowerInvariant();
                    IThemisProveedorIa provIa = ThemisOrquestadorIa.ResolverProveedor(proveedorReq);
                    bool usarWeb = !comparar && !pideAccion && ThemisPoliticaHerramientas.TieneRol(context.User, "RolWeb", false);
                    string modoReal = tieneDocumento ? modo : "CHAT_CONVERSACIONAL";
                    string jsonResp = numeroAislado
                        ? js.Serialize(new { resumenEjecutivo = "¿Qué necesitas hacer con ese número? Para una consulta del sistema, selecciona el registro o indica su código completo." })
                        : ThemisOrquestadorIa.EjecutarAsync(new SolicitudIaThemis
                        {
                            ProveedorId = provIa.Id,
                            Modo = modoReal,
                            ContextoTexto = ctxFinal,
                            InstruccionUsuario = instFinal,
                            HistorialMensajes = historialChat,
                            AdjuntosBinarios = adjuntosBinarios,
                            UsarWeb = usarWeb,
                            RevisionDocumental = pideRevision,
                            PermitePropuesta = pideAccion
                        }).GetAwaiter().GetResult();
                    bool reutilizable = (expId > 0 || ctrId > 0) && bibId == 0 && context.Request.Files.Count == 0 &&
                        textoManual.Length == 0 && !pideNotion && !pideAccion;
                    jsonResp = NormalizarResultado(jsonResp, js, tieneDocumento, pideRevision,
                        pideAccion ? instruccion : "", !pideNotion && !pideAccion, reutilizable);
                    jsonResp = EnriquecerChoquesAgenda(con, js, jsonResp);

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
                        cmdIns.Parameters.AddWithValue("@Modo", modoReal);
                        cmdIns.Parameters.AddWithValue("@Tit", tituloContexto);
                        cmdIns.Parameters.AddWithValue("@Prompt", string.IsNullOrEmpty(instruccion) ? (object)DBNull.Value : instruccion);
                        cmdIns.Parameters.AddWithValue("@Resp", jsonResp);
                        cmdIns.Parameters.AddWithValue("@Mod", provIa.ModeloActivo);
                        cmdIns.Parameters.AddWithValue("@Usr", usuario);
                        cmdIns.Parameters.AddWithValue("@Fec", ahoraEc);
                        analisisId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }

                    RegistrarAuditoria(con, context, usuario, "IA_ANALISIS_" + modoReal, "Legal_IaAnalisis", analisisId, tituloContexto);

                    object parsed = null;
                    try { parsed = js.DeserializeObject(jsonResp); } catch { }
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        chatId = chatId,
                        analisisId = analisisId,
                        expedienteId = expId,
                        contratoId = ctrId,
                        modo = modoReal,
                        tituloContexto = tituloContexto,
                        modelo = provIa.ModeloActivo,
                        proveedor = provIa.Id,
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
        catch (UnauthorizedAccessException ex)
        {
            context.Response.StatusCode = 403;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "No se pudo completar la operación en Themis IA." }));
        }
    }

    private static bool ValidarConfirmacion(HttpContext context, string usuario)
    {
        string token = context.Request.Form["confirmacion"] ?? "";
        if (token.Length == 0 || token.Length > 512) return false;
        try
        {
            byte[] datos = MachineKey.Unprotect(HttpServerUtility.UrlTokenDecode(token), "Legal.Themis.Confirmacion");
            return datos != null && string.Equals(Encoding.UTF8.GetString(datos),
                context.Session.SessionID + "\n" + usuario, StringComparison.Ordinal);
        }
        catch (CryptographicException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static object ObtenerCatalogos(SqlConnection con, string usuario, string seccion)
    {
        switch (seccion)
        {
            case "expedientes": return new { success = true, registros = ObtenerExpedientes(con) };
            case "contratos": return new { success = true, registros = ObtenerContratos(con) };
            case "biblioteca": return new { success = true, registros = ObtenerBiblioteca(con) };
            case "historial": return new { success = true, registros = ObtenerHistorial(con, usuario) };
            default: throw new InvalidOperationException("Catálogo desconocido.");
        }
    }

    private static List<object> ObtenerExpedientes(SqlConnection con)
    {
        var expedientes = new List<object>();
        string privacidad = TieneColumnaPrivacidad(con, "dbo.LegalExpedientes") ? "ISNULL(e.IaHabilitada,1)" : "CAST(0 AS bit)";
        using (var cmd = new SqlCommand(@"
            SELECT TOP 150 e.ExpedienteId, ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(e.Materia,''),
                   ISNULL(p.Nombre,'Ecuador'), ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''), " + privacidad + @"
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
        return expedientes;
    }

    private static List<object> ObtenerContratos(SqlConnection con)
    {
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
        string privacidad = TieneColumnaPrivacidad(con, "dbo.LegalContratos") ? "ISNULL(IaHabilitada,1)" : "CAST(0 AS bit)";
        using (var cmdC = new SqlCommand(@"
            SELECT TOP 150 ContratoId, ISNULL(CodigoContrato,''), ISNULL(Titulo,''), ISNULL(EtapaActual,''), " + privacidad + @"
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
        return contratos;
    }

    private static List<object> ObtenerBiblioteca(SqlConnection con)
    {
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
        return biblioteca;
    }

    private static List<object> ObtenerHistorial(SqlConnection con, string usuario)
    {
        var historial = new List<object>();
        using (var cmdH = new SqlCommand(@"
            SELECT TOP 80 AnalisisId, ISNULL(ExpedienteId,0), ISNULL(ContratoId,0), ModoAnalisis, ISNULL(TituloContexto,''),
                   ISNULL(PromptUsuario,''), RespuestaJson, ISNULL(ModeloUsado,''), EstadoRevision, ISNULL(AprobadoPor,''),
                   FechaAprobacion, FechaCreacion, ISNULL(ChatId, 'msg_' + CAST(AnalisisId AS NVARCHAR(20)))
            FROM dbo.Legal_IaAnalisis WHERE UsuarioSolicita = @U ORDER BY AnalisisId DESC", con))
        {
            cmdH.Parameters.AddWithValue("@U", usuario);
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
        }
        return historial;
    }

    private static int AutoDetectarContrato(SqlConnection con, string texto)
    {
        string codigo = CodigoUnico(texto, "CTR");
        if (codigo.Length > 0)
        {
            using (var cmd = new SqlCommand("SELECT TOP 1 ContratoId FROM dbo.LegalContratos WHERE UPPER(CodigoContrato)=@C", con))
            {
                cmd.Parameters.AddWithValue("@C", codigo);
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
                throw new InvalidOperationException("No se encontró el contrato indicado.");
            }
        }
        return 0;
    }

    private static int AutoDetectarExpediente(SqlConnection con, string texto)
    {
        string codigo = CodigoUnico(texto, "EXP");
        if (codigo.Length > 0)
        {
            using (var cmd = new SqlCommand("SELECT TOP 1 ExpedienteId FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador)=@C", con))
            {
                cmd.Parameters.AddWithValue("@C", codigo);
                object o = cmd.ExecuteScalar();
                if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
                throw new InvalidOperationException("No se encontró el expediente indicado.");
            }
        }
        return 0;
    }

    private static string CodigoUnico(string texto, string prefijo)
    {
        string codigo = "";
        foreach (Match coincidencia in Regex.Matches(texto, @"\b" + prefijo + @"-[A-Z0-9]+(?:-[A-Z0-9]+)*\b", RegexOptions.IgnoreCase))
        {
            string nuevo = coincidencia.Value.ToUpperInvariant();
            if (codigo.Length > 0 && codigo != nuevo)
                throw new InvalidOperationException("Indica un solo registro de cada tipo por consulta.");
            codigo = nuevo;
        }
        return codigo;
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

    private static void AgregarContextoContrato(SqlConnection con, int ctrId, int verId1, int verId2, bool comparar, StringBuilder sb, ref string tituloCtx)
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

        if (verId1 > 0) AgregarTextoVersion(con, ctrId, verId1, "PRIMERA VERSIÓN SELECCIONADA", comparar, sb);
        if (verId2 > 0) AgregarTextoVersion(con, ctrId, verId2, "SEGUNDA VERSIÓN SELECCIONADA", comparar, sb);
    }

    private static void AgregarTextoVersion(SqlConnection con, int ctrId, int verId, string etiqueta, bool exigirTexto, StringBuilder sb)
    {
        using (var cmd = new SqlCommand("SELECT NumeroVersion, NombreArchivo, ISNULL(TextoComparar,''), Contenido FROM dbo.LegalContratoVersiones WHERE VersionId=@V AND ContratoId=@C", con))
        {
            cmd.Parameters.AddWithValue("@V", verId);
            cmd.Parameters.AddWithValue("@C", ctrId);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    string num = r.IsDBNull(0) ? "" : r.GetString(0);
                    string nom = r.IsDBNull(1) ? "" : r.GetString(1);
                    string txt = r.GetString(2);
                    if (string.IsNullOrWhiteSpace(txt) && !r.IsDBNull(3))
                        txt = LegalAiService.ExtraerTextoArchivo((byte[])r[3], nom);
                    if (exigirTexto && string.IsNullOrWhiteSpace(txt))
                        throw new InvalidOperationException("La versión " + num + " no tiene texto extraíble para comparar. Selecciona otra versión.");

                    sb.AppendLine("=== " + etiqueta + " (" + num + " · " + nom + ") ===");
                    // Reserva espacio para ambas versiones dentro del límite de contexto del servicio.
                    if (exigirTexto && txt.Length > 19000)
                        txt = txt.Substring(0, 19000) + "\n[Texto de la versión recortado]";
                    sb.AppendLine(string.IsNullOrWhiteSpace(txt) ? "(Sin texto extraíble en esta versión)" : txt);
                }
                else throw new InvalidOperationException("La versión indicada no pertenece al contrato seleccionado.");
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

    private static void ValidarPrivacidad(SqlConnection con, int expId, int ctrId)
    {
        if (expId > 0)
        {
            if (!TieneColumnaPrivacidad(con, "dbo.LegalExpedientes"))
                throw new InvalidOperationException("El sistema no puede verificar el permiso de IA del expediente.");
            ValidarRegistroIa(con, "SELECT ISNULL(IaHabilitada,1) FROM dbo.LegalExpedientes WHERE ExpedienteId=@Id", expId, "expediente");
        }
        if (ctrId > 0)
        {
            if (!TieneColumnaPrivacidad(con, "dbo.LegalContratos"))
                throw new InvalidOperationException("El sistema no puede verificar el permiso de IA del contrato.");
            ValidarRegistroIa(con, "SELECT ISNULL(IaHabilitada,1) FROM dbo.LegalContratos WHERE ContratoId=@Id", ctrId, "contrato");
        }
    }

    private static bool TieneColumnaPrivacidad(SqlConnection con, string tabla)
    {
        using (var cmd = new SqlCommand("SELECT COL_LENGTH(@Tabla, 'IaHabilitada')", con))
        {
            cmd.Parameters.AddWithValue("@Tabla", tabla);
            object valor = cmd.ExecuteScalar();
            return valor != null && valor != DBNull.Value;
        }
    }

    private static void ValidarRegistroIa(SqlConnection con, string sql, int id, string tipo)
    {
        using (var cmd = new SqlCommand(sql, con))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            object valor = cmd.ExecuteScalar();
            if (valor == null || valor == DBNull.Value || !Convert.ToBoolean(valor))
                throw new InvalidOperationException("El " + tipo + " no está disponible para Themis IA.");
        }
    }

    private static string OcultarDatos(string texto)
    {
        string ids = Regex.Replace(texto, @"\b\d{10,13}\b", "[ID-PROTEGIDO]");
        return Regex.Replace(ids, @"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}", "[CORREO-PROTEGIDO]");
    }

    private static object Campo(Dictionary<string, object> valor, string clave)
    {
        object resultado;
        return valor != null && valor.TryGetValue(clave, out resultado) ? resultado : null;
    }

    private static string Texto(Dictionary<string, object> valor, string clave)
    {
        return (Campo(valor, clave) as string ?? "").Trim();
    }

    private static Dictionary<string, object> LeerResultadoPropio(SqlConnection con, JavaScriptSerializer js, int id, string usuario)
    {
        using (var cmd = new SqlCommand(@"
            SELECT RespuestaJson, ISNULL(ExpedienteId,0), ISNULL(ContratoId,0), FechaCreacion
            FROM dbo.Legal_IaAnalisis WHERE AnalisisId = @Id AND UsuarioSolicita = @U", con))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            cmd.Parameters.AddWithValue("@U", usuario);
            Dictionary<string, object> resultado;
            int expediente, contrato;
            DateTime fechaCreacion;
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) throw new InvalidOperationException("No se encontró el resultado.");
                resultado = js.Deserialize<Dictionary<string, object>>(r.GetString(0));
                expediente = r.GetInt32(1);
                contrato = r.GetInt32(2);
                fechaCreacion = r.IsDBNull(3) ? DateTime.UtcNow.AddHours(-5) : r.GetDateTime(3);
            }
            ValidarPrivacidad(con, expediente, contrato);
            if (resultado == null) throw new InvalidOperationException("Resultado inválido.");
            resultado["expedienteConfirmado"] = expediente;
            resultado["fechaCreacionRegistro"] = fechaCreacion;
            return resultado;
        }
    }

    private static List<Dictionary<string, string>> LeerHistorialPropio(
        SqlConnection con, JavaScriptSerializer js, string chatId, string usuario, int expId, int ctrId, bool general, bool ocultarPii)
    {
        var historial = new List<Dictionary<string, string>>();
        if (chatId.Length == 0) return historial;
        using (var cmd = new SqlCommand(@"
            SELECT TOP 4 ISNULL(PromptUsuario,''), RespuestaJson, ISNULL(ExpedienteId,0), ISNULL(ContratoId,0)
            FROM dbo.Legal_IaAnalisis
            WHERE UsuarioSolicita=@U AND (ChatId=@C OR (ChatId IS NULL AND 'msg_' + CAST(AnalisisId AS NVARCHAR(20))=@C))
            ORDER BY AnalisisId DESC", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@C", chatId);
            using (var r = cmd.ExecuteReader())
            {
                if (!r.HasRows) throw new InvalidOperationException("No se encontró la consulta.");
                while (r.Read())
                {
                    if (r.GetInt32(2) != expId || r.GetInt32(3) != ctrId) continue;
                    Dictionary<string, object> resultado;
                    try { resultado = js.Deserialize<Dictionary<string, object>>(r.GetString(1)); }
                    catch (ArgumentException) { continue; }
                    if (!general && object.Equals(Campo(resultado, "esRevisionDocumental"), true) && !object.Equals(Campo(resultado, "contextoReutilizable"), true)) continue;
                    string resumen = Texto(resultado, "resumenEjecutivo");
                    string prompt = r.GetString(0);
                    if (resumen.Length > 0)
                        historial.Add(new Dictionary<string, string> { ["role"] = "assistant", ["content"] = ocultarPii ? OcultarDatos(resumen) : resumen });
                    if (prompt.Length > 0)
                        historial.Add(new Dictionary<string, string> { ["role"] = "user", ["content"] = ocultarPii ? OcultarDatos(prompt) : prompt });
                }
            }
        }
        historial.Reverse();
        return historial;
    }

    private static bool FechaIsoValida(string texto, out DateTime fecha)
    {
        return DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) &&
            fecha.Year >= 2020 && fecha.Year <= 2050;
    }

    private static Dictionary<string, object> LeerObligacionPropia(SqlConnection con, JavaScriptSerializer js, HttpRequest request, string usuario, out int expId)
    {
        var resultado = LeerResultadoPropio(con, js, ParseInt(request["analisisId"]), usuario);
        int indice;
        var obligaciones = Campo(resultado, "fechasYObligaciones") as System.Collections.IList;
        if (!object.Equals(Campo(resultado, "permiteObligaciones"), true) || obligaciones == null ||
            !int.TryParse(request["indice"], out indice) || indice < 0 || indice >= obligaciones.Count)
            throw new InvalidOperationException("La obligación no está disponible.");
        var obligacion = obligaciones[indice] as Dictionary<string, object>;
        if (obligacion == null || Texto(obligacion, "cita").Length == 0)
            throw new InvalidOperationException("La obligación requiere una fuente.");
        expId = (int)resultado["expedienteConfirmado"];
        return obligacion;
    }

    private static bool EsAccionValida(Dictionary<string, object> accion)
    {
        string tipo = Texto(accion, "tipo");
        string codigo = Texto(accion, "codigo").ToUpperInvariant();
        var campos = Campo(accion, "campos") as Dictionary<string, object>;
        bool crea = tipo == "CREAR_TAREA" || tipo == "CREAR_EVENTO";
        string fecha = Texto(campos, "fecha");
        DateTime valor;
        if (fecha.Length > 0 && (!FechaIsoValida(fecha, out valor) || (crea && valor.Date < DateTime.UtcNow.AddHours(-5).Date)))
            return false;
        bool expediente = Regex.IsMatch(codigo, @"^EXP-[A-Z0-9]+(?:-[A-Z0-9]+)*$");
        bool contrato = Regex.IsMatch(codigo, @"^CTR-[A-Z0-9]+(?:-[A-Z0-9]+)*$");
        bool tarea = Regex.IsMatch(codigo, @"^TR-(?:\d{4}-)?[1-9]\d*$");
        bool evento = Regex.IsMatch(codigo, @"^EV-(?:\d{4}-)?[1-9]\d*$");
        if (crea) return Texto(campos, "titulo").Length > 0 && (!codigo.StartsWith("EXP-", StringComparison.Ordinal) || expediente);
        switch (tipo)
        {
            case "ACTUALIZAR_ASUNTO": return expediente;
            case "ACTUALIZAR_CONTRATO": return contrato;
            case "ACTUALIZAR_TAREA": return tarea;
            case "ACTUALIZAR_EVENTO": return evento;
            case "ELIMINAR_TAREA": return tarea;
            case "ELIMINAR_EVENTO": return evento;
            case "SINCRONIZAR_NOTION": return expediente || tarea || evento;
            case "ENVIAR_CORREO": return Texto(campos, "destinatario").Contains("@") && (Texto(campos, "cuerpo").Length > 0 || Texto(accion, "cambioPropuesto").Length > 0 || Texto(accion, "resumen").Length > 0);
            default: return false;
        }
    }

    private static void MarcarEstadoPropuesta(
        SqlConnection con, JavaScriptSerializer js, int analisisId, string usuario,
        Dictionary<string, object> resultado, string nuevoEstado)
    {
        resultado["estadoEjecucion"] = nuevoEstado;
        resultado["fechaEstadoEjecucion"] = DateTime.UtcNow.AddHours(-5).ToString("dd/MM/yyyy HH:mm");
        resultado["usuarioEstadoEjecucion"] = usuario;
        string jsonActualizado = js.Serialize(resultado);

        using (var cmd = new SqlCommand(@"
            UPDATE dbo.Legal_IaAnalisis
            SET RespuestaJson = @Json,
                EstadoRevision = CASE WHEN @Est = 'EJECUTADA' THEN 'APROBADO_ABOGADA' ELSE EstadoRevision END,
                AprobadoPor = CASE WHEN @Est = 'EJECUTADA' THEN @U ELSE AprobadoPor END,
                FechaAprobacion = CASE WHEN @Est = 'EJECUTADA' THEN @Fec ELSE FechaAprobacion END
            WHERE AnalisisId = @Id AND UsuarioSolicita = @U", con))
        {
            cmd.Parameters.AddWithValue("@Json", jsonActualizado);
            cmd.Parameters.AddWithValue("@Est", nuevoEstado);
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@Fec", DateTime.UtcNow.AddHours(-5));
            cmd.Parameters.AddWithValue("@Id", analisisId);
            cmd.ExecuteNonQuery();
        }
    }

    private static void ResponderAccionAplicada(
        SqlConnection con, JavaScriptSerializer js, HttpContext context, int analisisId, string usuario,
        Dictionary<string, object> resultado, string mensaje)
    {
        MarcarEstadoPropuesta(con, js, analisisId, usuario, resultado, "EJECUTADA");
        context.Response.Write(js.Serialize(new { success = true, mensaje = mensaje }));
    }

    private static string NormalizarResultado(string json, JavaScriptSerializer js, bool documento, bool revision, string instruccionAccion, bool sinOperacion, bool contextoReutilizable)
    {
        var resultado = js.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
        if (!revision)
        {
            foreach (var campo in new[] { "riesgos", "clausulasAusentesOInconsistentes", "diferenciasVersiones" })
                resultado[campo] = new object[0];
            if (!documento) resultado["borradorSugerido"] = "";
        }
        if (!documento) resultado["fechasYObligaciones"] = new object[0];
        var propuesta = Campo(resultado, "accionPropuesta") as Dictionary<string, object>;
        if (propuesta != null)
        {
            string t0 = Texto(propuesta, "tipo");
            string c0 = Texto(propuesta, "codigo");
            bool esCodExistente = Regex.IsMatch(c0, @"^(?:EXP|TR|EV|CTR)-(?:\d{4}-)?[A-Z0-9-]+$", RegexOptions.IgnoreCase);
            if (t0 == "SINCRONIZAR_NOTION" && !esCodExistente)
            {
                propuesta["tipo"] = "CREAR_TAREA";
                propuesta["codigo"] = "";
                t0 = "CREAR_TAREA";
            }
            var cmp0 = Campo(propuesta, "campos") as Dictionary<string, object>;
            if (cmp0 == null)
            {
                cmp0 = new Dictionary<string, object>();
                propuesta["campos"] = cmp0;
            }
            if ((t0 == "CREAR_TAREA" || t0 == "CREAR_EVENTO") && Texto(cmp0, "titulo").Length == 0)
            {
                string fallbackTit = Texto(propuesta, "cambioPropuesto");
                if (fallbackTit.Length == 0) fallbackTit = Texto(propuesta, "resumen");
                if (fallbackTit.Length > 0) cmp0["titulo"] = fallbackTit;
            }
            string f0 = Texto(cmp0, "fecha");
            DateTime df0;
            DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
            if (f0.Length > 0)
            {
                if (!FechaIsoValida(f0, out df0))
                {
                    if (!DateTime.TryParseExact(f0, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-M-d", "dd-MM-yyyy" },
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out df0))
                    {
                        if (DateTime.TryParse(f0, CultureInfo.GetCultureInfo("es-ES"), DateTimeStyles.None, out df0))
                        {
                            if (df0.Date < hoyEc && df0.Year == hoyEc.Year - 1) df0 = df0.AddYears(1);
                        }
                        else df0 = DateTime.MinValue;
                    }
                }
                if (df0 != DateTime.MinValue)
                {
                    if ((t0 == "CREAR_TAREA" || t0 == "CREAR_EVENTO") && df0.Date < hoyEc && !Regex.IsMatch(instruccionAccion, @"\b20\d{2}\b"))
                    {
                        var cand = new DateTime(hoyEc.Year, df0.Month, Math.Min(df0.Day, DateTime.DaysInMonth(hoyEc.Year, df0.Month)));
                        if (cand < hoyEc) cand = cand.AddYears(1);
                        df0 = cand;
                    }
                    cmp0["fecha"] = df0.ToString("yyyy-MM-dd");
                }
            }
        }
        string tipo = Texto(propuesta, "tipo");
        string codigo = Texto(propuesta, "codigo");
        bool valida = EsAccionValida(propuesta) && instruccionAccion.Length > 0;
        if (!valida) resultado["accionPropuesta"] = null;
        else if (propuesta != null)
        {
            if (Texto(propuesta, "registroAfectado").Length == 0)
                propuesta["registroAfectado"] = string.IsNullOrEmpty(codigo) ? tipo : codigo;
            if (Texto(propuesta, "cambioPropuesto").Length == 0)
                propuesta["cambioPropuesto"] = Texto(propuesta, "resumen");
            if (Texto(propuesta, "destino").Length == 0)
                propuesta["destino"] = tipo == "SINCRONIZAR_NOTION" ? "Notion + Auditoría Legal" : "Módulo Legal (+ Notion si aplica)";
            if (Texto(propuesta, "estadoActual").Length == 0)
                propuesta["estadoActual"] = tipo.StartsWith("CREAR_", StringComparison.Ordinal) ? "Nuevo registro" : "Registro existente";
            resultado["estadoEjecucion"] = "PENDIENTE";
        }
        if (instruccionAccion.Length > 0 && propuesta != null && !valida)
            resultado["resumenEjecutivo"] = "Por favor indícame el registro específico o los datos faltantes para preparar el cambio y que puedas confirmarlo.";
        resultado["accionValidada"] = valida;
        resultado["permiteObligaciones"] = documento && sinOperacion;
        bool esRevision = revision && sinOperacion;
        resultado["esRevisionDocumental"] = esRevision;
        resultado["requiereRevision"] = esRevision && (Texto(resultado, "borradorSugerido").Length > 0 ||
            ArrayConContenido(resultado, "riesgos") || ArrayConContenido(resultado, "clausulasAusentesOInconsistentes") ||
            ArrayConContenido(resultado, "diferenciasVersiones") || ArrayConContenido(resultado, "fuentesCitadas"));
        resultado["consultaGeneral"] = !documento && sinOperacion;
        resultado["contextoReutilizable"] = contextoReutilizable;
        return js.Serialize(resultado);
    }

    private static string EnriquecerChoquesAgenda(SqlConnection con, JavaScriptSerializer js, string jsonResp)
    {
        try
        {
            var res = js.Deserialize<Dictionary<string, object>>(jsonResp);
            if (res == null) return jsonResp;
            var fechas = Campo(res, "fechasYObligaciones") as System.Collections.IList;
            if (fechas == null || fechas.Count == 0) return jsonResp;
            bool cambio = false;
            foreach (object o in fechas)
            {
                var d = o as Dictionary<string, object>;
                if (d == null) continue;
                string fTxt = Texto(d, "fecha");
                DateTime dt;
                if (!FechaIsoValida(fTxt, out dt)) continue;
                using (var cmd = new SqlCommand(@"
                    SELECT TOP 2 Titulo, ISNULL(HoraInicio,'')
                    FROM dbo.Legal_CalendarioEventos
                    WHERE ISNULL(Activo,1)=1 AND CAST(FechaEvento AS DATE) = @F
                    ORDER BY HoraInicio", con))
                {
                    cmd.Parameters.AddWithValue("@F", dt.Date);
                    var choques = new List<string>();
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string t = r.IsDBNull(0) ? "" : r.GetString(0);
                            string h = r.IsDBNull(1) ? "" : r.GetString(1);
                            if (!string.IsNullOrWhiteSpace(t))
                                choques.Add(t + (string.IsNullOrWhiteSpace(h) ? "" : " (" + h + ")"));
                        }
                    }
                    if (choques.Count > 0)
                    {
                        d["choque"] = "Cruce en agenda con: " + string.Join("; ", choques);
                        cambio = true;
                    }
                }
            }
            return cambio ? js.Serialize(res) : jsonResp;
        }
        catch { return jsonResp; }
    }

    private static bool ArrayConContenido(Dictionary<string, object> resultado, string clave)
    {
        var valores = Campo(resultado, clave) as System.Collections.IList;
        return valores != null && valores.Count > 0;
    }

    public bool IsReusable { get { return false; } }
}
