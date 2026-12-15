<%@ Page Title="Asuntos - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Web" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    protected int TotalAsuntosCount = 0;

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected string RenderFilasAsuntosSql()
    {
        var sb = new StringBuilder();
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                var respCorreos = new Dictionary<int, int>();
                using (SqlCommand cmdC = new SqlCommand("IF OBJECT_ID('dbo.LegalCorreos','U') IS NOT NULL SELECT ExpedienteId, COUNT(*) AS Cnt FROM dbo.LegalCorreos WHERE Direccion = 'RECIBIDO' GROUP BY ExpedienteId", con))
                using (SqlDataReader rc = cmdC.ExecuteReader())
                {
                    while (rc.Read()) respCorreos[Convert.ToInt32(rc["ExpedienteId"])] = Convert.ToInt32(rc["Cnt"]);
                }
                string sql = @"
                    SELECT
                        e.ExpedienteId,
                        e.CodigoIdentificador,
                        e.Titulo,
                        e.Ambito,
                        e.Materia,
                        e.Estado,
                        e.AbogadaResponsable,
                        e.FechaCierre,
                        ISNULL(c.NombreRazonSocial, 'Sin cliente') AS Cliente,
                        ISNULL(p.Nombre, 'Ecuador') AS Pais
                    FROM dbo.LegalExpedientes e
                    LEFT JOIN dbo.LegalClientes c ON e.ClienteId = c.ClienteId
                    LEFT JOIN dbo.LegalPaises p ON e.PaisId = p.PaisId
                    ORDER BY e.ExpedienteId DESC";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        TotalAsuntosCount++;
                        int expId = Convert.ToInt32(r["ExpedienteId"]);
                        string codigo = Convert.ToString(r["CodigoIdentificador"] ?? ("EXP-" + expId));
                        string titulo = Convert.ToString(r["Titulo"] ?? "Sin título");
                        string ambito = Convert.ToString(r["Ambito"] ?? "LOCAL").ToUpperInvariant();
                        string scopeAttr = ambito == "INTERNACIONAL" ? "INTL" : "LOCAL";
                        string materia = Convert.ToString(r["Materia"] ?? "General");
                        string estadoRaw = Convert.ToString(r["Estado"] ?? "ACTIVO");
                        string estadoNorm = estadoRaw.ToUpperInvariant();
                        string resp = Convert.ToString(r["AbogadaResponsable"] ?? "Abogada 1");
                        string cliente = Convert.ToString(r["Cliente"] ?? "Sin cliente");
                        string pais = Convert.ToString(r["Pais"] ?? "Ecuador");
                        string vence = r["FechaCierre"] != DBNull.Value
                            ? Convert.ToDateTime(r["FechaCierre"]).ToString("dd/MM/yyyy")
                            : "Por definir";
                        string venceIso = r["FechaCierre"] != DBNull.Value
                            ? Convert.ToDateTime(r["FechaCierre"]).ToString("yyyy-MM-dd")
                            : "";

                        string badgeCls = "proceso";
                        string dotCls = "dot-amber";
                        if (estadoNorm == "ACTIVO") { badgeCls = "activo"; dotCls = "dot-green"; }
                        else if (estadoNorm.Contains("REVIS")) { badgeCls = "revision"; dotCls = "dot-blue"; }
                        else if (estadoNorm.Contains("PEND")) { badgeCls = "pendiente"; dotCls = "dot-amber"; }
                        else if (estadoNorm.Contains("URGEN")) { badgeCls = "urgente"; dotCls = "dot-red"; }
                        else if (estadoNorm.Contains("AUDIEN")) { badgeCls = "audiencia"; dotCls = "dot-green"; }
                        else if (estadoNorm.Contains("TRAM")) { badgeCls = "tramite"; dotCls = "dot-green"; }

                        string campanaHtml = (respCorreos.ContainsKey(expId) && respCorreos[expId] > 0)
                            ? "<a href=\"FichaAsunto.aspx?id=EXP-" + expId + "&tab=correos\" onclick=\"event.stopPropagation();\" title=\"Ver correos recibidos del expediente\" style=\"margin-left:6px;display:inline-flex;align-items:center;gap:4px;background:#EFF6FF;color:#0A54A9;border:1px solid #BFDBFE;border-radius:9999px;padding:1px 7px;font-size:11px;font-weight:800;text-decoration:none;\"><svg width=\"11\" height=\"11\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.4\"><rect x=\"2\" y=\"4\" width=\"20\" height=\"16\" rx=\"2\"/><polyline points=\"22 6 12 13 2 6\"/></svg> " + respCorreos[expId] + "</a>"
                            : "";
                        string agendarBtnHtml = " <a href=\"Calendario.aspx?asunto=" + HttpUtility.UrlEncode(codigo) + "&abrir=MEETING\" onclick=\"event.stopPropagation();\" title=\"Agendar Reunión / Plazo\" style=\"margin-left:6px;display:inline-flex;align-items:center;gap:4px;background:#EFF6FF;color:#0f4c81;border:1px solid #BFDBFE;border-radius:7px;padding:2px 7px;font-size:11px;font-weight:700;text-decoration:none;white-space:nowrap;\"><svg width=\"11\" height=\"11\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><rect x=\"3\" y=\"4\" width=\"18\" height=\"18\" rx=\"2\"/><line x1=\"16\" y1=\"2\" x2=\"16\" y2=\"6\"/><line x1=\"8\" y1=\"2\" x2=\"8\" y2=\"6\"/><line x1=\"3\" y1=\"10\" x2=\"21\" y2=\"10\"/></svg> Agendar</a>";
                        sb.AppendFormat(
                            "<tr data-id=\"{0}\" data-scope=\"{1}\" data-pais=\"{2}\" data-cliente=\"{3}\" data-tipo=\"{4}\" data-estado=\"{5}\" data-responsable=\"{12}\" data-vence=\"{13}\">" +
                            "<td><span class=\"dot-circle {6}\"></span><strong>{7}</strong>" + campanaHtml + "</td>" +
                            "<td>{8}</td>" +
                            "<td>{3}</td>" +
                            "<td>{2}</td>" +
                            "<td>{4}</td>" +
                            "<td><span class=\"badge-status {9}\">{5}</span></td>" +
                            "<td>{10}</td>" +
                            "<td style=\"white-space:nowrap;\">{11}" + agendarBtnHtml + "</td>" +
                            "</tr>",
                            "EXP-" + expId,
                            HttpUtility.HtmlAttributeEncode(scopeAttr),
                            HttpUtility.HtmlAttributeEncode(pais),
                            HttpUtility.HtmlAttributeEncode(cliente),
                            HttpUtility.HtmlAttributeEncode(materia),
                            HttpUtility.HtmlAttributeEncode(estadoRaw),
                            dotCls,
                            HttpUtility.HtmlEncode(codigo),
                            HttpUtility.HtmlEncode(titulo),
                            badgeCls,
                            HttpUtility.HtmlEncode(resp),
                            HttpUtility.HtmlEncode(vence),
                            HttpUtility.HtmlAttributeEncode(resp),
                            HttpUtility.HtmlAttributeEncode(venceIso)
                        );
                    }
                }
            }
        }
        catch
        {
            // Fallback silencioso
        }
        return sb.ToString();
    }

    protected string ObtenerCatalogosJson()
    {
        var clientes = new List<object>();
        var paises = new List<object>();
        var responsables = new List<string>();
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
                using (SqlCommand cmd = new SqlCommand("SELECT PaisId, Nombre FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY Nombre", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        paises.Add(new { id = Convert.ToInt32(r["PaisId"]), nombre = Convert.ToString(r["Nombre"]) });
                }
                using (SqlCommand cmd = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        responsables.Add(Convert.ToString(r["Nombre"]));
                }
            }
        }
        catch { }
        return new JavaScriptSerializer().Serialize(new { clientes = clientes, paises = paises, responsables = responsables });
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <style>
       
        .asuntos-container, .asuntos-container * {
            box-sizing: border-box;
        }

        .asuntos-container {
            padding: 20px 24px 32px;
            max-width: 100%;
            margin: 0 auto;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
        }

       
        .asuntos-container .rfdSelect,
        .asuntos-container .rfdSelect_Silk,
        .asuntos-container span.rfdSelect {
            display: none !important;
        }
        .asuntos-container select.filter-select {
            display: inline-block !important;
            visibility: visible !important;
            opacity: 1 !important;
            position: static !important;
            width: auto !important;
            min-width: 165px !important;
            max-width: 220px !important;
            flex: 0 0 auto !important;
            margin: 0 !important;
            height: 38px !important;
            min-height: 38px !important;
            border-radius: 9999px !important;
            border: 1px solid #cbd5e1 !important;
            background-color: #ffffff !important;
            padding: 0 30px 0 14px !important;
            box-sizing: border-box !important;
            box-shadow: none !important;
        }

        /* ===== TOPBAR CABECERA ===== */
        .asuntos-topbar {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .asuntos-topbar-left h1 {
            font-size: 1.5rem;
            font-weight: 800;
            color: #0b2341;
            margin: 0 0 4px 0;
            letter-spacing: -0.015em;
        }
        .asuntos-topbar-left p {
            font-size: 0.84rem;
            color: #64748b;
            margin: 0;
            font-weight: 400;
        }
        .asuntos-topbar-right {
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .btn-new-asunto {
            background-color: #084298 !important;
            background-image: none !important;
            color: #ffffff !important;
            border: 1px solid #084298 !important;
            border-radius: 9999px !important;
            padding: 8px 18px !important;
            font-size: 0.83rem !important;
            font-weight: 700 !important;
            cursor: pointer;
            display: inline-flex !important;
            align-items: center;
            gap: 6px;
            text-decoration: none !important;
            box-shadow: none !important;
            transition: background-color 0.15s;
        }
        .btn-new-asunto:hover {
            background-color: #06357a !important;
            border-color: #06357a !important;
            text-decoration: none !important;
        }
        .btn-more-dots {
            width: 38px !important;
            height: 38px !important;
            border-radius: 9999px !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            background-image: none !important;
            color: #374151 !important;
            display: inline-flex !important;
            align-items: center;
            justify-content: center;
            font-size: 1.15rem;
            cursor: pointer;
            box-shadow: none !important;
            transition: background-color 0.15s, border-color 0.15s;
        }
        .btn-more-dots:hover {
            background: #f8fafc !important;
            border-color: #084298 !important;
        }
        .more-menu-wrap { position: relative; display: inline-flex; }
        .more-menu-dropdown {
            display: none;
            position: absolute;
            right: 0;
            top: calc(100% + 6px);
            min-width: 265px;
            background: #ffffff !important;
            border: 1px solid #e2e8f0 !important;
            border-radius: 12px !important;
            box-shadow: 0 12px 28px rgba(15, 23, 42, 0.12) !important;
            padding: 6px;
            z-index: 600;
        }
        .more-menu-dropdown.open { display: flex; flex-direction: column; gap: 2px; }
        .more-menu-item {
            display: flex !important;
            align-items: center;
            gap: 10px;
            width: 100%;
            text-align: left !important;
            background: transparent !important;
            background-image: none !important;
            border: none !important;
            border-radius: 8px !important;
            padding: 9px 12px !important;
            font-size: 0.83rem !important;
            font-weight: 600 !important;
            color: #1e293b !important;
            box-shadow: none !important;
            cursor: pointer;
            transition: background-color 0.12s, color 0.12s;
        }
        .more-menu-item:hover { background: #eff6ff !important; color: #084298 !important; }

        /* ===== TOOLBAR DE FILTROS  ===== */
        .asuntos-toolbar {
            display: flex;
            flex-direction: column;
            gap: 12px;
            margin-bottom: 18px;
            width: 100%;
        }
        .asuntos-row-filters {
            display: flex !important;
            flex-direction: row !important;
            align-items: center !important;
            gap: 12px !important;
            width: 100% !important;
            flex-wrap: wrap !important;
        }

        /* Pills de Ámbito */
        .scope-pills-wrap {
            display: inline-flex;
            gap: 6px;
            flex-shrink: 0;
        }
        .pill-item {
            display: inline-flex !important;
            align-items: center !important;
            height: 38px !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            color: #334155 !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            padding: 0 16px !important;
            border-radius: 9999px !important;
            cursor: pointer;
            box-shadow: none !important;
            box-sizing: border-box !important;
            transition: all 0.15s;
        }
        .pill-item:hover {
            background: #f8fafc;
        }
        .pill-item.active {
            background: #084298 !important;
            border-color: #084298 !important;
            color: #ffffff !important;
        }
        .pill-intl-tint {
            background: #eff6ff !important;
            border-color: #bfdbfe !important;
            color: #1d4ed8 !important;
        }

        /* Selects de Filtros */
        .filter-select {
            background: #ffffff;
            border: 1px solid #d1d5db;
            border-radius: 8px;
            padding: 7px 14px;
            font-size: 0.82rem;
            color: #374151;
            font-weight: 500;
            outline: none;
            cursor: pointer;
            transition: border-color 0.15s;
        }
        .filter-select:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 2px rgba(37, 99, 235, 0.1);
        }

        /* Input de Búsqueda con Icono */
        .search-box-wrap {
            flex: 1 1 280px;
            min-width: 260px;
            position: relative;
            display: flex;
            align-items: center;
        }
        .asuntos-container input.search-input-field {
            width: 100% !important;
            height: 38px !important;
            min-height: 38px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 9999px !important;
            padding: 0 40px 0 16px !important;
            font-size: 0.82rem !important;
            color: #1f2937 !important;
            background: #ffffff !important;
            box-shadow: none !important;
            box-sizing: border-box !important;
            margin: 0 !important;
            outline: none !important;
            transition: border-color 0.15s;
        }
        .asuntos-container input.search-input-field:focus {
            border-color: #084298 !important;
            box-shadow: 0 0 0 2px rgba(8, 66, 152, 0.1) !important;
        }
        .search-icon-inside {
            position: absolute;
            right: 12px;
            width: 16px;
            height: 16px;
            color: #6b7280;
            pointer-events: none;
        }

        /* ===== TARJETA DE LA TABLA  ===== */
        .asuntos-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            overflow: hidden;
            box-shadow: 0 1px 3px rgba(0, 0, 0, 0.04);
        }
        .asuntos-table {
            width: 100%;
            border-collapse: collapse;
        }
        .asuntos-table th {
            background: #ffffff;
            font-size: 0.77rem;
            font-weight: 700;
            color: #374151;
            padding: 13px 16px;
            text-align: left;
            border-bottom: 1px solid #e5e7eb;
            letter-spacing: 0.01em;
        }
        .asuntos-table td {
            padding: 13px 16px;
            font-size: 0.83rem;
            color: #1e293b;
            border-bottom: 1px solid #f3f4f6;
            vertical-align: middle;
        }
        .asuntos-table tbody tr {
            cursor: pointer;
            transition: background 0.15s;
        }
        .asuntos-table tbody tr:hover td {
            background: #f8fafc;
        }

        /* Dots de Estado */
        .dot-circle {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            display: inline-block;
            margin-right: 8px;
            flex-shrink: 0;
        }
        .dot-green { background: #16a34a; }
        .dot-amber { background: #f59e0b; }
        .dot-brown { background: #78350f; }
        .dot-teal { background: #0d9488; }
        .dot-blue { background: #2563eb; }
        .dot-red { background: #dc2626; }

        /* Badges de Estado */
        .badge-status {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 6px;
            font-size: 0.75rem;
            font-weight: 600;
            white-space: nowrap;
        }
        .badge-status.activo { background: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
        .badge-status.revision { background: #dbeafe; color: #1e40af; border: 1px solid #bfdbfe; }
        .badge-status.proceso { background: #fef3c7; color: #92400e; border: 1px solid #fde68a; }
        .badge-status.pendiente { background: #fef3c7; color: #b45309; border: 1px solid #fde68a; }
        .badge-status.audiencia { background: #f3e8ff; color: #7e22ce; border: 1px solid #e9d5ff; }
        .badge-status.tramite { background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; }
        .badge-status.urgente { background: #fee2e2; color: #b91c1c; border: 1px solid #fca5a5; }

        /* Vence */
        .date-overdue {
            color: #dc2626 !important;
            font-weight: 700;
        }

        /* Footer de Tabla */
        .asuntos-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 13px 20px;
            font-size: 0.81rem;
            color: #6b7280;
            background: #ffffff;
            border-top: 1px solid #f3f4f6;
        }
        .pagination-cluster {
            display: inline-flex;
            gap: 4px;
        }
        .pag-btn {
            border: 1px solid #e5e7eb;
            background: #ffffff;
            color: #374151;
            width: 32px;
            height: 32px;
            border-radius: 6px;
            font-size: 0.78rem;
            font-weight: 600;
            display: flex;
            align-items: center;
            justify-content: center;
            cursor: pointer;
            transition: all 0.15s;
        }
        .pag-btn:hover {
            background: #f9fafb;
            border-color: #d1d5db;
        }
        .pag-btn.active {
            background: #2563eb;
            border-color: #2563eb;
            color: #ffffff;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="asuntos-container rfdPreventDecorate crm-pilot-cases">

    <!-- ================= CABECERA DE LA PÁGINA ================= -->
    <div class="asuntos-topbar">
        <div class="asuntos-topbar-left">
            <h1>Asuntos</h1>
        </div>
        <div class="asuntos-topbar-right">
            <button type="button" class="btn-new-asunto crm-pilot-secondary" onclick="LegalImport.abrir({ modulo: 'ASUNTOS', onSuccess: function(){ location.reload(); } })">
                Importar
            </button>
            <button type="button" class="btn-new-asunto" onclick="abrirModalNuevoAsunto()">
                ＋ Nuevo asunto
            </button>
            <div class="more-menu-wrap" id="wrapMoreAsuntos">
                <button type="button" class="btn-more-dots" id="btnMoreAsuntos" aria-label="Más acciones" aria-haspopup="true" aria-expanded="false" onclick="toggleMenuMoreAsuntos(event)">
                    ⋮
                </button>
                <div id="menuMoreAsuntos" class="more-menu-dropdown" role="menu">
                    <span role="menuitem" tabindex="0" class="more-menu-item" onclick="cerrarMenuMoreAsuntos(); exportarAsuntosExcel();">
                        <span>📊</span><span>Exportar catálogo de asuntos (Excel)</span>
                    </span>
                    <span role="menuitem" tabindex="0" class="more-menu-item" onclick="cerrarMenuMoreAsuntos(); abrirModalReasignacionMasiva();">
                        <span>🔄</span><span>Reasignación masiva de expedientes</span>
                    </span>
                    <span role="menuitem" tabindex="0" class="more-menu-item" onclick="cerrarMenuMoreAsuntos(); window.location.href='Reportes.aspx';">
                        <span>📈</span><span>Informe consolidado de carga procesal</span>
                    </span>
                </div>
            </div>
        </div>
    </div>

    <!-- ================= FILTROS COMPACTOS EN 2 FILAS ================= -->
    <div class="asuntos-toolbar">

        <!-- FILA 1: Ámbito (Todos, Local, Internacional) + País + Cliente -->
        <div class="asuntos-row-filters">
            <div class="scope-pills-wrap" id="scopePills">
                <button type="button" class="pill-item active" data-scope="ALL">Todos</button>
                <button type="button" class="pill-item" data-scope="LOCAL">Local (Ecuador)</button>
                <button type="button" class="pill-item pill-intl-tint" data-scope="INTL">Internacional</button>
            </div>

            <select id="fltPais" class="filter-select">
                <option value="">País: Todos</option>
            </select>

            <select id="fltCliente" class="filter-select">
                <option value="">Cliente: Todos</option>
                <option value="Nipponflex">Nipponflex</option>
                <option value="Mendoza">Mendoza</option>
                <option value="Cliente Local">Cliente Local</option>
                <option value="Grupo Andino">Grupo Andino</option>
                <option value="Proveedor Global">Proveedor Global</option>
                <option value="Pérez & Asociados">Pérez &amp; Asociados</option>
            </select>
        </div>

        <!-- FILA 2: Tipo de asunto + Estado + Buscador en tiempo real -->
        <div class="asuntos-row-filters">
            <select id="fltTipo" class="filter-select">
                <option value="">Tipo de asunto: Todos</option>
                <option value="Contrato">Contrato</option>
                <option value="Notarial">Notarial</option>
                <option value="Tributario">Tributario</option>
                <option value="Judicial">Judicial</option>
                <option value="SRI">SRI</option>
                <option value="Societario">Societario</option>
            </select>

            <select id="fltEstado" class="filter-select">
                <option value="">Estado: Todos</option>
                <option value="En revisión">En revisión</option>
                <option value="En proceso">En proceso</option>
                <option value="Pendiente">Pendiente</option>
                <option value="Audiencia">Audiencia</option>
                <option value="En trámite">En trámite</option>
                <option value="Urgente">Urgente</option>
            </select>

            <select id="fltResponsable" class="filter-select" aria-label="Abogada responsable">
                <option value="">Responsable: Todas</option>
            </select>
            <div class="search-box-wrap">
                <input type="text" id="txtBuscarAsunto" class="search-input-field" aria-label="Buscar por asunto, cliente o número" placeholder="Buscar por asunto, cliente o número..." autocomplete="off" />
                <svg class="search-icon-inside" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2">
                    <circle cx="11" cy="11" r="8"></circle>
                    <line x1="21" y1="21" x2="16.65" y2="16.65"></line>
                </svg>
            </div>
        </div>

    </div>

    <!-- ================= TARJETA DE TABLA PRINCIPAL  ================= -->
    <div class="asuntos-card" role="region" aria-label="Listado de asuntos" tabindex="0">
        <table class="asuntos-table" id="tablaAsuntos">
            <thead>
                <tr>
                    <th style="width:90px;">#</th>
                    <th>Asunto</th>
                    <th>Cliente</th>
                    <th>País</th>
                    <th>Tipo</th>
                    <th>Estado</th>
                    <th>Responsable</th>
                    <th>Vence</th>
                </tr>
            </thead>
            <tbody id="tbodyAsuntos">
                <%= RenderFilasAsuntosSql() %>
            </tbody>
        </table>

        <!-- FOOTER PAGINADOR -->
        <div class="asuntos-footer">
            <span id="lblContadorAsuntos">Mostrando <%= TotalAsuntosCount > 0 ? "1 - " + TotalAsuntosCount : "0" %> de <%= TotalAsuntosCount %></span>
            <div class="pagination-cluster">
                <button type="button" class="pag-btn active">1</button>
            </div>
        </div>
    </div>

</div>

<script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
<!-- ================= SCRIPT DE FILTRADO, CREACIÓN Y ENLACE ================= -->
<script>
    var LEGAL_CATALOGOS = <%= ObtenerCatalogosJson() %>;

    (function () {
        var currentScope = 'ALL';
        var pills = document.querySelectorAll('#scopePills .pill-item');
        var fltPais = document.getElementById('fltPais');
        var fltCliente = document.getElementById('fltCliente');
        var fltTipo = document.getElementById('fltTipo');
        var fltEstado = document.getElementById('fltEstado');
        var fltResponsable = document.getElementById('fltResponsable');
        var txtBuscar = document.getElementById('txtBuscarAsunto');
        var tbody = document.getElementById('tbodyAsuntos');
        var lblContador = document.getElementById('lblContadorAsuntos');

        // Poblar filtros de País y Cliente con los catálogos reales de SQL Server
        if (LEGAL_CATALOGOS && LEGAL_CATALOGOS.paises && fltPais) {
            fltPais.innerHTML = '<option value="">País: Todos</option>';
            for (var pIdx = 0; pIdx < LEGAL_CATALOGOS.paises.length; pIdx++) {
                var pItem = LEGAL_CATALOGOS.paises[pIdx];
                fltPais.innerHTML += '<option value="' + pItem.nombre + '">' + pItem.nombre + '</option>';
            }
        }
        if (LEGAL_CATALOGOS && LEGAL_CATALOGOS.clientes && fltCliente) {
            fltCliente.innerHTML = '<option value="">Cliente: Todos</option>';
            for (var cIdx = 0; cIdx < LEGAL_CATALOGOS.clientes.length; cIdx++) {
                var cItem = LEGAL_CATALOGOS.clientes[cIdx];
                fltCliente.innerHTML += '<option value="' + cItem.nombre + '">' + cItem.nombre + '</option>';
            }
        }

        window.obtenerMateriasAsuntos = function () {
            var base = ['Contrato', 'Notarial', 'Tributario', 'Judicial', 'SRI', 'Societario', 'Laboral'];
            var vistas = {};
            var lista = [];
            function agregar(val) {
                var v = (val || '').trim();
                if (!v || v === '—' || v === '-') return;
                var k = v.toLowerCase();
                if (!vistas[k]) { vistas[k] = true; lista.push(v); }
            }
            for (var i = 0; i < base.length; i++) agregar(base[i]);
            if (tbody) {
                var trs = tbody.querySelectorAll('tr[data-tipo]');
                for (var j = 0; j < trs.length; j++) agregar(trs[j].getAttribute('data-tipo'));
            }
            return lista;
        };

        window.sincronizarFiltroTipoAsunto = function () {
            if (!fltTipo) return;
            var actual = fltTipo.value || '';
            var materias = window.obtenerMateriasAsuntos();
            fltTipo.innerHTML = '<option value="">Tipo de asunto: Todos</option>';
            for (var i = 0; i < materias.length; i++) {
                var opt = document.createElement('option');
                opt.value = materias[i];
                opt.textContent = materias[i];
                fltTipo.appendChild(opt);
            }
            if (actual) fltTipo.value = actual;
        };
        window.sincronizarFiltroTipoAsunto();

        window.sincronizarFiltroResponsable = function () {
            var elegida = fltResponsable.value;
            var nombres = new Map();
            tbody.querySelectorAll('tr[data-responsable]').forEach(function (fila) {
                var nombre = fila.dataset.responsable.trim();
                if (nombre) nombres.set(nombre.toLowerCase(), nombre);
            });
            fltResponsable.options.length = 1;
            Array.from(nombres).sort(function (a, b) { return a[1].localeCompare(b[1], 'es'); })
                .forEach(function (entrada) { fltResponsable.add(new Option(entrada[1], entrada[0])); });
            fltResponsable.value = nombres.has(elegida) ? elegida : '';
        };
        window.sincronizarFiltroResponsable();

        var urlFiltroEspecial = '';
        (function initFiltrosDesdeUrl() {
            var sp = new URLSearchParams(window.location.search || '');
            var f = (sp.get('filtro') || '').toLowerCase();
            var est = sp.get('estado') || '';
            var q = sp.get('q') || '';
            if (f === 'vencidas' || f === 'pendientes') urlFiltroEspecial = f;
            if (est && fltEstado) {
                for (var i = 0; i < fltEstado.options.length; i++) {
                    if (fltEstado.options[i].value.toLowerCase() === est.toLowerCase()) {
                        fltEstado.value = fltEstado.options[i].value;
                        break;
                    }
                }
            }
            if (q && txtBuscar) txtBuscar.value = q;
        })();

        function aplicarFiltros() {
            var rows = tbody.querySelectorAll('tr');
            var paisVal = (fltPais.value || '').toLowerCase();
            var clienteVal = (fltCliente.value || '').toLowerCase();
            var tipoVal = (fltTipo.value || '').toLowerCase();
            var estadoVal = (fltEstado.value || '').toLowerCase();
            var query = (txtBuscar.value || '').trim().toLowerCase();
            var hoyIso = new Date(Date.now() - 5 * 3600000).toISOString().slice(0, 10);
            var visibles = 0;

            for (var i = 0; i < rows.length; i++) {
                var row = rows[i];
                var rowScope = row.getAttribute('data-scope');
                var rowPais = (row.getAttribute('data-pais') || '').toLowerCase();
                var rowCliente = (row.getAttribute('data-cliente') || '').toLowerCase();
                var rowTipo = (row.getAttribute('data-tipo') || '').toLowerCase();
                var rowEstado = (row.getAttribute('data-estado') || '').toLowerCase();
                var rowVence = row.getAttribute('data-vence') || '';
                var rowText = row.textContent.toLowerCase();

                var okScope = (currentScope === 'ALL') || (rowScope === currentScope);
                var okPais = !paisVal || (rowPais.indexOf(paisVal) >= 0);
                var okCliente = !clienteVal || (rowCliente.indexOf(clienteVal) >= 0);
                var okTipo = !tipoVal || (rowTipo.indexOf(tipoVal) >= 0);
                var okEstado = !estadoVal || (rowEstado.indexOf(estadoVal) >= 0);
                var okSearch = !query || (rowText.indexOf(query) >= 0);

                var cerrado = rowEstado.indexOf('cerrad') >= 0 || rowEstado.indexOf('finaliz') >= 0 || rowEstado.indexOf('archiv') >= 0;
                var okEspecial = true;
                if (urlFiltroEspecial === 'vencidas') {
                    okEspecial = !cerrado && !!rowVence && rowVence < hoyIso;
                } else if (urlFiltroEspecial === 'pendientes') {
                    okEspecial = !cerrado && (!!rowVence || rowEstado.indexOf('pend') >= 0 || rowEstado.indexOf('proces') >= 0 || rowEstado.indexOf('urgen') >= 0);
                }

                var okResponsable = !fltResponsable.value || (row.dataset.responsable || '').trim().toLowerCase() === fltResponsable.value;
                var match = okScope && okPais && okCliente && okTipo && okEstado && okSearch && okResponsable && okEspecial;
                row.style.display = match ? '' : 'none';
                if (match) visibles++;
            }

            if (urlFiltroEspecial) {
                var tagTxt = urlFiltroEspecial === 'vencidas' ? 'Vencidas' : 'Pendientes';
                lblContador.innerHTML = 'Mostrando ' + (visibles > 0 ? '1 - ' + visibles : '0') + ' de ' + rows.length +
                    ' <button type="button" onclick="limpiarFiltroUrlAsuntos()" style="margin-left:8px;padding:2px 8px;border-radius:999px;border:1px solid #bfdbfe;background:#eff6ff;color:#0a54a9;font-size:11px;font-weight:700;cursor:pointer;">Filtro: ' + tagTxt + ' ✕</button>';
            } else {
                lblContador.textContent = 'Mostrando ' + (visibles > 0 ? '1 - ' + visibles : '0') + ' de ' + rows.length;
            }
        }
        window.limpiarFiltroUrlAsuntos = function () {
            urlFiltroEspecial = '';
            if (window.history && window.history.replaceState) {
                window.history.replaceState(null, '', window.location.pathname);
            }
            aplicarFiltros();
        };
        window.aplicarFiltrosAsuntos = aplicarFiltros;
        if (urlFiltroEspecial || (fltEstado && fltEstado.value) || (txtBuscar && txtBuscar.value)) {
            aplicarFiltros();
        }

        for (var p = 0; p < pills.length; p++) {
            pills[p].addEventListener('click', function () {
                for (var k = 0; k < pills.length; k++) pills[k].classList.remove('active');
                this.classList.add('active');
                currentScope = this.getAttribute('data-scope');
                if (fltPais) fltPais.value = '';
                aplicarFiltros();
            });
        }

        fltPais.addEventListener('change', function () {
            var pVal = (fltPais.value || '').toLowerCase();
            if (pVal && ((currentScope === 'LOCAL' && pVal !== 'ecuador') || (currentScope === 'INTERNACIONAL' && pVal === 'ecuador'))) {
                currentScope = 'ALL';
                for (var k = 0; k < pills.length; k++) {
                    pills[k].classList.toggle('active', pills[k].getAttribute('data-scope') === 'ALL');
                }
            }
            aplicarFiltros();
        });
        fltCliente.addEventListener('change', aplicarFiltros);
        fltTipo.addEventListener('change', aplicarFiltros);
        fltEstado.addEventListener('change', aplicarFiltros);
        fltResponsable.addEventListener('change', aplicarFiltros);
        txtBuscar.addEventListener('input', aplicarFiltros);
        txtBuscar.addEventListener('keyup', aplicarFiltros);

        // Delegación de clic en filas (incluye asuntos recién creados)
        tbody.addEventListener('click', function (e) {
            var tr = e.target.closest('tr');
            if (!tr) return;
            var id = tr.getAttribute('data-id');
            if (id) window.location.href = 'FichaAsunto.aspx?id=' + encodeURIComponent(id);
        });
    })();

    function activarPredictorTab(inputEl, catalogo) {
        if (!inputEl || !catalogo || !catalogo.length) return;
        var wrap = inputEl.parentNode;
        if (!wrap) return;
        wrap.style.position = 'relative';
        var ghost = document.createElement('span');
        ghost.style.cssText = 'position:absolute;left:0;top:0;right:0;bottom:0;display:flex;align-items:center;padding:0 12px;font-size:0.84rem;color:#94a3b8;pointer-events:none;white-space:nowrap;overflow:hidden;z-index:1;';
        inputEl.style.position = 'relative';
        inputEl.style.zIndex = '2';
        inputEl.style.background = 'transparent';
        wrap.insertBefore(ghost, inputEl);

        function sugerir() {
            var v = inputEl.value || '';
            if (!v) { ghost.textContent = ''; return ''; }
            var vl = v.toLowerCase();
            for (var i = 0; i < catalogo.length; i++) {
                if (catalogo[i].toLowerCase().indexOf(vl) === 0 && catalogo[i].length > v.length) {
                    ghost.textContent = v + catalogo[i].slice(v.length);
                    return catalogo[i];
                }
            }
            ghost.textContent = '';
            return '';
        }
        inputEl.addEventListener('input', sugerir);
        inputEl.addEventListener('keydown', function (e) {
            if (e.key === 'Tab') {
                var m = sugerir();
                if (m) {
                    e.preventDefault();
                    inputEl.value = m;
                    ghost.textContent = '';
                }
            }
        });
        inputEl.addEventListener('blur', function () { ghost.textContent = ''; });
    }

    function abrirModalNuevoAsunto() {
        var optsClientes = '<option value="">-- Seleccionar cliente --</option>';
        var optsPaises = '<option value="">-- Seleccionar país --</option>';
        var optsResp = '<option value="">-- Seleccionar responsable --</option>';
        if (LEGAL_CATALOGOS && LEGAL_CATALOGOS.clientes) {
            for (var i = 0; i < LEGAL_CATALOGOS.clientes.length; i++) {
                var c = LEGAL_CATALOGOS.clientes[i];
                optsClientes += '<option value="' + c.id + '">' + c.nombre + '</option>';
            }
        }
        if (LEGAL_CATALOGOS && LEGAL_CATALOGOS.paises) {
            for (var j = 0; j < LEGAL_CATALOGOS.paises.length; j++) {
                var p = LEGAL_CATALOGOS.paises[j];
                optsPaises += '<option value="' + p.id + '">' + p.nombre + '</option>';
            }
        }
        if (LEGAL_CATALOGOS && LEGAL_CATALOGOS.responsables) {
            for (var k = 0; k < LEGAL_CATALOGOS.responsables.length; k++) {
                var rName = LEGAL_CATALOGOS.responsables[k];
                optsResp += '<option value="' + rName + '">' + rName + '</option>';
            }
        }

        Swal.fire({
            title: 'Nuevo asunto legal',
            width: 580,
            html:
                '<div style="text-align:left;display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:6px;">' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Título del asunto *</label>' +
                '    <input id="swalAsuntoTitulo" class="swal2-input" maxlength="200" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.86rem;" placeholder="Ej. Revisión de contrato comercial" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Cliente</label>' +
                '    <select id="swalAsuntoCliente" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsClientes + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">País</label>' +
                '    <select id="swalAsuntoPais" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsPaises + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Ámbito</label>' +
                '    <select id="swalAsuntoAmbito" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' +
                '      <option value="LOCAL">Local (Ecuador)</option><option value="INTERNACIONAL">Internacional</option>' +
                '    </select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Tipo / Materia</label>' +
                '    <div style="position:relative;"><input id="swalAsuntoMateria" type="text" class="swal2-input" maxlength="80" autocomplete="off" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 12px;" placeholder="Ej. Contrato, Judicial..." /></div></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Estado</label>' +
                '    <select id="swalAsuntoEstado" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' +
                '      <option value="ACTIVO">Activo</option><option value="En revisión">En revisión</option><option value="En proceso">En proceso</option>' +
                '      <option value="Pendiente">Pendiente</option><option value="Urgente">Urgente</option>' +
                '    </select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Responsable</label>' +
                '    <select id="swalAsuntoResp" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsResp + '</select></div>' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Fecha límite / Vence (opcional)</label>' +
                '    <input id="swalAsuntoVence" type="date" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;" /></div>' +
                '</div>',
            showCancelButton: true,
            allowOutsideClick: false,
            confirmButtonText: 'Guardar asunto',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2563eb',
            didOpen: function () {
                var mats = window.obtenerMateriasAsuntos ? window.obtenerMateriasAsuntos() : ['Contrato', 'Judicial', 'Notarial', 'Tributario', 'Societario', 'Laboral'];
                activarPredictorTab(document.getElementById('swalAsuntoMateria'), mats);
                var selPais = document.getElementById('swalAsuntoPais');
                var selAmb = document.getElementById('swalAsuntoAmbito');
                function syncAmbitoDesdePais() {
                    if (!selPais || !selAmb || selPais.selectedIndex < 0 || !selPais.value) return;
                    var pTxt = (selPais.options[selPais.selectedIndex].text || '').trim().toLowerCase();
                    selAmb.value = (pTxt === 'ecuador') ? 'LOCAL' : 'INTERNACIONAL';
                }
                if (selPais && selAmb) {
                    selPais.addEventListener('change', syncAmbitoDesdePais);
                    selAmb.addEventListener('change', function () {
                        if (selAmb.value === 'LOCAL') {
                            for (var i = 0; i < selPais.options.length; i++) {
                                if ((selPais.options[i].text || '').trim().toLowerCase() === 'ecuador') {
                                    selPais.selectedIndex = i;
                                    break;
                                }
                            }
                        }
                    });
                }
            },
            preConfirm: function () {
                var titulo = document.getElementById('swalAsuntoTitulo').value.trim();
                var clienteId = parseInt(document.getElementById('swalAsuntoCliente').value, 10) || 0;
                var paisId = parseInt(document.getElementById('swalAsuntoPais').value, 10) || 0;
                if (titulo.length < 3) {
                    Swal.showValidationMessage('Ingrese el título del asunto (mínimo 3 caracteres).');
                    return false;
                }
                if (!clienteId) {
                    Swal.showValidationMessage('Seleccione un cliente.');
                    return false;
                }
                if (!paisId) {
                    Swal.showValidationMessage('Seleccione un país.');
                    return false;
                }
                return {
                    titulo: titulo,
                    clienteId: clienteId,
                    paisId: paisId,
                    ambito: document.getElementById('swalAsuntoAmbito').value,
                    materia: document.getElementById('swalAsuntoMateria').value.trim() || 'General',
                    estado: document.getElementById('swalAsuntoEstado').value,
                    responsable: document.getElementById('swalAsuntoResp').value.trim(),
                    fechaCierre: document.getElementById('swalAsuntoVence').value
                };
            }
        }).then(function (res) {
            if (!res.isConfirmed || !res.value) return;
            fetch('GuardarAsunto.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify(res.value)
            }).then(function (r) { return r.json(); }).then(function (d) {
                if (!d || !d.success) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo guardar el asunto.' });
                    return;
                }
                var tbody = document.getElementById('tbodyAsuntos');
                var tr = document.createElement('tr');
                tr.setAttribute('data-id', 'EXP-' + d.expedienteId);
                tr.setAttribute('data-scope', d.ambito === 'INTERNACIONAL' ? 'INTL' : 'LOCAL');
                tr.setAttribute('data-pais', d.pais);
                tr.setAttribute('data-cliente', d.cliente);
                tr.setAttribute('data-tipo', d.materia);
                tr.setAttribute('data-estado', d.estado);
                tr.dataset.responsable = d.responsable || '';
                var estUpper = (d.estado || '').toUpperCase();
                var dotCls = estUpper === 'ACTIVO' ? 'dot-green' : (estUpper.indexOf('URGEN') >= 0 ? 'dot-red' : 'dot-amber');
                var bdgCls = estUpper === 'ACTIVO' ? 'activo' : (estUpper.indexOf('URGEN') >= 0 ? 'urgente' : (estUpper.indexOf('REVIS') >= 0 ? 'revision' : (estUpper.indexOf('PEND') >= 0 ? 'pendiente' : 'proceso')));
                tr.innerHTML =
                    '<td><span class="dot-circle ' + dotCls + '"></span><strong>' + d.codigoIdentificador + '</strong></td>' +
                    '<td>' + d.titulo + '</td>' +
                    '<td>' + d.cliente + '</td>' +
                    '<td>' + d.pais + '</td>' +
                    '<td>' + d.materia + '</td>' +
                    '<td><span class="badge-status ' + bdgCls + '">' + d.estado + '</span></td>' +
                    '<td>' + d.responsable + '</td>' +
                    '<td>' + d.vence + '</td>';
                tbody.insertBefore(tr, tbody.firstChild);
                if (window.sincronizarFiltroResponsable) window.sincronizarFiltroResponsable();
                if (window.sincronizarFiltroTipoAsunto) window.sincronizarFiltroTipoAsunto();
                if (window.aplicarFiltrosAsuntos) window.aplicarFiltrosAsuntos();
                Swal.fire({ icon: 'success', title: 'Guardado', text: 'Asunto ' + d.codigoIdentificador + ' agregado a la lista.', timer: 2000, showConfirmButton: false });
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
            });
        });
    }

    function toggleMenuMoreAsuntos(ev) {
        if (ev) ev.stopPropagation();
        var menu = document.getElementById('menuMoreAsuntos');
        var btn = document.getElementById('btnMoreAsuntos');
        if (!menu) return;
        var open = !menu.classList.contains('open');
        menu.classList.toggle('open', open);
        if (btn) btn.setAttribute('aria-expanded', open ? 'true' : 'false');
    }

    function cerrarMenuMoreAsuntos() {
        var menu = document.getElementById('menuMoreAsuntos');
        var btn = document.getElementById('btnMoreAsuntos');
        if (menu) menu.classList.remove('open');
        if (btn) btn.setAttribute('aria-expanded', 'false');
    }

    document.addEventListener('click', function (ev) {
        var wrap = document.getElementById('wrapMoreAsuntos');
        if (wrap && !wrap.contains(ev.target)) cerrarMenuMoreAsuntos();
    });

    function exportarAsuntosExcel() {
        var rows = document.querySelectorAll('#tbodyAsuntos tr[data-id]');
        var ids = [];
        for (var i = 0; i < rows.length; i++) {
            if (rows[i].style.display !== 'none') {
                var did = (rows[i].getAttribute('data-id') || '').replace('EXP-', '').trim();
                if (did) ids.push(did);
            }
        }
        if (ids.length === 0) {
            Swal.fire({ icon: 'info', title: 'Sin registros', text: 'No hay asuntos visibles para exportar.' });
            return;
        }
        var form = document.createElement('form');
        form.method = 'POST';
        form.action = 'GuardarAsunto.ashx';
        form.style.display = 'none';
        var inpAcc = document.createElement('input');
        inpAcc.type = 'hidden'; inpAcc.name = 'accion'; inpAcc.value = 'exportar_excel';
        var inpIds = document.createElement('input');
        inpIds.type = 'hidden'; inpIds.name = 'ids'; inpIds.value = ids.join(',');
        form.appendChild(inpAcc);
        form.appendChild(inpIds);
        document.body.appendChild(form);
        form.submit();
        document.body.removeChild(form);
    }

    function abrirModalReasignacionMasiva() {
        var rows = document.querySelectorAll('#tbodyAsuntos tr[data-id]');
        var conteo = {};
        for (var i = 0; i < rows.length; i++) {
            var c = rows[i].cells;
            if (!c || c.length < 7) continue;
            var resp = (c[6].textContent || '').trim();
            if (resp) conteo[resp] = (conteo[resp] || 0) + 1;
        }
        var actuales = Object.keys(conteo).sort();
        var activas = (LEGAL_CATALOGOS && LEGAL_CATALOGOS.responsables) ? LEGAL_CATALOGOS.responsables : [];

        if (actuales.length === 0) {
            Swal.fire({ icon: 'info', title: 'Sin asuntos', text: 'No hay expedientes registrados para reasignar.' });
            return;
        }
        if (activas.length === 0) {
            Swal.fire({ icon: 'warning', title: 'Sin responsables activas', text: 'Agrega al menos una abogada activa en Configuración Legal.' });
            return;
        }

        function escHtml(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        var optsOrigen = actuales.map(function (r) {
            return '<option value="' + escHtml(r) + '">' + escHtml(r) + ' (' + conteo[r] + ')</option>';
        }).join('');
        var optsDestino = activas.map(function (r) {
            return '<option value="' + escHtml(r) + '">' + escHtml(r) + '</option>';
        }).join('');

        Swal.fire({
            title: 'Reasignación masiva de expedientes',
            width: 480,
            html:
                '<div style="text-align:left;display:flex;flex-direction:column;gap:12px;margin-top:6px;">' +
                '  <div style="font-size:12.5px;color:#475569;">Transfiere todos los asuntos de un responsable actual a una abogada activa de Configuración Legal.</div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Responsable actual</label>' +
                '    <select id="swalReasigOrigen" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;padding:4px 8px;">' + optsOrigen + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Nueva abogada responsable</label>' +
                '    <select id="swalReasigDestino" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;padding:4px 8px;">' + optsDestino + '</select></div>' +
                '</div>',
            showCancelButton: true,
            confirmButtonText: 'Reasignar asuntos',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2563eb',
            preConfirm: function () {
                var origen = document.getElementById('swalReasigOrigen').value;
                var destino = document.getElementById('swalReasigDestino').value;
                if (!origen || !destino) {
                    Swal.showValidationMessage('Selecciona ambos responsables.');
                    return false;
                }
                if (origen.toLowerCase() === destino.toLowerCase()) {
                    Swal.showValidationMessage('El responsable origen y destino deben ser distintos.');
                    return false;
                }
                return { origen: origen, destino: destino };
            }
        }).then(function (res) {
            if (!res.isConfirmed || !res.value) return;
            fetch('GuardarAsunto.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: 'reasignar_masivo',
                    origen: res.value.origen,
                    destino: res.value.destino
                })
            }).then(function (r) { return r.json(); }).then(function (d) {
                if (!d || !d.success) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo completar la reasignación.' });
                    return;
                }
                Swal.fire({
                    icon: 'success',
                    title: 'Reasignación completada',
                    text: 'Se reasignaron ' + (d.actualizados || 0) + ' expediente(s) a ' + res.value.destino + '.',
                    timer: 1800,
                    showConfirmButton: false
                }).then(function () { window.location.reload(); });
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
            });
        });
    }
</script>
</asp:Content>
