<%@ Page Title="Tareas y Pendientes - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=numericaecuador;Connect Timeout=15;";

    protected int TotalTareas = 0;
    protected int TotalPendientes = 0;
    protected int TotalUrgentes = 0;
    protected int TotalCompletadas = 0;
    protected string HtmlFilasTareas = "";
    protected string JsonCatalogos = "{}";
    protected string JsonTareas = "[]";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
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

        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                using (SqlCommand cmdE = new SqlCommand("SELECT ExpedienteId, CodigoIdentificador, Titulo FROM dbo.LegalExpedientes ORDER BY FechaApertura DESC", con))
                using (SqlDataReader re = cmdE.ExecuteReader())
                {
                    while (re.Read())
                        expedientes.Add(new { id = Convert.ToInt32(re["ExpedienteId"]), texto = Convert.ToString(re["CodigoIdentificador"]) + " · " + Convert.ToString(re["Titulo"]) });
                }

                using (SqlCommand cmdR = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                using (SqlDataReader rr = cmdR.ExecuteReader())
                {
                    while (rr.Read())
                        responsables.Add(Convert.ToString(rr["Nombre"]));
                }

                string sql = @"
                    SELECT
                        t.TareaId, t.ExpedienteId, ISNULL(e.CodigoIdentificador,'') AS ExpCodigo,
                        t.SolicitudId, ISNULL(s.CodigoSolicitud,'') AS SolCodigo,
                        t.Titulo, ISNULL(t.Descripcion,'') AS Descripcion,
                        ISNULL(t.Responsable,'') AS Responsable, ISNULL(t.Colaboradoras,'') AS Colaboradoras,
                        t.Prioridad, t.Estado, t.PorcentajeAvance, t.FechaLimite,
                        ISNULL(t.Dependencia,'') AS Dependencia, ISNULL(t.SiguienteAccion,'') AS SiguienteAccion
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
                            estado = est, avance = av, fechaLimite = limIso, dependencia = dep, siguienteAccion = sig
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
                        string barCol = done ? "#059669" : (av >= 60 ? "#0A54A9" : "#D97706");

                        string icEdit = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M12 20h9'/><path d='M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z'/></svg>";
                        string icDel = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><polyline points='3 6 5 6 21 6'/><path d='M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2'/></svg>";

                        sb.Append("<tr data-estado='" + Server.HtmlEncode(est) + "' data-prio='" + Server.HtmlEncode(prio) + "' class='" + (done ? "tar-row-done" : "") + "'>")
                          .Append("<td style='width:36px;'><span role='checkbox' aria-checked='" + (done ? "true" : "false") + "' tabindex='0' class='tar-chk" + (done ? " checked" : "") + "' onclick='toggleTarea(" + id + ", " + (done ? "false" : "true") + ")'>" + (done ? "✓" : "") + "</span></td>")
                          .Append("<td><div class='tar-tit'>" + Server.HtmlEncode(tit) + " " + origen + "</div>" + extra + "</td>")
                          .Append("<td><div class='tar-resp-wrap'><span class='tar-av'>" + Server.HtmlEncode(Iniciales(respShow)) + "</span><div><div class='tar-resp'>" + Server.HtmlEncode(respShow) + "</div>" + (string.IsNullOrEmpty(colab) ? "" : "<div class='tar-sub'>+ " + Server.HtmlEncode(colab) + "</div>") + "</div></div></td>")
                          .Append("<td><div class='tar-bar-row'><div class='tar-bar-bg'><div class='tar-bar-fill' style='width:" + av + "%;background:" + barCol + ";'></div></div><span class='tar-pct'>" + av + "%</span></div></td>")
                          .Append("<td><span class='st-pill " + estCls + "'>" + estLabel + "</span></td>")
                          .Append("<td>" + prioBadge + "<div class='tar-sub' style='margin-top:4px;'>" + Server.HtmlEncode(limTxt) + "</div></td>")
                          .Append("<td style='white-space:nowrap;text-align:right;'><div class='tar-actions'><span role='button' tabindex='0' class='btn-ic' title='Editar' onclick='abrirModalTarea(" + id + ")'>" + icEdit + "</span><span role='button' tabindex='0' class='btn-ic btn-ic--del' title='Eliminar' onclick='eliminarTarea(" + id + ", \"" + HttpUtility.JavaScriptStringEncode(tit) + "\")'>" + icDel + "</span></div></td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            sb.Append("<tr><td colspan='7' style='color:#dc2626;padding:20px;'>Error cargando tareas: " + Server.HtmlEncode(ex.Message) + "</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr><td colspan='7' style='text-align:center;color:#64748b;padding:34px;'>No hay tareas registradas. Crea una con <strong>＋ Nueva tarea</strong> o convierte una solicitud desde <strong>Solicitudes</strong>.</td></tr>");

        HtmlFilasTareas = sb.ToString();
        JsonCatalogos = js.Serialize(new { expedientes = expedientes, responsables = responsables });
        JsonTareas = js.Serialize(tareasJson);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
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
        }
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
        .tar-bar-bg { flex: 1; height: 7px; background: #E2E8F0; border-radius: 9999px; overflow: hidden; }
        .tar-bar-fill { height: 100%; border-radius: 9999px; }
        .tar-pct { font-size: 11.5px; font-weight: 700; color: #334155; width: 34px; text-align: right; }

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
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="tar-container">
        <div class="tar-header">
            <div>
                <h1>Tareas y Pendientes</h1>
                <p>Control de plazos, responsables, dependencias y avance en tiempo real</p>
            </div>
            <span role="button" tabindex="0" class="btn-tar-primary" onclick="abrirModalTarea(0)">＋ Nueva tarea</span>
        </div>

        <div class="tar-kpi-strip">
            <div class="tar-kpi tar-kpi--hero">
                <div>
                    <div class="tar-kpi-lbl">Total tareas</div>
                    <div class="tar-kpi-num"><%= TotalTareas %></div>
                    <div class="tar-kpi-sub">Registradas en el estudio</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M9 11l3 3L22 4"/><path d="M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--pend">
                <div>
                    <div class="tar-kpi-lbl">Pendientes</div>
                    <div class="tar-kpi-num"><%= TotalPendientes %></div>
                    <div class="tar-kpi-sub">Por completar</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--urg">
                <div>
                    <div class="tar-kpi-lbl">Urgentes</div>
                    <div class="tar-kpi-num"><%= TotalUrgentes %></div>
                    <div class="tar-kpi-sub">Prioridad alta</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg></span>
            </div>
            <div class="tar-kpi tar-kpi--done">
                <div>
                    <div class="tar-kpi-lbl">Completadas</div>
                    <div class="tar-kpi-num"><%= TotalCompletadas %></div>
                    <div class="tar-kpi-sub">Finalizadas</div>
                </div>
                <span class="tar-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><polyline points="20 6 9 17 4 12"/></svg></span>
            </div>
        </div>

        <div class="tar-filters">
            <span role="button" tabindex="0" class="tar-fpill active" onclick="setFiltroTar('ALL', this)">Todas</span>
            <span role="button" tabindex="0" class="tar-fpill" onclick="setFiltroTar('PENDIENTE', this)">Pendientes</span>
            <span role="button" tabindex="0" class="tar-fpill" onclick="setFiltroTar('EN_PROGRESO', this)">En progreso</span>
            <span role="button" tabindex="0" class="tar-fpill" onclick="setFiltroTar('BLOQUEADA', this)">Bloqueadas</span>
            <span role="button" tabindex="0" class="tar-fpill" onclick="setFiltroTar('COMPLETADA', this)">Completadas</span>
            <span role="button" tabindex="0" class="tar-fpill" onclick="setFiltroTar('URGENTE', this)">Urgentes</span>
            <input type="text" id="txtBuscarTar" class="tar-search" placeholder="Buscar tarea, expediente, responsable o dependencia..." oninput="aplicarFiltrosTar()" />
        </div>

        <div class="tar-card">
            <table class="tar-table">
                <thead>
                    <tr>
                        <th></th>
                        <th>Tarea / Dependencia / Origen</th>
                        <th>Responsable</th>
                        <th>Avance</th>
                        <th>Estado</th>
                        <th>Prioridad / Límite</th>
                        <th style="text-align:right;">Acciones</th>
                    </tr>
                </thead>
                <tbody id="tbodyTareas">
                    <%= HtmlFilasTareas %>
                </tbody>
            </table>
        </div>
    </div>

    <div id="modalTarBg" class="tar-modal-bg" onclick="if(event.target===this){cerrarModalTar();}else{cerrarCSelectsTar(event.target);}">
        <div class="tar-modal">
            <h3 id="lblModalTarTit">Nueva tarea</h3>
            <input type="hidden" id="hdTarId" value="0" />
            <div class="tar-grid">
                <div class="tar-field tar-full">
                    <label>Título de la tarea *</label>
                    <input type="text" id="txtTarTitulo" class="tar-input" placeholder="Ej. Presentar escrito de contestación" oninput="limpiarErrTar()" />
                    <div id="errTarTitulo" class="tar-field-err">Este campo es obligatorio.</div>
                </div>
                <div class="tar-field tar-full">
                    <label>Expediente asociado (opcional)</label>
                    <div id="csTarExp" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Responsable</label>
                    <div id="csTarResp" class="tar-cselect"></div>
                </div>
                <div class="tar-field">
                    <label>Colaboradoras</label>
                    <input type="text" id="txtTarColab" class="tar-input" placeholder="Ej. Asistente Legal" />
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
                    <input type="number" id="txtTarAvance" class="tar-input" min="0" max="100" value="0" />
                </div>
                <div class="tar-field">
                    <label>Fecha límite</label>
                    <input type="date" id="txtTarLimite" class="tar-input" />
                </div>
                <div class="tar-field tar-full">
                    <label>Dependencia (opcional)</label>
                    <input type="text" id="txtTarDep" class="tar-input" placeholder="Ej. No se puede presentar hasta recibir poder apostillado" />
                </div>
                <div class="tar-field tar-full">
                    <label>Siguiente acción</label>
                    <input type="text" id="txtTarSig" class="tar-input" placeholder="Ej. Llamar a notaría para confirmar firma" />
                </div>
            </div>
            <div id="errTarGeneral" class="tar-err-banner"></div>
            <div class="tar-modal-actions">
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
    <script>
        var TAR_CAT = <%= JsonCatalogos %>;
        var TAR_LIST = <%= JsonTareas %>;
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
            }
        }

        function cerrarCSelectsTar(target) {
            var all = document.querySelectorAll('.tar-cselect.open');
            for (var i = 0; i < all.length; i++) {
                if (!target || !all[i].contains(target)) all[i].classList.remove('open');
            }
        }

        function setFiltroTar(val, el) {
            tarFiltro = val;
            var btns = document.querySelectorAll('.tar-fpill');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === el);
            aplicarFiltrosTar();
        }

        function aplicarFiltrosTar() {
            var q = (document.getElementById('txtBuscarTar').value || '').trim().toLowerCase();
            var trs = document.querySelectorAll('#tbodyTareas tr[data-estado]');
            for (var i = 0; i < trs.length; i++) {
                var tr = trs[i];
                var okF = tarFiltro === 'ALL' ||
                    (tarFiltro === 'URGENTE' && tr.getAttribute('data-prio') === 'URGENTE' && tr.getAttribute('data-estado') !== 'COMPLETADA') ||
                    (tr.getAttribute('data-estado') === tarFiltro);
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

        function abrirModalTarea(id) {
            limpiarErrTar();
            var t = null;
            for (var i = 0; i < TAR_LIST.length; i++) { if (TAR_LIST[i].id === id) { t = TAR_LIST[i]; break; } }
            document.getElementById('hdTarId').value = id || 0;
            document.getElementById('lblModalTarTit').textContent = t ? 'Editar tarea' : 'Nueva tarea';
            document.getElementById('txtTarTitulo').value = t ? t.titulo : '';
            document.getElementById('txtTarColab').value = t ? (t.colaboradoras || '') : '';
            document.getElementById('txtTarAvance').value = t ? t.avance : 0;
            document.getElementById('txtTarLimite').value = t ? (t.fechaLimite || '') : '';
            document.getElementById('txtTarDep').value = t ? (t.dependencia || '') : '';
            document.getElementById('txtTarSig').value = t ? (t.siguienteAccion || '') : '';

            var expOpts = [{ val: '0', text: '-- Sin expediente --' }];
            (TAR_CAT.expedientes || []).forEach(function (e) { expOpts.push({ val: e.id, text: e.texto }); });
            renderTarSelect('csTarExp', expOpts, t ? t.expedienteId : 0);

            var respOpts = [{ val: '', text: '-- Por asignar --' }];
            (TAR_CAT.responsables || []).forEach(function (r) { respOpts.push({ val: r, text: r }); });
            renderTarSelect('csTarResp', respOpts, t ? t.responsable : '');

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

            document.getElementById('modalTarBg').classList.add('open');
        }

        function cerrarModalTar() { cerrarCSelectsTar(); document.getElementById('modalTarBg').classList.remove('open'); }

        function guardarTarea() {
            limpiarErrTar();
            var id = parseInt(document.getElementById('hdTarId').value, 10) || 0;
            var inp = document.getElementById('txtTarTitulo');
            var titulo = (inp.value || '').trim();
            if (!titulo) {
                inp.classList.add('tar-input--err');
                document.getElementById('errTarTitulo').classList.add('show');
                inp.focus();
                return;
            }
            fetch('GuardarTarea.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: id > 0 ? 'editar' : 'crear',
                    tareaId: id,
                    titulo: titulo,
                    expedienteId: csTarVals['csTarExp'] || 0,
                    responsable: csTarVals['csTarResp'] || '',
                    colaboradoras: (document.getElementById('txtTarColab').value || '').trim(),
                    prioridad: csTarVals['csTarPrio'] || 'NORMAL',
                    estado: csTarVals['csTarEst'] || 'PENDIENTE',
                    avance: parseInt(document.getElementById('txtTarAvance').value, 10) || 0,
                    fechaLimite: document.getElementById('txtTarLimite').value || '',
                    dependencia: (document.getElementById('txtTarDep').value || '').trim(),
                    siguienteAccion: (document.getElementById('txtTarSig').value || '').trim()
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
                if (res && res.success) window.location.reload();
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
    </script>
</asp:Content>
