<%@ Page Title="Solicitudes Nuevas - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    protected int CntRecibida = 0;
    protected int CntRevision = 0;
    protected int CntAsignada = 0;
    protected int CntEjecucion = 0;
    protected int CntFinalizada = 0;
    protected string HtmlFilasSolicitudes = "";
    protected string JsonCatalogos = "{}";
    protected string JsonSolicitudes = "[]";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        CargarDatos();
    }

    private static string EtiquetaCanal(string canal)
    {
        switch ((canal ?? "").ToUpperInvariant())
        {
            case "WHATSAPP": return "WhatsApp";
            case "CORREO": return "Correo";
            case "REUNION": return "Reunión";
            case "GERENCIA": return "Gerencia";
            default: return string.IsNullOrEmpty(canal) ? "Otro" : canal;
        }
    }

    private static string ClaseCanal(string canal)
    {
        switch ((canal ?? "").ToUpperInvariant())
        {
            case "WHATSAPP": return "ch-wa";
            case "CORREO": return "ch-mail";
            case "REUNION": return "ch-meet";
            case "GERENCIA": return "ch-mgmt";
            default: return "ch-other";
        }
    }

    private static string EtiquetaEstado(string est)
    {
        switch ((est ?? "").ToUpperInvariant())
        {
            case "RECIBIDA": return "Recibida";
            case "PENDIENTE_REVISION": return "Pendiente revisión";
            case "ASIGNADA": return "Asignada";
            case "EN_EJECUCION": return "En ejecución";
            case "FINALIZADA": return "Finalizada";
            default: return string.IsNullOrEmpty(est) ? "Recibida" : est;
        }
    }

    private static string ClaseEstado(string est)
    {
        switch ((est ?? "").ToUpperInvariant())
        {
            case "RECIBIDA": return "st-rec";
            case "PENDIENTE_REVISION": return "st-rev";
            case "ASIGNADA": return "st-asg";
            case "EN_EJECUCION": return "st-eje";
            case "FINALIZADA": return "st-fin";
            default: return "st-rec";
        }
    }

    private void CargarDatos()
    {
        var js = new JavaScriptSerializer();
        var clientes = new List<object>();
        var paises = new List<object>();
        var responsables = new List<string>();
        var solicitudesJson = new List<object>();
        var sb = new StringBuilder();

        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();

                using (SqlCommand cmd = new SqlCommand("SELECT ClienteId, NombreRazonSocial FROM dbo.LegalClientes ORDER BY NombreRazonSocial", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        clientes.Add(new { id = Convert.ToInt32(r["ClienteId"]), nombre = Convert.ToString(r["NombreRazonSocial"]) });
                }

                using (SqlCommand cmd = new SqlCommand("SELECT PaisId, Nombre FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY CASE WHEN Nombre='Ecuador' THEN 0 ELSE 1 END, Nombre", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        paises.Add(new { id = Convert.ToInt32(r["PaisId"]), nombre = Convert.ToString(r["Nombre"]) });
                }

                var fotosResp = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                using (SqlCommand cmd = new SqlCommand("SELECT Nombre, ISNULL(FotoBase64,'') AS FotoBase64 FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string n = Convert.ToString(r["Nombre"]);
                        if (!string.IsNullOrWhiteSpace(n)) responsables.Add(n);
                        string f = Convert.ToString(r["FotoBase64"]);
                        if (!string.IsNullOrEmpty(n) && !string.IsNullOrEmpty(f)) fotosResp[n] = f;
                    }
                }

                string sql = @"
                    SELECT
                        s.SolicitudId, s.CodigoSolicitud, s.Titulo, ISNULL(s.Descripcion,'') AS Descripcion,
                        s.CanalOrigen, s.ClienteId, ISNULL(c.NombreRazonSocial,'') AS ClienteNombre,
                        ISNULL(s.SolicitanteTexto,'') AS SolicitanteTexto,
                        s.PaisId, ISNULL(p.Nombre,'Ecuador') AS PaisNombre,
                        s.Ambito, ISNULL(s.Materia,'Asesoría') AS Materia,
                        s.Prioridad, s.Estado, ISNULL(s.ResponsableAsignado,'') AS ResponsableAsignado,
                        s.FechaSolicitud, s.FechaEntrega,
                        s.ExpedienteConvertidoId, ISNULL(e.CodigoIdentificador,'') AS ExpedienteCodigo,
                        s.TareaConvertidaId
                    FROM dbo.LegalSolicitudes s
                    LEFT JOIN dbo.LegalClientes c ON s.ClienteId = c.ClienteId
                    LEFT JOIN dbo.LegalPaises p ON s.PaisId = p.PaisId
                    LEFT JOIN dbo.LegalExpedientes e ON s.ExpedienteConvertidoId = e.ExpedienteId
                    ORDER BY s.FechaSolicitud DESC, s.SolicitudId DESC";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["SolicitudId"]);
                        string cod = Convert.ToString(r["CodigoSolicitud"]);
                        string tit = Convert.ToString(r["Titulo"]);
                        string desc = Convert.ToString(r["Descripcion"]);
                        string canal = Convert.ToString(r["CanalOrigen"]).ToUpperInvariant();
                        int cliId = r["ClienteId"] != DBNull.Value ? Convert.ToInt32(r["ClienteId"]) : 0;
                        string cliNom = Convert.ToString(r["ClienteNombre"]);
                        string solTxt = Convert.ToString(r["SolicitanteTexto"]);
                        int paisId = r["PaisId"] != DBNull.Value ? Convert.ToInt32(r["PaisId"]) : 0;
                        string paisNom = Convert.ToString(r["PaisNombre"]);
                        string amb = paisNom.Equals("Ecuador", StringComparison.OrdinalIgnoreCase) ? "LOCAL" : "INTERNACIONAL";
                        string mat = Convert.ToString(r["Materia"]);
                        string prio = Convert.ToString(r["Prioridad"]).ToUpperInvariant();
                        string est = Convert.ToString(r["Estado"]).ToUpperInvariant();
                        string resp = Convert.ToString(r["ResponsableAsignado"]);
                        DateTime fSol = Convert.ToDateTime(r["FechaSolicitud"]);
                        string fEntIso = r["FechaEntrega"] != DBNull.Value ? Convert.ToDateTime(r["FechaEntrega"]).ToString("yyyy-MM-dd") : "";
                        string fEntTxt = r["FechaEntrega"] != DBNull.Value ? Convert.ToDateTime(r["FechaEntrega"]).ToString("dd/MM/yyyy") : "Por definir";
                        int expId = r["ExpedienteConvertidoId"] != DBNull.Value ? Convert.ToInt32(r["ExpedienteConvertidoId"]) : 0;
                        string expCod = Convert.ToString(r["ExpedienteCodigo"]);
                        int tarId = r["TareaConvertidaId"] != DBNull.Value ? Convert.ToInt32(r["TareaConvertidaId"]) : 0;

                        if (est == "RECIBIDA") CntRecibida++;
                        else if (est == "PENDIENTE_REVISION") CntRevision++;
                        else if (est == "ASIGNADA") CntAsignada++;
                        else if (est == "EN_EJECUCION") CntEjecucion++;
                        else if (est == "FINALIZADA") CntFinalizada++;

                        solicitudesJson.Add(new
                        {
                            id = id, codigo = cod, titulo = tit, descripcion = desc, canal = canal,
                            clienteId = cliId, clienteNombre = cliNom, solicitante = solTxt,
                            paisId = paisId, paisNombre = paisNom, ambito = amb, materia = mat,
                            prioridad = prio, estado = est, responsable = resp,
                            fechaEntrega = fEntIso, expedienteId = expId, expedienteCodigo = expCod, tareaId = tarId
                        });

                        string solicitanteDisplay = !string.IsNullOrEmpty(cliNom) ? cliNom : (!string.IsNullOrEmpty(solTxt) ? solTxt : "Sin especificar");
                        string prioBadge = prio == "URGENTE"
                            ? "<span class='prio-pill prio-urg'>Urgente</span>"
                            : (prio == "ALTA" ? "<span class='prio-pill prio-alta'>Alta</span>" : "<span class='prio-pill prio-norm'>Normal</span>");

                        string dotCol = canal == "WHATSAPP" ? "#16A34A" : (canal == "CORREO" ? "#0A54A9" : (canal == "REUNION" ? "#9333EA" : "#D97706"));
                        string chIcon = canal == "WHATSAPP"
                            ? "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'><path d='M21 11.5a8.38 8.38 0 0 1-.9 3.8 8.5 8.5 0 0 1-7.6 4.7 8.38 8.38 0 0 1-3.8-.9L3 21l1.9-5.7a8.38 8.38 0 0 1-.9-3.8 8.5 8.5 0 0 1 4.7-7.6 8.38 8.38 0 0 1 3.8-.9h.5a8.48 8.48 0 0 1 8 8v.5z'/></svg>"
                            : (canal == "CORREO"
                                ? "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'><path d='M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z'/><polyline points='22,6 12,13 2,6'/></svg>"
                                : (canal == "REUNION"
                                    ? "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'><path d='M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2'/><circle cx='9' cy='7' r='4'/></svg>"
                                    : "<svg width='12' height='12' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'><polygon points='12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2'/></svg>"));

                        string respShow = string.IsNullOrEmpty(resp) ? "Sin asignar" : resp;
                        string respIni = "SA";
                        if (!string.IsNullOrEmpty(resp))
                        {
                            string[] rPts = resp.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            var rClean = new List<string>();
                            foreach (string rp in rPts)
                            {
                                string cl = rp.Trim('.');
                                if (cl.Equals("Dra", StringComparison.OrdinalIgnoreCase) || cl.Equals("Dr", StringComparison.OrdinalIgnoreCase) || cl.Equals("Abg", StringComparison.OrdinalIgnoreCase)) continue;
                                rClean.Add(cl);
                            }
                            if (rClean.Count >= 2) respIni = (rClean[0].Substring(0, 1) + rClean[1].Substring(0, 1)).ToUpperInvariant();
                            else if (rClean.Count == 1 && rClean[0].Length >= 2) respIni = rClean[0].Substring(0, 2).ToUpperInvariant();
                            else if (rClean.Count == 1) respIni = rClean[0].Substring(0, 1).ToUpperInvariant();
                        }

                        string convHtml = "";
                        if (expId > 0)
                            convHtml += "<a class='conv-link' href='FichaAsunto.aspx?id=EXP-" + expId + "'>" + Server.HtmlEncode(string.IsNullOrEmpty(expCod) ? ("EXP-" + expId) : expCod) + "</a> ";
                        if (tarId > 0)
                            convHtml += "<span class='conv-task'>Tarea #" + tarId + "</span> ";
                        if (expId == 0)
                            convHtml += "<span role='button' tabindex='0' class='btn-conv-exp' onclick='abrirModalConvertir(" + id + ", \"expediente\")'>Expediente</span> ";
                        if (tarId == 0)
                            convHtml += "<span role='button' tabindex='0' class='btn-conv-tar' onclick='abrirModalConvertir(" + id + ", \"tarea\")'>Tarea</span> ";

                        string icEdit = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M12 20h9'/><path d='M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z'/></svg>";
                        string icDel = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><polyline points='3 6 5 6 21 6'/><path d='M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2'/></svg>";

                        sb.Append("<tr data-canal='" + Server.HtmlEncode(canal) + "' data-estado='" + Server.HtmlEncode(est) + "' data-ambito='" + Server.HtmlEncode(amb) + "'>")
                          .Append("<td><div class='sol-cod'>" + Server.HtmlEncode(cod) + "</div><div class='sol-date'><span class='sol-ch-dot' style='background:" + dotCol + ";'></span>" + fSol.ToString("dd/MM/yyyy") + "</div></td>")
                          .Append("<td><span class='ch-pill " + ClaseCanal(canal) + "'>" + chIcon + " " + EtiquetaCanal(canal) + "</span></td>")
                          .Append("<td><div class='sol-tit'>" + Server.HtmlEncode(tit) + "</div><div class='sol-sub'>" + Server.HtmlEncode(solicitanteDisplay) + " · " + Server.HtmlEncode(paisNom) + " (" + (amb == "INTERNACIONAL" ? "Intl." : "Local") + ")</div></td>")
                          .Append("<td>" + prioBadge + "</td>")
                          .Append("<td><span role='button' tabindex='0' class='st-pill " + ClaseEstado(est) + "' onclick='abrirModalEstado(" + id + ")' title='Cambiar estado'>" + EtiquetaEstado(est) + " ▾</span></td>")
                          .Append("<td><div class='sol-resp-wrap'>" + (fotosResp.ContainsKey(respShow) ? "<img src='" + HttpUtility.HtmlAttributeEncode(fotosResp[respShow]) + "' alt='' style='width:30px;height:30px;border-radius:9999px;object-fit:cover;border:1.5px solid #cbd5e1;flex-shrink:0;' />" : "<span class='sol-resp-av'>" + Server.HtmlEncode(respIni) + "</span>") + "<div><div class='sol-resp'>" + Server.HtmlEncode(respShow) + "</div><div class='sol-date'>Entrega: " + Server.HtmlEncode(fEntTxt) + "</div></div></div></td>")
                          .Append("<td style='white-space:nowrap;'><div class='sol-actions-wrap'>" + convHtml + "<span role='button' tabindex='0' class='btn-ic' title='Editar' onclick='abrirModalSolicitud(" + id + ")'>" + icEdit + "</span><span role='button' tabindex='0' class='btn-ic btn-ic--del' title='Eliminar' onclick='eliminarSolicitud(" + id + ", \"" + HttpUtility.JavaScriptStringEncode(cod) + "\")'>" + icDel + "</span></div></td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='7' style='color:#dc2626;padding:20px;'>No se pudieron cargar las solicitudes. Inténtalo nuevamente.</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr id='rowEmptySol'><td colspan='7' style='text-align:center;color:#64748b;padding:34px;'>No hay solicitudes registradas todavía. Haz clic en <strong>＋ Nueva solicitud</strong> para registrar una.</td></tr>");

        HtmlFilasSolicitudes = sb.ToString();
        JsonCatalogos = js.Serialize(new { clientes = clientes, paises = paises, responsables = responsables });
        JsonSolicitudes = js.Serialize(solicitudesJson);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <style>
        .sol-container { width: 100%; background: #F8FAFC; padding: 16px 20px 24px; box-sizing: border-box; font-family: 'Segoe UI', system-ui, sans-serif; color: #0f172a; }
        .sol-header { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; margin-bottom: 18px; }
        .sol-header h1 { margin: 0; font-size: 1.6rem; font-weight: 800; color: #0F315F; letter-spacing: -.02em; }
        .sol-header p { margin: 4px 0 0; font-size: 13px; color: #64748B; }
        .btn-sol-primary {
            display: inline-flex; align-items: center; gap: 6px; padding: 10px 20px; border-radius: 9999px;
            background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); color: #FFFFFF; font-size: 13px; font-weight: 700;
            cursor: pointer; user-select: none; box-shadow: 0 6px 18px rgba(10, 84, 169, 0.28); transition: transform .12s, filter .15s;
        }
        .btn-sol-primary:hover { filter: brightness(1.08); transform: translateY(-1px); }

        /* KPIs 5 Columnas */
        .sol-kpi-strip { display: grid; grid-template-columns: repeat(5, 1fr); gap: 14px; margin-bottom: 18px; }
        .sol-kpi {
            position: relative; background: #FFFFFF; border-radius: 16px; padding: 16px 18px;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04); cursor: pointer;
            transition: transform .14s, box-shadow .15s; user-select: none;
            display: flex; justify-content: space-between; align-items: flex-start; gap: 10px;
        }
        .sol-kpi:hover { transform: translateY(-2px); box-shadow: 0 10px 24px rgba(15, 49, 95, 0.10); }
        .sol-kpi.active { box-shadow: 0 0 0 2.5px #0A54A9, 0 10px 24px rgba(10, 84, 169, 0.14); }
        .sol-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .sol-kpi-num { font-size: 30px; font-weight: 800; line-height: 1.1; margin-top: 6px; }
        .sol-kpi-sub { font-size: 11.5px; color: #64748B; margin-top: 4px; font-weight: 500; }
        .sol-kpi-ic {
            width: 32px; height: 32px; border-radius: 9999px; flex-shrink: 0;
            display: inline-flex; align-items: center; justify-content: center;
        }

        /* Primera Tarjeta: Hero Card */
        .sol-kpi--hero {
            background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%);
            border: 1.5px solid #0A54A9;
            box-shadow: 0 10px 24px rgba(15, 49, 95, 0.22);
        }
        .sol-kpi--hero .sol-kpi-lbl { color: #BAE6FD; }
        .sol-kpi--hero .sol-kpi-num { color: #FFFFFF; }
        .sol-kpi--hero .sol-kpi-sub { color: #E0F2FE; }
        .sol-kpi--hero .sol-kpi-ic {
            background: rgba(255, 255, 255, 0.15);
            border: 1px solid rgba(255, 255, 255, 0.25);
            color: #FFFFFF;
        }
        /* Otras 4 Tarjetas */
        .sol-kpi--rev { border: 1.5px solid #FDE68A; }
        .sol-kpi--rev .sol-kpi-num { color: #B45309; }
        .sol-kpi--rev .sol-kpi-ic { background: #FFFBEB; color: #D97706; }

        .sol-kpi--asg { border: 1.5px solid #C7D2FE; }
        .sol-kpi--asg .sol-kpi-num { color: #4338CA; }
        .sol-kpi--asg .sol-kpi-ic { background: #EEF2FF; color: #4F46E5; }

        .sol-kpi--eje { border: 1.5px solid #E9D5FF; }
        .sol-kpi--eje .sol-kpi-num { color: #7E22CE; }
        .sol-kpi--eje .sol-kpi-ic { background: #FAF5FF; color: #9333EA; }

        .sol-kpi--fin { border: 1.5px solid #A7F3D0; }
        .sol-kpi--fin .sol-kpi-num { color: #047857; }
        .sol-kpi--fin .sol-kpi-ic { background: #ECFDF5; color: #059669; }

        /* Barra de filtros en píldora */
        .sol-filters {
            display: flex; flex-wrap: wrap; gap: 10px; align-items: center; margin-bottom: 16px;
            background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 16px; padding: 12px 16px;
            box-shadow: 0 2px 10px rgba(15, 23, 42, 0.03);
        }
        .sol-pill-group { display: inline-flex; gap: 6px; flex-wrap: wrap; }
        .sol-fpill {
            padding: 6px 14px; border-radius: 9999px; border: 1px solid #E2E8F0; background: #F8FAFC;
            font-size: 12px; font-weight: 600; color: #475569; cursor: pointer; user-select: none; transition: all .14s;
        }
        .sol-fpill:hover { background: #F1F5F9; border-color: #CBD5E1; }
        #grpCanal .sol-fpill.active { background: #0A54A9; border-color: #0A54A9; color: #FFFFFF; }
        #grpAmbito .sol-fpill.active { background: #0F315F; border-color: #0F315F; color: #FFFFFF; }
        .sol-search {
            flex: 1 1 220px; min-width: 180px; padding: 8px 16px !important; border: 1px solid #CBD5E1 !important;
            border-radius: 9999px !important; font-size: 13px !important; background: #F8FAFC !important; color: #0f172a !important; box-shadow: none !important;
        }
        .sol-search:focus { background: #FFFFFF !important; border-color: #0A54A9 !important; outline: none !important; }

        /* Tabla Limpia */
        .sol-card {
            background: #FFFFFF; border-radius: 16px; border: 2px solid rgba(15, 49, 95, 0.15);
            box-shadow: 0 10px 28px rgba(15, 49, 95, 0.06); overflow: hidden; overflow-x: auto;
        }
        .sol-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .sol-table th {
            text-align: left; padding: 13px 16px; font-size: 11px; text-transform: uppercase; letter-spacing: .05em;
            color: #64748B; font-weight: 800; background: linear-gradient(180deg, #F8FAFC 0%, #F1F5F9 100%);
            border-bottom: 1px solid #E2E8F0; border-left: none; border-right: none;
        }
        .sol-table td { padding: 16px 16px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .sol-table tbody tr { transition: background .12s; }
        .sol-table tbody tr:hover { background: #F4F8FF; }
        .sol-table tr:last-child td { border-bottom: none; }
        .sol-cod { font-weight: 800; color: #0F315F; font-size: 12.5px; }
        .sol-date { display: flex; align-items: center; gap: 6px; font-size: 11.5px; color: #64748B; margin-top: 3px; }
        .sol-ch-dot { width: 7px; height: 7px; border-radius: 9999px; display: inline-block; flex-shrink: 0; }
        .sol-tit { font-weight: 700; color: #0f172a; }
        .sol-sub { font-size: 12px; color: #64748B; margin-top: 3px; }
        .sol-resp-wrap { display: flex; align-items: center; gap: 10px; }
        .sol-resp-av {
            width: 32px; height: 32px; border-radius: 9999px; flex-shrink: 0;
            background: linear-gradient(135deg, #0F315F, #0A54A9); color: #FFFFFF;
            font-size: 11px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center;
        }
        .sol-resp { font-weight: 700; color: #1e293b; font-size: 12.5px; }

        .ch-pill { display: inline-flex; align-items: center; gap: 5px; padding: 4px 11px; border-radius: 9999px; font-size: 11.5px; font-weight: 700; }
        .ch-wa { background: #dcfce7; color: #15803d; }
        .ch-mail { background: #dbeafe; color: #0A54A9; }
        .ch-meet { background: #f3e8ff; color: #7e22ce; }
        .ch-mgmt { background: #fef3c7; color: #b45309; }
        .ch-other { background: #f1f5f9; color: #475569; }

        .prio-pill { display: inline-block; padding: 4px 11px; border-radius: 9999px; font-size: 11.5px; font-weight: 700; }
        .prio-urg { background: #fee2e2; color: #b91c1c; }
        .prio-alta { background: #ffedd5; color: #c2410c; }
        .prio-norm { background: #f1f5f9; color: #475569; }

        .st-pill { display: inline-flex; align-items: center; gap: 4px; padding: 5px 12px; border-radius: 9999px; font-size: 11.5px; font-weight: 700; cursor: pointer; user-select: none; }
        .st-rec { background: #e0f2fe; color: #0369a1; }
        .st-rev { background: #fef3c7; color: #b45309; }
        .st-asg { background: #e0e7ff; color: #4338ca; }
        .st-eje { background: #fae8ff; color: #86198f; }
        .st-fin { background: #dcfce7; color: #047857; }

        .sol-actions-wrap { display: inline-flex; align-items: center; gap: 6px; }
        .btn-conv-exp, .btn-conv-tar, .conv-link, .conv-task {
            display: inline-flex; align-items: center; padding: 5px 12px; border-radius: 9999px; font-size: 11.5px;
            font-weight: 700; cursor: pointer; text-decoration: none; user-select: none;
        }
        .btn-conv-exp { background: #eff6ff; color: #0A54A9; border: 1px solid #bfdbfe; }
        .btn-conv-exp:hover { background: #0A54A9; color: #FFFFFF; border-color: #0A54A9; }
        .btn-conv-tar { background: #ecfdf5; color: #047857; border: 1px solid #a7f3d0; }
        .btn-conv-tar:hover { background: #059669; color: #FFFFFF; border-color: #059669; }
        .conv-link { background: #dbeafe; color: #0A54A9; border: 1px solid #93c5fd; }
        .conv-task { background: #dcfce7; color: #047857; border: 1px solid #86efac; cursor: default; }
        .btn-ic {
            display: inline-flex; align-items: center; justify-content: center; width: 32px; height: 32px;
            border-radius: 9999px; border: 1px solid #e2e8f0; background: #ffffff; color: #475569; cursor: pointer; user-select: none;
            transition: all .14s;
        }
        .btn-ic:hover { background: #eff6ff; border-color: #bfdbfe; color: #0A54A9; }
        .btn-ic--del:hover { background: #fef2f2; border-color: #fecaca; color: #dc2626; }

        /* Modales propios sin Telerik */
        .sol-modal-bg {
            display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0;
            background: linear-gradient(135deg, rgba(15,23,42,.58), rgba(11,51,82,.72));
            backdrop-filter: blur(4px); -webkit-backdrop-filter: blur(4px);
            z-index: 99999; align-items: center; justify-content: center;
        }
        .sol-modal-bg.open { display: flex; }
        .sol-modal {
            background: #fff; border-radius: 16px; width: 94%; max-width: 580px; padding: 22px 24px;
            box-shadow: 0 24px 48px rgba(15,23,42,.3); border: 1px solid #e2e8f0; max-height: 92vh; overflow-y: auto;
        }
        .sol-modal h3 { margin: 0 0 14px; font-size: 17px; font-weight: 800; color: #0b3352; }
        .sol-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 11px; }
        .sol-full { grid-column: 1 / -1; }
        .sol-field label { display: block; font-size: 11.5px; font-weight: 700; color: #475569; margin-bottom: 4px; text-transform: uppercase; letter-spacing: .03em; }
        .sol-input {
            width: 100% !important; box-sizing: border-box !important; padding: 8px 11px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important; font-family: inherit !important;
        }
        .sol-cselect { position: relative; user-select: none; }
        .sol-cselect-btn {
            display: flex; align-items: center; justify-content: space-between; padding: 8px 11px;
            border: 1px solid #cbd5e1; border-radius: 9px; background: #fff; font-size: 13px; color: #0f172a; cursor: pointer;
        }
        .sol-cselect-list {
            display: none; position: absolute; left: 0; right: 0; top: calc(100% + 4px); background: #fff;
            border: 1px solid #cbd5e1; border-radius: 10px; box-shadow: 0 12px 26px rgba(15,23,42,.16);
            z-index: 100005; max-height: 190px; overflow-y: auto; padding: 4px;
        }
        .sol-cselect.open .sol-cselect-list { display: block; }
        .sol-cselect-opt { padding: 7px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer; }
        .sol-cselect-opt:hover { background: #eff6ff; color: #1d4ed8; }
        .sol-cselect-opt.active { background: #dbeafe; color: #1d4ed8; font-weight: 700; }
        .sol-modal-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .btn-sol-cancel { padding: 9px 16px; border-radius: 10px; background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; font-size: 13px; font-weight: 600; cursor: pointer; user-select: none; }
        .sol-field-err { display: none; color: #dc2626; font-size: 11.5px; font-weight: 600; margin-top: 4px; }
        .sol-field-err.show { display: block; }
        .sol-input--err { border-color: #ef4444 !important; background: #fef2f2 !important; }
        .sol-err-banner { display: none; margin-top: 10px; padding: 9px 12px; border-radius: 9px; background: #fef2f2; border: 1px solid #fecaca; color: #b91c1c; font-size: 12.5px; font-weight: 600; }
        .sol-err-banner.show { display: block; }
        @media (max-width: 900px) { .sol-kpi-strip { grid-template-columns: repeat(2, 1fr); } .sol-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="sol-container">
        <div class="sol-header">
            <div>
                <h1>Bandeja de Solicitudes</h1>
                <p>Registro centralizado de pedidos por WhatsApp, correo, reunión o gerencia antes de convertirse en trámite o tarea</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                <span role="button" tabindex="0" class="btn-sol-primary legal-theme-secondary" style="background:#fff;color:#0F172A;border:1px solid #CBD5E1;" onclick="LegalImport.abrir({ modulo: 'SOLICITUDES', onSuccess: function(){ location.reload(); } })">Importar</span>
                <span role="button" tabindex="0" class="btn-sol-primary" onclick="abrirModalSolicitud(0)">＋ Nueva solicitud</span>
            </div>
        </div>

        <div class="sol-kpi-strip">
            <div class="sol-kpi sol-kpi--hero" data-st="RECIBIDA" onclick="filtrarPorKpi('RECIBIDA', this)">
                <div>
                    <div class="sol-kpi-lbl">Recibidas</div>
                    <div class="sol-kpi-num"><%= CntRecibida %></div>
                    <div class="sol-kpi-sub">Nuevos ingresos hoy</div>
                </div>
                <span class="sol-kpi-ic" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><polyline points="22 12 16 12 14 15 10 15 8 12 2 12"/><path d="M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z"/></svg>
                </span>
            </div>
            <div class="sol-kpi sol-kpi--rev" data-st="PENDIENTE_REVISION" onclick="filtrarPorKpi('PENDIENTE_REVISION', this)">
                <div>
                    <div class="sol-kpi-lbl">Pendiente revisión</div>
                    <div class="sol-kpi-num"><%= CntRevision %></div>
                    <div class="sol-kpi-sub">Por validar alcance</div>
                </div>
                <span class="sol-kpi-ic" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
                </span>
            </div>
            <div class="sol-kpi sol-kpi--asg" data-st="ASIGNADA" onclick="filtrarPorKpi('ASIGNADA', this)">
                <div>
                    <div class="sol-kpi-lbl">Asignadas</div>
                    <div class="sol-kpi-num"><%= CntAsignada %></div>
                    <div class="sol-kpi-sub">Con responsable</div>
                </div>
                <span class="sol-kpi-ic" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="8.5" cy="7" r="4"/><polyline points="17 11 19 13 23 9"/></svg>
                </span>
            </div>
            <div class="sol-kpi sol-kpi--eje" data-st="EN_EJECUCION" onclick="filtrarPorKpi('EN_EJECUCION', this)">
                <div>
                    <div class="sol-kpi-lbl">En ejecución</div>
                    <div class="sol-kpi-num"><%= CntEjecucion %></div>
                    <div class="sol-kpi-sub">En trámite activo</div>
                </div>
                <span class="sol-kpi-ic" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><polygon points="13 2 3 14 12 14 11 22 21 10 12 10 13 2"/></svg>
                </span>
            </div>
            <div class="sol-kpi sol-kpi--fin" data-st="FINALIZADA" onclick="filtrarPorKpi('FINALIZADA', this)">
                <div>
                    <div class="sol-kpi-lbl">Finalizadas</div>
                    <div class="sol-kpi-num"><%= CntFinalizada %></div>
                    <div class="sol-kpi-sub">Completadas</div>
                </div>
                <span class="sol-kpi-ic" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/><polyline points="22 4 12 14.01 9 11.01"/></svg>
                </span>
            </div>
        </div>

        <div class="sol-filters">
            <div class="sol-pill-group" id="grpCanal">
                <span role="button" tabindex="0" class="sol-fpill active" data-val="" onclick="setFiltroCanal('', this)">Todos los canales</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="WHATSAPP" onclick="setFiltroCanal('WHATSAPP', this)">WhatsApp</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="CORREO" onclick="setFiltroCanal('CORREO', this)">Correo</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="REUNION" onclick="setFiltroCanal('REUNION', this)">Reunión</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="GERENCIA" onclick="setFiltroCanal('GERENCIA', this)">Gerencia</span>
            </div>
            <div class="sol-pill-group" id="grpAmbito">
                <span role="button" tabindex="0" class="sol-fpill active" data-val="" onclick="setFiltroAmbito('', this)">Todo ámbito</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="LOCAL" onclick="setFiltroAmbito('LOCAL', this)">Local</span>
                <span role="button" tabindex="0" class="sol-fpill" data-val="INTERNACIONAL" onclick="setFiltroAmbito('INTERNACIONAL', this)">Internacional</span>
            </div>
            <input type="text" id="txtBuscarSol" class="sol-search" placeholder="Buscar por código, asunto, solicitante o responsable..." oninput="aplicarFiltrosSol()" />
        </div>

        <div class="sol-card">
            <table class="sol-table">
                <thead>
                    <tr>
                        <th>Código</th>
                        <th>Canal</th>
                        <th>Requerimiento / Solicitante</th>
                        <th>Prioridad</th>
                        <th>Estado</th>
                        <th>Responsable / Entrega</th>
                        <th>Convertir / Acciones</th>
                    </tr>
                </thead>
                <tbody id="tbodySolicitudes">
                    <%= HtmlFilasSolicitudes %>
                </tbody>
            </table>
        </div>
    </div>

    <!-- MODAL CREAR / EDITAR SOLICITUD -->
    <div id="modalSolBg" class="sol-modal-bg" onclick="if(event.target!==this){cerrarCSelectsSol(event.target);}else{cerrarCSelectsSol();}">
        <div class="sol-modal">
            <h3 id="lblModalSolTitulo">Nueva solicitud</h3>
            <input type="hidden" id="hdSolId" value="0" />
            <div class="sol-grid">
                <div class="sol-field sol-full">
                    <label>Asunto / requerimiento *</label>
                    <input type="text" id="txtSolTitulo" class="sol-input" maxlength="200" placeholder="Ej. Revisión de contrato de distribución Perú" oninput="limpiarErrSol()" />
                    <div id="errSolTitulo" class="sol-field-err">Este campo es obligatorio.</div>
                </div>
                <div class="sol-field">
                    <label>Canal de origen</label>
                    <div id="csCanal" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Prioridad</label>
                    <div id="csPrioridad" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Cliente registrado</label>
                    <div id="csCliente" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>O solicitante libre</label>
                    <input type="text" id="txtSolSolicitante" class="sol-input" maxlength="120" placeholder="Ej. Gerencia / Juan Pérez" />
                </div>
                <div class="sol-field">
                    <label>Ámbito</label>
                    <div id="csAmbito" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>País</label>
                    <div id="csPais" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Responsable asignado</label>
                    <div id="csResponsable" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Fecha de entrega</label>
                    <input type="date" id="txtSolEntrega" class="sol-input" />
                </div>
                <div class="sol-field sol-full">
                    <label>Detalle / notas del pedido</label>
                    <textarea id="txtSolDesc" class="sol-input" rows="3" maxlength="1000" placeholder="Resume qué pidió el cliente o gerencia..."></textarea>
                </div>
            </div>
            <div id="errSolGeneral" class="sol-err-banner"></div>
            <div class="sol-modal-actions">
                <span role="button" tabindex="0" class="btn-sol-cancel" onclick="cerrarModalSol()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-sol-primary" onclick="guardarSolicitud()">Guardar solicitud</span>
            </div>
        </div>
    </div>

    <!-- MODAL CAMBIAR ESTADO -->
    <div id="modalEstBg" class="sol-modal-bg" onclick="if(event.target===this)cerrarModalEst();">
        <div class="sol-modal" style="max-width:380px;">
            <h3>Actualizar estado</h3>
            <input type="hidden" id="hdEstSolId" value="0" />
            <div id="listaEstadosSol" style="display:flex;flex-direction:column;gap:7px;"></div>
            <div class="sol-modal-actions">
                <span role="button" tabindex="0" class="btn-sol-cancel" onclick="cerrarModalEst()">Cerrar</span>
            </div>
        </div>
    </div>

    <!-- MODAL CONVERTIR A EXPEDIENTE O TAREA -->
    <div id="modalConvBg" class="sol-modal-bg" onclick="if(event.target===this){cerrarModalConv();}else{cerrarCSelectsSol(event.target);}">
        <div class="sol-modal" style="max-width:440px;">
            <h3 id="lblModalConvTitulo">Convertir solicitud</h3>
            <input type="hidden" id="hdConvSolId" value="0" />
            <input type="hidden" id="hdConvTipo" value="expediente" />
            <div class="sol-grid" style="grid-template-columns:1fr;">
                <div class="sol-field" id="wrapConvCliente">
                    <label>Cliente del expediente</label>
                    <div id="csConvCliente" class="sol-cselect"></div>
                </div>
                <div class="sol-field" id="wrapConvMateria">
                    <label>Materia</label>
                    <div id="csConvMateria" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Responsable asignado</label>
                    <div id="csConvResp" class="sol-cselect"></div>
                </div>
                <div class="sol-field">
                    <label>Fecha límite / entrega</label>
                    <input type="date" id="txtConvEntrega" class="sol-input" />
                </div>
            </div>
            <div id="errConvGeneral" class="sol-err-banner"></div>
            <div class="sol-modal-actions">
                <span role="button" tabindex="0" class="btn-sol-cancel" onclick="cerrarModalConv()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-sol-primary" onclick="ejecutarConversion()">Confirmar</span>
            </div>
        </div>
    </div>

    <!-- MODAL CONFIRMAR ELIMINACIÓN -->
    <div id="modalDelSolBg" class="sol-modal-bg" onclick="if(event.target===this)cerrarModalDelSol();">
        <div class="sol-modal" style="max-width:390px;">
            <h3>Eliminar solicitud</h3>
            <input type="hidden" id="hdDelSolId" value="0" />
            <p id="lblDelSolMsg" style="margin:0;font-size:13.5px;color:#475569;line-height:1.45;"></p>
            <div id="errDelGeneral" class="sol-err-banner"></div>
            <div class="sol-modal-actions">
                <span role="button" tabindex="0" class="btn-sol-cancel" onclick="cerrarModalDelSol()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-sol-primary" style="background:linear-gradient(135deg,#dc2626,#b91c1c);box-shadow:0 6px 16px rgba(220,38,38,.25);" onclick="confirmarEliminarSol()">Sí, eliminar</span>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var SOL_CAT = <%= JsonCatalogos %>;
        var SOL_LIST = <%= JsonSolicitudes %>;
        var filtroCanal = '', filtroAmbito = '', filtroEstadoKpi = '';
        var csValues = {};

        function renderCSelect(containerId, items, initialVal) {
            var wrap = document.getElementById(containerId);
            if (!wrap) return;
            var selItem = items[0] || { val: '', text: 'Seleccionar...' };
            for (var i = 0; i < items.length; i++) {
                if (String(items[i].val) === String(initialVal)) { selItem = items[i]; break; }
            }
            csValues[containerId] = selItem.val;
            var opts = '';
            for (var j = 0; j < items.length; j++) {
                var act = (String(items[j].val) === String(selItem.val)) ? ' active' : '';
                opts += '<div class="sol-cselect-opt' + act + '" data-val="' + String(items[j].val).replace(/"/g, '&quot;') + '" onclick="pickCSelect(\'' + containerId + '\', this, event)">' +
                    String(items[j].text).replace(/</g, '&lt;') + '</div>';
            }
            wrap.innerHTML =
                '<div role="button" tabindex="0" class="sol-cselect-btn" onclick="toggleCSelect(\'' + containerId + '\', event)">' +
                '  <span class="cs-lbl">' + String(selItem.text).replace(/</g, '&lt;') + '</span>' +
                '  <span style="color:#64748b;font-size:11px;">▾</span>' +
                '</div>' +
                '<div class="sol-cselect-list">' + opts + '</div>';
        }

        function toggleCSelect(id, ev) {
            if (ev) ev.stopPropagation();
            var el = document.getElementById(id);
            var wasOpen = el && el.classList.contains('open');
            cerrarCSelectsSol();
            if (el && !wasOpen) el.classList.add('open');
        }

        function pickCSelect(id, optEl, ev) {
            if (ev) ev.stopPropagation();
            var val = optEl.getAttribute('data-val');
            csValues[id] = val;
            var wrap = document.getElementById(id);
            if (wrap) {
                wrap.querySelector('.cs-lbl').textContent = optEl.textContent;
                var all = wrap.querySelectorAll('.sol-cselect-opt');
                for (var i = 0; i < all.length; i++) all[i].classList.toggle('active', all[i] === optEl);
                wrap.classList.remove('open');
            }
            if (id === 'csPais') {
                syncAmbitoPorPaisSol(val);
            } else if (id === 'csAmbito') {
                syncPaisPorAmbitoSol(val);
            }
        }

        function setCSelectValueSol(id, val) {
            var wrap = document.getElementById(id);
            if (!wrap) return;
            var opts = wrap.querySelectorAll('.sol-cselect-opt');
            for (var i = 0; i < opts.length; i++) {
                if (String(opts[i].getAttribute('data-val')) === String(val)) {
                    csValues[id] = String(val);
                    wrap.querySelector('.cs-lbl').textContent = opts[i].textContent;
                    for (var j = 0; j < opts.length; j++) opts[j].classList.toggle('active', j === i);
                    break;
                }
            }
        }

        function getPaisNombreSol(pid) {
            var list = (SOL_CAT && SOL_CAT.paises) ? SOL_CAT.paises : [];
            for (var i = 0; i < list.length; i++) {
                if (String(list[i].id) === String(pid)) return String(list[i].nombre || '');
            }
            return '';
        }

        function syncAmbitoPorPaisSol(paisId) {
            var nom = getPaisNombreSol(paisId).trim().toLowerCase();
            if (!nom) return;
            setCSelectValueSol('csAmbito', nom === 'ecuador' ? 'LOCAL' : 'INTERNACIONAL');
        }

        function syncPaisPorAmbitoSol(amb) {
            var list = (SOL_CAT && SOL_CAT.paises) ? SOL_CAT.paises : [];
            if (amb === 'LOCAL') {
                for (var i = 0; i < list.length; i++) {
                    if (String(list[i].nombre || '').trim().toLowerCase() === 'ecuador') {
                        setCSelectValueSol('csPais', list[i].id);
                        break;
                    }
                }
            } else if (amb === 'INTERNACIONAL') {
                var curNom = getPaisNombreSol(csValues['csPais']).trim().toLowerCase();
                if (curNom === 'ecuador') {
                    for (var j = 0; j < list.length; j++) {
                        if (String(list[j].nombre || '').trim().toLowerCase() !== 'ecuador') {
                            setCSelectValueSol('csPais', list[j].id);
                            break;
                        }
                    }
                }
            }
        }

        function cerrarCSelectsSol(target) {
            var all = document.querySelectorAll('.sol-cselect.open');
            for (var i = 0; i < all.length; i++) {
                if (!target || !all[i].contains(target)) all[i].classList.remove('open');
            }
        }

        function buscarSolPorId(id) {
            for (var i = 0; i < SOL_LIST.length; i++) {
                if (SOL_LIST[i].id === id) return SOL_LIST[i];
            }
            return null;
        }

        function filtrarPorKpi(st, el) {
            if (filtroEstadoKpi === st) {
                filtroEstadoKpi = '';
                el.classList.remove('active');
            } else {
                filtroEstadoKpi = st;
                var kpis = document.querySelectorAll('.sol-kpi');
                for (var i = 0; i < kpis.length; i++) kpis[i].classList.remove('active');
                el.classList.add('active');
            }
            aplicarFiltrosSol();
        }

        function setFiltroCanal(val, el) {
            filtroCanal = val;
            var btns = document.querySelectorAll('#grpCanal .sol-fpill');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === el);
            aplicarFiltrosSol();
        }

        function setFiltroAmbito(val, el) {
            filtroAmbito = val;
            var btns = document.querySelectorAll('#grpAmbito .sol-fpill');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === el);
            aplicarFiltrosSol();
        }

        function aplicarFiltrosSol() {
            var q = (document.getElementById('txtBuscarSol').value || '').trim().toLowerCase();
            var trs = document.querySelectorAll('#tbodySolicitudes tr[data-canal]');
            for (var i = 0; i < trs.length; i++) {
                var tr = trs[i];
                var okC = !filtroCanal || tr.getAttribute('data-canal') === filtroCanal;
                var okA = !filtroAmbito || tr.getAttribute('data-ambito') === filtroAmbito;
                var okE = !filtroEstadoKpi || tr.getAttribute('data-estado') === filtroEstadoKpi;
                var okQ = !q || tr.textContent.toLowerCase().indexOf(q) >= 0;
                tr.style.display = (okC && okA && okE && okQ) ? '' : 'none';
            }
        }

        function limpiarErrSol() {
            var inp = document.getElementById('txtSolTitulo');
            var err = document.getElementById('errSolTitulo');
            var ban = document.getElementById('errSolGeneral');
            if (inp) inp.classList.remove('sol-input--err');
            if (err) err.classList.remove('show');
            if (ban) { ban.classList.remove('show'); ban.textContent = ''; }
        }

        function abrirModalSolicitud(id) {
            limpiarErrSol();
            var s = id > 0 ? buscarSolPorId(id) : null;
            document.getElementById('hdSolId').value = id || 0;
            document.getElementById('lblModalSolTitulo').textContent = s ? ('Editar ' + s.codigo) : 'Nueva solicitud';
            document.getElementById('txtSolTitulo').value = s ? s.titulo : '';
            document.getElementById('txtSolSolicitante').value = s ? (s.solicitante || '') : '';
            document.getElementById('txtSolEntrega').value = s ? (s.fechaEntrega || '') : '';
            document.getElementById('txtSolDesc').value = s ? (s.descripcion || '') : '';

            renderCSelect('csCanal', [
                { val: 'WHATSAPP', text: 'WhatsApp' },
                { val: 'CORREO', text: 'Correo electrónico' },
                { val: 'REUNION', text: 'Reunión' },
                { val: 'GERENCIA', text: 'Instrucción de gerencia' }
            ], s ? s.canal : 'WHATSAPP');

            renderCSelect('csPrioridad', [
                { val: 'NORMAL', text: 'Normal' },
                { val: 'ALTA', text: 'Alta' },
                { val: 'URGENTE', text: 'Urgente' }
            ], s ? s.prioridad : 'NORMAL');

            var cliOpts = [{ val: '0', text: '-- Sin cliente / Otro --' }];
            (SOL_CAT.clientes || []).forEach(function (c) { cliOpts.push({ val: c.id, text: c.nombre }); });
            renderCSelect('csCliente', cliOpts, s ? s.clienteId : 0);

            renderCSelect('csAmbito', [
                { val: 'LOCAL', text: 'Local (Ecuador)' },
                { val: 'INTERNACIONAL', text: 'Internacional' }
            ], s ? s.ambito : 'LOCAL');

            var paisOpts = [];
            (SOL_CAT.paises || []).forEach(function (p) { paisOpts.push({ val: p.id, text: p.nombre }); });
            renderCSelect('csPais', paisOpts, s ? s.paisId : (paisOpts[0] ? paisOpts[0].val : 1));
            syncAmbitoPorPaisSol(csValues['csPais']);

            var respOpts = [{ val: '', text: '-- Por asignar --' }];
            (SOL_CAT.responsables || []).forEach(function (r) { respOpts.push({ val: r, text: r }); });
            renderCSelect('csResponsable', respOpts, s ? s.responsable : '');

            document.getElementById('modalSolBg').classList.add('open');
        }

        function cerrarModalSol() {
            cerrarCSelectsSol();
            document.getElementById('modalSolBg').classList.remove('open');
        }

        function guardarSolicitud() {
            limpiarErrSol();
            var id = parseInt(document.getElementById('hdSolId').value, 10) || 0;
            var inpTit = document.getElementById('txtSolTitulo');
            var titulo = (inpTit.value || '').trim();
            if (!titulo) {
                inpTit.classList.add('sol-input--err');
                document.getElementById('errSolTitulo').classList.add('show');
                inpTit.focus();
                return;
            }
            var sOld = id > 0 ? buscarSolPorId(id) : null;

            fetch('GuardarSolicitud.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: id > 0 ? 'editar' : 'crear',
                    solicitudId: id,
                    titulo: titulo,
                    canal: csValues['csCanal'] || 'CORREO',
                    prioridad: csValues['csPrioridad'] || 'NORMAL',
                    clienteId: csValues['csCliente'] || 0,
                    solicitante: (document.getElementById('txtSolSolicitante').value || '').trim(),
                    ambito: csValues['csAmbito'] || 'LOCAL',
                    paisId: csValues['csPais'] || 1,
                    responsable: csValues['csResponsable'] || '',
                    fechaEntrega: document.getElementById('txtSolEntrega').value || '',
                    descripcion: (document.getElementById('txtSolDesc').value || '').trim(),
                    estado: sOld ? sOld.estado : 'RECIBIDA'
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalSol();
                    if (window.Swal) {
                        Swal.fire({
                            icon: 'success',
                            title: id > 0 ? 'Solicitud actualizada' : 'Solicitud creada',
                            text: res.codigo ? ('Código ' + res.codigo) : '',
                            timer: 1500,
                            showConfirmButton: false
                        }).then(function () { window.location.reload(); });
                    } else {
                        window.location.reload();
                    }
                } else {
                    var ban = document.getElementById('errSolGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo guardar la solicitud.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errSolGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }

        function abrirModalEstado(id) {
            var s = buscarSolPorId(id);
            if (!s) return;
            document.getElementById('hdEstSolId').value = id;
            var estados = [
                { val: 'RECIBIDA', txt: '1. Recibida' },
                { val: 'PENDIENTE_REVISION', txt: '2. Pendiente de revisión' },
                { val: 'ASIGNADA', txt: '3. Asignada' },
                { val: 'EN_EJECUCION', txt: '4. En ejecución' },
                { val: 'FINALIZADA', txt: '5. Finalizada' }
            ];
            var html = '';
            for (var i = 0; i < estados.length; i++) {
                var act = (estados[i].val === s.estado);
                html += '<div role="button" tabindex="0" onclick="cambiarEstadoSol(\'' + estados[i].val + '\')" ' +
                    'style="padding:10px 13px;border-radius:9px;border:1.5px solid ' + (act ? '#2563eb' : '#e2e8f0') + ';background:' + (act ? '#eff6ff' : '#fff') + ';color:' + (act ? '#1d4ed8' : '#1e293b') + ';font-weight:' + (act ? '700' : '600') + ';font-size:13px;cursor:pointer;">' +
                    estados[i].txt + '</div>';
            }
            document.getElementById('listaEstadosSol').innerHTML = html;
            document.getElementById('modalEstBg').classList.add('open');
        }

        function cerrarModalEst() {
            document.getElementById('modalEstBg').classList.remove('open');
        }

        function cambiarEstadoSol(nuevoEstado) {
            var id = parseInt(document.getElementById('hdEstSolId').value, 10) || 0;
            fetch('GuardarSolicitud.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'cambiarestado', solicitudId: id, estado: nuevoEstado })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) window.location.reload();
            });
        }

        function abrirModalConvertir(id, tipo) {
            var errConv = document.getElementById('errConvGeneral');
            if (errConv) { errConv.classList.remove('show'); errConv.textContent = ''; }
            var s = buscarSolPorId(id);
            if (!s) return;
            document.getElementById('hdConvSolId').value = id;
            document.getElementById('hdConvTipo').value = tipo;
            document.getElementById('lblModalConvTitulo').textContent = (tipo === 'expediente') ? 'Convertir en Expediente' : 'Convertir en Tarea';
            document.getElementById('wrapConvCliente').style.display = (tipo === 'expediente') ? '' : 'none';
            document.getElementById('wrapConvMateria').style.display = (tipo === 'expediente') ? '' : 'none';
            document.getElementById('txtConvEntrega').value = s.fechaEntrega || '';

            var cliOpts = [];
            (SOL_CAT.clientes || []).forEach(function (c) { cliOpts.push({ val: c.id, text: c.nombre }); });
            renderCSelect('csConvCliente', cliOpts, s.clienteId || (cliOpts[0] ? cliOpts[0].val : 0));

            renderCSelect('csConvMateria', [
                { val: 'Asesoría', text: 'Asesoría' },
                { val: 'Contrato', text: 'Contrato' },
                { val: 'Judicial', text: 'Judicial' },
                { val: 'Tributario', text: 'Tributario' },
                { val: 'Societario', text: 'Societario' },
                { val: 'Notarial', text: 'Notarial' },
                { val: 'Laboral', text: 'Laboral' }
            ], s.materia || 'Asesoría');

            var respOpts = [];
            (SOL_CAT.responsables || []).forEach(function (r) { respOpts.push({ val: r, text: r }); });
            if (!respOpts.length) respOpts.push({ val: 'Por asignar', text: 'Por asignar' });
            renderCSelect('csConvResp', respOpts, s.responsable || respOpts[0].val);

            document.getElementById('modalConvBg').classList.add('open');
        }

        function cerrarModalConv() {
            cerrarCSelectsSol();
            document.getElementById('modalConvBg').classList.remove('open');
        }

        function ejecutarConversion() {
            var id = parseInt(document.getElementById('hdConvSolId').value, 10) || 0;
            var tipo = document.getElementById('hdConvTipo').value;
            var accion = (tipo === 'expediente') ? 'convertirexpediente' : 'convertirtarea';

            fetch('GuardarSolicitud.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: accion,
                    solicitudId: id,
                    clienteId: csValues['csConvCliente'] || 0,
                    materia: csValues['csConvMateria'] || 'Asesoría',
                    responsable: csValues['csConvResp'] || '',
                    fechaEntrega: document.getElementById('txtConvEntrega').value || ''
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalConv();
                    if (window.Swal) {
                        Swal.fire({
                            icon: 'success',
                            title: (tipo === 'expediente') ? 'Convertida a expediente' : 'Convertida a tarea',
                            text: res.codigo ? ('Expediente ' + res.codigo) : '',
                            timer: 1500,
                            showConfirmButton: false
                        }).then(function () { window.location.reload(); });
                    } else {
                        window.location.reload();
                    }
                } else {
                    var ban = document.getElementById('errConvGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo convertir la solicitud.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errConvGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }

        function eliminarSolicitud(id, cod) {
            document.getElementById('hdDelSolId').value = id;
            document.getElementById('lblDelSolMsg').innerHTML = '¿Deseas eliminar la solicitud <strong>' + String(cod).replace(/</g, '&lt;') + '</strong>? Esta acción no se puede deshacer.';
            var ban = document.getElementById('errDelGeneral');
            if (ban) { ban.classList.remove('show'); ban.textContent = ''; }
            document.getElementById('modalDelSolBg').classList.add('open');
        }

        function cerrarModalDelSol() {
            document.getElementById('modalDelSolBg').classList.remove('open');
        }

        function confirmarEliminarSol() {
            var id = parseInt(document.getElementById('hdDelSolId').value, 10) || 0;
            fetch('GuardarSolicitud.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'eliminar', solicitudId: id })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalDelSol();
                    if (window.Swal) {
                        Swal.fire({
                            icon: 'success',
                            title: 'Solicitud eliminada',
                            timer: 1400,
                            showConfirmButton: false
                        }).then(function () { window.location.reload(); });
                    } else {
                        window.location.reload();
                    }
                } else {
                    var ban = document.getElementById('errDelGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo eliminar la solicitud.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errDelGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }

        (function () {
            var sp = new URLSearchParams(window.location.search || '');
            var sid = parseInt(sp.get('id') || '0', 10);
            if (sid > 0 && typeof abrirModalSolicitud === 'function') {
                setTimeout(function () { abrirModalSolicitud(sid); }, 120);
            }
        })();
    </script>
</asp:Content>
