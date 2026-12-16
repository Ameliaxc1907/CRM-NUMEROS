<%@ Page Title="Tareas y Pendientes - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    protected int TotalTareas = 0;
    protected int TotalPendientes = 0;
    protected int TotalUrgentes = 0;
    protected int TotalCompletadas = 0;
    protected string HtmlFilasTareas = "";
    protected string JsonCatalogos = "{}";
    protected string JsonTareas = "[]";
    protected string JsonFotosResp = "{}";
    protected string JsonPlantillas = "[]";
    protected string JsonReasignaciones = "{}";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        AspxMvc.Legal.Datos.NotionSyncService.ImportarDesdeNotionSiCorresponde(15, 4000);
        CargarTareas();
    }

    private static string Iniciales(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "SA";
        string[] p = nombre.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var clean = new List<string>();
        foreach (string s in p)
        {
            string l = s.Trim('.');
            if (l.Equals("Dra", StringComparison.OrdinalIgnoreCase) || l.Equals("Dr", StringComparison.OrdinalIgnoreCase) || l.Equals("Abg", StringComparison.OrdinalIgnoreCase)) continue;
            clean.Add(l);
        }
        if (clean.Count >= 2) return (clean[0].Substring(0, 1) + clean[1].Substring(0, 1)).ToUpperInvariant();
        if (clean.Count == 1 && clean[0].Length >= 2) return clean[0].Substring(0, 2).ToUpperInvariant();
        return clean.Count == 1 ? clean[0].Substring(0, 1).ToUpperInvariant() : "SA";
    }

    private void CargarTareas()
    {
        var js = new JavaScriptSerializer();
        var expedientes = new List<object>();
        var responsables = new List<string>();
        var tareasJson = new List<object>();
        var sb = new StringBuilder();
        var fotosResp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (SqlCommand cmdInit = new SqlCommand(@"
                    IF COL_LENGTH('dbo.LegalTareas','PasosJson') IS NULL ALTER TABLE dbo.LegalTareas ADD PasosJson NVARCHAR(MAX) NULL;
                    IF OBJECT_ID('dbo.LegalPlantillasTramite', 'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.LegalPlantillasTramite (
                            PlantillaId INT IDENTITY(1,1) PRIMARY KEY,
                            NombreTramite NVARCHAR(150) NOT NULL,
                            PasosJson NVARCHAR(MAX) NOT NULL,
                            FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                        );
                        INSERT INTO dbo.LegalPlantillasTramite (NombreTramite, PasosJson) VALUES
                        ('Cancelación de S.A.S.', '[""Acta de junta de accionistas"",""Certificado de no adeudar al SRI"",""Solicitud en Superintendencia de Compañías"",""Inscripción en Registro Mercantil""]'),
                        ('Devolución de IVA', '[""Recopilar comprobantes y retenciones"",""Cuadrar anexos transaccionales"",""Ingresar solicitud en portal SRI"",""Seguimiento a resolución""]');
                    END", con))
                {
                    cmdInit.ExecuteNonQuery();
                }

                var comCount = new Dictionary<int, int>();
                using (SqlCommand cmdTblCom = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalTareaComentarios', 'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.LegalTareaComentarios (
                            ComentarioId INT IDENTITY(1,1) PRIMARY KEY,
                            TareaId INT NOT NULL,
                            Usuario NVARCHAR(100) NOT NULL,
                            Texto NVARCHAR(1000) NOT NULL,
                            FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                        );
                        CREATE INDEX IX_LegalTareaComentarios_TareaId ON dbo.LegalTareaComentarios (TareaId);
                    END", con))
                {
                    cmdTblCom.ExecuteNonQuery();
                }
                using (SqlCommand cmdCnt = new SqlCommand("SELECT TareaId, COUNT(*) AS Total FROM dbo.LegalTareaComentarios GROUP BY TareaId", con))
                using (SqlDataReader rc = cmdCnt.ExecuteReader())
                {
                    while (rc.Read()) comCount[Convert.ToInt32(rc["TareaId"])] = Convert.ToInt32(rc["Total"]);
                }

                var plantillasList = new List<object>();
                using (SqlCommand cmdPl = new SqlCommand("SELECT PlantillaId, NombreTramite, PasosJson FROM dbo.LegalPlantillasTramite ORDER BY NombreTramite ASC", con))
                using (SqlDataReader rpl = cmdPl.ExecuteReader())
                {
                    while (rpl.Read())
                        plantillasList.Add(new { id = Convert.ToInt32(rpl["PlantillaId"]), nombre = Convert.ToString(rpl["NombreTramite"]), pasosJson = Convert.ToString(rpl["PasosJson"]) });
                }
                JsonPlantillas = js.Serialize(plantillasList);

                var reasigMap = new Dictionary<string, List<object>>();
                using (SqlCommand cmdAud = new SqlCommand("SELECT RegistroId, ISNULL(Detalle,'') AS Detalle, FechaEvento FROM dbo.LegalAuditoria WHERE Entidad = 'LegalTareas' AND Accion = 'REASIGNAR' ORDER BY FechaEvento DESC", con))
                using (SqlDataReader ra = cmdAud.ExecuteReader())
                {
                    while (ra.Read())
                    {
                        string rid = Convert.ToString(ra["RegistroId"]);
                        if (!reasigMap.ContainsKey(rid)) reasigMap[rid] = new List<object>();
                        reasigMap[rid].Add(new { detalle = Convert.ToString(ra["Detalle"]), fecha = Convert.ToDateTime(ra["FechaEvento"]).ToString("dd/MM/yyyy HH:mm") });
                    }
                }
                JsonReasignaciones = js.Serialize(reasigMap);

                using (SqlCommand cmdE = new SqlCommand("SELECT ExpedienteId, CodigoIdentificador, Titulo FROM dbo.LegalExpedientes ORDER BY FechaApertura DESC", con))
                using (SqlDataReader re = cmdE.ExecuteReader())
                {
                    while (re.Read())
                        expedientes.Add(new { id = Convert.ToInt32(re["ExpedienteId"]), texto = Convert.ToString(re["CodigoIdentificador"]) + " · " + Convert.ToString(re["Titulo"]) });
                }

                using (SqlCommand cmdR = new SqlCommand(@"
                    SELECT Nombre, Activo, ISNULL(FotoBase64,'') AS FotoBase64
                    FROM dbo.LegalResponsables
                    WHERE Activo = 1
                    ORDER BY Nombre", con))
                using (SqlDataReader rr = cmdR.ExecuteReader())
                {
                    while (rr.Read())
                    {
                        string n = Convert.ToString(rr["Nombre"]);
                        if (Convert.ToBoolean(rr["Activo"])) responsables.Add(n);
                        string f = Convert.ToString(rr["FotoBase64"]);
                        if (!string.IsNullOrEmpty(n) && !string.IsNullOrEmpty(f)) fotosResp[n] = f;
                    }
                }

                string sql = @"
                    SELECT
                        t.TareaId, t.ExpedienteId, ISNULL(e.CodigoIdentificador,'') AS ExpCodigo,
                        t.SolicitudId, ISNULL(s.CodigoSolicitud,'') AS SolCodigo,
                        t.Titulo, ISNULL(t.Descripcion,'') AS Descripcion,
                        ISNULL(t.Responsable,'') AS Responsable, ISNULL(t.Colaboradoras,'') AS Colaboradoras,
                        t.Prioridad, t.Estado, t.PorcentajeAvance, t.FechaLimite,
                        ISNULL(t.Dependencia,'') AS Dependencia, ISNULL(t.SiguienteAccion,'') AS SiguienteAccion, ISNULL(t.PasosJson,'[]') AS PasosJson
                    FROM dbo.LegalTareas t
                    LEFT JOIN dbo.LegalExpedientes e ON t.ExpedienteId = e.ExpedienteId
                    LEFT JOIN dbo.LegalSolicitudes s ON t.SolicitudId = s.SolicitudId
                    ORDER BY CASE WHEN t.Estado = 'COMPLETADA' THEN 1 ELSE 0 END,
                             CASE WHEN t.Prioridad = 'URGENTE' THEN 0 WHEN t.Prioridad = 'ALTA' THEN 1 ELSE 2 END,
                             t.FechaLimite ASC, t.TareaId DESC";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["TareaId"]);
                        int expId = r["ExpedienteId"] != DBNull.Value ? Convert.ToInt32(r["ExpedienteId"]) : 0;
                        string expCod = Convert.ToString(r["ExpCodigo"]);
                        string solCod = Convert.ToString(r["SolCodigo"]);
                        string tit = Convert.ToString(r["Titulo"]);
                        string desc = Convert.ToString(r["Descripcion"]);
                        string resp = Convert.ToString(r["Responsable"]);
                        string colab = Convert.ToString(r["Colaboradoras"]);
                        string prio = Convert.ToString(r["Prioridad"]).ToUpperInvariant();
                        string est = Convert.ToString(r["Estado"]).ToUpperInvariant();
                        int av = Convert.ToInt32(r["PorcentajeAvance"]);
                        string limIso = r["FechaLimite"] != DBNull.Value ? Convert.ToDateTime(r["FechaLimite"]).ToString("yyyy-MM-dd") : "";
                        string limTxt = r["FechaLimite"] != DBNull.Value ? Convert.ToDateTime(r["FechaLimite"]).ToString("dd/MM/yyyy") : "Por definir";
                        string dep = Convert.ToString(r["Dependencia"]);
                        string sig = Convert.ToString(r["SiguienteAccion"]);

                        TotalTareas++;
                        if (est == "COMPLETADA") TotalCompletadas++;
                        else TotalPendientes++;
                        if (prio == "URGENTE" && est != "COMPLETADA") TotalUrgentes++;

                        tareasJson.Add(new
                        {
                            id = id, expedienteId = expId, titulo = tit, descripcion = desc,
                            responsable = resp, colaboradoras = colab, prioridad = prio,
                            estado = est, avance = av, fechaLimite = limIso, dependencia = dep, siguienteAccion = sig, pasosJson = Convert.ToString(r["PasosJson"])
                        });

                        bool done = (est == "COMPLETADA");
                        string prioBadge = prio == "URGENTE"
                            ? "<span class='prio-pill prio-urg'>Urgente</span>"
                            : (prio == "ALTA" ? "<span class='prio-pill prio-alta'>Alta</span>" : "<span class='prio-pill prio-norm'>Normal</span>");

                        string estLabel = est == "COMPLETADA" ? "Completada" : (est == "EN_PROGRESO" ? "En progreso" : (est == "BLOQUEADA" ? "Bloqueada" : "Pendiente"));
                        string estCls = est == "COMPLETADA" ? "st-fin" : (est == "EN_PROGRESO" ? "st-prog" : (est == "BLOQUEADA" ? "st-bloq" : "st-pend"));

                        string origen = "";
                        if (!string.IsNullOrEmpty(expCod))
                            origen += "<a class='tar-orig' href='FichaAsunto.aspx?id=EXP-" + expId + "'>" + Server.HtmlEncode(expCod) + "</a> ";
                        if (!string.IsNullOrEmpty(solCod))
                            origen += "<span class='tar-sol'>" + Server.HtmlEncode(solCod) + "</span> ";

                        string extra = "";
                        if (!string.IsNullOrEmpty(dep))
                            extra += "<div class='tar-dep'>🔒 Dependencia: " + Server.HtmlEncode(dep) + "</div>";
                        if (!string.IsNullOrEmpty(sig))
                            extra += "<div class='tar-sig'>Siguiente: " + Server.HtmlEncode(sig) + "</div>";

                        string respShow = string.IsNullOrEmpty(resp) ? "Sin asignar" : resp;
                        string optsEst = "<option value='PENDIENTE'" + (est == "PENDIENTE" ? " selected" : "") + ">Pendiente</option>"
                            + "<option value='EN_PROGRESO'" + (est == "EN_PROGRESO" ? " selected" : "") + ">En progreso</option>"
                            + "<option value='BLOQUEADA'" + (est == "BLOQUEADA" ? " selected" : "") + ">Bloqueada</option>"
                            + "<option value='COMPLETADA'" + (est == "COMPLETADA" ? " selected" : "") + ">Completada</option>";
                        int nCom = comCount.ContainsKey(id) ? comCount[id] : 0;
                        int nReasig = reasigMap.ContainsKey(id.ToString()) ? reasigMap[id.ToString()].Count : 0;
                        string icCom = "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2'><path d='M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z'/></svg>";
                        string icRea = "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2'><polyline points='17 1 21 5 17 9'/><path d='M3 11V9a4 4 0 0 1 4-4h14'/><polyline points='7 23 3 19 7 15'/><path d='M21 13v2a4 4 0 0 1-4 4H3'/></svg>";
                        string barCol = est == "COMPLETADA" ? "#059669" : (est == "BLOQUEADA" ? "#FDA4AF" : (est == "EN_PROGRESO" ? "#0A54A9" : "#F59E0B"));

                        string icEdit = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M12 20h9'/><path d='M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z'/></svg>";
                        string icDel = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><polyline points='3 6 5 6 21 6'/><path d='M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2'/></svg>";

                        bool bloq = (est == "BLOQUEADA");
                        string barLockCls = bloq ? " tar-bar-locked" : "";
                        string btnLockAttr = bloq ? " disabled='disabled'" : "";
                        string btnLockCls = bloq ? " is-disabled" : "";
                        sb.Append("<tr data-estado='" + Server.HtmlEncode(est) + "' data-prio='" + Server.HtmlEncode(prio) + "' class='" + (done ? "tar-row-done" : "") + "'>")
                          .Append("<td><div><span class='no-task-code'>TR-" + DateTime.Now.Year + "-" + id.ToString("D3") + "</span> " + prioBadge + "</div><span class='no-task-title'>" + Server.HtmlEncode(tit) + "</span>" + (string.IsNullOrEmpty(origen) ? "" : "<span class='no-task-exp'>" + origen + "</span>") + (string.IsNullOrEmpty(sig) ? "" : (string.Equals(sig, "Todos los pasos completados", StringComparison.OrdinalIgnoreCase) ? "<div class='no-next-action' style='background:#ECFDF5;border-color:#A7F3D0;color:#047857;'>✓ Pasos completados</div>" : "<div class='no-next-action'>→ Siguiente acción: " + Server.HtmlEncode(sig) + "</div>")) + (string.IsNullOrEmpty(dep) ? "" : "<div class='no-blocked-box' style='cursor:pointer;flex-wrap:wrap;' onclick='toggleBloqueo(this)'><svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2'><rect x='3' y='11' width='18' height='11' rx='2' ry='2'/><path d='M7 11V7a5 5 0 0 1 10 0v4'/></svg><span class='bq-head' style='flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;'>Bloqueada: " + Server.HtmlEncode(dep) + "</span><span class='bq-chev'>&#9662;</span><div class='bq-detail' style='display:none;width:100%;margin-top:8px;padding-top:8px;border-top:1px dashed #FECDD3;cursor:default;' onclick='event.stopPropagation()'><div style='font-size:10.5px;font-weight:800;color:#9F1239;letter-spacing:.04em;margin-bottom:4px;'>MOTIVO DEL BLOQUEO</div><div style='font-size:11.5px;color:#BE123C;font-weight:500;margin-bottom:8px;white-space:normal;'>" + Server.HtmlEncode(dep) + "</div><div style='display:flex;gap:6px;flex-wrap:wrap;'><span role='button' tabindex='0' class='no-btn-mini' onclick='resolverBloqueo(" + id + ")'>Marcar como resuelto</span><span role='button' tabindex='0' class='no-btn-mini' onclick='abrirModalTarea(" + id + ")'>Editar dependencia</span></div></div></div>") + "</td>")

                          .Append("<td><div style='display:flex;align-items:center;'>" + (fotosResp.ContainsKey(respShow) ? "<img src='" + HttpUtility.HtmlAttributeEncode(fotosResp[respShow]) + "' alt='' class='no-avatar' style='object-fit:cover;border:1.5px solid #cbd5e1;' />" : "<span class='no-avatar'>" + Server.HtmlEncode(Iniciales(respShow)) + "</span>") + "<strong>" + Server.HtmlEncode(respShow) + "</strong></div>" + (string.IsNullOrEmpty(colab) ? "" : "<div style='margin-top:6px;display:flex;align-items:center;gap:4px;'><span class='no-collab-badge' title='" + Server.HtmlEncode(colab) + "'>" + Server.HtmlEncode(Iniciales(colab)) + "</span><span style='font-size:11px;color:#64748B;'>" + Server.HtmlEncode(colab) + "</span></div>") + "</td>")
                          .Append("<td><strong style='font-variant-numeric:tabular-nums;color:#0F172A;'>" + Server.HtmlEncode(limTxt) + "</strong></td>")
                          .Append("<td><span role='button' tabindex='0' class='no-status-select " + estCls + "' onclick='abrirMenuEstado(event, this, " + id + ")'>" + estLabel + "</span><div class='no-progress-wrap'><div class='tar-bar-bg tar-bar-drag" + barLockCls + "' data-id='" + id + "' onmousedown='iniciarDragAvance(event, this)' ontouchstart='iniciarDragAvance(event, this)'><div class='tar-bar-fill' style='width:" + av + "%;background:" + (bloq ? "#FDA4AF" : barCol) + ";'></div><div class='tar-bar-knob' style='left:" + av + "%;border-color:" + (bloq ? "#E11D48" : barCol) + ";'></div></div><span class='tar-pct'>" + av + "%</span></div></td>")

                          .Append("<td style='white-space:nowrap;text-align:right;'><div style='display:inline-flex;flex-direction:column;align-items:flex-end;gap:6px;'><div style='display:inline-flex;gap:6px;'><span role='button' tabindex='0' class='no-btn-mini' title='Comentarios' onclick='abrirModalComentarios(" + id + ")'>" + icCom + "Comentarios (" + nCom + ")</span><span role='button' tabindex='0' class='no-btn-mini' title='Reasignar' onclick='abrirModalReasignar(" + id + ")'>" + icRea + "Reasignar</span></div><div style='display:inline-flex;gap:6px;align-items:center;'>" + (nReasig > 0 ? "<span role='button' tabindex='0' class='no-badge-reasig' title='Ver historial de reasignaciones' onclick='abrirModalReasignar(" + id + ")'>Reasignada (" + nReasig + ")</span>" : "") + "<span role='button' tabindex='0' class='no-btn-mini' title='Editar' onclick='abrirModalTarea(" + id + ")'>" + icEdit + "</span><span role='button' tabindex='0' class='no-btn-mini' style='color:#dc2626;' title='Eliminar' onclick='eliminarTarea(" + id + ", \"" + HttpUtility.JavaScriptStringEncode(tit) + "\")'>" + icDel + "</span></div></div></td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='7' style='color:#dc2626;padding:20px;'>No se pudieron cargar las tareas. Inténtalo nuevamente.</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr><td colspan='7' style='text-align:center;color:#64748b;padding:34px;'>No hay tareas registradas. Crea una con <strong>＋ Nueva tarea</strong> o convierte una solicitud desde <strong>Solicitudes</strong>.</td></tr>");

        HtmlFilasTareas = sb.ToString();
        JsonCatalogos = js.Serialize(new { expedientes = expedientes, responsables = responsables });
        JsonTareas = js.Serialize(tareasJson);
        JsonFotosResp = js.Serialize(fotosResp);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <style>
        .tar-container { width: 100%; background: #F8FAFC; padding: 16px 20px 24px; box-sizing: border-box; font-family: 'Segoe UI', system-ui, sans-serif; color: #0f172a; }
        .tar-header { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; margin-bottom: 18px; }
        .tar-header h1 { margin: 0; font-size: 1.6rem; font-weight: 800; color: #0F315F; letter-spacing: -.02em; }
        .tar-header p { margin: 4px 0 0; font-size: 13px; color: #64748B; }
        .btn-tar-primary {
            display: inline-flex; align-items: center; gap: 6px; padding: 10px 20px; border-radius: 9999px;
            background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); color: #FFFFFF; font-size: 13px; font-weight: 700;
            cursor: pointer; user-select: none; box-shadow: 0 6px 18px rgba(10, 84, 169, 0.28);
        }
        .btn-tar-primary:hover { filter: brightness(1.08); }

        .tar-kpi-strip { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 18px; }
        .tar-kpi {
            background: #FFFFFF; border-radius: 16px; padding: 16px 18px; border: 1.5px solid #E2E8F0;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04); display: flex; justify-content: space-between; align-items: flex-start; gap: 10px;
            cursor: pointer; transition: transform .15s ease;
        }
        .tar-kpi:hover { transform: translateY(-1px); }
        .tar-kpi--hero { background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); border-color: #0A54A9; box-shadow: 0 10px 24px rgba(15, 49, 95, 0.22); }
        .tar-kpi--hero .tar-kpi-lbl { color: #BAE6FD; }
        .tar-kpi--hero .tar-kpi-num { color: #FFFFFF; }
        .tar-kpi--hero .tar-kpi-sub { color: #E0F2FE; }
        .tar-kpi--hero .tar-kpi-ic { background: rgba(255,255,255,0.16); border: 1px solid rgba(255,255,255,0.28); color: #FFFFFF; }
        .tar-kpi--pend { border-color: #FDE68A; }
        .tar-kpi--pend .tar-kpi-num { color: #B45309; }
        .tar-kpi--pend .tar-kpi-ic { background: #FFFBEB; color: #D97706; }
        .tar-kpi--urg { border-color: #FECACA; }
        .tar-kpi--urg .tar-kpi-num { color: #DC2626; }
        .tar-kpi--urg .tar-kpi-ic { background: #FEF2F2; color: #DC2626; }
        .tar-kpi--done { border-color: #A7F3D0; }
        .tar-kpi--done .tar-kpi-num { color: #047857; }
        .tar-kpi--done .tar-kpi-ic { background: #ECFDF5; color: #059669; }
        .tar-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .tar-kpi-num { font-size: 30px; font-weight: 800; line-height: 1.1; margin-top: 6px; }
        .tar-kpi-sub { font-size: 11.5px; color: #64748B; margin-top: 4px; font-weight: 500; }
        .tar-kpi-ic { width: 34px; height: 34px; border-radius: 9999px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }

        .tar-filters {
            display: flex; flex-wrap: wrap; gap: 10px; align-items: center; margin-bottom: 16px;
            background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 16px; padding: 12px 16px;
        }
        .tar-fpill {
            padding: 6px 14px; border-radius: 9999px; border: 1px solid #E2E8F0; background: #F8FAFC;
            font-size: 12px; font-weight: 600; color: #475569; cursor: pointer; user-select: none;
        }
        .tar-fpill.active { background: #0A54A9; border-color: #0A54A9; color: #FFFFFF; }
        .tar-search {
            flex: 1 1 220px; min-width: 180px; padding: 8px 16px !important; border: 1px solid #CBD5E1 !important;
            border-radius: 9999px !important; font-size: 13px !important; background: #F8FAFC !important; color: #0f172a !important; box-shadow: none !important;
        }

        .tar-card {
            background: #FFFFFF; border-radius: 16px; border: 2px solid rgba(15, 49, 95, 0.15);
            box-shadow: 0 10px 28px rgba(15, 49, 95, 0.06); overflow: hidden; overflow-x: auto;
        }
        .tar-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .tar-table th {
            text-align: left; padding: 13px 16px; font-size: 11px; text-transform: uppercase; letter-spacing: .05em;
            color: #64748B; font-weight: 800; background: linear-gradient(180deg, #F8FAFC 0%, #F1F5F9 100%); border-bottom: 1px solid #E2E8F0;
        }
        .tar-table td { padding: 15px 16px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .tar-table tbody tr:hover { background: #F4F8FF; }
        .tar-table tr:last-child td { border-bottom: none; }
        .tar-row-done .tar-tit { text-decoration: line-through; color: #64748B; }

        .tar-chk {
            width: 22px; height: 22px; border-radius: 9999px; border: 2px solid #CBD5E1; background: #FFFFFF;
            display: inline-flex; align-items: center; justify-content: center; cursor: pointer; font-size: 12px; font-weight: 800; color: #fff; user-select: none;
        }
        .tar-chk.checked { background: #059669; border-color: #059669; }
        .tar-tit { font-weight: 700; color: #0f172a; }
        .tar-orig { display: inline-block; padding: 2px 8px; border-radius: 9999px; background: #EFF6FF; border: 1px solid #BFDBFE; color: #0A54A9; font-size: 11px; font-weight: 700; text-decoration: none; margin-left: 6px; }
        .tar-sol { display: inline-block; padding: 2px 8px; border-radius: 9999px; background: #F3E8FF; color: #7E22CE; font-size: 11px; font-weight: 700; margin-left: 4px; }
        .tar-dep { margin-top: 4px; display: inline-block; padding: 3px 9px; border-radius: 7px; background: #FEF3C7; color: #92400E; font-size: 11.5px; font-weight: 600; }
        .tar-sig { font-size: 11.5px; color: #64748B; margin-top: 3px; }
        .tar-resp-wrap { display: flex; align-items: center; gap: 9px; }
        .tar-av {
            width: 30px; height: 30px; border-radius: 9999px; flex-shrink: 0;
            background: linear-gradient(135deg, #0F315F, #0A54A9); color: #FFFFFF;
            font-size: 11px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center;
        }
        .tar-resp { font-weight: 700; color: #1e293b; font-size: 12.5px; }
        .tar-sub { font-size: 11.5px; color: #64748B; }
        .tar-bar-row { display: flex; align-items: center; gap: 8px; min-width: 110px; }
        .tar-bar-bg { flex: 1; height: 8px; background: #E2E8F0; border-radius: 9999px; position: relative; overflow: visible; }
        .tar-bar-drag { cursor: pointer; user-select: none; touch-action: none; }
        .tar-bar-drag.tar-bar-locked { opacity: .55; cursor: not-allowed !important; background: #FEE2E2 !important; }
        .no-btn-mini.is-disabled, .tar-btn-plus15:disabled { opacity: .48; cursor: not-allowed !important; pointer-events: none; background: #FFF1F2 !important; color: #BE123C !important; border-color: #FECDD3 !important; }
        .tar-bar-knob {
            position: absolute; top: 50%; transform: translate(-50%, -50%);
            width: 14px; height: 14px; border-radius: 9999px; background: #FFFFFF;
            border: 2.5px solid #0A54A9; box-shadow: 0 1px 4px rgba(15, 23, 42, 0.25); cursor: grab;
        }
        .tar-bar-drag:hover .tar-bar-knob { transform: translate(-50%, -50%) scale(1.15); }
        .tar-bar-fill { height: 100%; border-radius: 9999px; }
        .tar-pct { font-size: 11.5px; font-weight: 700; color: #334155; width: 34px; text-align: right; }
        .tar-slider {
            -webkit-appearance: none !important; appearance: none !important; flex: 1; height: 7px !important;
            min-height: 7px !important; border-radius: 9999px !important; outline: none !important;
            cursor: pointer; margin: 0 !important; padding: 0 !important; border: none !important; box-shadow: none !important;
        }
        .tar-slider::-webkit-slider-thumb {
            -webkit-appearance: none; appearance: none; width: 15px; height: 15px; border-radius: 9999px;
            background: #FFFFFF; border: 2.5px solid #0A54A9; box-shadow: 0 1px 4px rgba(15, 23, 42, 0.25);
            cursor: grab; transition: transform .12s ease;
        }
        .tar-slider::-webkit-slider-thumb:hover { transform: scale(1.15); }
        .tar-slider::-moz-range-thumb {
            width: 15px; height: 15px; border-radius: 9999px; background: #FFFFFF;
            border: 2.5px solid #0A54A9; box-shadow: 0 1px 4px rgba(15, 23, 42, 0.25); cursor: grab;
        }

        .prio-pill { display: inline-block; padding: 3px 10px; border-radius: 9999px; font-size: 11px; font-weight: 700; }
        .prio-urg { background: #FEE2E2; color: #B91C1C; }
        .prio-alta { background: #FFEDD5; color: #C2410C; }
        .prio-norm { background: #F1F5F9; color: #475569; }
        .st-pill { display: inline-block; padding: 4px 10px; border-radius: 9999px; font-size: 11px; font-weight: 700; }
        .st-pend { background: #FEF3C7; color: #B45309; }
        .st-prog { background: #DBEAFE; color: #0A54A9; }
        .st-bloq { background: #FEE2E2; color: #B91C1C; }
        .st-fin { background: #DCFCE7; color: #047857; }
        .tar-actions { display: inline-flex; align-items: center; gap: 6px; }
        .btn-ic {
            display: inline-flex; align-items: center; justify-content: center; width: 32px; height: 32px;
            border-radius: 9999px; border: 1px solid #e2e8f0; background: #fff; color: #475569; cursor: pointer; user-select: none;
        }
        .btn-ic:hover { background: #eff6ff; border-color: #bfdbfe; color: #0A54A9; }
        .btn-ic--del:hover { background: #fef2f2; border-color: #fecaca; color: #dc2626; }

        .tar-modal-bg {
            display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0;
            background: linear-gradient(135deg, rgba(15,23,42,.58), rgba(11,51,82,.72));
            backdrop-filter: blur(4px); -webkit-backdrop-filter: blur(4px);
            z-index: 99999; align-items: center; justify-content: center;
        }
        .tar-modal-bg.open { display: flex; }
        .tar-modal {
            background: #fff; border-radius: 16px; width: 94%; max-width: 580px; padding: 22px 24px;
            box-shadow: 0 24px 48px rgba(15,23,42,.3); border: 1px solid #e2e8f0; max-height: 92vh; overflow-y: auto;
        }
        .tar-modal h3 { margin: 0 0 14px; font-size: 17px; font-weight: 800; color: #0F315F; }
        .tar-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 11px; }
        .tar-full { grid-column: 1 / -1; }
        .tar-field label { display: block; font-size: 11.5px; font-weight: 700; color: #475569; margin-bottom: 4px; text-transform: uppercase; letter-spacing: .03em; }
        .tar-input {
            width: 100% !important; box-sizing: border-box !important; padding: 8px 11px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important; font-family: inherit !important;
        }
        .tar-input--err { border-color: #ef4444 !important; background: #fef2f2 !important; }
        .tar-field-err { display: none; color: #dc2626; font-size: 11.5px; font-weight: 600; margin-top: 4px; }
        .tar-field-err.show { display: block; }
        .tar-err-banner { display: none; margin-top: 10px; padding: 9px 12px; border-radius: 9px; background: #fef2f2; border: 1px solid #fecaca; color: #b91c1c; font-size: 12.5px; font-weight: 600; }
        .tar-err-banner.show { display: block; }
        .tar-cselect { position: relative; user-select: none; }
        .tar-cselect-btn {
            display: flex; align-items: center; justify-content: space-between; padding: 8px 11px;
            border: 1px solid #cbd5e1; border-radius: 9px; background: #fff; font-size: 13px; color: #0f172a; cursor: pointer;
        }
        .tar-cselect-list {
            display: none; position: absolute; left: 0; right: 0; top: calc(100% + 4px); background: #fff;
            border: 1px solid #cbd5e1; border-radius: 10px; box-shadow: 0 12px 26px rgba(15,23,42,.16);
            z-index: 100005; max-height: 190px; overflow-y: auto; padding: 4px;
        }
        .tar-cselect.open .tar-cselect-list { display: block; }
        .tar-cselect-opt { padding: 7px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer; }
        .tar-cselect-opt:hover { background: #eff6ff; color: #0A54A9; }
        .tar-cselect-opt.active { background: #dbeafe; color: #0A54A9; font-weight: 700; }
        .tar-modal-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .btn-tar-cancel { padding: 9px 16px; border-radius: 10px; background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; font-size: 13px; font-weight: 600; cursor: pointer; user-select: none; }
        @media (max-width: 900px) { .tar-kpi-strip { grid-template-columns: repeat(2, 1fr); } .tar-grid { grid-template-columns: 1fr; } }
        .tar-tabs { display: flex; gap: 8px; margin-bottom: 16px; flex-wrap: wrap; }
        .tar-tab {
            padding: 8px 18px; border-radius: 9999px; border: 1.5px solid #E2E8F0; background: #FFFFFF;
            font-size: 13px; font-weight: 700; color: #475569; cursor: pointer; user-select: none; transition: all .15s;
        }
        .tar-tab:hover { border-color: #94A3B8; color: #0F315F; }
        .tar-tab.active { background: #0F315F; border-color: #0F315F; color: #FFFFFF; box-shadow: 0 4px 12px rgba(15, 49, 95, 0.2); }
        .md-toolbar { display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 16px; padding: 14px 18px; margin-bottom: 14px; }
        .md-list { display: flex; flex-direction: column; gap: 10px; }
        .md-item { background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 14px; padding: 14px 18px; display: flex; align-items: center; justify-content: space-between; gap: 14px; flex-wrap: wrap; }
        .md-item--urg { border-left: 4px solid #DC2626; }
        .eq-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(270px, 1fr)); gap: 14px; }
        .eq-card { background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 18px; box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04); cursor: pointer; transition: transform .12s, border-color .12s; }
        .eq-card:hover { transform: translateY(-2px); border-color: #0A54A9; }
        .eq-head { display: flex; align-items: center; gap: 12px; margin-bottom: 14px; }
        .eq-stats { display: grid; grid-template-columns: repeat(3, 1fr); gap: 8px; text-align: center; margin-bottom: 12px; }
        .eq-stat { background: #F8FAFC; border-radius: 10px; padding: 8px 6px; }
        .eq-stat-n { font-size: 18px; font-weight: 800; color: #0F315F; }
        .eq-stat-l { font-size: 10.5px; font-weight: 700; color: #64748B; text-transform: uppercase; }
        .tar-modal-actions { flex-wrap: wrap !important; }
        .no-header-actions { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
        .no-segmented { display: inline-flex; background: #E2E8F0; padding: 3px; border-radius: 9999px; }
        .no-seg-btn { border: none; background: transparent; padding: 6px 14px; border-radius: 9999px; font-size: 12px; font-weight: 700; color: #64748B; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center; gap: 5px; }
        .no-seg-btn.active { background: #FFFFFF; color: #0F315F; box-shadow: 0 1px 3px rgba(15,23,42,0.1); }
        .no-btn-secondary { background: #FFFFFF; border: 1px solid #CBD5E1; color: #1E293B; padding: 8px 16px; border-radius: 9999px; font-size: 12px; font-weight: 700; cursor: pointer; display: inline-flex; align-items: center; gap: 6px; }
        .no-btn-secondary:hover { background: #F8FAFC; border-color: #94A3B8; }
        .no-btn-hero { background-color: #084298; background-image: none; border: 1px solid #084298; color: #FFFFFF; padding: 7px 16px; border-radius: 9999px; font-size: 12.5px; font-weight: 700; cursor: pointer; box-shadow: none; display: inline-flex; align-items: center; gap: 5px; transition: background-color .15s ease; }
        .no-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .no-table-card { background: #FFFFFF; border-radius: 16px; border: 1.5px solid rgba(15, 49, 95, 0.14); box-shadow: 0 10px 28px rgba(15, 49, 95, 0.05); overflow: hidden; overflow-x: auto; margin-top: 14px; }
        .no-table { width: 100%; border-collapse: collapse; text-align: left; }
        .no-table thead th { background: #F8FAFC; padding: 12px 16px; font-size: 10.5px; font-weight: 800; text-transform: uppercase; letter-spacing: 0.06em; color: #64748B; border-bottom: 1px solid #E2E8F0; }
        .no-table tbody td { padding: 14px 16px; border-bottom: 1px solid #F1F5F9; vertical-align: top; font-size: 12.5px; color: #1E293B; }
        .no-table tbody tr:hover { background: #F8FAFC; }
        .no-task-code { font-family: monospace; font-size: 11px; font-weight: 700; color: #64748B; background: #F1F5F9; padding: 2px 7px; border-radius: 6px; }
        .no-task-title { font-size: 13.5px; font-weight: 700; color: #0F172A; margin: 5px 0 2px 0; display: block; }
        .no-task-exp { font-size: 11.5px; color: #64748B; display: block; }
        .no-next-action { margin-top: 8px; background: #EFF6FF; border: 1px solid #BFDBFE; color: #0A54A9; padding: 6px 10px; border-radius: 8px; font-size: 11.5px; font-weight: 600; }
        .no-blocked-box { margin-top: 6px; background: #FFF1F2; border: 1px solid #FECDD3; color: #BE123C; padding: 6px 10px; border-radius: 8px; font-size: 11.5px; font-weight: 600; display: flex; align-items: center; gap: 5px; }
        .no-avatar { width: 28px; height: 28px; border-radius: 9999px; background: #0F315F; color: #FFFFFF; font-size: 10.5px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center; margin-right: 6px; flex-shrink: 0; }
        .no-collab-badge { display: inline-flex; align-items: center; justify-content: center; width: 22px; height: 22px; border-radius: 9999px; background: #E0F2FE; color: #0369A1; border: 1.5px solid #FFFFFF; font-size: 9.5px; font-weight: 800; margin-left: -4px; }
        .no-progress-wrap { display: flex; align-items: center; gap: 6px; margin-top: 7px; }
        .no-progress-track { flex: 1; height: 6px; background: #E2E8F0; border-radius: 9999px; overflow: hidden; }
        .no-progress-fill { height: 100%; background: #0A54A9; border-radius: 9999px; }
        .no-btn-mini { background: #FFFFFF; border: 1px solid #CBD5E1; color: #334155; padding: 5px 10px; border-radius: 8px; font-size: 11px; font-weight: 700; cursor: pointer; display: inline-flex; align-items: center; gap: 4px; }
        .no-btn-mini:hover { border-color: #0A54A9; color: #0A54A9; background: #EFF6FF; }
        #appGlobalLoader, .app-global-loader { display: none !important; }
        .swal2-container { z-index: 200000 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="tar-container">
        <div class="tar-header">
            <div>
                <h1>Tareas y Pendientes</h1>
                <p>Responsables, colaboradoras, dependencias bloqueantes, siguiente acción y plantillas editables por trámite.</p>
            </div>
            <div class="no-header-actions">
                <div class="no-segmented">
                    <span role="button" tabindex="0" class="no-seg-btn tar-tab active" data-vista="TODAS" onclick="cambiarVistaTareas('TODAS', this)"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>Toda la Firma</span>
                    <span role="button" tabindex="0" class="no-seg-btn tar-tab" data-vista="MIDIA" onclick="cambiarVistaTareas('MIDIA', this)"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="5"/><line x1="12" y1="1" x2="12" y2="3"/><line x1="12" y1="21" x2="12" y2="23"/><line x1="4.22" y1="4.22" x2="5.64" y2="5.64"/><line x1="18.36" y1="18.36" x2="19.78" y2="19.78"/><line x1="1" y1="12" x2="3" y2="12"/><line x1="21" y1="12" x2="23" y2="12"/></svg>Mi Día</span>
                </div>
                <span role="button" tabindex="0" class="no-btn-secondary tar-tab" data-vista="PLANTILLAS" onclick="cambiarVistaTareas('PLANTILLAS', this)"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>Plantillas de Trámite</span>
                <span role="button" tabindex="0" class="no-btn-secondary" onclick="LegalImport.abrir({ modulo: 'TAREAS', onSuccess: function(){ location.reload(); } })">Importar</span>
                <span role="button" tabindex="0" class="no-btn-hero" onclick="abrirModalTarea(0)"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>Nueva Tarea</span>
            </div>
        </div>

        <div class="tar-kpi-strip">
            <div class="tar-kpi tar-kpi--hero" role="button" tabindex="0" onclick="filtrarPorKpi('ALL')">
                <div>
                    <div class="tar-kpi-lbl">Total tareas</div>
                    <div class="tar-kpi-num"><%= TotalTareas %></div>
                    <div class="tar-kpi-sub">Registradas en el estudio</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--pend" role="button" tabindex="0" onclick="filtrarPorKpi('POR_COMPLETAR')">
                <div>
                    <div class="tar-kpi-lbl">Pendientes</div>
                    <div class="tar-kpi-num"><%= TotalPendientes %></div>
                    <div class="tar-kpi-sub">Por completar</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--urg" role="button" tabindex="0" onclick="filtrarPorKpi('URGENTE')">
                <div>
                    <div class="tar-kpi-lbl">Urgentes</div>
                    <div class="tar-kpi-num"><%= TotalUrgentes %></div>
                    <div class="tar-kpi-sub">Prioridad alta</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--done" role="button" tabindex="0" onclick="filtrarPorKpi('COMPLETADA')">
                <div>
                    <div class="tar-kpi-lbl">Completadas</div>
                    <div class="tar-kpi-num"><%= TotalCompletadas %></div>
                    <div class="tar-kpi-sub">Finalizadas</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><polyline points="20 6 9 17 4 12"/></svg></span>
            </div>
        </div>

        <div class="tar-tabs" style="display:none;">
            <span role="button" tabindex="0" class="tar-tab active" data-vista="TODAS" onclick="cambiarVistaTareas('TODAS', this)">📋 Todas las tareas</span>
            <span role="button" tabindex="0" class="tar-tab" data-vista="MIDIA" onclick="cambiarVistaTareas('MIDIA', this)">☀️ Mi Día</span>
            <span role="button" tabindex="0" class="tar-tab" data-vista="EQUIPO" onclick="cambiarVistaTareas('EQUIPO', this)">👥 Equipo (Vista Jefa)</span>
            <span role="button" tabindex="0" class="tar-tab" data-vista="PLANTILLAS" onclick="cambiarVistaTareas('PLANTILLAS', this)">📑 Plantillas de trámites</span>
        </div>

        <div id="vistaMiDia" style="display:none;">
            <div class="md-toolbar">
                <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                    <strong style="color:#0F315F;font-size:14px;">Pendientes de hoy / urgentes para:</strong>
                    <select id="selMiDiaResp" class="tar-search" style="flex:0 0 auto;min-width:210px;" onchange="renderMiDia()"></select>
                </div>
                <span id="lblMiDiaResumen" style="font-size:12.5px;color:#64748B;font-weight:600;"></span>
            </div>
            <div id="listaMiDia" class="md-list"></div>
        </div>

        <div id="vistaEquipo" style="display:none;">
            <div id="gridEquipo" class="eq-grid"></div>
        </div>

        <div id="vistaPlantillas" style="display:none;">
            <div class="md-toolbar">
                <strong style="color:#0F315F;font-size:14px;">Listas de pasos y requisitos por tipo de trámite</strong>
                <span role="button" tabindex="0" class="btn-tar-primary" style="padding:7px 14px;font-size:12px;" onclick="abrirModalPlantilla(0)">＋ Nueva plantilla</span>
            </div>
            <div id="gridPlantillas" class="eq-grid"></div>
        </div>

        <div id="widgetPapelesInsistir" style="display:none;background:#FFFBEB;border:1px solid #FDE68A;border-radius:14px;padding:12px 16px;margin-bottom:14px;">
            <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:8px;">
                <strong style="font-size:13px;color:#92400E;">Papeles pendientes de terceros por insistir hoy / próximos (<span id="cntPapelesInsistir">0</span>)</strong>
                <span style="font-size:11.5px;color:#B45309;">Haz clic en un expediente para registrar insistencia o adjuntar el documento recibido</span>
            </div>
            <div id="listaPapelesInsistir" style="display:flex;flex-wrap:wrap;gap:8px;"></div>
        </div>

        <div id="vistaTodasWrap">
        <div class="tar-filters">
            <span role="button" tabindex="0" class="tar-fpill active" data-filtro="ALL" onclick="setFiltroTar('ALL', this)">Todas</span>
            <span role="button" tabindex="0" class="tar-fpill" data-filtro="PENDIENTE" onclick="setFiltroTar('PENDIENTE', this)">Pendientes</span>
            <span role="button" tabindex="0" class="tar-fpill" data-filtro="EN_PROGRESO" onclick="setFiltroTar('EN_PROGRESO', this)">En progreso</span>
            <span role="button" tabindex="0" class="tar-fpill" data-filtro="BLOQUEADA" onclick="setFiltroTar('BLOQUEADA', this)">Bloqueadas</span>
            <span role="button" tabindex="0" class="tar-fpill" data-filtro="COMPLETADA" onclick="setFiltroTar('COMPLETADA', this)">Completadas</span>
            <span role="button" tabindex="0" class="tar-fpill" data-filtro="URGENTE" onclick="setFiltroTar('URGENTE', this)">Urgentes</span>
            <input type="text" id="txtBuscarTar" class="tar-search" placeholder="Buscar tarea, expediente, responsable o dependencia..." oninput="aplicarFiltrosTar()" />
        </div>

        <div class="no-table-card">
            <table class="no-table">
                <thead>
                    <tr>

                        <th style="width:38%;">Tarea / Expediente / Siguiente acción</th>
                        <th style="width:16%;">Equipo</th>
                        <th style="width:12%;">Fecha límite</th>
                        <th style="width:18%;">Estado y avance</th>
                        <th style="width:16%;text-align:right;">Acciones y trazabilidad</th>

                    </tr>
                </thead>
                <tbody id="tbodyTareas">
                    <%= HtmlFilasTareas %>
                </tbody>
            </table>
        </div>
        </div>
    </div>

    <div id="modalTarBg" class="tar-modal-bg" onclick="if(event.target!==this){cerrarCSelectsTar(event.target);}else{cerrarCSelectsTar();}">
        <div class="tar-modal">
            <h3 id="lblModalTarTit">Nueva tarea</h3>
            <input type="hidden" id="hdTarId" value="0" />
            <div class="tar-grid">
                <div class="tar-field tar-full">
                    <label>Título de la tarea *</label>
                    <input type="text" id="txtTarTitulo" class="tar-input" maxlength="200" placeholder="Ej. Presentar escrito de contestación" oninput="limpiarErrTar()" />
                    <div id="errTarTitulo" class="tar-field-err">Este campo es obligatorio.</div>
                </div>
                <div class="tar-field tar-full">
                    <label>Expediente asociado (opcional)</label>
                    <div id="csTarExp" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Responsable *</label>
                    <div id="csTarResp" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Colaboradoras</label>
                    <input type="text" id="txtTarColab" class="tar-input" maxlength="150" placeholder="Ej. Asistente Legal" />
                </div>
                <div class="tar-field">
                    <label>Prioridad</label>
                    <div id="csTarPrio" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Estado</label>
                    <div id="csTarEst" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Avance (%)</label>
                    <input type="number" id="txtTarAvance" class="tar-input" min="0" max="100" value="0" oninput="if(this.value!==''){var n=parseInt(this.value,10);if(isNaN(n)||n<0)this.value=0;else if(n>100)this.value=100;}syncEstadoPorAvance(this.value)" />
                </div>
                <div class="tar-field">
                    <label>Fecha límite *</label>
                    <input type="date" id="txtTarLimite" class="tar-input" />
                </div>
                <div class="tar-field tar-full">
                    <label>Dependencia (opcional)</label>
                    <input type="text" id="txtTarDep" class="tar-input" maxlength="150" placeholder="Ej. No se puede presentar hasta recibir poder apostillado" />
                </div>
                <div class="tar-field tar-full">
                    <label>Siguiente acción</label>
                    <input type="text" id="txtTarSig" tabindex="-1" class="tar-input" readonly="readonly" style="background:#F1F5F9 !important;color:#64748B !important;pointer-events:none;user-select:none;" placeholder="Se actualiza automáticamente según el checklist" />
                </div>
            </div>
            <div id="errTarGeneral" class="tar-err-banner"></div>
            <div class="tar-modal-actions">
                <div class="tar-field" style="margin-top:8px;flex-basis:100%;width:100%;">
                    <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;margin-bottom:6px;flex-wrap:wrap;">
                        <label style="margin:0;">Checklist de pasos / requisitos</label>
                        <select id="selAplicarPlantilla" class="tar-input" style="width:auto;padding:4px 10px;font-size:12px;" onchange="aplicarPlantillaATarea(this.value);"></select>
                    </div>
                    <div id="listaPasosTarea" style="display:flex;flex-direction:column;gap:6px;max-height:260px;overflow-y:auto;margin-bottom:6px;"></div>
                </div>
                <span role="button" tabindex="0" class="btn-tar-cancel" onclick="cerrarModalTar()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-tar-primary" onclick="guardarTarea()">Guardar</span>
            </div>
        </div>
    </div>

    <div id="modalDelTarBg" class="tar-modal-bg" onclick="if(event.target===this)cerrarModalDelTar();">
        <div class="tar-modal" style="max-width:390px;">
            <h3>Eliminar tarea</h3>
            <input type="hidden" id="hdDelTarId" value="0" />
            <p id="lblDelTarMsg" style="margin:0;font-size:13.5px;color:#475569;line-height:1.45;"></p>
            <div id="errDelTarGeneral" class="tar-err-banner"></div>
            <div class="tar-modal-actions">
                <span role="button" tabindex="0" class="btn-tar-cancel" onclick="cerrarModalDelTar()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-tar-primary" style="background:linear-gradient(135deg,#dc2626,#b91c1c);box-shadow:0 6px 16px rgba(220,38,38,.25);" onclick="confirmarEliminarTar()">Sí, eliminar</span>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <div id="modalPlantillaBg" class="tar-modal-bg" onclick="if(event.target===this)cerrarModalPlantilla()">
        <div class="tar-modal" style="max-width:500px;">
            <h3 id="titModalPlantilla">Nueva plantilla de trámite</h3>
            <input type="hidden" id="hdPlantillaId" value="0" />
            <div class="tar-field">
                <label>Nombre del trámite *</label>
                <input type="text" id="txtPlantillaNombre" class="tar-input" placeholder="Ej. Cancelación de S.A.S." />
            </div>
            <div class="tar-field">
                <label>Pasos / Requisitos (uno por línea) *</label>
                <textarea id="txtPlantillaPasos" class="tar-input" rows="6" placeholder="Paso 1&#10;Paso 2&#10;Paso 3"></textarea>
            </div>
            <div class="tar-modal-actions">
                <span role="button" tabindex="0" class="btn-tar-cancel" onclick="cerrarModalPlantilla()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-tar-primary" onclick="guardarPlantilla()">Guardar plantilla</span>
            </div>
        </div>
    </div>

    <div id="modalReasignarBg" class="tar-modal-bg" style="z-index:99999;" onclick="if(event.target===this)cerrarModalReasignar()">
        <div class="tar-modal" style="max-width:560px;padding:22px 24px;">
            <div style="display:flex;justify-content:space-between;align-items:flex-start;gap:12px;margin-bottom:12px;">
                <div>
                    <div id="lblReasigSub" style="font-size:11px;font-weight:700;color:#64748B;"></div>
                    <h3 id="lblReasigTit" style="margin:2px 0 0;font-size:16px;color:#0F172A;">Reasignar tarea</h3>
                </div>
                <span role="button" tabindex="0" onclick="cerrarModalReasignar()" style="width:28px;height:28px;border-radius:9999px;border:1px solid #E2E8F0;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;color:#64748B;font-weight:700;">✕</span>
            </div>
            <div style="border-bottom:1px solid #E2E8F0;margin-bottom:14px;display:flex;gap:18px;">
                <span style="font-size:12.5px;font-weight:700;color:#0A54A9;padding-bottom:8px;border-bottom:2px solid #0A54A9;">Reasignar por Ausencia / Historial <span id="lblReasigCnt">(0)</span></span>
            </div>
            <input type="hidden" id="hdReasigTarId" value="0" />
            <div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:14px;padding:14px 16px;margin-bottom:16px;">
                <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:12px;">
                    <span style="font-size:13px;font-weight:700;color:#0F172A;">Responsable actual: <span id="lblReasigActual">Sin asignar</span></span>
                    <span style="background:#DCFCE7;color:#15803D;font-size:11px;font-weight:700;padding:3px 10px;border-radius:9999px;">Historial protegido</span>
                </div>
                <div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-bottom:10px;">
                    <div class="tar-field" style="margin:0;">
                        <label style="font-size:10.5px;">TRANSFERIR A:</label>
                        <select id="selReasigResp" class="tar-input"></select>
                    </div>
                    <div class="tar-field" style="margin:0;">
                        <label style="font-size:10.5px;">MOTIVO: *</label>
                        <input type="text" id="selReasigMotivoTipo" list="dlReasigMotivos" class="tar-input" placeholder="Ej. Ausencia médica, vacaciones o redistribución" />
                        <datalist id="dlReasigMotivos">
                            <option value="Ausencia médica / permiso"></option>
                            <option value="Vacaciones"></option>
                            <option value="Redistribución de carga procesal"></option>
                            <option value="Salida de la firma"></option>
                        </datalist>
                    </div>
                </div>
                <input type="text" id="txtReasigMotivo" class="tar-input" style="margin-bottom:12px;" placeholder="Nota de entrega (ej. Todo el expediente está al día)..." />
                <span role="button" tabindex="0" class="no-btn-hero" style="width:100%;justify-content:center;padding:10px 16px;font-size:13px;" onclick="confirmarReasignar()">Confirmar Reasignación Conservando Historial</span>
            </div>
            <div style="font-size:10.5px;font-weight:800;color:#64748B;letter-spacing:.05em;margin-bottom:8px;">AUDITORÍA DE RESPONSABLES ANTERIORES</div>
            <div id="listaAuditoriaReasig" style="display:flex;flex-direction:column;gap:8px;max-height:150px;overflow-y:auto;"></div>
        </div>
    </div>
    <script>
        window.abrirModalReasignar = function (id) {
            var m = document.getElementById('modalReasignarBg');
            if (!m) return;
            document.getElementById('hdReasigTarId').value = id;
            document.getElementById('selReasigMotivoTipo').value = '';
            document.getElementById('txtReasigMotivo').value = '';
            var tList = window.TAREAS_DATA || [];
            var t = null;
            for (var x = 0; x < tList.length; x++) { if (tList[x].id === id) { t = tList[x]; break; } }
            document.getElementById('lblReasigSub').textContent = 'TR-' + new Date().getFullYear() + '-' + String(id).padStart(3, '0');
            document.getElementById('lblReasigTit').textContent = t ? t.titulo : 'Reasignar tarea';
            document.getElementById('lblReasigActual').textContent = (t && t.responsable) ? t.responsable : 'Sin asignar';
            var sel = document.getElementById('selReasigResp');
            sel.innerHTML = '';
            var lista = (window.CATALOGOS_TAR && window.CATALOGOS_TAR.responsables) ? window.CATALOGOS_TAR.responsables : [];
            for (var i = 0; i < lista.length; i++) {
                var o = document.createElement('option');
                o.value = lista[i];
                o.textContent = lista[i];
                sel.appendChild(o);
            }
            var rMap = window.REASIG_DATA || {};
            var hist = rMap[String(id)] || [];
            document.getElementById('lblReasigCnt').textContent = '(' + hist.length + ')';
            var cont = document.getElementById('listaAuditoriaReasig');
            if (!hist.length) {
                cont.innerHTML = '<div style="font-size:12px;color:#94A3B8;padding:8px 0;">Sin reasignaciones previas registradas.</div>';
            } else {
                var h = '';
                for (var j = 0; j < hist.length; j++) {
                    h += '<div style="background:#FFFFFF;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;display:flex;justify-content:space-between;align-items:flex-start;gap:8px;">' +
                        '<div style="font-size:12px;color:#0F172A;font-weight:700;">' + String(hist[j].detalle || '').replace(/</g, '&lt;') + '</div>' +
                        '<div style="font-size:11px;color:#64748B;white-space:nowrap;">' + String(hist[j].fecha || '').replace(/</g, '&lt;') + '</div>' +
                        '</div>';
                }
                cont.innerHTML = h;
            }
            m.classList.add('open');
            m.style.display = 'flex';
        };
    </script>

    <script>
        var TAR_CAT = <%= JsonCatalogos %>;
        var TAR_LIST = <%= JsonTareas %>;
        var TAREAS_DATA = TAR_LIST;
        var CATALOGOS_TAR = TAR_CAT;
        var tarFiltro = 'ALL';
        var csTarVals = {};

        function renderTarSelect(id, items, val) {
            var wrap = document.getElementById(id);
            if (!wrap) return;
            var sel = items[0] || { val: '', text: 'Seleccionar...' };
            for (var i = 0; i < items.length; i++) {
                if (String(items[i].val) === String(val)) { sel = items[i]; break; }
            }
            csTarVals[id] = sel.val;
            var opts = '';
            for (var j = 0; j < items.length; j++) {
                var act = (String(items[j].val) === String(sel.val)) ? ' active' : '';
                opts += '<div class="tar-cselect-opt' + act + '" data-val="' + String(items[j].val).replace(/"/g, '&quot;') + '" onclick="pickTarSelect(\'' + id + '\', this, event)">' +
                    String(items[j].text).replace(/</g, '&lt;') + '</div>';
            }
            wrap.innerHTML =
                '<div role="button" tabindex="0" class="tar-cselect-btn" onclick="toggleTarSelect(\'' + id + '\', event)">' +
                '  <span class="cs-lbl">' + String(sel.text).replace(/</g, '&lt;') + '</span>' +
                '  <span style="color:#64748b;font-size:11px;">▾</span>' +
                '</div>' +
                '<div class="tar-cselect-list">' + opts + '</div>';
        }

        function toggleTarSelect(id, ev) {
            if (ev) ev.stopPropagation();
            var el = document.getElementById(id);
            var was = el && el.classList.contains('open');
            cerrarCSelectsTar();
            if (el && !was) el.classList.add('open');
        }

        function pickTarSelect(id, opt, ev) {
            if (ev) ev.stopPropagation();
            csTarVals[id] = opt.getAttribute('data-val');
            var wrap = document.getElementById(id);
            if (wrap) {
                wrap.querySelector('.cs-lbl').textContent = opt.textContent;
                var all = wrap.querySelectorAll('.tar-cselect-opt');
                for (var i = 0; i < all.length; i++) all[i].classList.toggle('active', all[i] === opt);
                wrap.classList.remove('open');
                if (id === 'csTarEst') syncAvancePorEstado(opt.getAttribute('data-val'));
            }
        }

        function syncAvancePorEstado(est) {
            var inpAv = document.getElementById('txtTarAvance');
            var listaPasos = document.getElementById('listaPasosTarea');
            if (!inpAv) return;
            var bloq = (est === 'BLOQUEADA');
            inpAv.disabled = bloq;
            inpAv.style.background = bloq ? '#FFF1F2' : '';
            inpAv.style.color = bloq ? '#BE123C' : '';
            if (listaPasos) {
                listaPasos.style.pointerEvents = bloq ? 'none' : 'auto';
                listaPasos.style.opacity = bloq ? '0.55' : '1';
            }
            if (bloq) return;
            var total = (pasosTareaActual || []).length;
            if (est === 'COMPLETADA') {
                inpAv.value = 100;
                if (total) {
                    for (var i = 0; i < total; i++) pasosTareaActual[i].hecho = true;
                    if (typeof renderPasosModal === 'function') renderPasosModal();
                    var sig = document.getElementById('txtTarSig');
                    if (sig) sig.value = 'Todos los pasos completados';
                }
            } else if (est === 'EN_PROGRESO' || est === 'PENDIENTE') {
                var curAv = parseInt(inpAv.value, 10) || 0;
                if (total) {
                    var done = 0;
                    for (var j = 0; j < total; j++) if (pasosTareaActual[j].hecho) done++;
                    if (done === total) {
                        pasosTareaActual[total - 1].hecho = false;
                        done = total - 1;
                        if (typeof renderPasosModal === 'function') renderPasosModal();
                        var sig2 = document.getElementById('txtTarSig');
                        if (sig2) sig2.value = siguientePasoTarea() || '';
                    }
                    inpAv.value = Math.round(done * 100 / total);
                } else if (curAv >= 100) {
                    inpAv.value = (est === 'PENDIENTE') ? 0 : 85;
                }
            }
        }

        function cerrarCSelectsTar(target) {
            var all = document.querySelectorAll('.tar-cselect.open');
            for (var i = 0; i < all.length; i++) {
                if (!target || !all[i].contains(target)) all[i].classList.remove('open');
            }
        }

        function filtrarPorKpi(val) {
            var pill = document.querySelector('.tar-fpill[data-filtro="' + val + '"]');
            setFiltroTar(val, pill);
            var fil = document.querySelector('.tar-filters');
            if (fil) fil.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }

        function setFiltroTar(val, el) {
            tarFiltro = val;
            var btns = document.querySelectorAll('.tar-fpill');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', !!el && btns[i] === el);
            aplicarFiltrosTar();
        }

        function aplicarFiltrosTar() {
            var q = (document.getElementById('txtBuscarTar').value || '').trim().toLowerCase();
            var trs = document.querySelectorAll('#tbodyTareas tr[data-estado]');
            for (var i = 0; i < trs.length; i++) {
                var tr = trs[i];
                var est = tr.getAttribute('data-estado');
                var okF = tarFiltro === 'ALL' ||
                    (tarFiltro === 'POR_COMPLETAR' && est !== 'COMPLETADA') ||
                    (tarFiltro === 'URGENTE' && tr.getAttribute('data-prio') === 'URGENTE' && est !== 'COMPLETADA') ||
                    (est === tarFiltro);
                var okQ = !q || tr.textContent.toLowerCase().indexOf(q) >= 0;
                tr.style.display = (okF && okQ) ? '' : 'none';
            }
        }

        function limpiarErrTar() {
            document.getElementById('txtTarTitulo').classList.remove('tar-input--err');
            document.getElementById('errTarTitulo').classList.remove('show');
            var ban = document.getElementById('errTarGeneral');
            ban.classList.remove('show'); ban.textContent = '';
        }

        function syncEstadoPorAvance(val) {
            var n = parseInt(val, 10);
            if (n === 100) {
                renderTarSelect('csTarEst', [
                    { val: 'PENDIENTE', text: 'Pendiente' },
                    { val: 'EN_PROGRESO', text: 'En progreso' },
                    { val: 'BLOQUEADA', text: 'Bloqueada' },
                    { val: 'COMPLETADA', text: 'Completada' }
                ], 'COMPLETADA');
            }
        }

        function abrirModalTarea(id, prefill) {
            limpiarErrTar();
            var t = null;
            for (var i = 0; i < TAR_LIST.length; i++) { if (TAR_LIST[i].id === id) { t = TAR_LIST[i]; break; } }
            document.getElementById('hdTarId').value = id || 0;
            document.getElementById('lblModalTarTit').textContent = t ? 'Editar tarea' : 'Nueva tarea';
            document.getElementById('txtTarTitulo').value = t ? t.titulo : (prefill && prefill.titulo ? prefill.titulo : '');
            document.getElementById('txtTarColab').value = t ? (t.colaboradoras || '') : '';
            document.getElementById('txtTarAvance').value = t ? t.avance : 0;
            document.getElementById('txtTarLimite').value = t ? (t.fechaLimite || '') : (prefill && prefill.fechaLimite ? prefill.fechaLimite : '');
            document.getElementById('txtTarDep').value = t ? (t.dependencia || '') : '';
            document.getElementById('txtTarSig').value = t ? (t.siguienteAccion || '') : '';

            var expOpts = [{ val: '0', text: '-- Sin expediente --' }];
            (TAR_CAT.expedientes || []).forEach(function (e) { expOpts.push({ val: e.id, text: e.texto }); });
            renderTarSelect('csTarExp', expOpts, t ? t.expedienteId : (prefill && prefill.expedienteId ? prefill.expedienteId : 0));

            var respOpts = [{ val: '', text: '-- Por asignar --' }];
            (TAR_CAT.responsables || []).forEach(function (r) { respOpts.push({ val: r, text: r }); });
            renderTarSelect('csTarResp', respOpts, t ? t.responsable : (prefill && prefill.responsable ? prefill.responsable : ''));

            renderTarSelect('csTarPrio', [
                { val: 'NORMAL', text: 'Normal' },
                { val: 'ALTA', text: 'Alta' },
                { val: 'URGENTE', text: 'Urgente' }
            ], t ? t.prioridad : 'NORMAL');

            renderTarSelect('csTarEst', [
                { val: 'PENDIENTE', text: 'Pendiente' },
                { val: 'EN_PROGRESO', text: 'En progreso' },
                { val: 'BLOQUEADA', text: 'Bloqueada' },
                { val: 'COMPLETADA', text: 'Completada' }
            ], t ? t.estado : 'PENDIENTE');

            cargarPasosModalTarea(t);
            syncAvancePorEstado(t ? t.estado : 'PENDIENTE');
            document.getElementById('modalTarBg').classList.add('open');
        }

        function cerrarModalTar() { cerrarCSelectsTar(); document.getElementById('modalTarBg').classList.remove('open'); }

        function guardarTarea() {
            limpiarErrTar();
            var id = parseInt(document.getElementById('hdTarId').value, 10) || 0;
            var inp = document.getElementById('txtTarTitulo');
            var titulo = (inp.value || '').trim();
            var resp = (csTarVals['csTarResp'] || '').trim();
            var fLim = (document.getElementById('txtTarLimite').value || '').trim();
            var avRaw = (document.getElementById('txtTarAvance').value || '').trim();
            var avance = avRaw === '' ? 0 : parseInt(avRaw, 10);
            var ban = document.getElementById('errTarGeneral');

            if (!titulo) {
                inp.classList.add('tar-input--err');
                document.getElementById('errTarTitulo').classList.add('show');
                inp.focus();
                return;
            }
            if (!resp) {
                ban.textContent = 'Selecciona una abogada o responsable obligatoriamente.';
                ban.classList.add('show');
                return;
            }
            if (!fLim) {
                ban.textContent = 'Selecciona la fecha límite de la tarea.';
                ban.classList.add('show');
                document.getElementById('txtTarLimite').focus();
                return;
            }
            if (isNaN(avance) || avance < 0 || avance > 100) {
                ban.textContent = 'El avance (%) debe estar entre 0 y 100.';
                ban.classList.add('show');
                document.getElementById('txtTarAvance').focus();
                return;
            }
            var estFinal = csTarVals['csTarEst'] || 'PENDIENTE';
            if (pasosTareaActual && pasosTareaActual.length > 0) {
                if (estFinal === 'COMPLETADA') {
                    for (var pi = 0; pi < pasosTareaActual.length; pi++) pasosTareaActual[pi].hecho = true;
                    avance = 100;
                } else {
                    var pDone = 0;
                    for (var pj = 0; pj < pasosTareaActual.length; pj++) if (pasosTareaActual[pj].hecho) pDone++;
                    avance = Math.round(pDone * 100 / pasosTareaActual.length);
                    if (avance === 100) estFinal = 'COMPLETADA';
                }
            } else {
                if (estFinal === 'COMPLETADA') avance = 100;
                else if (avance === 100) estFinal = 'COMPLETADA';
                else if ((estFinal === 'EN_PROGRESO' || estFinal === 'PENDIENTE') && avance >= 100) avance = (estFinal === 'PENDIENTE' ? 0 : 85);
            }
            fetch('GuardarTarea.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: id > 0 ? 'editar' : 'crear',
                    tareaId: id,
                    titulo: titulo,
                    expedienteId: csTarVals['csTarExp'] || 0,
                    responsable: resp,
                    colaboradoras: (document.getElementById('txtTarColab').value || '').trim(),
                    prioridad: csTarVals['csTarPrio'] || 'NORMAL',
                    estado: estFinal,
                    avance: avance,
                    fechaLimite: fLim,
                    dependencia: (document.getElementById('txtTarDep').value || '').trim(),
                    siguienteAccion: (document.getElementById('txtTarSig').value || '').trim(),
                pasosJson: JSON.stringify(pasosTareaActual)
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalTar();
                    if (window.Swal) {
                        Swal.fire({ icon: 'success', title: id > 0 ? 'Tarea actualizada' : 'Tarea creada', timer: 1400, showConfirmButton: false })
                            .then(function () { window.location.reload(); });
                    } else { window.location.reload(); }
                } else {
                    var ban = document.getElementById('errTarGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo guardar la tarea.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errTarGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }

        function toggleTarea(id, completar) {
            fetch('GuardarTarea.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: 'toggle',
                    tareaId: id,
                    estado: completar ? 'COMPLETADA' : 'PENDIENTE',
                    avance: completar ? 100 : 0
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    if (completar) preguntarSiguienteActividad(id);
                    else window.location.reload();
                }
            });
        }

        function eliminarTarea(id, tit) {
            document.getElementById('hdDelTarId').value = id;
            document.getElementById('lblDelTarMsg').innerHTML = '¿Deseas eliminar la tarea <strong>' + String(tit).replace(/</g, '&lt;') + '</strong>?';
            var ban = document.getElementById('errDelTarGeneral');
            ban.classList.remove('show'); ban.textContent = '';
            document.getElementById('modalDelTarBg').classList.add('open');
        }

        function cerrarModalDelTar() { document.getElementById('modalDelTarBg').classList.remove('open'); }

        function confirmarEliminarTar() {
            var id = parseInt(document.getElementById('hdDelTarId').value, 10) || 0;
            fetch('GuardarTarea.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'eliminar', tareaId: id })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalDelTar();
                    if (window.Swal) {
                        Swal.fire({ icon: 'success', title: 'Tarea eliminada', timer: 1400, showConfirmButton: false })
                            .then(function () { window.location.reload(); });
                    } else { window.location.reload(); }
                } else {
                    var ban = document.getElementById('errDelTarGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo eliminar la tarea.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errDelTarGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }
        function aplicarAvanceVisual(bar, val, est) {
            var estado = est;
            if (!estado && bar && bar.getAttribute) {
                var tid = parseInt(bar.getAttribute('data-id'), 10) || 0;
                var tObj = typeof buscarTareaPorId === 'function' ? buscarTareaPorId(tid) : null;
                if (tObj && tObj.estado === 'BLOQUEADA') estado = 'BLOQUEADA';
            }
            if (!estado) estado = val >= 100 ? 'COMPLETADA' : (val > 0 ? 'EN_PROGRESO' : 'PENDIENTE');
            var col = estado === 'COMPLETADA' ? '#059669' : (estado === 'BLOQUEADA' ? '#FDA4AF' : (val > 0 || estado === 'EN_PROGRESO' ? '#0A54A9' : '#F59E0B'));
            var knobCol = estado === 'BLOQUEADA' ? '#E11D48' : col;
            var fill = bar.querySelector('.tar-bar-fill');
            var knob = bar.querySelector('.tar-bar-knob');
            var pct = bar.parentNode.querySelector('.tar-pct');
            if (fill) { fill.style.width = val + '%'; fill.style.background = col; }
            if (knob) { knob.style.left = val + '%'; knob.style.borderColor = knobCol; }
            if (pct) pct.textContent = val + '%';
        }

        function iniciarDragAvance(ev, bar) {
            if (bar.classList.contains('tar-bar-locked')) return;
            ev.preventDefault();
            var id = parseInt(bar.getAttribute('data-id'), 10) || 0;
            var tChk = typeof buscarTareaPorId === 'function' ? buscarTareaPorId(id) : null;
            if (tChk && tChk.estado === 'BLOQUEADA') return;
            var ultimoVal = 0;
            function calc(e) {
                var clientX = (e.touches && e.touches.length) ? e.touches[0].clientX : e.clientX;
                var rect = bar.getBoundingClientRect();
                var p = Math.round(((clientX - rect.left) / rect.width) * 100);
                ultimoVal = Math.max(0, Math.min(100, p));
                aplicarAvanceVisual(bar, ultimoVal);
            }
            calc(ev);
            function onMove(e) { calc(e); }
            function onUp() {
                document.removeEventListener('mousemove', onMove);
                document.removeEventListener('mouseup', onUp);
                document.removeEventListener('touchmove', onMove);
                document.removeEventListener('touchend', onUp);
                if (id > 0) guardarAvanceTarea(id, { value: ultimoVal });
            }
            document.addEventListener('mousemove', onMove);
            document.addEventListener('mouseup', onUp);
            document.addEventListener('touchmove', onMove);
            document.addEventListener('touchend', onUp);
        }

        function guardarAvanceTarea(id, el) {
            var val = Math.max(0, Math.min(100, parseInt(el.value, 10) || 0));
            var t = typeof buscarTareaPorId === 'function' ? buscarTareaPorId(id) : null;
            var nuevoEst = val >= 100 ? 'COMPLETADA' : (val > 0 ? (t && t.estado === 'BLOQUEADA' ? 'BLOQUEADA' : 'EN_PROGRESO') : (t && t.estado === 'BLOQUEADA' ? 'BLOQUEADA' : 'PENDIENTE'));
            if (t) {
                t.avance = val;
                t.estado = nuevoEst;
                if (typeof actualizarFilaTarea === 'function') actualizarFilaTarea(id);
            }
            if (typeof enviarSilencioso === 'function') {
                enviarSilencioso('GuardarTarea.ashx', { accion: 'toggle', tareaId: id, estado: nuevoEst, avance: val });
            } else if (navigator.sendBeacon) {
                navigator.sendBeacon('GuardarTarea.ashx', new Blob([JSON.stringify({ accion: 'toggle', tareaId: id, estado: nuevoEst, avance: val })], { type: 'application/json; charset=utf-8' }));
            }
            if (nuevoEst === 'COMPLETADA' && typeof preguntarSiguienteActividad === 'function') preguntarSiguienteActividad(id);
        }
        var FOTOS_RESP = <%= JsonFotosResp %> || {};

        function escHtml(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        function iniNombre(n) {
            var p = (n || '').trim().split(/\s+/);
            return p.length >= 2 ? (p[0][0] + p[1][0]).toUpperCase() : ((n || 'SA').substring(0, 2).toUpperCase());
        }

        function cambiarVistaTareas(vista, btn) {
            var tabs = document.querySelectorAll('.tar-tab');
            for (var i = 0; i < tabs.length; i++) tabs[i].classList.remove('active');
            if (btn) btn.classList.add('active');
            document.getElementById('vistaTodasWrap').style.display = vista === 'TODAS' ? 'block' : 'none';
            document.getElementById('vistaMiDia').style.display = vista === 'MIDIA' ? 'block' : 'none';
            document.getElementById('vistaEquipo').style.display = vista === 'EQUIPO' ? 'block' : 'none';
            document.getElementById('vistaPlantillas').style.display = vista === 'PLANTILLAS' ? 'block' : 'none';
            if (vista === 'MIDIA') {
                poblarSelectMiDia();
                renderMiDia();
            } else if (vista === 'EQUIPO') {
                renderEquipo();
            } else if (vista === 'PLANTILLAS') {
                renderPlantillas();
            }
        }

        function poblarSelectMiDia() {
            var sel = document.getElementById('selMiDiaResp');
            if (!sel || sel.options.length > 0) return;
            var optAll = document.createElement('option');
            optAll.value = '';
            optAll.textContent = '-- Todas las abogadas --';
            sel.appendChild(optAll);
            var lista = (CATALOGOS_TAR && CATALOGOS_TAR.responsables) ? CATALOGOS_TAR.responsables : [];
            for (var i = 0; i < lista.length; i++) {
                var o = document.createElement('option');
                o.value = lista[i];
                o.textContent = lista[i];
                sel.appendChild(o);
            }
        }

        function renderMiDia() {
            var resp = (document.getElementById('selMiDiaResp') || {}).value || '';
            var hoy = new Date();
            hoy.setHours(23, 59, 59, 999);
            var items = [];
            for (var i = 0; i < TAREAS_DATA.length; i++) {
                var t = TAREAS_DATA[i];
                if (t.estado === 'COMPLETADA') continue;
                if (resp && (t.responsable || '').toLowerCase() !== resp.toLowerCase()) continue;
                var esHoyOVencida = false;
                if (t.fechaLimite) {
                    var f = new Date(t.fechaLimite + 'T00:00:00');
                    if (f <= hoy) esHoyOVencida = true;
                }
                if (esHoyOVencida || t.prioridad === 'URGENTE' || t.estado === 'EN_PROGRESO') {
                    items.push(t);
                }
            }
            document.getElementById('lblMiDiaResumen').textContent = items.length + ' tarea(s) prioritaria(s)';
            var cont = document.getElementById('listaMiDia');
            if (!items.length) {
                cont.innerHTML = "<div class='md-item' style='justify-content:center;color:#64748b;'>🎉 No hay pendientes urgentes o para hoy.</div>";
                return;
            }
            var html = '';
            for (var j = 0; j < items.length; j++) {
                var it = items[j];
                var urgCls = it.prioridad === 'URGENTE' ? ' md-item--urg' : '';
                html += "<div class='md-item" + urgCls + "'>" +
                    "<div><div style='font-weight:700;color:#0F315F;font-size:14px;'>" + escHtml(it.titulo) + "</div>" +
                    "<div style='font-size:12px;color:#64748B;margin-top:3px;'>Responsable: <strong>" + escHtml(it.responsable || 'Sin asignar') + "</strong> · Avance: <strong>" + (it.avance || 0) + "%</strong>" + (it.fechaLimite ? " · Límite: " + escHtml(it.fechaLimite) : "") + "</div></div>" +
                    "<div style='display:flex;gap:8px;align-items:center;'>" +
                    "<span class='btn-ic' title='Editar' onclick='abrirModalTarea(" + it.id + ")'>✏️</span>" +
                    "</div></div>";
            }
            cont.innerHTML = html;
        }

        function renderEquipo() {
            var mapa = {};
            var lista = (CATALOGOS_TAR && CATALOGOS_TAR.responsables) ? CATALOGOS_TAR.responsables : [];
            for (var i = 0; i < lista.length; i++) {
                mapa[lista[i]] = { nombre: lista[i], pend: 0, urg: 0, done: 0, total: 0 };
            }
            for (var j = 0; j < TAREAS_DATA.length; j++) {
                var t = TAREAS_DATA[j];
                var r = t.responsable || 'Sin asignar';
                if (!mapa[r]) mapa[r] = { nombre: r, pend: 0, urg: 0, done: 0, total: 0 };
                mapa[r].total++;
                if (t.estado === 'COMPLETADA') mapa[r].done++;
                else mapa[r].pend++;
                if (t.prioridad === 'URGENTE' && t.estado !== 'COMPLETADA') mapa[r].urg++;
            }
            var html = '';
            for (var k in mapa) {
                if (!mapa.hasOwnProperty(k)) continue;
                var m = mapa[k];
                var foto = FOTOS_RESP[m.nombre] || '';
                var av = foto
                    ? "<img src='" + escHtml(foto) + "' style='width:42px;height:42px;border-radius:9999px;object-fit:cover;border:1.5px solid #cbd5e1;' />"
                    : "<span class='tar-av' style='width:42px;height:42px;font-size:13px;'>" + escHtml(iniNombre(m.nombre)) + "</span>";
                var pctDone = m.total > 0 ? Math.round((m.done / m.total) * 100) : 0;
                html += "<div class='eq-card' onclick=\"filtrarPorAbogadaEquipo('" + escHtml(m.nombre).replace(/'/g, "\\'") + "')\">" +
                    "<div class='eq-head'>" + av + "<div><div style='font-weight:800;color:#0F315F;font-size:14.5px;'>" + escHtml(m.nombre) + "</div><div style='font-size:12px;color:#64748B;'>" + m.total + " tarea(s) asignadas</div></div></div>" +
                    "<div class='eq-stats'>" +
                    "<div class='eq-stat'><div class='eq-stat-n'>" + m.pend + "</div><div class='eq-stat-l'>Activas</div></div>" +
                    "<div class='eq-stat'><div class='eq-stat-n' style='color:#DC2626;'>" + m.urg + "</div><div class='eq-stat-l'>Urgentes</div></div>" +
                    "<div class='eq-stat'><div class='eq-stat-n' style='color:#059669;'>" + m.done + "</div><div class='eq-stat-l'>Listas</div></div>" +
                    "</div>" +
                    "<div style='font-size:11px;color:#64748B;display:flex;justify-content:space-between;margin-bottom:4px;'><span>Cumplimiento</span><span>" + pctDone + "%</span></div>" +
                    "<div style='height:6px;background:#E2E8F0;border-radius:9999px;overflow:hidden;'><div style='height:100%;width:" + pctDone + "%;background:#0A54A9;'></div></div>" +
                    "</div>";
            }
            document.getElementById('gridEquipo').innerHTML = html || "<div style='color:#64748B;'>No hay responsables registrados.</div>";
        }

        function filtrarPorAbogadaEquipo(nombre) {
            var tabTodas = document.querySelector('.tar-tab[data-vista="TODAS"]');
            cambiarVistaTareas('TODAS', tabTodas);
            var bus = document.getElementById('txtBuscarTar');
            if (bus) {
                bus.value = nombre === 'Sin asignar' ? '' : nombre;
                aplicarFiltrosTar();
            }
        }
        var PLANTILLAS_DATA = <%= JsonPlantillas %> || [];
        var pasosTareaActual = [];

        function cargarPasosModalTarea(t) {
            var sel = document.getElementById('selAplicarPlantilla');
            if (sel) {
                sel.innerHTML = '<option value="">-- Aplicar plantilla --</option>';
                for (var i = 0; i < PLANTILLAS_DATA.length; i++) {
                    var o = document.createElement('option');
                    o.value = PLANTILLAS_DATA[i].id;
                    o.textContent = PLANTILLAS_DATA[i].nombre;
                    sel.appendChild(o);
                }
            }
            pasosTareaActual = [];
            if (t && t.pasosJson) {
                try { pasosTareaActual = JSON.parse(t.pasosJson) || []; } catch (e) { pasosTareaActual = []; }
            }
            renderPasosTarea();
        }

        function aplicarPlantillaATarea(pid) {
            if (!pid) return;
            var cont = document.getElementById('listaPasosTarea');
            if (cont) cont.innerHTML = '<div style="font-size:12px;color:#0A54A9;font-weight:600;padding:8px 0;">⏳ Cargando próximos pasos...</div>';
            setTimeout(function () {
                pasosTareaActual = [];
                for (var i = 0; i < PLANTILLAS_DATA.length; i++) {
                    if (String(PLANTILLAS_DATA[i].id) === String(pid)) {
                        try {
                            var arr = JSON.parse(PLANTILLAS_DATA[i].pasosJson) || [];
                            for (var j = 0; j < arr.length; j++) {
                                var txt = typeof arr[j] === 'string' ? arr[j] : (arr[j].texto || '');
                                if (txt) pasosTareaActual.push({ texto: txt, hecho: false });
                            }
                        } catch (e) { }
                        break;
                    }
                }
                renderPasosTarea();
            }, 250);
        }

        function agregarPasoManual() {
            var inp = document.getElementById('txtNuevoPasoTar');
            var txt = (inp && inp.value || '').trim();
            if (!txt) return;
            pasosTareaActual.push({ texto: txt, hecho: false });
            inp.value = '';
            renderPasosTarea();
        }

        function togglePasoTarea(idx) {
            if (pasosTareaActual[idx]) {
                pasosTareaActual[idx].hecho = !pasosTareaActual[idx].hecho;
                renderPasosTarea();
            }
        }

        function quitarPasoTarea(idx) {
            pasosTareaActual.splice(idx, 1);
            renderPasosTarea();
        }

        function renderPasosTarea() {
            var cont = document.getElementById('listaPasosTarea');
            if (!cont) return;
            if (!pasosTareaActual.length) {
                cont.innerHTML = '<div style="font-size:12px;color:#94a3b8;padding:4px 0;">Sin pasos aún. Aplica una plantilla o agrega uno manual.</div>';
                return;
            }
            var html = '';
            for (var i = 0; i < pasosTareaActual.length; i++) {
                var p = pasosTareaActual[i];
                html += '<div style="display:flex;align-items:center;gap:8px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:6px 10px;">' +
                    '<input type="checkbox" ' + (p.hecho ? 'checked' : '') + ' onchange="togglePasoTarea(' + i + ')" style="cursor:pointer;" />' +
                    '<span style="flex:1;font-size:12.5px;' + (p.hecho ? 'text-decoration:line-through;color:#94a3b8;' : 'color:#1e293b;') + '">' + escHtml(p.texto) + '</span>' +
                    '<span role="button" tabindex="0" onclick="quitarPasoTarea(' + i + ')" style="color:#dc2626;cursor:pointer;font-size:12px;font-weight:700;">✕</span>' +
                    '</div>';
            }
            cont.innerHTML = html;
        }

        function renderPlantillas() {
            var cont = document.getElementById('gridPlantillas');
            if (!cont) return;
            var html = '';
            for (var i = 0; i < PLANTILLAS_DATA.length; i++) {
                var pl = PLANTILLAS_DATA[i];
                var pasos = [];
                try { pasos = JSON.parse(pl.pasosJson) || []; } catch (e) { }
                var lis = '';
                for (var j = 0; j < pasos.length; j++) lis += '<li style="margin-bottom:3px;">' + escHtml(pasos[j]) + '</li>';
                html += '<div class="eq-card" style="cursor:default;">' +
                    '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;">' +
                    '<strong style="color:#0F315F;font-size:14.5px;">' + escHtml(pl.nombre) + '</strong>' +
                    '<div style="display:flex;gap:6px;">' +
                    '<span class="btn-ic" title="Editar" onclick="abrirModalPlantilla(' + pl.id + ')">✏️</span>' +
                    '<span class="btn-ic btn-ic--del" title="Eliminar" onclick="eliminarPlantilla(' + pl.id + ')">🗑️</span>' +
                    '</div></div>' +
                    '<ul style="margin:0;padding-left:18px;font-size:12.5px;color:#475569;">' + lis + '</ul>' +
                    '</div>';
            }
            cont.innerHTML = html || '<div style="color:#64748b;">No hay plantillas registradas.</div>';
        }

        function abrirModalPlantilla(id) {
            document.getElementById('hdPlantillaId').value = id || 0;
            var pl = null;
            for (var i = 0; i < PLANTILLAS_DATA.length; i++) { if (PLANTILLAS_DATA[i].id === id) { pl = PLANTILLAS_DATA[i]; break; } }
            document.getElementById('titModalPlantilla').textContent = pl ? 'Editar plantilla' : 'Nueva plantilla de trámite';
            document.getElementById('txtPlantillaNombre').value = pl ? pl.nombre : '';
            var pasos = [];
            if (pl) { try { pasos = JSON.parse(pl.pasosJson) || []; } catch (e) { } }
            document.getElementById('txtPlantillaPasos').value = pasos.join('\n');
            document.getElementById('modalPlantillaBg').classList.add('open');
        }

        function cerrarModalPlantilla() { document.getElementById('modalPlantillaBg').classList.remove('open'); }

        function guardarPlantilla() {
            var id = parseInt(document.getElementById('hdPlantillaId').value, 10) || 0;
            var nombre = (document.getElementById('txtPlantillaNombre').value || '').trim();
            var raw = (document.getElementById('txtPlantillaPasos').value || '').split(/\r?\n/);
            var pasos = [];
            for (var i = 0; i < raw.length; i++) { var s = raw[i].trim(); if (s) pasos.push(s); }
            if (!nombre || !pasos.length) {
                if (window.Swal) Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Ingresa el nombre y al menos un paso.' });
                return;
            }
            fetch('GuardarPlantilla.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: id > 0 ? 'editar' : 'crear', plantillaId: id, nombre: nombre, pasosJson: JSON.stringify(pasos) })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) window.location.reload();
                else if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        }

        /* ===== Drawer deslizante: Plantillas de Pasos y Requisitos ===== */
        var drawerPlIdx = 0;
        var drawerPasos = [];

        function ensureDrawerPl() {
            if (document.getElementById('drawerPlBg')) return;
            var st = document.createElement('style');
            st.textContent =
                '.swal2-container{z-index:200000 !important;}' +
                '.dpl-bg{position:fixed;top:0;left:0;right:0;bottom:0;background:rgba(15,23,42,.5);-webkit-backdrop-filter:blur(2px);backdrop-filter:blur(2px);z-index:100000;opacity:0;pointer-events:none;transition:opacity .25s ease;}' +
                '.dpl-bg.open{opacity:1;pointer-events:auto;}' +
                '.dpl-panel{position:absolute;top:0;right:0;height:100%;width:440px;max-width:100%;background:#fff;box-shadow:-12px 0 40px rgba(15,23,42,.28);transform:translateX(100%);transition:transform .28s ease;display:flex;flex-direction:column;font-family:"Plus Jakarta Sans","Segoe UI",sans-serif;}' +
                '.dpl-bg.open .dpl-panel{transform:translateX(0);}' +
                '.dpl-head{padding:20px 24px 14px;border-bottom:1px solid #E2E8F0;display:flex;justify-content:space-between;align-items:flex-start;gap:12px;}' +
                '.dpl-kicker{font-size:10.5px;font-weight:800;letter-spacing:.06em;color:#0A54A9;text-transform:uppercase;}' +
                '.dpl-title{margin:4px 0 0;font-size:19px;font-weight:800;color:#0F172A;}' +
                '.dpl-close{width:30px;height:30px;border-radius:9999px;border:1px solid #E2E8F0;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;color:#64748B;font-weight:700;flex-shrink:0;}' +
                '.dpl-close:hover{background:#F1F5F9;}' +
                '.dpl-tabs{display:flex;flex-wrap:wrap;gap:8px;padding:14px 24px 4px;}' +
                '.dpl-tab{padding:6px 14px;border-radius:9999px;background:#F1F5F9;color:#475569;font-size:12px;font-weight:700;cursor:pointer;user-select:none;border:1px solid #E2E8F0;}' +
                '.dpl-tab.active{background:#0F315F;border-color:#0F315F;color:#fff;}' +
                '.dpl-tab--new{background:#fff;color:#0A54A9;border:1px dashed #93C5FD;}' +
                '.dpl-body{flex:1;overflow-y:auto;padding:10px 24px 8px;}' +
                '.dpl-resumen{background:#EFF6FF;border:1px solid #BFDBFE;border-radius:14px;padding:12px 14px;margin-bottom:12px;}' +
                '.dpl-step{display:flex;align-items:flex-start;gap:10px;background:#fff;border:1.5px solid #E2E8F0;border-radius:12px;padding:11px 12px;margin-bottom:9px;}' +
                '.dpl-step.done{background:#F0FDF4;border-color:#A7F3D0;}' +
                '.dpl-step.done .dpl-txt{text-decoration:line-through;color:#94A3B8;}' +
                '.dpl-txt{font-size:13px;font-weight:600;color:#0F172A;}' +
                '.dpl-req{font-size:10.5px;font-weight:700;color:#B45309;margin-top:3px;}' +
                '.dpl-ic{cursor:pointer;color:#94A3B8;font-size:13px;padding:2px 4px;user-select:none;}' +
                '.dpl-ic:hover{color:#0A54A9;}' +
                '.dpl-foot{border-top:1px solid #E2E8F0;padding:14px 24px 18px;background:#fff;}' +
                '.dpl-add{display:flex;gap:8px;margin-bottom:12px;}' +
                '.dpl-inp{flex:1;border:1px solid #CBD5E1;border-radius:10px;padding:8px 12px;font-size:12.5px;outline:none;}' +
                '.dpl-btn{background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%);color:#fff;border-radius:9999px;padding:8px 16px;font-size:12px;font-weight:700;cursor:pointer;white-space:nowrap;user-select:none;}' +
                '.dpl-btn--ghost{background:#fff;color:#BE123C;border:1px solid #FECDD3;}';
            document.head.appendChild(st);

            var bg = document.createElement('div');
            bg.id = 'drawerPlBg';
            bg.className = 'dpl-bg';
            bg.innerHTML =
                '<aside class="dpl-panel">' +
                '<div class="dpl-head"><div><div class="dpl-kicker">Checklist editable por trámite</div><h3 class="dpl-title">Plantillas de Pasos y Requisitos</h3></div>' +
                '<span role="button" tabindex="0" class="dpl-close" onclick="cerrarDrawerPlantillas()">&#10005;</span></div>' +
                '<div id="dplTabs" class="dpl-tabs"></div>' +
                '<div class="dpl-body"><div id="dplResumen"></div><div id="dplLista"></div></div>' +
                '<div class="dpl-foot">' +
                '<div style="font-size:11.5px;font-weight:700;color:#334155;margin-bottom:6px;">Agregar nuevo paso o requisito:</div>' +
                '<div class="dpl-add"><input type="text" id="dplNuevoPaso" class="dpl-inp" placeholder="Ej. Adjuntar certificado bancario actualizado..." />' +
                '<span role="button" tabindex="0" class="dpl-btn" onclick="agregarPasoDrawer()">+ Agregar</span></div>' +
                '<div style="display:flex;justify-content:space-between;gap:8px;">' +
                '<span role="button" tabindex="0" class="dpl-btn dpl-btn--ghost" onclick="eliminarPlantillaDrawer()">Eliminar plantilla</span>' +
                '<span role="button" tabindex="0" class="dpl-btn" onclick="guardarPlantillaDrawer()">Guardar plantilla</span></div>' +
                '</div></aside>';
            bg.addEventListener('click', function (e) { if (e.target === bg) cerrarDrawerPlantillas(); });
            document.body.appendChild(bg);
            var inp = document.getElementById('dplNuevoPaso');
            if (inp) inp.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); agregarPasoDrawer(); } });
        }

        function cargarPasosDrawer() {
            drawerPasos = [];
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            if (!pl) return;
            var arr = [];
            try { arr = JSON.parse(pl.pasosJson) || []; } catch (e) { arr = []; }
            for (var i = 0; i < arr.length; i++) {
                var tx = (typeof arr[i] === 'string') ? arr[i] : (arr[i].texto || '');
                if (tx) drawerPasos.push({ texto: tx, hecho: false });
            }
        }

        function abrirDrawerPlantillas() {
            ensureDrawerPl();
            if (drawerPlIdx >= PLANTILLAS_DATA.length) drawerPlIdx = 0;
            cargarPasosDrawer();
            renderDrawerPl();
            var bg = document.getElementById('drawerPlBg');
            setTimeout(function () { bg.classList.add('open'); }, 10);
        }

        function cerrarDrawerPlantillas() {
            var bg = document.getElementById('drawerPlBg');
            if (bg) bg.classList.remove('open');
        }

        function seleccionarPlantillaDrawer(i) {
            drawerPlIdx = i;
            cargarPasosDrawer();
            renderDrawerPl();
        }

        function renderDrawerPl() {
            var tabs = '';
            for (var i = 0; i < PLANTILLAS_DATA.length; i++) {
                tabs += '<span role="button" tabindex="0" class="dpl-tab' + (i === drawerPlIdx ? ' active' : '') + '" onclick="seleccionarPlantillaDrawer(' + i + ')">' + escHtml(PLANTILLAS_DATA[i].nombre) + '</span>';
            }
            tabs += '<span role="button" tabindex="0" class="dpl-tab dpl-tab--new" onclick="nuevaPlantillaDrawer()">+ Nueva</span>';
            document.getElementById('dplTabs').innerHTML = tabs;

            var pl = PLANTILLAS_DATA[drawerPlIdx];
            var total = drawerPasos.length, done = 0, k;
            for (k = 0; k < total; k++) if (drawerPasos[k].hecho) done++;
            var pct = total ? Math.round(done * 100 / total) : 0;
            document.getElementById('dplResumen').innerHTML = pl
                ? '<div class="dpl-resumen"><div style="display:flex;justify-content:space-between;font-size:13px;font-weight:800;color:#0F315F;"><span>' + escHtml(pl.nombre) + '</span><span>' + done + '/' + total + ' (' + pct + '%)</span></div>' +
                  '<div style="height:6px;background:#DBEAFE;border-radius:9999px;margin-top:8px;overflow:hidden;"><div style="height:100%;width:' + pct + '%;background:#0A54A9;"></div></div>' +
                  '<div style="font-size:11px;color:#64748B;margin-top:7px;">Vista previa del avance · Usa el lápiz para editar cualquier requisito. El avance real se marca dentro de cada tarea.</div></div>'
                : '<div style="color:#64748B;font-size:13px;padding:10px 0;">No hay plantillas. Crea una con "+ Nueva".</div>';

            var lis = '';
            for (var j = 0; j < drawerPasos.length; j++) {
                var p = drawerPasos[j];
                lis += '<div class="dpl-step' + (p.hecho ? ' done' : '') + '">' +
                    '<input type="checkbox" ' + (p.hecho ? 'checked' : '') + ' onchange="togglePasoDrawer(' + j + ')" style="margin-top:3px;cursor:pointer;" />' +
                    '<div style="flex:1;"><div class="dpl-txt">' + (j + 1) + '. ' + escHtml(p.texto) + '</div><div class="dpl-req">Requisito obligatorio</div></div>' +
                    '<span role="button" tabindex="0" class="dpl-ic" title="Editar" onclick="editarPasoDrawer(' + j + ')">&#9998;</span>' +
                    '<span role="button" tabindex="0" class="dpl-ic" title="Quitar" onclick="quitarPasoDrawer(' + j + ')">&#10005;</span></div>';
            }
            document.getElementById('dplLista').innerHTML = lis;
        }

        function togglePasoDrawer(i) { if (drawerPasos[i]) { drawerPasos[i].hecho = !drawerPasos[i].hecho; renderDrawerPl(); } }
        function quitarPasoDrawer(i) { drawerPasos.splice(i, 1); renderDrawerPl(); }

        function agregarPasoDrawer() {
            var inp = document.getElementById('dplNuevoPaso');
            var tx = (inp.value || '').trim();
            if (!tx) return;
            drawerPasos.push({ texto: tx, hecho: false });
            inp.value = '';
            renderDrawerPl();
        }

        function editarPasoDrawer(i) {
            Swal.fire({ title: 'Editar paso', input: 'text', inputValue: drawerPasos[i].texto, showCancelButton: true, confirmButtonText: 'Guardar', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9',
                inputValidator: function (v) { return !String(v || '').trim() ? 'Escribe el texto del paso' : null; } })
                .then(function (r) { if (r.isConfirmed) { drawerPasos[i].texto = String(r.value).trim(); renderDrawerPl(); } });
        }

        function nuevaPlantillaDrawer() {
            Swal.fire({ title: 'Nueva plantilla de trámite', input: 'text', inputPlaceholder: 'Ej. Constitución de compañía', showCancelButton: true, confirmButtonText: 'Crear', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9',
                inputValidator: function (v) { return !String(v || '').trim() ? 'Escribe el nombre del trámite' : null; } })
                .then(function (r) {
                    if (!r.isConfirmed) return;
                    var nombre = String(r.value).trim();
                    fetch('GuardarPlantilla.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'crear', nombre: nombre, pasosJson: '[]' }) })
                        .then(function (x) { return x.json(); })
                        .then(function (res) {
                            if (res && res.success) {
                                PLANTILLAS_DATA.push({ id: res.plantillaId, nombre: nombre, pasosJson: '[]' });
                                drawerPlIdx = PLANTILLAS_DATA.length - 1;
                                cargarPasosDrawer();
                                renderDrawerPl();
                            } else { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo crear.' }); }
                        });
                });
        }

        function guardarPlantillaDrawer() {
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            if (!pl) return;
            var textos = [];
            for (var i = 0; i < drawerPasos.length; i++) textos.push(drawerPasos[i].texto);
            if (!textos.length) { Swal.fire({ icon: 'warning', title: 'Agrega al menos un paso' }); return; }
            fetch('GuardarPlantilla.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'editar', plantillaId: pl.id, nombre: pl.nombre, pasosJson: JSON.stringify(textos) }) })
                .then(function (x) { return x.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        pl.pasosJson = JSON.stringify(textos);
                        Swal.fire({ icon: 'success', title: 'Plantilla guardada', timer: 1100, showConfirmButton: false });
                    } else { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' }); }
                });
        }

        function eliminarPlantillaDrawer() {
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            if (pl) eliminarPlantilla(pl.id);
        }

        var _cambiarVistaOrig = cambiarVistaTareas;
        cambiarVistaTareas = function (vista, btn) {
            if (vista === 'PLANTILLAS') { abrirDrawerPlantillas(); return; }
            _cambiarVistaOrig(vista, btn);
        };

        /* ===== Checklist de la tarea: al marcar, se designa el siguiente paso ===== */
        var pasosCambiadosTar = false;

        function siguientePasoTarea() {
            for (var i = 0; i < pasosTareaActual.length; i++) {
                if (!pasosTareaActual[i].hecho) return pasosTareaActual[i].texto;
            }
            return '';
        }

        function persistirPasosTarea() {
            var id = parseInt(document.getElementById('hdTarId').value, 10) || 0;
            if (id <= 0) return;
            var payload = {
                accion: 'pasos', tareaId: id,
                pasosJson: JSON.stringify(pasosTareaActual),
                siguienteAccion: (document.getElementById('txtTarSig').value || '').trim(),
                avance: parseInt(document.getElementById('txtTarAvance').value, 10) || 0,
                estado: csTarVals['csTarEst'] || ''
            };
            fetch('GuardarTarea.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' }, body: JSON.stringify(payload) })
                .then(function (r) { return r.json(); })
                .then(function (res) { if (res && res.success) pasosCambiadosTar = true; });
        }

        function sincronizarDesdePasos() {
            var total = pasosTareaActual.length, done = 0, i;
            for (i = 0; i < total; i++) if (pasosTareaActual[i].hecho) done++;
            var sig = siguientePasoTarea();
            document.getElementById('txtTarSig').value = sig || (total ? 'Todos los pasos completados' : '');
            document.getElementById('txtTarAvance').value = total ? Math.round(done * 100 / total) : 0;
            if (total && csTarVals['csTarEst'] !== 'BLOQUEADA') {
                var est = (done === total) ? 'COMPLETADA' : (done > 0 ? 'EN_PROGRESO' : 'PENDIENTE');
                renderTarSelect('csTarEst', [
                    { val: 'PENDIENTE', text: 'Pendiente' },
                    { val: 'EN_PROGRESO', text: 'En progreso' },
                    { val: 'BLOQUEADA', text: 'Bloqueada' },
                    { val: 'COMPLETADA', text: 'Completada' }
                ], est);
            }
            renderPasosTarea();
            persistirPasosTarea();
        }

        function togglePasoTarea(idx) {
            if (csTarVals['csTarEst'] === 'BLOQUEADA') return;
            if (!pasosTareaActual[idx]) return;
            pasosTareaActual[idx].hecho = !pasosTareaActual[idx].hecho;
            sincronizarDesdePasos();
        }

        function quitarPasoTarea(idx) {
            pasosTareaActual.splice(idx, 1);
            sincronizarDesdePasos();
        }

        function agregarPasoManual() {
            var inp = document.getElementById('txtNuevoPasoTar');
            var tx = (inp && inp.value || '').trim();
            if (!tx) return;
            pasosTareaActual.push({ texto: tx, hecho: false });
            inp.value = '';
            sincronizarDesdePasos();
        }

        function editarPasoTarea(idx) {
            Swal.fire({ title: 'Editar paso', input: 'text', inputValue: pasosTareaActual[idx].texto, showCancelButton: true, confirmButtonText: 'Guardar', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9',
                inputValidator: function (v) { return !String(v || '').trim() ? 'Escribe el texto del paso' : null; } })
                .then(function (r) { if (r.isConfirmed) { pasosTareaActual[idx].texto = String(r.value).trim(); sincronizarDesdePasos(); } });
        }

        function aplicarPlantillaATarea(pid) {
            if (!pid) return;
            var cont = document.getElementById('listaPasosTarea');
            if (cont) cont.innerHTML = '<div style="font-size:12px;color:#0A54A9;font-weight:600;padding:8px 0;">Cargando próximos pasos...</div>';
            setTimeout(function () {
                pasosTareaActual = [];
                for (var i = 0; i < PLANTILLAS_DATA.length; i++) {
                    if (String(PLANTILLAS_DATA[i].id) === String(pid)) {
                        try {
                            var arr = JSON.parse(PLANTILLAS_DATA[i].pasosJson) || [];
                            for (var j = 0; j < arr.length; j++) {
                                var txt = typeof arr[j] === 'string' ? arr[j] : (arr[j].texto || '');
                                if (txt) pasosTareaActual.push({ texto: txt, hecho: false });
                            }
                        } catch (e) { }
                        break;
                    }
                }
                sincronizarDesdePasos();
            }, 250);
        }

        function renderPasosTarea() {
            var cont = document.getElementById('listaPasosTarea');
            if (!cont) return;
            var total = pasosTareaActual.length, done = 0, i;
            if (!total) {
                cont.innerHTML = '<div style="font-size:12px;color:#94a3b8;padding:4px 0;">Sin pasos aún. Elige una plantilla o agrega uno manual.</div>';
                return;
            }
            for (i = 0; i < total; i++) if (pasosTareaActual[i].hecho) done++;
            var pct = Math.round(done * 100 / total);
            var sig = siguientePasoTarea();
            var html = '<div style="background:#EFF6FF;border:1px solid #BFDBFE;border-radius:12px;padding:10px 12px;margin-bottom:4px;">' +
                '<div style="display:flex;justify-content:space-between;font-size:12px;font-weight:800;color:#0F315F;"><span>Progreso del trámite</span><span>' + done + '/' + total + ' (' + pct + '%)</span></div>' +
                '<div style="height:6px;background:#DBEAFE;border-radius:9999px;margin-top:6px;overflow:hidden;"><div style="height:100%;width:' + pct + '%;background:#0A54A9;"></div></div>' +
                (sig ? '<div style="font-size:11.5px;color:#0A54A9;margin-top:6px;">Siguiente paso: <strong>' + escHtml(sig) + '</strong></div>'
                     : '<div style="font-size:11.5px;color:#047857;margin-top:6px;font-weight:700;">Todos los pasos completados</div>') + '</div>';
            for (i = 0; i < total; i++) {
                var p = pasosTareaActual[i];
                var esSig = (!p.hecho && p.texto === sig);
                html += '<div style="display:flex;align-items:center;gap:8px;background:' + (p.hecho ? '#F0FDF4' : (esSig ? '#EFF6FF' : '#F8FAFC')) + ';border:1px solid ' + (p.hecho ? '#A7F3D0' : (esSig ? '#93C5FD' : '#E2E8F0')) + ';border-radius:8px;padding:6px 10px;">' +
                    '<input type="checkbox" ' + (p.hecho ? 'checked' : '') + ' onchange="togglePasoTarea(' + i + ')" style="cursor:pointer;" />' +
                    '<span style="flex:1;font-size:12.5px;' + (p.hecho ? 'text-decoration:line-through;color:#94a3b8;' : 'color:#1e293b;') + '">' + (i + 1) + '. ' + escHtml(p.texto) + '</span>' +
                    '<span role="button" tabindex="0" onclick="editarPasoTarea(' + i + ')" style="color:#94A3B8;cursor:pointer;font-size:12px;">&#9998;</span>' +
                    '<span role="button" tabindex="0" onclick="quitarPasoTarea(' + i + ')" style="color:#dc2626;cursor:pointer;font-size:12px;font-weight:700;">&#10005;</span>' +
                    '</div>';
            }
            cont.innerHTML = html;
        }

        var _cerrarModalTarOrig = cerrarModalTar;
        cerrarModalTar = function () {
            _cerrarModalTarOrig();
            if (pasosCambiadosTar) { pasosCambiadosTar = false; window.location.reload(); }
        };

        /* ===== Buscador con menú desplegable de plantillas (escala a miles) ===== */
        var BP_MAX = 50;

        function bpEstilos() {
            if (document.getElementById('bpStyle')) return;
            var st = document.createElement('style');
            st.id = 'bpStyle';
            st.textContent =
                '.bp-wrap{position:relative;flex:1;min-width:0;}' +
                '.bp-inp{width:100%;box-sizing:border-box;border:1.5px solid #CBD5E1;border-radius:9999px;padding:8px 34px 8px 14px;font-size:12.5px;font-weight:600;color:#0F172A;outline:none;background:#fff;}' +
                '.bp-inp:focus{border-color:#0A54A9;box-shadow:0 0 0 3px rgba(10,84,169,.12);}' +
                '.bp-caret{position:absolute;right:14px;top:50%;transform:translateY(-50%);color:#64748B;font-size:10px;pointer-events:none;}' +
                '.bp-list{display:none;position:absolute;left:0;right:0;top:calc(100% + 6px);background:#fff;border:1px solid #CBD5E1;border-radius:14px;box-shadow:0 14px 32px rgba(15,23,42,.18);z-index:100010;max-height:260px;overflow-y:auto;padding:6px;}' +
                '.bp-wrap.open .bp-list{display:block;}' +
                '.bp-opt{padding:8px 10px;border-radius:8px;font-size:12.5px;font-weight:600;color:#1E293B;cursor:pointer;display:flex;justify-content:space-between;gap:8px;}' +
                '.bp-opt:hover{background:#EFF6FF;color:#0A54A9;}' +
                '.bp-opt.active{background:#DBEAFE;color:#0A54A9;}' +
                '.bp-opt small{color:#94A3B8;font-weight:600;white-space:nowrap;}' +
                '.bp-foot{padding:6px 10px;font-size:11px;color:#64748B;border-top:1px solid #F1F5F9;margin-top:4px;}' +
                '.bp-empty{padding:12px 10px;font-size:12.5px;color:#64748B;}';
            document.head.appendChild(st);
            document.addEventListener('click', function (e) {
                var ws = document.querySelectorAll('.bp-wrap.open');
                for (var i = 0; i < ws.length; i++) { if (!ws[i].contains(e.target)) ws[i].classList.remove('open'); }
            });
        }

        function bpNumPasos(pl) {
            try { return (JSON.parse(pl.pasosJson) || []).length; } catch (e) { return 0; }
        }

        function crearBuscadorPlantillas(placeholder, valorInicial, activoIdx, onPick, limpiarAlElegir) {
            bpEstilos();
            var wrap = document.createElement('div');
            wrap.className = 'bp-wrap';
            wrap.innerHTML = '<input type="text" class="bp-inp" autocomplete="off" /><span class="bp-caret">&#9660;</span><div class="bp-list"></div>';
            var inp = wrap.querySelector('.bp-inp');
            var list = wrap.querySelector('.bp-list');
            inp.placeholder = placeholder;
            inp.value = valorInicial || '';

            function pintar(q) {
                q = (q || '').trim().toLowerCase();
                var html = '', shown = 0, total = 0, i;
                for (i = 0; i < PLANTILLAS_DATA.length; i++) {
                    var nom = String(PLANTILLAS_DATA[i].nombre || '');
                    if (q && nom.toLowerCase().indexOf(q) < 0) continue;
                    total++;
                    if (shown >= BP_MAX) continue;
                    shown++;
                    html += '<div class="bp-opt' + (i === activoIdx ? ' active' : '') + '" data-i="' + i + '"><span>' + escHtml(nom) + '</span><small>' + bpNumPasos(PLANTILLAS_DATA[i]) + ' pasos</small></div>';
                }
                if (!total) html = '<div class="bp-empty">Sin resultados para "' + escHtml(q) + '"</div>';
                else html += '<div class="bp-foot">Mostrando ' + shown + ' de ' + total + (total > shown ? ' · sigue escribiendo para filtrar' : '') + '</div>';
                list.innerHTML = html;
            }

            inp.addEventListener('focus', function () { inp.select(); pintar(''); wrap.classList.add('open'); });
            inp.addEventListener('input', function () { pintar(inp.value); wrap.classList.add('open'); });
            list.addEventListener('mousedown', function (e) {
                var el = e.target;
                while (el && el !== list && !(el.getAttribute && el.getAttribute('data-i') !== null)) el = el.parentNode;
                if (!el || el === list) return;
                e.preventDefault();
                var i = parseInt(el.getAttribute('data-i'), 10);
                wrap.classList.remove('open');
                inp.value = limpiarAlElegir ? '' : PLANTILLAS_DATA[i].nombre;
                inp.blur();
                onPick(i);
            });
            return wrap;
        }

        function montarBuscadorDrawer() {
            var tabs = document.getElementById('dplTabs');
            if (!tabs) return;
            tabs.innerHTML = '';
            tabs.style.flexWrap = 'nowrap';
            tabs.style.alignItems = 'center';
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            var wrap = crearBuscadorPlantillas('Buscar trámite entre ' + PLANTILLAS_DATA.length + ' plantillas...', pl ? pl.nombre : '', drawerPlIdx,
                function (i) { seleccionarPlantillaDrawer(i); }, false);
            tabs.appendChild(wrap);
            var nuevo = document.createElement('span');
            nuevo.setAttribute('role', 'button');
            nuevo.className = 'dpl-tab dpl-tab--new';
            nuevo.style.whiteSpace = 'nowrap';
            nuevo.textContent = '+ Nueva';
            nuevo.onclick = nuevaPlantillaDrawer;
            tabs.appendChild(nuevo);
        }

        var _renderDrawerPlOrig = renderDrawerPl;
        renderDrawerPl = function () { _renderDrawerPlOrig(); montarBuscadorDrawer(); };

        function montarBuscadorTarea() {
            var sel = document.getElementById('selAplicarPlantilla');
            if (!sel) return;
            sel.style.display = 'none';
            var viejo = document.getElementById('bpTareaWrap');
            if (viejo && viejo.parentNode) viejo.parentNode.removeChild(viejo);
            var cont = document.createElement('div');
            cont.id = 'bpTareaWrap';
            cont.style.cssText = 'width:260px;max-width:100%;';
            cont.appendChild(crearBuscadorPlantillas('Buscar y aplicar plantilla...', '', -1,
                function (i) { aplicarPlantillaATarea(PLANTILLAS_DATA[i].id); }, true));
            var aux = document.createElement('div');
            aux.style.cssText = 'font-size:11px;color:#64748B;margin-top:4px;';
            aux.textContent = 'Selecciona una plantilla de pasos o gestiónalas desde Plantillas de Pasos y Requisitos.';
            cont.appendChild(aux);
            sel.parentNode.insertBefore(cont, sel);
        }

        var _cargarPasosModalTareaOrig = cargarPasosModalTarea;
        cargarPasosModalTarea = function (t) { _cargarPasosModalTareaOrig(t); montarBuscadorTarea(); };

        /* ===== Mensajes SweetAlert, bloqueo desplegable, estado, +15% y comentarios ===== */
        (function () {
            var st = document.createElement('style');
            st.textContent =
                '.no-status-select{appearance:none;-webkit-appearance:none;border:1px solid #CBD5E1;border-radius:9999px;padding:4px 26px 4px 12px;font-size:11.5px;font-weight:700;cursor:pointer;outline:none;background-repeat:no-repeat;background-position:right 9px center;background-image:url("data:image/svg+xml;utf8,<svg xmlns=\'http://www.w3.org/2000/svg\' width=\'10\' height=\'6\' viewBox=\'0 0 10 6\'><path d=\'M1 1l4 4 4-4\' fill=\'none\' stroke=\'%23475569\' stroke-width=\'1.6\'/></svg>");}' +
                '.no-status-select.st-pend{background-color:#FFFBEB;color:#B45309;border-color:#FDE68A;}' +
                '.no-status-select.st-prog{background-color:#EFF6FF;color:#0A54A9;border-color:#BFDBFE;}' +
                '.no-status-select.st-bloq{background-color:#FFF1F2;color:#BE123C;border-color:#FECDD3;}' +
                '.no-status-select.st-fin{background-color:#ECFDF5;color:#047857;border-color:#A7F3D0;}' +
                '.no-badge-reasig{display:inline-flex;align-items:center;background:#F1F5F9;color:#475569;border:1px solid #E2E8F0;border-radius:9999px;padding:3px 9px;font-size:10.5px;font-weight:700;cursor:pointer;}' +
                '.no-badge-reasig:hover{background:#E0F2FE;color:#0369A1;}' +
                '.bq-chev{font-size:10px;transition:transform .15s;}' +
                '.no-blocked-box.open .bq-chev{transform:rotate(180deg);}' +
                '.no-blocked-box.open .bq-head{white-space:normal !important;}' +
                '.com-item{background:#fff;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;margin-bottom:8px;}';
            document.head.appendChild(st);
        })();

        function toastOk(msg) {
            if (window.Swal) Swal.fire({ toast: true, position: 'top-end', icon: 'success', title: msg, showConfirmButton: false, timer: 1600, timerProgressBar: true });
        }

        function confirmarSwal(titulo, texto, btn) {
            return Swal.fire({ icon: 'warning', title: titulo, text: texto, showCancelButton: true, confirmButtonText: btn || 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626', cancelButtonColor: '#64748B' })
                .then(function (r) { return r.isConfirmed; });
        }

        function preguntarSiguienteActividad(tareaId) {
            var t = buscarTareaPorId(tareaId);
            if (!t || !window.Swal) { window.location.reload(); return; }
            Swal.fire({
                icon: 'success',
                title: 'Tarea completada',
                text: '¿Deseas agendar automáticamente la siguiente actividad relacionada a este expediente?',
                showCancelButton: true,
                confirmButtonText: 'Sí, agendar siguiente',
                cancelButtonText: 'No, solo finalizar',
                confirmButtonColor: '#0A54A9'
            }).then(function (r) {
                if (r.isConfirmed) {
                    abrirModalTarea(0, { expedienteId: t.expedienteId || 0, responsable: t.responsable || '' });
                } else {
                    window.location.reload();
                }
            });
        }

        function postTarea(payload, msgOk) {
            return fetch('GuardarTarea.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' }, body: JSON.stringify(payload) })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        if (payload && payload.estado === 'COMPLETADA' && payload.tareaId) {
                            preguntarSiguienteActividad(payload.tareaId);
                        } else {
                            Swal.fire({ icon: 'success', title: msgOk, timer: 1200, showConfirmButton: false }).then(function () { window.location.reload(); });
                        }
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                    }
                })
                .catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' }); });
        }

        function buscarTareaPorId(id) {
            for (var i = 0; i < TAR_LIST.length; i++) { if (TAR_LIST[i].id === id) return TAR_LIST[i]; }
            return null;
        }

        function toggleBloqueo(box) {
            var d = box.querySelector('.bq-detail');
            if (!d) return;
            var abrir = d.style.display === 'none';
            d.style.display = abrir ? 'block' : 'none';
            box.classList.toggle('open', abrir);
        }

        function resolverBloqueo(id) {
            confirmarSwal('¿Marcar el bloqueo como resuelto?', 'Se quitará la dependencia y la tarea pasará a "En progreso".', 'Sí, resolver')
                .then(function (ok) { if (ok) postTarea({ accion: 'dependencia', tareaId: id, dependencia: '' }, 'Bloqueo resuelto'); });
        }

        function cambiarEstadoTarea(id, est) {
            var t = buscarTareaPorId(id);
            var av = 0;
            if (est === 'COMPLETADA') {
                av = 100;
            } else if (t) {
                av = t.avance || 0;
                if ((est === 'EN_PROGRESO' || est === 'PENDIENTE') && av >= 100) {
                    var pasos = [];
                    try { pasos = JSON.parse(t.pasosJson || '[]'); } catch (e) { }
                    if (pasos.length > 0) {
                        var d = 0;
                        for (var i = 0; i < pasos.length; i++) if (pasos[i].hecho) d++;
                        var pct = Math.round(d * 100 / pasos.length);
                        av = pct < 100 ? pct : (est === 'PENDIENTE' ? 0 : 85);
                    } else {
                        av = (est === 'PENDIENTE') ? 0 : 85;
                    }
                }
            }
            postTarea({ accion: 'toggle', tareaId: id, estado: est, avance: av }, 'Estado actualizado');
        }

        function sumarAvance(id) {
            var t = buscarTareaPorId(id);
            if (!t || t.estado === 'BLOQUEADA') return;
            var nuevo = Math.min(100, (t.avance || 0) + 15);
            var est = t.estado;
            if (nuevo >= 100) est = 'COMPLETADA';
            else if (est === 'PENDIENTE') est = 'EN_PROGRESO';
            postTarea({ accion: 'toggle', tareaId: id, estado: est, avance: nuevo }, 'Avance actualizado a ' + nuevo + '%');
        }

        /* Comentarios (hilo de notas internas) */
        var comTareaId = 0, comCambios = false;

        function abrirModalComentarios(id) {
            comTareaId = id;
            comCambios = false;
            var m = document.getElementById('modalComBg');
            if (!m) {
                m = document.createElement('div');
                m.id = 'modalComBg';
                m.className = 'tar-modal-bg';
                m.style.zIndex = '99999';
                m.innerHTML =
                    '<div class="tar-modal" style="max-width:520px;padding:22px 24px;">' +
                    '<div style="display:flex;justify-content:space-between;align-items:flex-start;gap:12px;margin-bottom:12px;">' +
                    '<div><div id="comSub" style="font-size:11px;font-weight:700;color:#64748B;"></div><h3 id="comTit" style="margin:2px 0 0;font-size:16px;color:#0F172A;"></h3></div>' +
                    '<span role="button" tabindex="0" onclick="cerrarModalComentarios()" style="width:28px;height:28px;border-radius:9999px;border:1px solid #E2E8F0;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;color:#64748B;font-weight:700;">&#10005;</span></div>' +
                    '<div style="border-bottom:1px solid #E2E8F0;margin-bottom:12px;"><span style="font-size:12.5px;font-weight:700;color:#0A54A9;display:inline-block;padding-bottom:8px;border-bottom:2px solid #0A54A9;">Notas internas <span id="comCnt">(0)</span></span></div>' +
                    '<textarea id="comTxt" class="tar-input" rows="3" placeholder="Escribe una nota interna sobre esta tarea..." style="width:100%;box-sizing:border-box;"></textarea>' +
                    '<div style="display:flex;justify-content:flex-end;margin:8px 0 12px;"><span role="button" tabindex="0" class="no-btn-hero" onclick="publicarComentario()">Publicar nota</span></div>' +
                    '<div id="comLista" style="max-height:240px;overflow-y:auto;"></div></div>';
                m.addEventListener('click', function (e) { if (e.target === m) cerrarModalComentarios(); });
                document.body.appendChild(m);
            }
            var t = buscarTareaPorId(id);
            document.getElementById('comSub').textContent = 'TR-' + new Date().getFullYear() + '-' + String(id).padStart(3, '0');
            document.getElementById('comTit').textContent = t ? t.titulo : 'Tarea';
            document.getElementById('comTxt').value = '';
            document.getElementById('comLista').innerHTML = '<div style="font-size:12px;color:#0A54A9;padding:8px 0;">Cargando notas...</div>';
            m.classList.add('open');
            m.style.display = 'flex';
            llamarComentarios({ accion: 'listar', tareaId: id }, null);
        }

        function cerrarModalComentarios() {
            var m = document.getElementById('modalComBg');
            if (m) { m.classList.remove('open'); m.style.display = 'none'; }
            if (comCambios) window.location.reload();
        }

        function llamarComentarios(payload, msgOk) {
            fetch('GuardarComentario.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' }, body: JSON.stringify(payload) })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar.' }); return; }
                    document.getElementById('comCnt').textContent = '(' + res.total + ')';
                    var h = '';
                    for (var i = 0; i < res.items.length; i++) {
                        var it = res.items[i];
                        h += '<div class="com-item"><div style="display:flex;justify-content:space-between;gap:8px;font-size:11px;color:#64748B;margin-bottom:4px;"><strong style="color:#0F315F;">' + escHtml(it.usuario) + '</strong><span>' + escHtml(it.fecha) + '</span></div><div style="font-size:12.5px;color:#1E293B;white-space:pre-wrap;">' + escHtml(it.texto) + '</div></div>';
                    }
                    document.getElementById('comLista').innerHTML = h || '<div style="font-size:12px;color:#94A3B8;padding:8px 0;">Aún no hay notas internas en esta tarea.</div>';
                    if (msgOk) { comCambios = true; toastOk(msgOk); }
                })
                .catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' }); });
        }

        function publicarComentario() {
            var tx = (document.getElementById('comTxt').value || '').trim();
            if (!tx) { Swal.fire({ icon: 'warning', title: 'Escribe una nota', timer: 1400, showConfirmButton: false }); return; }
            document.getElementById('comTxt').value = '';
            llamarComentarios({ accion: 'crear', tareaId: comTareaId, texto: tx }, 'Nota publicada');
        }

        /* Panel de plantillas: confirmaciones y mensajes, guardado automático */
        function persistirDrawer(msg) {
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            if (!pl) return;
            var textos = [];
            for (var i = 0; i < drawerPasos.length; i++) textos.push(drawerPasos[i].texto);
            fetch('GuardarPlantilla.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'editar', plantillaId: pl.id, nombre: pl.nombre, pasosJson: JSON.stringify(textos) }) })
                .then(function (x) { return x.json(); })
                .then(function (res) {
                    if (res && res.success) { pl.pasosJson = JSON.stringify(textos); toastOk(msg); }
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
                });
        }

        function editarPasoDrawer(i) {
            Swal.fire({ title: 'Editar paso', input: 'text', inputValue: drawerPasos[i].texto, showCancelButton: true, confirmButtonText: 'Guardar', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9',
                inputValidator: function (v) { return !String(v || '').trim() ? 'Escribe el texto del paso' : null; } })
                .then(function (r) { if (r.isConfirmed) { drawerPasos[i].texto = String(r.value).trim(); renderDrawerPl(); persistirDrawer('Paso actualizado'); } });
        }

        function quitarPasoDrawer(i) {
            confirmarSwal('¿Eliminar este paso?', 'Se quitará "' + drawerPasos[i].texto + '" de la plantilla.')
                .then(function (ok) { if (ok) { drawerPasos.splice(i, 1); renderDrawerPl(); persistirDrawer('Paso eliminado'); } });
        }

        function agregarPasoDrawer() {
            var inp = document.getElementById('dplNuevoPaso');
            var tx = (inp.value || '').trim();
            if (!tx) return;
            drawerPasos.push({ texto: tx, hecho: false });
            inp.value = '';
            renderDrawerPl();
            persistirDrawer('Paso agregado');
        }

        /* Checklist dentro de la tarea: confirmaciones y mensajes */
        function editarPasoTarea(idx) {
            Swal.fire({ title: 'Editar paso', input: 'text', inputValue: pasosTareaActual[idx].texto, showCancelButton: true, confirmButtonText: 'Guardar', cancelButtonText: 'Cancelar', confirmButtonColor: '#0A54A9',
                inputValidator: function (v) { return !String(v || '').trim() ? 'Escribe el texto del paso' : null; } })
                .then(function (r) { if (r.isConfirmed) { pasosTareaActual[idx].texto = String(r.value).trim(); sincronizarDesdePasos(); toastOk('Paso actualizado'); } });
        }

        function quitarPasoTarea(idx) {
            confirmarSwal('¿Eliminar este paso?', 'Se quitará "' + pasosTareaActual[idx].texto + '" del checklist de la tarea.')
                .then(function (ok) { if (ok) { pasosTareaActual.splice(idx, 1); sincronizarDesdePasos(); toastOk('Paso eliminado'); } });
        }

        function agregarPasoManual() {
            var inp = document.getElementById('txtNuevoPasoTar');
            var tx = (inp && inp.value || '').trim();
            if (!tx) return;
            pasosTareaActual.push({ texto: tx, hecho: false });
            inp.value = '';
            sincronizarDesdePasos();
            toastOk('Paso agregado');
        }

        function togglePasoTarea(idx) {
            if (csTarVals['csTarEst'] === 'BLOQUEADA') return;
            if (!pasosTareaActual[idx]) return;
            pasosTareaActual[idx].hecho = !pasosTareaActual[idx].hecho;
            sincronizarDesdePasos();
            toastOk(pasosTareaActual[idx].hecho ? 'Paso completado' : 'Paso reabierto');
        }

        /* ===== Acciones rápidas y fluidas: sin cartel "Procesando", sin avisos por cada clic ===== */
        window.AppGlobalLoader = { show: function () {}, hide: function () {} };
        try { if (window.parent && window.parent !== window && window.parent.AppGlobalLoader) { var _pHide = window.parent.AppGlobalLoader.hide; if (_pHide) _pHide(); } } catch (e) {}
        (function () {
            var st = document.createElement('style');
            st.textContent =
                'span.no-status-select{display:inline-block;user-select:none;}' +
                '.est-menu{position:fixed;z-index:100020;background:#fff;border:1px solid #E2E8F0;border-radius:14px;box-shadow:0 14px 32px rgba(15,23,42,.2);padding:6px;min-width:170px;}' +
                '.est-item{display:flex;align-items:center;gap:9px;padding:7px 10px;border-radius:9px;cursor:pointer;font-size:12px;font-weight:700;color:#1E293B;}' +
                '.est-item:hover{background:#F8FAFC;}' +
                '.est-item.actual{background:#F1F5F9;}' +
                '.est-dot{width:10px;height:10px;border-radius:9999px;flex-shrink:0;}';
            document.head.appendChild(st);
            document.addEventListener('click', function () { cerrarMenuEstado(); });
        })();

        var ESTADOS_TAR = [
            { v: 'PENDIENTE', l: 'Pendiente', c: 'st-pend', dot: '#D97706' },
            { v: 'EN_PROGRESO', l: 'En progreso', c: 'st-prog', dot: '#0A54A9' },
            { v: 'BLOQUEADA', l: 'Bloqueada', c: 'st-bloq', dot: '#E11D48' },
            { v: 'COMPLETADA', l: 'Completada', c: 'st-fin', dot: '#059669' }
        ];

        function enviarSilencioso(url, payload) {
            try {
                if (navigator.sendBeacon) {
                    navigator.sendBeacon(url, new Blob([JSON.stringify(payload)], { type: 'application/json; charset=utf-8' }));
                    return;
                }
            } catch (e) { }
            var x = new XMLHttpRequest();
            x.open('POST', url, true);
            x.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
            x.send(JSON.stringify(payload));
        }

        function cerrarMenuEstado() {
            var m = document.getElementById('menuEstadoTar');
            if (m && m.parentNode) m.parentNode.removeChild(m);
        }

        function abrirMenuEstado(ev, btn, id) {
            ev.stopPropagation();
            var yaAbierto = !!document.getElementById('menuEstadoTar');
            cerrarMenuEstado();
            if (yaAbierto) return;
            var t = buscarTareaPorId(id);
            var actual = t ? t.estado : '';
            var m = document.createElement('div');
            m.id = 'menuEstadoTar';
            m.className = 'est-menu';
            var h = '';
            for (var i = 0; i < ESTADOS_TAR.length; i++) {
                var e = ESTADOS_TAR[i];
                h += '<div class="est-item' + (e.v === actual ? ' actual' : '') + '" data-v="' + e.v + '"><span class="est-dot" style="background:' + e.dot + ';"></span><span>' + e.l + '</span>' + (e.v === actual ? '<span style="margin-left:auto;color:#64748B;">&#10003;</span>' : '') + '</div>';
            }
            m.innerHTML = h;
            m.addEventListener('click', function (e2) {
                e2.stopPropagation();
                var el = e2.target;
                while (el && el !== m && !(el.getAttribute && el.getAttribute('data-v'))) el = el.parentNode;
                if (!el || el === m) return;
                cerrarMenuEstado();
                cambiarEstadoTarea(id, el.getAttribute('data-v'));
            });
            var r = btn.getBoundingClientRect();
            m.style.left = Math.max(8, r.left) + 'px';
            m.style.top = (r.bottom + 6) + 'px';
            document.body.appendChild(m);
        }

        function actualizarFilaTarea(id) {
            var t = buscarTareaPorId(id);
            if (!t) return;
            var bars = document.querySelectorAll('.tar-bar-drag');
            var bar = null;
            for (var i = 0; i < bars.length; i++) { if (parseInt(bars[i].getAttribute('data-id'), 10) === id) { bar = bars[i]; break; } }
            if (!bar) return;
            var bloq = (t.estado === 'BLOQUEADA');
            bar.classList.toggle('tar-bar-locked', bloq);
            aplicarAvanceVisual(bar, t.avance, t.estado);
            var tr = bar;
            while (tr && tr.tagName !== 'TR') tr = tr.parentNode;
            if (!tr) return;
            tr.setAttribute('data-estado', t.estado);
            tr.classList.toggle('tar-row-done', t.estado === 'COMPLETADA');
            var btn15 = tr.querySelector('.tar-btn-plus15');
            if (btn15) { btn15.disabled = bloq; btn15.classList.toggle('is-disabled', bloq); }
            var pill = tr.querySelector('.no-status-select');
            for (var k = 0; k < ESTADOS_TAR.length; k++) {
                if (ESTADOS_TAR[k].v === t.estado && pill) { pill.className = 'no-status-select ' + ESTADOS_TAR[k].c; pill.textContent = ESTADOS_TAR[k].l; }
            }
        }

        function cambiarEstadoTarea(id, est) {
            var t = buscarTareaPorId(id);
            if (!t) return;
            t.estado = est;
            if (est === 'COMPLETADA') {
                t.avance = 100;
            } else if (est === 'PENDIENTE') {
                t.avance = 0;
            } else if (est === 'EN_PROGRESO' && ((t.avance || 0) <= 0 || (t.avance || 0) >= 100)) {
                var pasos = [];
                try { pasos = JSON.parse(t.pasosJson || '[]'); } catch (e) { }
                if (pasos.length > 0) {
                    var done = 0;
                    for (var i = 0; i < pasos.length; i++) if (pasos[i].hecho) done++;
                    var pct = Math.round(done * 100 / pasos.length);
                    t.avance = (pct > 0 && pct < 100) ? pct : 50;
                } else {
                    t.avance = 50;
                }
            }
            actualizarFilaTarea(id);
            enviarSilencioso('GuardarTarea.ashx', { accion: 'toggle', tareaId: id, estado: est, avance: t.avance });
            if (est === 'COMPLETADA' && typeof preguntarSiguienteActividad === 'function') preguntarSiguienteActividad(id);
        }

        function sumarAvance(id) {
            var t = buscarTareaPorId(id);
            if (!t || t.estado === 'BLOQUEADA') return;
            t.avance = Math.min(100, (t.avance || 0) + 15);
            if (t.avance >= 100) t.estado = 'COMPLETADA';
            else if (t.avance > 0 && t.estado !== 'BLOQUEADA') t.estado = 'EN_PROGRESO';
            else if (t.avance === 0 && t.estado !== 'BLOQUEADA') t.estado = 'PENDIENTE';
            actualizarFilaTarea(id);
            enviarSilencioso('GuardarTarea.ashx', { accion: 'toggle', tareaId: id, estado: t.estado, avance: t.avance });
            if (t.estado === 'COMPLETADA' && typeof preguntarSiguienteActividad === 'function') preguntarSiguienteActividad(id);
        }

        function persistirPasosTarea() {
            var id = parseInt(document.getElementById('hdTarId').value, 10) || 0;
            if (id <= 0) return;
            pasosCambiadosTar = true;
            enviarSilencioso('GuardarTarea.ashx', {
                accion: 'pasos', tareaId: id,
                pasosJson: JSON.stringify(pasosTareaActual),
                siguienteAccion: (document.getElementById('txtTarSig').value || '').trim(),
                avance: parseInt(document.getElementById('txtTarAvance').value, 10) || 0,
                estado: csTarVals['csTarEst'] || ''
            });
        }

        function togglePasoTarea(idx) {
            if (csTarVals['csTarEst'] === 'BLOQUEADA') return;
            if (!pasosTareaActual[idx]) return;
            pasosTareaActual[idx].hecho = !pasosTareaActual[idx].hecho;
            sincronizarDesdePasos();
        }

        function agregarPasoManual() {
            var inp = document.getElementById('txtNuevoPasoTar');
            var tx = (inp && inp.value || '').trim();
            if (!tx) return;
            pasosTareaActual.push({ texto: tx, hecho: false });
            inp.value = '';
            sincronizarDesdePasos();
        }

        function persistirDrawer(msg) {
            var pl = PLANTILLAS_DATA[drawerPlIdx];
            if (!pl) return;
            var textos = [];
            for (var i = 0; i < drawerPasos.length; i++) textos.push(drawerPasos[i].texto);
            pl.pasosJson = JSON.stringify(textos);
            enviarSilencioso('GuardarPlantilla.ashx', { accion: 'editar', plantillaId: pl.id, nombre: pl.nombre, pasosJson: pl.pasosJson });
            if (msg) toastOk(msg);
        }

        function agregarPasoDrawer() {
            var inp = document.getElementById('dplNuevoPaso');
            var tx = (inp.value || '').trim();
            if (!tx) return;
            drawerPasos.push({ texto: tx, hecho: false });
            inp.value = '';
            renderDrawerPl();
            persistirDrawer(null);
        }

        function eliminarPlantilla(id) {
            if (!window.Swal) return;
            Swal.fire({ icon: 'warning', title: '¿Eliminar plantilla?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626' })
                .then(function (r) {
                    if (!r.isConfirmed) return;
                    fetch('GuardarPlantilla.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'eliminar', plantillaId: id })
                    }).then(function (x) { return x.json(); }).then(function (res) {
                        if (res && res.success) window.location.reload();
                    });
                });
        }
        var REASIG_DATA = <%= JsonReasignaciones %> || {};

        function abrirModalReasignar(id) {
            document.getElementById('hdReasigTarId').value = id;
            document.getElementById('selReasigMotivoTipo').value = '';
            document.getElementById('txtReasigMotivo').value = '';
            var t = null;
            for (var x = 0; x < TAREAS_DATA.length; x++) { if (TAREAS_DATA[x].id === id) { t = TAREAS_DATA[x]; break; } }
            document.getElementById('lblReasigSub').textContent = 'TR-' + new Date().getFullYear() + '-' + String(id).padStart(3, '0');
            document.getElementById('lblReasigTit').textContent = t ? t.titulo : 'Reasignar tarea';
            document.getElementById('lblReasigActual').textContent = (t && t.responsable) ? t.responsable : 'Sin asignar';

            var sel = document.getElementById('selReasigResp');
            sel.innerHTML = '';
            var actualNorm = ((t && t.responsable) ? t.responsable : '').trim().toLowerCase();
            var lista = (CATALOGOS_TAR && CATALOGOS_TAR.responsables) ? CATALOGOS_TAR.responsables : [];
            for (var i = 0; i < lista.length; i++) {
                if (actualNorm && String(lista[i] || '').trim().toLowerCase() === actualNorm) continue;
                var o = document.createElement('option');
                o.value = lista[i];
                o.textContent = lista[i];
                sel.appendChild(o);
            }
            if (sel.options.length === 0) {
                var oEmpty = document.createElement('option');
                oEmpty.value = '';
                oEmpty.textContent = 'No hay otros responsables disponibles';
                sel.appendChild(oEmpty);
            }

            var hist = REASIG_DATA[String(id)] || [];
            document.getElementById('lblReasigCnt').textContent = '(' + hist.length + ')';
            var cont = document.getElementById('listaAuditoriaReasig');
            if (!hist.length) {
                cont.innerHTML = '<div style="font-size:12px;color:#94A3B8;padding:8px 0;">Sin reasignaciones previas registradas.</div>';
            } else {
                var h = '';
                for (var j = 0; j < hist.length; j++) {
                    h += '<div style="background:#FFFFFF;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;display:flex;justify-content:space-between;align-items:flex-start;gap:8px;">' +
                        '<div style="font-size:12px;color:#0F172A;font-weight:700;">' + escHtml(hist[j].detalle) + '</div>' +
                        '<div style="font-size:11px;color:#64748B;white-space:nowrap;">' + escHtml(hist[j].fecha) + '</div>' +
                        '</div>';
                }
                cont.innerHTML = h;
            }
            var m = document.getElementById('modalReasignarBg');
            if (m) { m.classList.add('open'); m.style.display = 'flex'; }
        }

        function cerrarModalReasignar() { var m = document.getElementById('modalReasignarBg'); if (m) { m.classList.remove('open'); m.style.display = 'none'; } }

        function confirmarReasignar() {
            var id = parseInt(document.getElementById('hdReasigTarId').value, 10) || 0;
            var resp = (document.getElementById('selReasigResp').value || '').trim();
            if (!resp) {
                if (window.Swal) Swal.fire({ icon: 'warning', title: 'Responsable requerido', text: 'No hay otro responsable disponible para transferir.' });
                return;
            }
            var inpMot = document.getElementById('selReasigMotivoTipo');
            var tipoMot = (inpMot ? inpMot.value : '').trim();
            if (!tipoMot) {
                if (window.Swal) Swal.fire({ icon: 'warning', title: 'Motivo requerido', text: 'Ingresa el motivo de la reasignación.' });
                if (inpMot) inpMot.focus();
                return;
            }
            var notaMot = (document.getElementById('txtReasigMotivo').value || '').trim();
            var motivo = tipoMot + (notaMot ? ' - ' + notaMot : '');
            fetch('GuardarTarea.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'reasignar', tareaId: id, responsable: resp, motivo: motivo })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalReasignar();
                    if (window.Swal) Swal.fire({ icon: 'success', title: 'Tarea reasignada', timer: 1200, showConfirmButton: false }).then(function () { window.location.reload(); });
                    else window.location.reload();
                } else if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo reasignar.' });
                }
            });
        }
        function cargarPapelesInsistirHoy() {
            var box = document.getElementById('widgetPapelesInsistir');
            var list = document.getElementById('listaPapelesInsistir');
            var cnt = document.getElementById('cntPapelesInsistir');
            if (!box || !list) return;
            fetch('DocumentoPendiente.ashx?accion=insistirhoy&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success || !res.items || !res.items.length) { box.style.display = 'none'; return; }
                    if (cnt) cnt.textContent = res.items.length;
                    list.innerHTML = res.items.map(function (p) {
                        var bg = p.vencido ? '#FEF2F2' : '#FFFFFF';
                        var bd = p.vencido ? '#FECACA' : '#FDE68A';
                        var col = p.vencido ? '#DC2626' : '#B45309';
                        return '<a href="FichaAsunto.aspx?id=EXP-' + p.asuntoId + '&tab=documentos" style="text-decoration:none;display:inline-flex;align-items:center;gap:8px;background:' + bg + ';border:1px solid ' + bd + ';border-radius:10px;padding:7px 11px;font-size:12px;color:#0F172A;">' +
                            '<span style="font-weight:800;color:' + col + ';">' + escHtml(p.codigo) + '</span>' +
                            '<span><strong>' + escHtml(p.documento) + '</strong> (' + escHtml(p.tercero) + ') · ' + escHtml(p.fechaInsistir) + '</span></a>';
                    }).join('');
                    box.style.display = 'block';
                });
        }
        setTimeout(cargarPapelesInsistirHoy, 200);
        (function () {
            var sp = new URLSearchParams(window.location.search || '');
            var tid = parseInt(sp.get('id') || '0', 10);
            if (tid > 0 && typeof abrirModalTarea === 'function') {
                setTimeout(function () { abrirModalTarea(tid); }, 150);
            }
        })();
    </script>
</asp:Content>
