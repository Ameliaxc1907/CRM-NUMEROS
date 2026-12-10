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

                using (SqlCommand cmdP = new SqlCommand("SELECT PaisId, Nombre FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY CASE WHEN Nombre='Ecuador' THEN 0 ELSE 1 END, Nombre", con))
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
    <script src="LegalImportModal.js?v=20261209"></script>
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
            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                <span role="button" tabindex="0" class="btn-cli-primary" style="background:#fff;color:#0F172A;border:1px solid #CBD5E1;" onclick="LegalImport.abrir({ modulo: 'CLIENTES', onSuccess: function(){ location.reload(); } })">Importar</span>
                <span role="button" tabindex="0" class="btn-cli-primary" onclick="abrirModalCliente(0)">＋ Nuevo cliente</span>
            </div>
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

    <div id="modalCliBg" class="cli-modal-bg" onclick="if(event.target!==this){cerrarCSelectsCli(event.target);}else{cerrarCSelectsCli();}">
        <div class="cli-modal">
            <h3 id="lblModalCliTit">Nuevo cliente</h3>
            <input type="hidden" id="hdCliId" value="0" />
            <div class="cli-grid">
                <div class="cli-field cli-full">
                    <label>Nombre o razón social *</label>
                    <input type="text" id="txtCliNombre" class="cli-input" maxlength="150" placeholder="Ej. Corporación Favorita C.A." oninput="limpiarErrCli()" />
                    <div id="errCliNombre" class="cli-field-err">Este campo es obligatorio.</div>
                </div>
                <div class="cli-field">
                    <label id="lblCliIdent">RUC / Cédula / ID</label>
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

        var REGLAS_ID_PAIS = {
            'argentina': { soloNum: true, emp: { lbl: 'CUIT', max: 11, ph: '11 dígitos (ej. 30712345678)', rx: /^\d{11}$/, msg: 'Para <strong>Argentina (Empresa)</strong>, el <strong>CUIT</strong> debe tener 11 dígitos.' }, per: { lbl: 'DNI / CUIL', max: 11, ph: '7 a 11 dígitos', rx: /^\d{7,11}$/, msg: 'Para <strong>Argentina (Persona)</strong>, el <strong>DNI / CUIL</strong> debe tener entre 7 y 11 dígitos.' } },
            'colombia': { soloNum: true, emp: { lbl: 'NIT', max: 10, ph: '9 a 10 dígitos', rx: /^\d{9,10}$/, msg: 'Para <strong>Colombia (Empresa)</strong>, el <strong>NIT</strong> debe tener 9 o 10 dígitos.' }, per: { lbl: 'Cédula / NIT', max: 10, ph: '6 a 10 dígitos', rx: /^\d{6,10}$/, msg: 'Para <strong>Colombia (Persona)</strong>, la <strong>Cédula</strong> debe tener entre 6 y 10 dígitos.' } },
            'peru': { soloNum: true, emp: { lbl: 'RUC', max: 11, ph: '11 dígitos (inicia en 10 o 20)', rx: /^(10|20)\d{9}$/, msg: 'Para <strong>Perú (Empresa)</strong>, el <strong>RUC</strong> debe tener 11 dígitos e iniciar en 10 o 20.' }, per: { lbl: 'DNI / RUC', max: 11, ph: 'DNI (8) o RUC (11 dígitos)', rx: /^(\d{8}|\d{11})$/, msg: 'Para <strong>Perú (Persona)</strong>, ingresa un <strong>DNI</strong> de 8 dígitos o <strong>RUC</strong> de 11 dígitos.' } },
            'perú': 'peru',
            'brasil': { soloNum: true, emp: { lbl: 'CNPJ', max: 14, ph: '14 dígitos', rx: /^\d{14}$/, msg: 'Para <strong>Brasil (Empresa)</strong>, el <strong>CNPJ</strong> debe tener 14 dígitos.' }, per: { lbl: 'CPF', max: 11, ph: '11 dígitos', rx: /^\d{11}$/, msg: 'Para <strong>Brasil (Persona)</strong>, el <strong>CPF</strong> debe tener 11 dígitos.' } },
            'mexico': { soloNum: false, emp: { lbl: 'RFC', max: 12, ph: '12 caracteres (ej. ABC010101XYZ)', rx: /^[A-Za-zÑñ&]{3}\d{6}[A-Za-z0-9]{3}$/, msg: 'Para <strong>México (Empresa)</strong>, el <strong>RFC</strong> debe tener 12 caracteres (3 letras + 6 dígitos + 3 homoclave).' }, per: { lbl: 'RFC / CURP', max: 18, ph: 'RFC (13) o CURP (18)', rx: /^([A-Za-zÑñ&]{4}\d{6}[A-Za-z0-9]{3}|[A-Za-z]{4}\d{6}[HMhm][A-Za-z]{5}[A-Za-z0-9]{2})$/, msg: 'Para <strong>México (Persona)</strong>, ingresa un <strong>RFC</strong> de 13 o <strong>CURP</strong> de 18 caracteres.' } },
            'méxico': 'mexico',
            'chile': { soloNum: false, emp: { lbl: 'RUT', max: 9, ph: '8 a 9 caracteres (sin guion)', rx: /^\d{7,8}[0-9Kk]$/, msg: 'Para <strong>Chile</strong>, el <strong>RUT</strong> debe tener 7 u 8 dígitos seguidos del dígito verificador (0-9 o K).' }, per: { lbl: 'RUT', max: 9, ph: '8 a 9 caracteres (sin guion)', rx: /^\d{7,8}[0-9Kk]$/, msg: 'Para <strong>Chile</strong>, el <strong>RUT</strong> debe tener 7 u 8 dígitos seguidos del dígito verificador (0-9 o K).' } },
            'espana': { soloNum: false, emp: { lbl: 'CIF', max: 9, ph: '9 caracteres (ej. A12345678)', rx: /^[A-HJNPQRSUVWa-hjnpqrsuvw]\d{7}[0-9A-Ja-j]$/, msg: 'Para <strong>España (Empresa)</strong>, el <strong>CIF</strong> debe tener 9 caracteres (letra + 7 dígitos + control).' }, per: { lbl: 'NIF / NIE', max: 9, ph: '9 caracteres (ej. 12345678A)', rx: /^(\d{8}[A-Za-z]|[XYZxyz]\d{7}[A-Za-z])$/, msg: 'Para <strong>España (Persona)</strong>, el <strong>NIF / NIE</strong> debe tener 9 caracteres válidos.' } },
            'españa': 'espana',
            'costa rica': { soloNum: true, emp: { lbl: 'Cédula Jurídica', max: 10, ph: '10 dígitos', rx: /^\d{10}$/, msg: 'Para <strong>Costa Rica (Empresa)</strong>, la <strong>Cédula Jurídica</strong> debe tener 10 dígitos.' }, per: { lbl: 'Cédula Física', max: 9, ph: '9 dígitos', rx: /^\d{9}$/, msg: 'Para <strong>Costa Rica (Persona)</strong>, la <strong>Cédula Física</strong> debe tener 9 dígitos.' } },
            'estados unidos': { soloNum: true, emp: { lbl: 'EIN', max: 9, ph: '9 dígitos', rx: /^\d{9}$/, msg: 'Para <strong>EE.UU. (Empresa)</strong>, el <strong>EIN</strong> debe tener 9 dígitos.' }, per: { lbl: 'SSN / ITIN', max: 9, ph: '9 dígitos', rx: /^\d{9}$/, msg: 'Para <strong>EE.UU. (Persona)</strong>, el <strong>SSN / ITIN</strong> debe tener 9 dígitos.' } },
            'usa': 'estados unidos',
            'ee.uu.': 'estados unidos',
            'uruguay': { soloNum: true, emp: { lbl: 'RUT', max: 12, ph: '12 dígitos', rx: /^\d{12}$/, msg: 'Para <strong>Uruguay (Empresa)</strong>, el <strong>RUT</strong> debe tener 12 dígitos.' }, per: { lbl: 'Cédula', max: 8, ph: '7 a 8 dígitos', rx: /^\d{7,8}$/, msg: 'Para <strong>Uruguay (Persona)</strong>, la <strong>Cédula</strong> debe tener 7 u 8 dígitos.' } },
            'paraguay': { soloNum: true, emp: { lbl: 'RUC', max: 9, ph: '6 a 9 dígitos', rx: /^\d{6,9}$/, msg: 'Para <strong>Paraguay</strong>, el <strong>RUC</strong> debe tener entre 6 y 9 dígitos.' }, per: { lbl: 'Cédula / RUC', max: 9, ph: '6 a 9 dígitos', rx: /^\d{6,9}$/, msg: 'Para <strong>Paraguay</strong>, la identificación debe tener entre 6 y 9 dígitos.' } },
            'bolivia': { soloNum: true, emp: { lbl: 'NIT', max: 13, ph: '7 a 13 dígitos', rx: /^\d{7,13}$/, msg: 'Para <strong>Bolivia</strong>, el <strong>NIT</strong> debe tener entre 7 y 13 dígitos.' }, per: { lbl: 'C.I. / NIT', max: 13, ph: '7 a 13 dígitos', rx: /^\d{7,13}$/, msg: 'Para <strong>Bolivia</strong>, la identificación debe tener entre 7 y 13 dígitos.' } }
        };

        function obtenerReglaPaisCli() {
            var pais = getPaisNombreCli().trim().toLowerCase();
            var r = REGLAS_ID_PAIS[pais];
            if (typeof r === 'string') r = REGLAS_ID_PAIS[r];
            return r || null;
        }

        function filtrarIdentCli(inp) {
            if (!inp) return;
            var reg = obtenerReglaPaisCli();
            if (esEcuadorCli()) {
                inp.value = (inp.value || '').replace(/\D+/g, '').slice(0, 13);
            } else if (reg && reg.soloNum) {
                var tipo = csCliVals['csCliTipo'] || 'EMPRESA';
                var sub = tipo === 'EMPRESA' ? reg.emp : reg.per;
                inp.value = (inp.value || '').replace(/\D+/g, '').slice(0, sub.max);
            } else {
                var maxLen = reg ? (csCliVals['csCliTipo'] === 'PERSONA' ? reg.per.max : reg.emp.max) : 20;
                inp.value = (inp.value || '').replace(/[^A-Za-z0-9Ññ&-]/g, '').slice(0, maxLen);
            }
            inp.classList.remove('cli-input--err');
        }

        var REGLAS_TEL_PAIS = {
            'ecuador': { pref: '593', min: 9, max: 10, conPrefMin: 8, conPrefMax: 9, msg: 'Para <strong>Ecuador</strong>, ingresa 9 dígitos (fijo) o 10 dígitos (celular 09...), o con prefijo <code>+593</code>.' },
            'colombia': { pref: '57', min: 10, max: 10, msg: 'Para <strong>Colombia</strong>, el teléfono debe tener 10 dígitos (o con prefijo <code>+57</code>).' },
            'peru': { pref: '51', min: 8, max: 9, msg: 'Para <strong>Perú</strong>, el teléfono debe tener 8 o 9 dígitos (o con prefijo <code>+51</code>).' },
            'perú': 'peru',
            'argentina': { pref: '54', min: 10, max: 11, msg: 'Para <strong>Argentina</strong>, el teléfono debe tener 10 u 11 dígitos (o con prefijo <code>+54</code>).' },
            'brasil': { pref: '55', min: 10, max: 11, msg: 'Para <strong>Brasil</strong>, el teléfono debe tener 10 u 11 dígitos (o con prefijo <code>+55</code>).' },
            'mexico': { pref: '52', min: 10, max: 10, msg: 'Para <strong>México</strong>, el teléfono debe tener 10 dígitos (o con prefijo <code>+52</code>).' },
            'méxico': 'mexico',
            'chile': { pref: '56', min: 9, max: 9, msg: 'Para <strong>Chile</strong>, el teléfono debe tener 9 dígitos (o con prefijo <code>+56</code>).' },
            'espana': { pref: '34', min: 9, max: 9, msg: 'Para <strong>España</strong>, el teléfono debe tener 9 dígitos (o con prefijo <code>+34</code>).' },
            'españa': 'espana',
            'costa rica': { pref: '506', min: 8, max: 8, msg: 'Para <strong>Costa Rica</strong>, el teléfono debe tener 8 dígitos (o con prefijo <code>+506</code>).' },
            'panama': { pref: '507', min: 7, max: 8, msg: 'Para <strong>Panamá</strong>, el teléfono debe tener 7 u 8 dígitos (o con prefijo <code>+507</code>).' },
            'panamá': 'panama',
            'estados unidos': { pref: '1', min: 10, max: 10, msg: 'Para <strong>EE.UU.</strong>, el teléfono debe tener 10 dígitos (o con prefijo <code>+1</code>).' },
            'usa': 'estados unidos',
            'ee.uu.': 'estados unidos',
            'uruguay': { pref: '598', min: 8, max: 9, msg: 'Para <strong>Uruguay</strong>, el teléfono debe tener 8 o 9 dígitos (o con prefijo <code>+598</code>).' },
            'paraguay': { pref: '595', min: 9, max: 9, msg: 'Para <strong>Paraguay</strong>, el teléfono debe tener 9 dígitos (o con prefijo <code>+595</code>).' },
            'bolivia': { pref: '591', min: 8, max: 8, msg: 'Para <strong>Bolivia</strong>, el teléfono debe tener 8 dígitos (o con prefijo <code>+591</code>).' }
        };

        function validarTelefonoPorPaisCli(tel) {
            if (!/^\+?[0-9\s-]{7,18}$/.test(tel)) return 'El <strong>Teléfono</strong> tiene caracteres inválidos o excede el largo permitido.';
            var soloDig = tel.replace(/\D/g, '');
            if (/^(\d)\1+$/.test(soloDig)) return 'El <strong>Teléfono</strong> no puede tener todos los dígitos repetidos.';
            var pais = getPaisNombreCli().trim().toLowerCase();
            var reg = REGLAS_TEL_PAIS[pais];
            if (typeof reg === 'string') reg = REGLAS_TEL_PAIS[reg];
            if (!reg) {
                return (soloDig.length >= 7 && soloDig.length <= 15) ? '' : 'El <strong>Teléfono</strong> debe tener entre 7 y 15 dígitos.';
            }
            var tieneMas = tel.charAt(0) === '+';
            var sinPref = soloDig;
            var usoPref = false;
            if ((tieneMas || soloDig.length > reg.max) && soloDig.indexOf(reg.pref) === 0) {
                sinPref = soloDig.slice(reg.pref.length);
                usoPref = true;
            }
            var minL = (usoPref && reg.conPrefMin) ? reg.conPrefMin : reg.min;
            var maxL = (usoPref && reg.conPrefMax) ? reg.conPrefMax : reg.max;
            if (sinPref.length < minL || sinPref.length > maxL) return reg.msg;
            return '';
        }

        function filtrarTelefonoCli(inp) {
            if (!inp) return;
            var v = inp.value || '';
            var hasPlus = v.charAt(0) === '+';
            var rest = v.replace(/[^0-9\s-]/g, '');
            var pais = getPaisNombreCli().trim().toLowerCase();
            var reg = REGLAS_TEL_PAIS[pais];
            if (typeof reg === 'string') reg = REGLAS_TEL_PAIS[reg];
            var maxDig = 15;
            if (reg) {
                var soloDig = rest.replace(/\D/g, '');
                var usoPref = (hasPlus || soloDig.length > reg.max) && soloDig.indexOf(reg.pref) === 0;
                maxDig = usoPref ? (reg.pref.length + (reg.conPrefMax || reg.max)) : reg.max;
            }
            var out = '', cnt = 0;
            for (var i = 0; i < rest.length; i++) {
                var ch = rest.charAt(i);
                if (/\d/.test(ch)) {
                    if (cnt >= maxDig) continue;
                    cnt++;
                }
                out += ch;
            }
            inp.value = (hasPlus ? '+' : '') + out;
            inp.classList.remove('cli-input--err');
        }

        function actualizarCamposPorPaisCli() {
            var pais = getPaisNombreCli().trim().toLowerCase();
            var pref = PREFIJO_PAIS_CLI[pais] || '+593';
            var telInp = document.getElementById('txtCliTel');
            if (telInp) {
                telInp.maxLength = 18;
                telInp.placeholder = pref + ' 999 999 999';
            }

            var idInp = document.getElementById('txtCliIdent');
            var idLbl = document.getElementById('lblCliIdent');
            if (idInp) {
                var tipo = csCliVals['csCliTipo'] || 'EMPRESA';
                var reg = obtenerReglaPaisCli();
                if (esEcuadorCli()) {
                    idInp.maxLength = 13;
                    idInp.placeholder = tipo === 'EMPRESA' ? 'Ej. 1790016919001 (13 dígitos)' : 'Cédula (10) o RUC (13 dígitos)';
                    if (idLbl) idLbl.textContent = tipo === 'EMPRESA' ? 'RUC (Ecuador)' : 'Cédula / RUC (Ecuador)';
                } else if (reg) {
                    var sub = tipo === 'EMPRESA' ? reg.emp : reg.per;
                    idInp.maxLength = sub.max;
                    idInp.placeholder = sub.ph;
                    if (idLbl) idLbl.textContent = sub.lbl + ' (' + getPaisNombreCli() + ')';
                } else {
                    idInp.maxLength = 20;
                    idInp.placeholder = 'ID alfanumérico (5-20 caracteres, mín. 4 dígitos)';
                    if (idLbl) idLbl.textContent = 'RUC / Cédula / ID';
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

            var inpDir = document.getElementById('txtCliDir');
            var nombre = (inpNom.value || '').trim();
            var ident = (inpIdn.value || '').trim();
            var tipo = csCliVals['csCliTipo'] || 'EMPRESA';
            var paisId = csCliVals['csCliPais'] || 1;
            var telefono = (inpTel.value || '').trim();
            var email = (inpEml.value || '').trim();
            var direccion = inpDir ? (inpDir.value || '').trim() : '';

            var errores = [];
            var firstBad = null;

            if (nombre.length < 3) {
                inpNom.classList.add('cli-input--err');
                document.getElementById('errCliNombre').classList.add('show');
                errores.push('El <strong>Nombre o razón social</strong> es obligatorio (mínimo 3 caracteres).');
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
                var regPais = obtenerReglaPaisCli();
                if (regPais) {
                    var subReg = tipo === 'EMPRESA' ? regPais.emp : regPais.per;
                    if (!subReg.rx.test(ident) || /^(\d)\1+$/.test(ident)) {
                        inpIdn.classList.add('cli-input--err');
                        errores.push(subReg.msg);
                        if (!firstBad) firstBad = inpIdn;
                    }
                } else {
                    var digCnt = (ident.match(/\d/g) || []).length;
                    if (!/^[A-Za-z0-9]([A-Za-z0-9-]{3,18})[A-Za-z0-9]$/.test(ident) || ident.indexOf('--') >= 0 || digCnt < 4 || /^(\d)\1+$/.test(ident.replace(/-/g, ''))) {
                        inpIdn.classList.add('cli-input--err');
                        errores.push('Para clientes internacionales, el <strong>RUC / Cédula / ID</strong> debe tener 5 a 20 caracteres válidos, incluir al menos <strong>4 dígitos</strong> y no ser repetitivo.');
                        if (!firstBad) firstBad = inpIdn;
                    }
                }
            }

            if (telefono) {
                var errTel = validarTelefonoPorPaisCli(telefono);
                if (errTel) {
                    inpTel.classList.add('cli-input--err');
                    errores.push(errTel);
                    if (!firstBad) firstBad = inpTel;
                }
            }

            if (email && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(email)) {
                inpEml.classList.add('cli-input--err');
                errores.push('El <strong>Correo electrónico</strong> no tiene un formato válido.');
                if (!firstBad) firstBad = inpEml;
            }

            if (direccion && direccion.length < 4) {
                if (inpDir) inpDir.classList.add('cli-input--err');
                errores.push('Si ingresas <strong>Dirección</strong>, debe tener al menos 4 caracteres.');
                if (!firstBad && inpDir) firstBad = inpDir;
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
