<%@ Page Title="Clientes - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Text" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    protected int TotalClientes = 0;
    protected int TotalEmpresas = 0;
    protected int TotalPersonas = 0;
    protected int TotalActivos = 0;
    protected string HtmlFilasClientes = "";
    protected string JsonPaises = "[]";
    protected string JsonClientes = "[]";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        CargarClientes();
    }

    private static string Iniciales(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "CL";
        string[] p = nombre.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (p.Length >= 2) return (p[0].Substring(0, 1) + p[1].Substring(0, 1)).ToUpperInvariant();
        return p[0].Length >= 2 ? p[0].Substring(0, 2).ToUpperInvariant() : p[0].Substring(0, 1).ToUpperInvariant();
    }

    private void CargarClientes()
    {
        var js = new JavaScriptSerializer();
        var paises = new List<object>();
        var clientesJson = new List<object>();
        var sb = new StringBuilder();

        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                using (SqlCommand cmdP = new SqlCommand("SELECT PaisId, Nombre FROM dbo.LegalPaises ORDER BY CASE WHEN Nombre='Ecuador' THEN 0 ELSE 1 END, Nombre", con))
                using (SqlDataReader rp = cmdP.ExecuteReader())
                {
                    while (rp.Read())
                        paises.Add(new { id = Convert.ToInt32(rp["PaisId"]), nombre = Convert.ToString(rp["Nombre"]) });
                }

                string sql = @"
                    SELECT
                        c.ClienteId,
                        c.NombreRazonSocial,
                        ISNULL(c.Identificacion,'') AS Identificacion,
                        ISNULL(c.TipoCliente,'EMPRESA') AS TipoCliente,
                        ISNULL(c.PaisId, 1) AS PaisId,
                        ISNULL(p.Nombre,'Ecuador') AS PaisNombre,
                        ISNULL(c.Email,'') AS Email,
                        ISNULL(c.Telefono,'') AS Telefono,
                        ISNULL(c.Direccion,'') AS Direccion,
                        c.Activo,
                        (SELECT COUNT(*) FROM dbo.LegalExpedientes e WHERE e.ClienteId = c.ClienteId) AS TotalAsuntos
                    FROM dbo.LegalClientes c
                    LEFT JOIN dbo.LegalPaises p ON c.PaisId = p.PaisId
                    ORDER BY c.Activo DESC, c.NombreRazonSocial ASC";

                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["ClienteId"]);
                        string nom = Convert.ToString(r["NombreRazonSocial"]);
                        string idn = Convert.ToString(r["Identificacion"]);
                        string tipo = Convert.ToString(r["TipoCliente"]).ToUpperInvariant();
                        int paisId = Convert.ToInt32(r["PaisId"]);
                        string paisNom = Convert.ToString(r["PaisNombre"]);
                        string email = Convert.ToString(r["Email"]);
                        string tel = Convert.ToString(r["Telefono"]);
                        string dir = Convert.ToString(r["Direccion"]);
                        bool activo = Convert.ToBoolean(r["Activo"]);
                        int asuntos = Convert.ToInt32(r["TotalAsuntos"]);
                        string ambito = paisNom.Equals("Ecuador", StringComparison.OrdinalIgnoreCase) ? "LOCAL" : "INTERNACIONAL";

                        TotalClientes++;
                        if (tipo == "PERSONA") TotalPersonas++; else TotalEmpresas++;
                        if (activo) TotalActivos++;

                        clientesJson.Add(new
                        {
                            id = id, nombre = nom, identificacion = idn, tipo = tipo,
                            paisId = paisId, paisNombre = paisNom, email = email,
                            telefono = tel, direccion = dir, activo = activo, asuntos = asuntos
                        });

                        string ini = Iniciales(nom);
                        string tipoBadge = tipo == "PERSONA"
                            ? "<span class='cli-tipo cli-tipo--per'>Persona</span>"
                            : "<span class='cli-tipo cli-tipo--emp'>Empresa</span>";
                        string estBadge = activo
                            ? "<span class='cli-st cli-st--on'>ACTIVO</span>"
                            : "<span class='cli-st cli-st--off'>INACTIVO</span>";

                        string contacto = !string.IsNullOrEmpty(email) ? email : (!string.IsNullOrEmpty(tel) ? tel : "Sin contacto");
                        string contactoSub = (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(tel)) ? tel : (!string.IsNullOrEmpty(dir) ? dir : "");

                        string icEdit = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M12 20h9'/><path d='M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z'/></svg>";
                        string icDel = "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><polyline points='3 6 5 6 21 6'/><path d='M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2'/></svg>";

                        sb.Append("<tr data-tipo='" + Server.HtmlEncode(tipo) + "' data-ambito='" + ambito + "' data-activo='" + (activo ? "1" : "0") + "'>")
                          .Append("<td><div class='cli-name-wrap'><span class='cli-av'>" + Server.HtmlEncode(ini) + "</span><div><div class='cli-nom'>" + Server.HtmlEncode(nom) + "</div><div class='cli-sub'>" + (string.IsNullOrEmpty(idn) ? "Sin RUC / ID" : Server.HtmlEncode(idn)) + "</div></div></div></td>")
                          .Append("<td>" + tipoBadge + "</td>")
                          .Append("<td><div class='cli-pais'>" + Server.HtmlEncode(paisNom) + "</div><div class='cli-sub'>" + (ambito == "LOCAL" ? "Local" : "Internacional") + "</div></td>")
                          .Append("<td><div class='cli-nom' style='font-weight:600;'>" + Server.HtmlEncode(contacto) + "</div>" + (string.IsNullOrEmpty(contactoSub) ? "" : "<div class='cli-sub'>" + Server.HtmlEncode(contactoSub) + "</div>") + "</td>")
                          .Append("<td><a class='cli-asuntos-pill' href='Asuntos.aspx'>" + asuntos + " asunto(s)</a></td>")
                          .Append("<td>" + estBadge + "</td>")
                          .Append("<td style='white-space:nowrap;text-align:right;'><div class='cli-actions'><span role='button' tabindex='0' class='btn-ic' title='Editar' onclick='abrirModalCliente(" + id + ")'>" + icEdit + "</span><span role='button' tabindex='0' class='btn-ic btn-ic--del' title='Eliminar' onclick='eliminarCliente(" + id + ", \"" + HttpUtility.JavaScriptStringEncode(nom) + "\")'>" + icDel + "</span></div></td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='7' style='color:#dc2626;padding:20px;'>No se pudieron cargar los clientes. Inténtalo nuevamente.</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr><td colspan='7' style='text-align:center;color:#64748b;padding:34px;'>No hay clientes registrados. Haz clic en <strong>＋ Nuevo cliente</strong>.</td></tr>");

        HtmlFilasClientes = sb.ToString();
        JsonPaises = js.Serialize(paises);
        JsonClientes = js.Serialize(clientesJson);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js"></script>
    <style>
        .cli-container { width: 100%; background: #F8FAFC; padding: 16px 20px 24px; box-sizing: border-box; font-family: 'Segoe UI', system-ui, sans-serif; color: #0f172a; }
        .cli-header { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; margin-bottom: 18px; }
        .cli-header h1 { margin: 0; font-size: 1.6rem; font-weight: 800; color: #0F315F; letter-spacing: -.02em; }
        .cli-header p { margin: 4px 0 0; font-size: 13px; color: #64748B; }
        .btn-cli-primary {
            display: inline-flex; align-items: center; gap: 6px; padding: 10px 20px; border-radius: 9999px;
            background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); color: #FFFFFF; font-size: 13px; font-weight: 700;
            cursor: pointer; user-select: none; box-shadow: 0 6px 18px rgba(10, 84, 169, 0.28); transition: transform .12s, filter .15s;
        }
        .btn-cli-primary:hover { filter: brightness(1.08); transform: translateY(-1px); }

        .cli-kpi-strip { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 18px; }
        .cli-kpi {
            background: #FFFFFF; border-radius: 16px; padding: 16px 18px; border: 1.5px solid #E2E8F0;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04); display: flex; justify-content: space-between; align-items: flex-start; gap: 10px;
        }
        .cli-kpi--hero { background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%); border-color: #0A54A9; box-shadow: 0 10px 24px rgba(15, 49, 95, 0.22); }
        .cli-kpi--hero .cli-kpi-lbl { color: #BAE6FD; }
        .cli-kpi--hero .cli-kpi-num { color: #FFFFFF; }
        .cli-kpi--hero .cli-kpi-sub { color: #E0F2FE; }
        .cli-kpi--hero .cli-kpi-ic { background: rgba(255,255,255,0.16); border: 1px solid rgba(255,255,255,0.28); color: #FFFFFF; }
        .cli-kpi--emp { border-color: #BFDBFE; }
        .cli-kpi--emp .cli-kpi-num { color: #0A54A9; }
        .cli-kpi--emp .cli-kpi-ic { background: #EFF6FF; color: #0A54A9; }
        .cli-kpi--per { border-color: #E9D5FF; }
        .cli-kpi--per .cli-kpi-num { color: #7E22CE; }
        .cli-kpi--per .cli-kpi-ic { background: #FAF5FF; color: #9333EA; }
        .cli-kpi--act { border-color: #A7F3D0; }
        .cli-kpi--act .cli-kpi-num { color: #047857; }
        .cli-kpi--act .cli-kpi-ic { background: #ECFDF5; color: #059669; }
        .cli-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .cli-kpi-num { font-size: 30px; font-weight: 800; line-height: 1.1; margin-top: 6px; }
        .cli-kpi-sub { font-size: 11.5px; color: #64748B; margin-top: 4px; font-weight: 500; }
        .cli-kpi-ic { width: 34px; height: 34px; border-radius: 9999px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }

        .cli-filters {
            display: flex; flex-wrap: wrap; gap: 10px; align-items: center; margin-bottom: 16px;
            background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 16px; padding: 12px 16px;
        }
        .cli-fpill {
            padding: 6px 14px; border-radius: 9999px; border: 1px solid #E2E8F0; background: #F8FAFC;
            font-size: 12px; font-weight: 600; color: #475569; cursor: pointer; user-select: none;
        }
        .cli-fpill.active { background: #0A54A9; border-color: #0A54A9; color: #FFFFFF; }
        .cli-search {
            flex: 1 1 220px; min-width: 180px; padding: 8px 16px !important; border: 1px solid #CBD5E1 !important;
            border-radius: 9999px !important; font-size: 13px !important; background: #F8FAFC !important; color: #0f172a !important; box-shadow: none !important;
        }

        .cli-card {
            background: #FFFFFF; border-radius: 16px; border: 2px solid rgba(15, 49, 95, 0.15);
            box-shadow: 0 10px 28px rgba(15, 49, 95, 0.06); overflow: hidden; overflow-x: auto;
        }
        .cli-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .cli-table th {
            text-align: left; padding: 13px 16px; font-size: 11px; text-transform: uppercase; letter-spacing: .05em;
            color: #64748B; font-weight: 800; background: linear-gradient(180deg, #F8FAFC 0%, #F1F5F9 100%); border-bottom: 1px solid #E2E8F0;
        }
        .cli-table td { padding: 15px 16px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .cli-table tbody tr:hover { background: #F4F8FF; }
        .cli-table tr:last-child td { border-bottom: none; }

        .cli-name-wrap { display: flex; align-items: center; gap: 11px; }
        .cli-av {
            width: 34px; height: 34px; border-radius: 9999px; flex-shrink: 0;
            background: linear-gradient(135deg, #0F315F, #0A54A9); color: #FFFFFF;
            font-size: 11.5px; font-weight: 800; display: inline-flex; align-items: center; justify-content: center;
        }
        .cli-nom { font-weight: 700; color: #0f172a; }
        .cli-sub { font-size: 11.5px; color: #64748B; margin-top: 2px; }
        .cli-pais { font-weight: 600; color: #1e293b; }
        .cli-tipo { display: inline-block; padding: 3px 10px; border-radius: 9999px; font-size: 11.5px; font-weight: 700; }
        .cli-tipo--emp { background: #DBEAFE; color: #0A54A9; }
        .cli-tipo--per { background: #F3E8FF; color: #7E22CE; }
        .cli-st { display: inline-block; padding: 4px 10px; border-radius: 9999px; font-size: 11px; font-weight: 700; }
        .cli-st--on { background: #DCFCE7; color: #15803D; }
        .cli-st--off { background: #F1F5F9; color: #64748B; }
        .cli-asuntos-pill {
            display: inline-block; padding: 4px 11px; border-radius: 9999px; background: #EFF6FF; border: 1px solid #BFDBFE;
            color: #0A54A9; font-size: 11.5px; font-weight: 700; text-decoration: none;
        }
        .cli-asuntos-pill:hover { background: #0A54A9; color: #FFFFFF; border-color: #0A54A9; }
        .cli-actions { display: inline-flex; align-items: center; gap: 6px; }
        .btn-ic {
            display: inline-flex; align-items: center; justify-content: center; width: 32px; height: 32px;
            border-radius: 9999px; border: 1px solid #e2e8f0; background: #fff; color: #475569; cursor: pointer; user-select: none;
        }
        .btn-ic:hover { background: #eff6ff; border-color: #bfdbfe; color: #0A54A9; }
        .btn-ic--del:hover { background: #fef2f2; border-color: #fecaca; color: #dc2626; }

        .cli-modal-bg {
            display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0;
            background: linear-gradient(135deg, rgba(15,23,42,.58), rgba(11,51,82,.72));
            backdrop-filter: blur(4px); -webkit-backdrop-filter: blur(4px);
            z-index: 99999; align-items: center; justify-content: center;
        }
        .cli-modal-bg.open { display: flex; }
        .cli-modal {
            background: #fff; border-radius: 16px; width: 94%; max-width: 560px; padding: 22px 24px;
            box-shadow: 0 24px 48px rgba(15,23,42,.3); border: 1px solid #e2e8f0; max-height: 92vh; overflow-y: auto;
        }
        .cli-modal h3 { margin: 0 0 14px; font-size: 17px; font-weight: 800; color: #0F315F; }
        .cli-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 11px; }
        .cli-full { grid-column: 1 / -1; }
        .cli-field label { display: block; font-size: 11.5px; font-weight: 700; color: #475569; margin-bottom: 4px; text-transform: uppercase; letter-spacing: .03em; }
        .cli-input {
            width: 100% !important; box-sizing: border-box !important; padding: 8px 11px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important; font-family: inherit !important;
        }
        .cli-input--err { border-color: #ef4444 !important; background: #fef2f2 !important; }
        .cli-field-err { display: none; color: #dc2626; font-size: 11.5px; font-weight: 600; margin-top: 4px; }
        .cli-field-err.show { display: block; }
        .cli-err-banner { display: none; margin-top: 10px; padding: 9px 12px; border-radius: 9px; background: #fef2f2; border: 1px solid #fecaca; color: #b91c1c; font-size: 12.5px; font-weight: 600; }
        .cli-err-banner.show { display: block; }
        .cli-cselect { position: relative; user-select: none; }
        .cli-cselect-btn {
            display: flex; align-items: center; justify-content: space-between; padding: 8px 11px;
            border: 1px solid #cbd5e1; border-radius: 9px; background: #fff; font-size: 13px; color: #0f172a; cursor: pointer;
        }
        .cli-cselect-list {
            display: none; position: absolute; left: 0; right: 0; top: calc(100% + 4px); background: #fff;
            border: 1px solid #cbd5e1; border-radius: 10px; box-shadow: 0 12px 26px rgba(15,23,42,.16);
            z-index: 100005; max-height: 190px; overflow-y: auto; padding: 4px;
        }
        .cli-cselect.open .cli-cselect-list { display: block; }
        .cli-cselect-opt { padding: 7px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer; }
        .cli-cselect-opt:hover { background: #eff6ff; color: #0A54A9; }
        .cli-cselect-opt.active { background: #dbeafe; color: #0A54A9; font-weight: 700; }
        .cli-toggle-row { display: flex; align-items: center; gap: 9px; margin-top: 10px; cursor: pointer; user-select: none; font-size: 13px; font-weight: 600; color: #334155; }
        .cli-toggle-box { width: 18px; height: 18px; border-radius: 5px; border: 1.5px solid #cbd5e1; display: inline-flex; align-items: center; justify-content: center; background: #fff; color: #fff; font-size: 12px; font-weight: 800; }
        .cli-toggle-box.checked { background: #0A54A9; border-color: #0A54A9; }
        .cli-modal-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .btn-cli-cancel { padding: 9px 16px; border-radius: 10px; background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; font-size: 13px; font-weight: 600; cursor: pointer; user-select: none; }
        @media (max-width: 900px) { .cli-kpi-strip { grid-template-columns: repeat(2, 1fr); } .cli-grid { grid-template-columns: 1fr; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cli-container">
        <div class="cli-header">
            <div>
                <h1>Clientes</h1>
                <p>Directorio de empresas y personas locales e internacionales</p>
            </div>
            <span role="button" tabindex="0" class="btn-cli-primary" onclick="abrirModalCliente(0)">＋ Nuevo cliente</span>
        </div>

        <div class="cli-kpi-strip">
            <div class="cli-kpi cli-kpi--hero">
                <div>
                    <div class="cli-kpi-lbl">Total clientes</div>
                    <div class="cli-kpi-num"><%= TotalClientes %></div>
                    <div class="cli-kpi-sub">Registrados en el estudio</div>
                </div>
                <span class="cli-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg></span>
            </div>
            <div class="cli-kpi cli-kpi--emp">
                <div>
                    <div class="cli-kpi-lbl">Empresas</div>
                    <div class="cli-kpi-num"><%= TotalEmpresas %></div>
                    <div class="cli-kpi-sub">Personas jurídicas</div>
                </div>
                <span class="cli-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><rect x="3" y="3" width="18" height="18" rx="2"/><path d="M9 3v18"/><path d="M15 3v18"/></svg></span>
            </div>
            <div class="cli-kpi cli-kpi--per">
                <div>
                    <div class="cli-kpi-lbl">Personas</div>
                    <div class="cli-kpi-num"><%= TotalPersonas %></div>
                    <div class="cli-kpi-sub">Clientes naturales</div>
                </div>
                <span class="cli-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/></svg></span>
            </div>
            <div class="cli-kpi cli-kpi--act">
                <div>
                    <div class="cli-kpi-lbl">Activos</div>
                    <div class="cli-kpi-num"><%= TotalActivos %></div>
                    <div class="cli-kpi-sub">Habilitados para trámites</div>
                </div>
                <span class="cli-kpi-ic"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><polyline points="20 6 9 17 4 12"/></svg></span>
            </div>
        </div>

        <div class="cli-filters">
            <span role="button" tabindex="0" class="cli-fpill active" data-f="ALL" onclick="setFiltroCli('ALL', this)">Todos</span>
            <span role="button" tabindex="0" class="cli-fpill" data-f="LOCAL" onclick="setFiltroCli('LOCAL', this)">Local (Ecuador)</span>
            <span role="button" tabindex="0" class="cli-fpill" data-f="INTERNACIONAL" onclick="setFiltroCli('INTERNACIONAL', this)">Internacional</span>
            <span role="button" tabindex="0" class="cli-fpill" data-f="EMPRESA" onclick="setFiltroCli('EMPRESA', this)">Empresas</span>
            <span role="button" tabindex="0" class="cli-fpill" data-f="PERSONA" onclick="setFiltroCli('PERSONA', this)">Personas</span>
            <input type="text" id="txtBuscarCli" class="cli-search" placeholder="Buscar por nombre, RUC/ID, país o correo..." oninput="aplicarFiltrosCli()" />
        </div>

        <div class="cli-card">
            <table class="cli-table">
                <thead>
                    <tr>
                        <th>Cliente / RUC o ID</th>
                        <th>Tipo</th>
                        <th>País / Ámbito</th>
                        <th>Contacto</th>
                        <th>Asuntos</th>
                        <th>Estado</th>
                        <th style="text-align:right;">Acciones</th>
                    </tr>
                </thead>
                <tbody id="tbodyClientes">
                    <%= HtmlFilasClientes %>
                </tbody>
            </table>
        </div>
    </div>

    <div id="modalCliBg" class="cli-modal-bg" onclick="if(event.target===this){cerrarModalCli();}else{cerrarCSelectsCli(event.target);}">
        <div class="cli-modal">
            <h3 id="lblModalCliTit">Nuevo cliente</h3>
            <input type="hidden" id="hdCliId" value="0" />
            <div class="cli-grid">
                <div class="cli-field cli-full">
                    <label>Nombre o razón social *</label>
                    <input type="text" id="txtCliNombre" class="cli-input" placeholder="Ej. Corporación Favorita C.A." oninput="limpiarErrCli()" />
                    <div id="errCliNombre" class="cli-field-err">Este campo es obligatorio.</div>
                </div>
                <div class="cli-field">
                    <label>RUC / Cédula / ID</label>
                    <input type="text" id="txtCliIdent" class="cli-input" placeholder="Ej. 1790016919001" oninput="filtrarIdentCli(this)" />
                </div>
                <div class="cli-field">
                    <label>Tipo de cliente</label>
                    <div id="csCliTipo" class="cli-cselect"></div>
                </div>
                <div class="cli-field">
                    <label>País</label>
                    <div id="csCliPais" class="cli-cselect"></div>
                </div>
                <div class="cli-field">
                    <label>Teléfono</label>
                    <input type="text" id="txtCliTel" class="cli-input" placeholder="Ej. +593 999 999 9999" oninput="filtrarTelefonoCli(this)" />
                </div>
                <div class="cli-field cli-full">
                    <label>Correo electrónico</label>
                    <input type="text" id="txtCliEmail" class="cli-input" placeholder="Ej. legal@empresa.com" />
                </div>
                <div class="cli-field cli-full">
                    <label>Dirección</label>
                    <input type="text" id="txtCliDir" class="cli-input" placeholder="Ciudad / dirección principal" />
                </div>
            </div>
            <div class="cli-toggle-row" role="checkbox" aria-checked="true" tabindex="0" onclick="toggleCliActivo()">
                <span id="chkCliBox" class="cli-toggle-box checked">✓</span>
                <span>Activo</span>
            </div>
            <div id="errCliGeneral" class="cli-err-banner"></div>
            <div class="cli-modal-actions">
                <span role="button" tabindex="0" class="btn-cli-cancel" onclick="cerrarModalCli()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-cli-primary" onclick="guardarCliente()">Guardar</span>
            </div>
        </div>
    </div>

    <div id="modalDelCliBg" class="cli-modal-bg" onclick="if(event.target===this)cerrarModalDelCli();">
        <div class="cli-modal" style="max-width:390px;">
            <h3>Eliminar cliente</h3>
            <input type="hidden" id="hdDelCliId" value="0" />
            <p id="lblDelCliMsg" style="margin:0;font-size:13.5px;color:#475569;line-height:1.45;"></p>
            <div id="errDelCliGeneral" class="cli-err-banner"></div>
            <div class="cli-modal-actions">
                <span role="button" tabindex="0" class="btn-cli-cancel" onclick="cerrarModalDelCli()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-cli-primary" style="background:linear-gradient(135deg,#dc2626,#b91c1c);box-shadow:0 6px 16px rgba(220,38,38,.25);" onclick="confirmarEliminarCli()">Sí, eliminar</span>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var CLI_PAISES = <%= JsonPaises %>;
        var CLI_LIST = <%= JsonClientes %>;
        var cliFiltro = 'ALL';
        var cliActivoState = true;
        var csCliVals = {};

        function renderCliSelect(id, items, val) {
            var wrap = document.getElementById(id);
            if (!wrap) return;
            var sel = items[0] || { val: '', text: 'Seleccionar...' };
            for (var i = 0; i < items.length; i++) {
                if (String(items[i].val) === String(val)) { sel = items[i]; break; }
            }
            csCliVals[id] = sel.val;
            var opts = '';
            for (var j = 0; j < items.length; j++) {
                var act = (String(items[j].val) === String(sel.val)) ? ' active' : '';
                opts += '<div class="cli-cselect-opt' + act + '" data-val="' + String(items[j].val).replace(/"/g, '&quot;') + '" onclick="pickCliSelect(\'' + id + '\', this, event)">' +
                    String(items[j].text).replace(/</g, '&lt;') + '</div>';
            }
            wrap.innerHTML =
                '<div role="button" tabindex="0" class="cli-cselect-btn" onclick="toggleCliSelect(\'' + id + '\', event)">' +
                '  <span class="cs-lbl">' + String(sel.text).replace(/</g, '&lt;') + '</span>' +
                '  <span style="color:#64748b;font-size:11px;">▾</span>' +
                '</div>' +
                '<div class="cli-cselect-list">' + opts + '</div>';
        }

        function toggleCliSelect(id, ev) {
            if (ev) ev.stopPropagation();
            var el = document.getElementById(id);
            var was = el && el.classList.contains('open');
            cerrarCSelectsCli();
            if (el && !was) el.classList.add('open');
        }

        function pickCliSelect(id, opt, ev) {
            if (ev) ev.stopPropagation();
            csCliVals[id] = opt.getAttribute('data-val');
            var wrap = document.getElementById(id);
            if (wrap) {
                wrap.querySelector('.cs-lbl').textContent = opt.textContent;
                var all = wrap.querySelectorAll('.cli-cselect-opt');
                for (var i = 0; i < all.length; i++) all[i].classList.toggle('active', all[i] === opt);
                wrap.classList.remove('open');
            }
            if (id === 'csCliPais' || id === 'csCliTipo') {
                actualizarCamposPorPaisCli();
            }
        }

        function cerrarCSelectsCli(target) {
            var all = document.querySelectorAll('.cli-cselect.open');
            for (var i = 0; i < all.length; i++) {
                if (!target || !all[i].contains(target)) all[i].classList.remove('open');
            }
        }

        function setFiltroCli(val, el) {
            cliFiltro = val;
            var btns = document.querySelectorAll('.cli-fpill');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === el);
            aplicarFiltrosCli();
        }

        function aplicarFiltrosCli() {
            var q = (document.getElementById('txtBuscarCli').value || '').trim().toLowerCase();
            var trs = document.querySelectorAll('#tbodyClientes tr[data-tipo]');
            for (var i = 0; i < trs.length; i++) {
                var tr = trs[i];
                var okF = cliFiltro === 'ALL' ||
                    (cliFiltro === 'LOCAL' && tr.getAttribute('data-ambito') === 'LOCAL') ||
                    (cliFiltro === 'INTERNACIONAL' && tr.getAttribute('data-ambito') === 'INTERNACIONAL') ||
                    (cliFiltro === 'EMPRESA' && tr.getAttribute('data-tipo') === 'EMPRESA') ||
                    (cliFiltro === 'PERSONA' && tr.getAttribute('data-tipo') === 'PERSONA');
                var okQ = !q || tr.textContent.toLowerCase().indexOf(q) >= 0;
                tr.style.display = (okF && okQ) ? '' : 'none';
            }
        }

        function syncCliActivo() {
            var b = document.getElementById('chkCliBox');
            if (!b) return;
            b.classList.toggle('checked', cliActivoState);
            b.textContent = cliActivoState ? '✓' : '';
        }

        function toggleCliActivo() { cliActivoState = !cliActivoState; syncCliActivo(); }

        var PREFIJO_PAIS_CLI = {
            'ecuador': '+593', 'colombia': '+57', 'peru': '+51', 'perú': '+51',
            'chile': '+56', 'argentina': '+54', 'brasil': '+55', 'mexico': '+52', 'méxico': '+52',
            'estados unidos': '+1', 'usa': '+1', 'ee.uu.': '+1', 'canada': '+1', 'canadá': '+1',
            'espana': '+34', 'españa': '+34', 'portugal': '+351', 'panama': '+507', 'panamá': '+507',
            'costa rica': '+506', 'uruguay': '+598', 'paraguay': '+595', 'bolivia': '+591',
            'venezuela': '+58', 'reino unido': '+44', 'francia': '+33', 'alemania': '+49',
            'italia': '+39', 'suiza': '+41', 'china': '+86', 'japon': '+81', 'japón': '+81'
        };

        function getPaisNombreCli() {
            var pid = String(csCliVals['csCliPais'] || '');
            for (var i = 0; i < (CLI_PAISES || []).length; i++) {
                if (String(CLI_PAISES[i].id) === pid) return String(CLI_PAISES[i].nombre || '');
            }
            return '';
        }

        function esEcuadorCli() {
            return getPaisNombreCli().trim().toLowerCase() === 'ecuador';
        }

        function filtrarIdentCli(inp) {
            if (!inp) return;
            if (esEcuadorCli()) {
                inp.value = (inp.value || '').replace(/\D+/g, '').slice(0, 13);
            } else {
                inp.value = (inp.value || '').replace(/[^A-Za-z0-9-]/g, '').slice(0, 20);
            }
            inp.classList.remove('cli-input--err');
        }

        function filtrarTelefonoCli(inp) {
            if (!inp) return;
            var v = inp.value || '';
            var hasPlus = v.charAt(0) === '+';
            var rest = v.replace(/[^0-9\s-]/g, '');
            inp.value = (hasPlus ? '+' : '') + rest;
            inp.classList.remove('cli-input--err');
        }

        function actualizarCamposPorPaisCli() {
            var pais = getPaisNombreCli().trim().toLowerCase();
            var pref = PREFIJO_PAIS_CLI[pais] || '+593';
            var telInp = document.getElementById('txtCliTel');
            if (telInp) telInp.placeholder = pref + ' 999 999 9999';

            var idInp = document.getElementById('txtCliIdent');
            if (idInp) {
                var tipo = csCliVals['csCliTipo'] || 'EMPRESA';
                if (esEcuadorCli()) {
                    idInp.maxLength = 13;
                    idInp.placeholder = tipo === 'EMPRESA' ? 'Ej. 1790016919001 (13 dígitos)' : 'Cédula (10) o RUC (13 dígitos)';
                } else {
                    idInp.maxLength = 20;
                    idInp.placeholder = 'ID alfanumérico (5-20 caracteres)';
                }
                filtrarIdentCli(idInp);
            }
        }

        function validarCedulaEcuador(ced) {
            if (!/^\d{10}$/.test(ced)) return false;
            var prov = parseInt(ced.substring(0, 2), 10);
            if (!((prov >= 1 && prov <= 24) || prov === 30)) return false;
            var d3 = parseInt(ced.charAt(2), 10);
            if (d3 >= 6) return false;
            var coef = [2, 1, 2, 1, 2, 1, 2, 1, 2], sum = 0;
            for (var i = 0; i < 9; i++) {
                var p = parseInt(ced.charAt(i), 10) * coef[i];
                if (p >= 10) p -= 9;
                sum += p;
            }
            var verif = (10 - (sum % 10)) % 10;
            return verif === parseInt(ced.charAt(9), 10);
        }

        function validarRucEcuador(ruc, soloNatural) {
            if (!/^\d{13}$/.test(ruc)) return false;
            if (ruc.slice(-3) !== '001') return false;
            var prov = parseInt(ruc.substring(0, 2), 10);
            if (!((prov >= 1 && prov <= 24) || prov === 30)) return false;
            var d3 = parseInt(ruc.charAt(2), 10);
            if (d3 < 6) return validarCedulaEcuador(ruc.substring(0, 10));
            if (soloNatural) return false;
            if (d3 === 9) {
                var coef9 = [4, 3, 2, 7, 6, 5, 4, 3, 2], s9 = 0;
                for (var i = 0; i < 9; i++) s9 += parseInt(ruc.charAt(i), 10) * coef9[i];
                var r9 = s9 % 11, v9 = r9 === 0 ? 0 : 11 - r9;
                return v9 < 10 && v9 === parseInt(ruc.charAt(9), 10);
            }
            if (d3 === 6) {
                var coef6 = [3, 2, 7, 6, 5, 4, 3, 2], s6 = 0;
                for (var j = 0; j < 8; j++) s6 += parseInt(ruc.charAt(j), 10) * coef6[j];
                var r6 = s6 % 11, v6 = r6 === 0 ? 0 : 11 - r6;
                return v6 < 10 && v6 === parseInt(ruc.charAt(8), 10);
            }
            return false;
        }

        function limpiarErrCli() {
            ['txtCliNombre', 'txtCliIdent', 'txtCliTel', 'txtCliEmail'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.classList.remove('cli-input--err');
            });
            document.getElementById('errCliNombre').classList.remove('show');
            var ban = document.getElementById('errCliGeneral');
            ban.classList.remove('show'); ban.textContent = '';
        }

        function abrirModalCliente(id) {
            limpiarErrCli();
            var c = null;
            for (var i = 0; i < CLI_LIST.length; i++) { if (CLI_LIST[i].id === id) { c = CLI_LIST[i]; break; } }
            document.getElementById('hdCliId').value = id || 0;
            document.getElementById('lblModalCliTit').textContent = c ? 'Editar cliente' : 'Nuevo cliente';
            document.getElementById('txtCliNombre').value = c ? c.nombre : '';
            document.getElementById('txtCliIdent').value = c ? (c.identificacion || '') : '';
            document.getElementById('txtCliTel').value = c ? (c.telefono || '') : '';
            document.getElementById('txtCliEmail').value = c ? (c.email || '') : '';
            document.getElementById('txtCliDir').value = c ? (c.direccion || '') : '';
            cliActivoState = c ? (c.activo !== false) : true;
            syncCliActivo();

            renderCliSelect('csCliTipo', [
                { val: 'EMPRESA', text: 'Empresa' },
                { val: 'PERSONA', text: 'Persona natural' }
            ], c ? c.tipo : 'EMPRESA');

            var pOpts = (CLI_PAISES || []).map(function (p) { return { val: p.id, text: p.nombre }; });
            renderCliSelect('csCliPais', pOpts, c ? c.paisId : (pOpts[0] ? pOpts[0].val : 1));
            actualizarCamposPorPaisCli();

            document.getElementById('modalCliBg').classList.add('open');
        }

        function cerrarModalCli() { cerrarCSelectsCli(); document.getElementById('modalCliBg').classList.remove('open'); }

        function guardarCliente() {
            limpiarErrCli();
            var id = parseInt(document.getElementById('hdCliId').value, 10) || 0;
            var inpNom = document.getElementById('txtCliNombre');
            var inpIdn = document.getElementById('txtCliIdent');
            var inpTel = document.getElementById('txtCliTel');
            var inpEml = document.getElementById('txtCliEmail');

            var nombre = (inpNom.value || '').trim();
            var ident = (inpIdn.value || '').trim();
            var tipo = csCliVals['csCliTipo'] || 'EMPRESA';
            var paisId = csCliVals['csCliPais'] || 1;
            var telefono = (inpTel.value || '').trim();
            var email = (inpEml.value || '').trim();

            var errores = [];
            var firstBad = null;

            if (!nombre) {
                inpNom.classList.add('cli-input--err');
                document.getElementById('errCliNombre').classList.add('show');
                errores.push('El <strong>Nombre o razón social</strong> es obligatorio.');
                if (!firstBad) firstBad = inpNom;
            }

            if (esEcuadorCli()) {
                if (tipo === 'EMPRESA') {
                    if (!validarRucEcuador(ident, false)) {
                        inpIdn.classList.add('cli-input--err');
                        errores.push('Para <strong>Ecuador (Empresa)</strong>, el RUC debe tener 13 dígitos válidos, terminar en <strong>001</strong> y cumplir el dígito verificador.');
                        if (!firstBad) firstBad = inpIdn;
                    }
                } else {
                    if (!(validarCedulaEcuador(ident) || validarRucEcuador(ident, true))) {
                        inpIdn.classList.add('cli-input--err');
                        errores.push('Para <strong>Ecuador (Persona)</strong>, ingresa una cédula válida de 10 dígitos o un RUC persona natural de 13 dígitos.');
                        if (!firstBad) firstBad = inpIdn;
                    }
                }
            } else {
                if (!/^[A-Za-z0-9-]{5,20}$/.test(ident)) {
                    inpIdn.classList.add('cli-input--err');
                    errores.push('Para clientes internacionales, el <strong>RUC / Cédula / ID</strong> debe tener entre 5 y 20 caracteres alfanuméricos o guiones.');
                    if (!firstBad) firstBad = inpIdn;
                }
            }

            if (telefono && !/^\+?[0-9\s-]{6,25}$/.test(telefono)) {
                inpTel.classList.add('cli-input--err');
                errores.push('El <strong>Teléfono</strong> solo puede contener dígitos, espacios, guiones y un <code>+</code> inicial.');
                if (!firstBad) firstBad = inpTel;
            }

            if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
                inpEml.classList.add('cli-input--err');
                errores.push('El <strong>Correo electrónico</strong> no tiene un formato válido.');
                if (!firstBad) firstBad = inpEml;
            }

            if (errores.length > 0) {
                if (window.Swal) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Revisa los datos del cliente',
                        html: '<ul style="text-align:left;margin:0;padding-left:18px;font-size:13.5px;line-height:1.5;"><li>' + errores.join('</li><li>') + '</li></ul>',
                        confirmButtonText: 'Entendido',
                        confirmButtonColor: '#2563eb'
                    }).then(function () { if (firstBad) firstBad.focus(); });
                } else {
                    var ban = document.getElementById('errCliGeneral');
                    ban.innerHTML = errores.join('<br/>');
                    ban.classList.add('show');
                    if (firstBad) firstBad.focus();
                }
                return;
            }

            fetch('GuardarCliente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: id > 0 ? 'editar' : 'crear',
                    clienteId: id,
                    nombre: nombre,
                    identificacion: ident,
                    tipo: tipo,
                    paisId: paisId,
                    telefono: telefono,
                    email: email,
                    direccion: (document.getElementById('txtCliDir').value || '').trim(),
                    activo: cliActivoState
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalCli();
                    if (window.Swal) {
                        Swal.fire({ icon: 'success', title: id > 0 ? 'Cliente actualizado' : 'Cliente registrado', timer: 1400, showConfirmButton: false })
                            .then(function () { window.location.reload(); });
                    } else { window.location.reload(); }
                } else {
                    var ban = document.getElementById('errCliGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo guardar el cliente.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errCliGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }

        function eliminarCliente(id, nom) {
            document.getElementById('hdDelCliId').value = id;
            document.getElementById('lblDelCliMsg').innerHTML = '¿Deseas eliminar al cliente <strong>' + String(nom).replace(/</g, '&lt;') + '</strong>?';
            var ban = document.getElementById('errDelCliGeneral');
            ban.classList.remove('show'); ban.textContent = '';
            document.getElementById('modalDelCliBg').classList.add('open');
        }

        function cerrarModalDelCli() { document.getElementById('modalDelCliBg').classList.remove('open'); }

        function confirmarEliminarCli() {
            var id = parseInt(document.getElementById('hdDelCliId').value, 10) || 0;
            fetch('GuardarCliente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'eliminar', clienteId: id })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalDelCli();
                    if (window.Swal) {
                        Swal.fire({ icon: 'success', title: 'Cliente eliminado', timer: 1400, showConfirmButton: false })
                            .then(function () { window.location.reload(); });
                    } else { window.location.reload(); }
                } else {
                    var ban = document.getElementById('errDelCliGeneral');
                    ban.textContent = (res && res.error) ? res.error : 'No se pudo eliminar el cliente.';
                    ban.classList.add('show');
                }
            }).catch(function () {
                var ban = document.getElementById('errDelCliGeneral');
                ban.textContent = 'No se pudo conectar con el servidor.';
                ban.classList.add('show');
            });
        }
    </script>
</asp:Content>
