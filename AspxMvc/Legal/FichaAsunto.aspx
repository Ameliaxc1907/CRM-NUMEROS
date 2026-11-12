<%@ Page Title="Ficha de Asunto - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Web.Services" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=numericaecuador;Connect Timeout=15;";

    [WebMethod]
    public static object GuardarBitacoraEnSql(string expedienteKey, string tipoActuacion, string descripcion, bool esNotaInterna, string usuario)
    {
        try
        {
            int expId = 1;
            if (!string.IsNullOrEmpty(expedienteKey))
            {
                string cleanId = expedienteKey.Replace("EXP-", "").Replace("A-00", "").Replace("A-0", "").Replace("A-", "");
                int parsed;
                if (int.TryParse(cleanId, out parsed))
                    expId = parsed;
            }

            if (string.IsNullOrWhiteSpace(usuario))
                usuario = "Abogada";

            string sql = @"
                INSERT INTO LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro)
                VALUES (@ExpedienteId, @TipoActuacion, @Descripcion, @EsNotaInterna, @UsuarioResponsable, GETDATE(), GETDATE())";

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@ExpedienteId", expId);
                    cmd.Parameters.AddWithValue("@TipoActuacion", (tipoActuacion ?? "GESTION").ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@Descripcion", descripcion ?? "");
                    cmd.Parameters.AddWithValue("@EsNotaInterna", esNotaInterna);
                    cmd.Parameters.AddWithValue("@UsuarioResponsable", usuario);
                    cmd.ExecuteNonQuery();
                }
            }

            return new { success = true, mensaje = "Guardado en base de datos con éxito." };
        }
        catch (Exception ex)
        {
            return new { success = false, mensaje = ex.Message };
        }
    }

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected string ObtenerExpedientesSqlJson()
    {
        var dict = new Dictionary<string, object>();
        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                string sqlExp = @"
                    SELECT
                        e.ExpedienteId,
                        e.CodigoIdentificador,
                        e.Titulo,
                        e.Ambito,
                        e.Materia,
                        e.EntidadJudicatura,
                        e.NumeroProceso,
                        e.Estado,
                        e.AbogadaResponsable,
                        e.FechaApertura,
                        e.FechaCierre,
                        ISNULL(c.NombreRazonSocial, 'Sin cliente') AS Cliente,
                        ISNULL(c.Email, '') AS ClienteEmail,
                        ISNULL(c.Telefono, '') AS ClienteTel,
                        ISNULL(p.Nombre, 'Ecuador') AS Pais,
                        ISNULL(cp.Nombre, 'No aplica / Sin contraparte') AS Contraparte,
                        ISNULL(cp.AbogadoPatrocinador, '') AS AbogadoContra,
                        ISNULL(cp.ContactoAbogado, '') AS ContactoContra
                    FROM LegalExpedientes e
                    LEFT JOIN LegalClientes c ON e.ClienteId = c.ClienteId
                    LEFT JOIN LegalPaises p ON e.PaisId = p.PaisId
                    LEFT JOIN LegalContrapartes cp ON e.ContraparteId = cp.ContraparteId";

                var bitacorasPorExp = new Dictionary<int, List<object>>();
                string sqlBit = @"
                    SELECT ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion
                    FROM LegalBitacora
                    ORDER BY FechaActuacion DESC, BitacoraId DESC";

                using (SqlCommand cmdBit = new SqlCommand(sqlBit, con))
                using (SqlDataReader rBit = cmdBit.ExecuteReader())
                {
                    while (rBit.Read())
                    {
                        int expId = Convert.ToInt32(rBit["ExpedienteId"]);
                        if (!bitacorasPorExp.ContainsKey(expId))
                            bitacorasPorExp[expId] = new List<object>();

                        bool esInterna = rBit["EsNotaInterna"] != DBNull.Value && Convert.ToBoolean(rBit["EsNotaInterna"]);
                        string tipoAct = Convert.ToString(rBit["TipoActuacion"] ?? "GESTION").ToUpperInvariant();
                        string node = esInterna ? "🔒" : (tipoAct == "LLAMADA" ? "📞" : (tipoAct == "REUNION" ? "🤝" : (tipoAct == "CORREO" ? "✉️" : "📄")));
                        string badge = esInterna ? "tb-internal" : (tipoAct == "LLAMADA" ? "tb-call" : (tipoAct == "REUNION" ? "tb-meeting" : "tb-public"));
                        string badgeText = esInterna ? "🔒 Nota interna" : (tipoAct == "LLAMADA" ? "📞 Llamada" : (tipoAct == "REUNION" ? "🤝 Reunión" : "Visible cliente"));
                        DateTime fAct = rBit["FechaActuacion"] != DBNull.Value ? Convert.ToDateTime(rBit["FechaActuacion"]) : DateTime.Now;

                        bitacorasPorExp[expId].Add(new
                        {
                            node = node,
                            autor = Convert.ToString(rBit["UsuarioResponsable"] ?? "Abogada"),
                            contra = "",
                            badge = badge,
                            badgeText = badgeText,
                            visible = !esInterna,
                            fecha = fAct.ToString("dd MMM yyyy, HH:mm", new System.Globalization.CultureInfo("es-ES")),
                            desc = Convert.ToString(rBit["Descripcion"] ?? "")
                        });
                    }
                }

                using (SqlCommand cmdExp = new SqlCommand(sqlExp, con))
                using (SqlDataReader r = cmdExp.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int expId = Convert.ToInt32(r["ExpedienteId"]);
                        string key = "EXP-" + expId;
                        string codigo = Convert.ToString(r["CodigoIdentificador"] ?? key);
                        string titulo = Convert.ToString(r["Titulo"] ?? "Expediente Legal");
                        string ambitoRaw = Convert.ToString(r["Ambito"] ?? "LOCAL").ToUpperInvariant();
                        string ambito = (ambitoRaw == "INTERNACIONAL") ? "Internacional" : "Local";
                        string pais = Convert.ToString(r["Pais"] ?? "Ecuador");
                        string materia = Convert.ToString(r["Materia"] ?? "General");
                        string entidad = Convert.ToString(r["EntidadJudicatura"] ?? "Por definir");
                        string proceso = Convert.ToString(r["NumeroProceso"] ?? codigo);
                        string estadoRaw = Convert.ToString(r["Estado"] ?? "ACTIVO").ToUpperInvariant();
                        string estado = estadoRaw == "ACTIVO" ? "En proceso" : (estadoRaw == "URGENTE" ? "Urgente" : estadoRaw);
                        string estadoClass = estadoRaw == "URGENTE" ? "badge-urgente" : (estadoRaw == "CERRADO" ? "badge-pendiente" : "badge-proceso");
                        string resp = Convert.ToString(r["AbogadaResponsable"] ?? "Abogada 1");
                        string cliente = Convert.ToString(r["Cliente"]);
                        string clienteEmail = Convert.ToString(r["ClienteEmail"]);
                        string clienteTel = Convert.ToString(r["ClienteTel"]);
                        string contraparte = Convert.ToString(r["Contraparte"]);
                        string abogadoContra = Convert.ToString(r["AbogadoContra"]);
                        string contactoContra = Convert.ToString(r["ContactoContra"]);

                        DateTime fAp = r["FechaApertura"] != DBNull.Value ? Convert.ToDateTime(r["FechaApertura"]) : DateTime.Now;
                        string fLimite = r["FechaCierre"] != DBNull.Value ? Convert.ToDateTime(r["FechaCierre"]).ToString("dd/MM/yyyy") : "Por definir";

                        string[] parts = resp.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        string avatar = parts.Length >= 2 ? (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpper() : (resp.Length >= 2 ? resp.Substring(0, 2).ToUpper() : "AB");

                        var contactos = new List<object>();
                        if (!string.IsNullOrWhiteSpace(cliente))
                            contactos.Add(new { icon = "🏢", nombre = cliente, rol = "Cliente", email = (clienteEmail + (string.IsNullOrWhiteSpace(clienteTel) ? "" : " · " + clienteTel)).Trim(' ', '·') });
                        if (!string.IsNullOrWhiteSpace(abogadoContra) || (contraparte != "No aplica / Sin contraparte"))
                            contactos.Add(new { icon = "⚖️", nombre = string.IsNullOrWhiteSpace(abogadoContra) ? contraparte : abogadoContra, rol = "Contraparte (" + contraparte + ")", email = contactoContra });

                        var bitacora = bitacorasPorExp.ContainsKey(expId) ? bitacorasPorExp[expId] : new List<object>();

                        dict[key] = new
                        {
                            id = key,
                            codigo = codigo,
                            titulo = titulo,
                            estado = estado,
                            estadoClass = estadoClass,
                            ambito = ambito,
                            pais = pais,
                            bandera = "",
                            cliente = cliente,
                            contraparte = contraparte,
                            entidad = string.IsNullOrWhiteSpace(entidad) ? "Por definir" : entidad,
                            proceso = string.IsNullOrWhiteSpace(proceso) ? codigo : proceso,
                            tipo = materia,
                            materia = materia,
                            responsable = resp,
                            avatar = avatar,
                            avatarColor = ambito == "Internacional" ? "#1e3a8a" : "#0f766e",
                            inicio = fAp.ToString("dd/MM/yyyy"),
                            limite = fLimite,
                            descripcion = string.Format("Expediente {0} ({1} · {2}) gestionado para {3}. Entidad/Judicatura: {4}.", codigo, ambito, pais, cliente, entidad),
                            contactos = contactos,
                            relacionados = new object[0],
                            documentos = new object[0],
                            tareas = new object[0],
                            bitacora = bitacora,
                            correos = new object[0],
                            reuniones = new object[0]
                        };
                    }
                }
            }
        }
        catch
        {
            // Fallback silencioso a ASUNTOS_DB si no hay conexión
        }
        return new JavaScriptSerializer().Serialize(dict);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .legal-container {
            padding: 22px 26px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
        }

        .legal-container .rfdSelect,
        .legal-container select {
            width: auto !important;
            min-width: 140px;
            display: inline-flex !important;
        }

        /* ===== TOPBAR HEADER DE LA FICHA  ===== */
        .ficha-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 16px;
            flex-wrap: wrap;
            gap: 12px;
            
        }
        .ficha-title-wrap {
            display: flex;
            flex-direction: column;
            gap: 4px;
        }
        .ficha-title-row {
            display: flex;
            align-items: center;
            gap: 12px;
            flex-wrap: wrap;
        }
        .btn-back-link {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 32px;
            height: 32px;
            border-radius: 8px;
            border: 1px solid #cbd5e1;
            background: #ffffff;
            color: #334155;
            text-decoration: none;
            font-weight: 700;
            font-size: 1.1rem;
            transition: all 0.15s;
        }
        .btn-back-link:hover {
            background: #f1f5f9;
            color: #0f172a;
            border-color: #94a3b8;
            text-decoration: none;
        }
        .ficha-title {
            font-size: 1.45rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0;
            letter-spacing: -0.02em;
        }
        .badge-estado {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 6px;
            font-size: 0.74rem;
            font-weight: 700;
        }
        .badge-revision { background: #dbeafe; color: #1d4ed8; }
        .badge-proceso { background: #fef3c7; color: #b45309; }
        .badge-pendiente { background: #f1f5f9; color: #475569; }
        .badge-urgente { background: #fee2e2; color: #dc2626; }
        .badge-audiencia { background: #f3e8ff; color: #7e22ce; }
        .badge-tramite { background: #e0f2fe; color: #0369a1; }
        .badge-programado { background: #e0e7ff; color: #3730a3; }

        .ficha-subtitle {
            font-size: 0.82rem;
            color: #64748b;
            margin: 0;
            display: flex;
            align-items: center;
            gap: 8px;
            padding-left: 44px;
            flex-wrap: wrap;
        }
        .ficha-subtitle strong { color: #1e293b; }

        .ficha-actions {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .btn-client-summary {
            background: #059669;
            color: #ffffff !important;
            border: 1px solid #059669;
            border-radius: 8px;
            padding: 8px 14px;
            font-size: 0.82rem;
            font-weight: 700;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            transition: all 0.15s;
            text-decoration: none !important;
            box-shadow: 0 1px 2px rgba(5, 150, 105, 0.2);
        }
        .btn-client-summary:hover { background: #047857; border-color: #047857; }
        .btn-secondary-action {
            background: #ffffff;
            color: #334155;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 8px 14px;
            font-size: 0.82rem;
            font-weight: 600;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            transition: all 0.15s;
        }
        .btn-secondary-action:hover { background: #f8fafc; border-color: #94a3b8; }

        /* ===== BARRA DE PESTAÑAS (TABS) ===== */
        .ficha-tabs-nav {
            display: flex;
            gap: 6px;
            border-bottom: 2px solid #e2e8f0;
            margin-bottom: 20px;
            overflow-x: auto;
            padding-bottom: 2px;
        }
        .ficha-tab-btn {
            border: none;
            background: transparent;
            color: #64748b;
            font-size: 0.84rem;
            font-weight: 700;
            padding: 9px 16px;
            border-radius: 8px 8px 0 0;
            cursor: pointer;
            position: relative;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            transition: all 0.15s;
        }
        .ficha-tab-btn:hover { color: #1e293b; background: #f8fafc; }
        .ficha-tab-btn.active {
            color: #2563eb;
            background: #eff6ff;
            border-bottom: 3px solid #2563eb;
            margin-bottom: -2px;
        }
        .tab-badge {
            background: #e2e8f0;
            color: #475569;
            font-size: 0.7rem;
            font-weight: 800;
            padding: 1px 6px;
            border-radius: 999px;
        }
        .ficha-tab-btn.active .tab-badge {
            background: #bfdbfe;
            color: #1e40af;
        }

        /* ===== TAB PANES ===== */
        .tab-pane { display: none; }
        .tab-pane.active { display: block; }

        /* ===== GRILLA 2 COLUMNAS TAB RESUMEN ===== */
        .ficha-main-grid {
            display: grid;
            grid-template-columns: 1.45fr 1fr;
            gap: 20px;
            align-items: start;
        }
        .panel-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            overflow: hidden;
            margin-bottom: 18px;
        }
        .panel-card-header {
            padding: 16px 20px 14px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid #f1f5f9;
        }
        .panel-card-header h2 {
            font-size: 0.98rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0;
        }
        .btn-card-action {
            font-size: 0.78rem;
            font-weight: 700;
            color: #2563eb;
            background: #eff6ff;
            border: 1px solid #bfdbfe;
            padding: 4px 10px;
            border-radius: 6px;
            cursor: pointer;
            text-decoration: none;
            display: inline-flex;
            align-items: center;
            gap: 4px;
        }
        .btn-card-action:hover { background: #dbeafe; color: #1d4ed8; }
        .panel-card-body { padding: 18px 20px; }

        /* ===== LISTA DE INFORMACIÓN GENERAL ===== */
        .info-grid {
            display: grid;
            grid-template-columns: 140px 1fr;
            row-gap: 14px;
            column-gap: 12px;
            font-size: 0.84rem;
        }
        .info-label {
            color: #64748b;
            font-weight: 600;
        }
        .info-val {
            color: #0f172a;
            font-weight: 600;
        }
        .info-val-user {
            display: inline-flex;
            align-items: center;
            gap: 8px;
        }
        .user-dot-avatar {
            width: 22px;
            height: 22px;
            border-radius: 50%;
            background: #1e3a8a;
            color: #fff;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-size: 0.65rem;
            font-weight: 800;
        }

        /* ===== CONTACTOS Y CONTRAPARTES CARDS ===== */
        .contact-card-item {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 12px;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            background: #f8fafc;
            margin-bottom: 10px;
            transition: all 0.15s;
        }
        .contact-card-item:hover { border-color: #cbd5e1; background: #ffffff; }
        .contact-icon-box {
            width: 40px;
            height: 40px;
            border-radius: 10px;
            background: #eff6ff;
            color: #2563eb;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 1.15rem;
            flex-shrink: 0;
            border: 1px solid #dbeafe;
        }
        .contact-info { flex: 1; min-width: 0; }
        .contact-name { font-size: 0.85rem; font-weight: 700; color: #0f172a; }
        .contact-role { font-size: 0.74rem; color: #64748b; font-weight: 500; margin-top: 1px; }
        .contact-email { font-size: 0.74rem; color: #2563eb; margin-top: 2px; }

        /* ===== ASUNTOS RELACIONADOS ===== */
        .related-item {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 10px 12px;
            border-bottom: 1px solid #f1f5f9;
            font-size: 0.82rem;
        }
        .related-item:last-child { border-bottom: none; }
        .related-left { display: flex; align-items: center; gap: 8px; }
        .related-dot { width: 8px; height: 8px; border-radius: 50%; }
        .related-code { font-weight: 700; color: #0f172a; }
        .related-title { color: #334155; }
        .related-tag {
            font-size: 0.68rem;
            color: #64748b;
            background: #f1f5f9;
            padding: 2px 6px;
            border-radius: 4px;
            margin-left: 4px;
        }

        /* ===== BITÁCORA CRONOLÓGICA  ===== */
                /* ===== BITÁCORA CRONOLÓGICA PREMIUM UX/UI ===== */
        .bitacora-timeline {
            position: relative;
            padding-left: 36px;
            margin-top: 15px;
        }
        .bitacora-timeline::before {
            content: '';
            position: absolute;
            left: 17px;
            top: 14px;
            bottom: 24px;
            width: 2px;
            background: linear-gradient(180deg, #3b82f6 0%, #cbd5e1 70%, transparent 100%);
            border-radius: 2px;
        }
        .timeline-entry {
            position: relative;
            margin-bottom: 24px;
            transition: transform 0.2s cubic-bezier(0.16, 1, 0.3, 1);
        }
        .timeline-entry:hover {
            transform: translateY(-2px);
        }
        .timeline-entry-node {
            position: absolute;
            left: -36px;
            top: 8px;
            width: 36px;
            height: 36px;
            border-radius: 12px;
            background: #ffffff;
            border: 2px solid #3b82f6;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.95rem;
            box-shadow: 0 4px 12px rgba(59, 130, 246, 0.18), inset 0 1px 0 rgba(255, 255, 255, 0.9);
            z-index: 2;
            transition: all 0.25s ease;
        }
        .timeline-entry:hover .timeline-entry-node {
            box-shadow: 0 6px 16px rgba(59, 130, 246, 0.3);
            transform: scale(1.08);
        }
        .timeline-entry.internal .timeline-entry-node {
            border-color: #ef4444;
            background: linear-gradient(135deg, #fef2f2 0%, #ffffff 100%);
            box-shadow: 0 4px 12px rgba(239, 68, 68, 0.2);
        }
        .timeline-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            padding: 16px 20px;
            box-shadow: 0 3px 10px rgba(15, 23, 42, 0.04), 0 1px 2px rgba(15, 23, 42, 0.03);
            position: relative;
            transition: all 0.2s ease;
        }
        .timeline-card:hover {
            box-shadow: 0 8px 24px rgba(15, 23, 42, 0.08);
            border-color: #cbd5e1;
        }
        .timeline-card.is-internal {
            background: linear-gradient(135deg, #fffafa 0%, #ffffff 100%);
            border: 1px solid #fecaca;
            border-left: 5px solid #ef4444;
            box-shadow: 0 3px 12px rgba(239, 68, 68, 0.05);
        }
        .timeline-meta {
            display: flex;
            justify-content: space-between;
            align-items: center;
            font-size: 0.8rem;
            color: #64748b;
            margin-bottom: 8px;
            flex-wrap: wrap;
            gap: 8px;
        }
        .timeline-author { 
            font-weight: 700; 
            color: #0f172a;
            display: inline-flex;
            align-items: center;
            gap: 6px;
        }
        .timeline-author .author-dot {
            width: 7px;
            height: 7px;
            border-radius: 50%;
            background: #3b82f6;
            display: inline-block;
        }
        .timeline-entry.internal .timeline-author .author-dot {
            background: #ef4444;
        }
        .timeline-badge {
            font-size: 0.72rem;
            font-weight: 700;
            padding: 4px 10px;
            border-radius: 20px;
            display: inline-flex;
            align-items: center;
            gap: 5px;
            letter-spacing: 0.01em;
        }
        .tb-public { 
            background: linear-gradient(135deg, #ecfdf5 0%, #d1fae5 100%); 
            color: #065f46; 
            border: 1px solid #a7f3d0;
        }
        .tb-internal { 
            background: linear-gradient(135deg, #fef2f2 0%, #fee2e2 100%); 
            color: #991b1b; 
            border: 1px solid #fecaca;
        }
        .tb-call { 
            background: linear-gradient(135deg, #eff6ff 0%, #dbeafe 100%); 
            color: #1e40af; 
            border: 1px solid #bfdbfe;
        }
        .tb-meeting { 
            background: linear-gradient(135deg, #fffbeb 0%, #fef3c7 100%); 
            color: #92400e; 
            border: 1px solid #fde68a;
        }
        .timeline-desc {
            font-size: 0.88rem;
            color: #334155;
            line-height: 1.55;
            margin: 0;
            letter-spacing: 0.005em;
        }

        /* Caja de Registro Premium */
        .new-entry-box {
            background: linear-gradient(180deg, #f8fafc 0%, #ffffff 100%);
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            padding: 18px 22px;
            margin-bottom: 28px;
            box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
            position: relative;
        }
        .new-entry-box-header {
            display: flex;
            align-items: center;
            gap: 8px;
            font-size: 0.85rem;
            font-weight: 800;
            color: #1e293b;
            margin-bottom: 12px;
            letter-spacing: -0.01em;
        }
        .new-entry-box-header .plus-icon {
            width: 22px;
            height: 22px;
            border-radius: 6px;
            background: #eff6ff;
            color: #2563eb;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-size: 0.9rem;
        }
        .new-entry-box textarea {
            width: 100%;
            border: 1.5px solid #e2e8f0;
            border-radius: 12px;
            padding: 12px 14px;
            font-size: 0.88rem;
            font-family: inherit;
            resize: vertical;
            outline: none;
            box-sizing: border-box;
            background: #ffffff;
            transition: all 0.2s ease;
            color: #1e293b;
        }
        .new-entry-box textarea:focus {
            border-color: #3b82f6;
            box-shadow: 0 0 0 3px rgba(59, 130, 246, 0.15);
        }
        .new-entry-actions {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-top: 14px;
            flex-wrap: wrap;
            gap: 12px;
        }
        .privacy-toggle-label {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-size: 0.82rem;
            font-weight: 700;
            color: #dc2626;
            cursor: pointer;
            padding: 6px 12px;
            border-radius: 8px;
            background: #fef2f2;
            border: 1px solid #fee2e2;
            transition: all 0.15s ease;
        }
        .privacy-toggle-label:hover {
            background: #fee2e2;
        }
        .btn-bitacora-save {
            background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 100%);
            color: #ffffff;
            font-size: 0.82rem;
            font-weight: 700;
            padding: 9px 18px;
            border-radius: 10px;
            border: none;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            box-shadow: 0 4px 12px rgba(37, 99, 235, 0.25);
            transition: all 0.15s ease;
        }
        .btn-bitacora-save:hover {
            background: linear-gradient(135deg, #1d4ed8 0%, #1e40af 100%);
            transform: translateY(-1px);
            box-shadow: 0 6px 16px rgba(37, 99, 235, 0.35);
        }
        .btn-bitacora-save:active {
            transform: translateY(0);
        }

        .docs-table, .tasks-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.83rem;
        }
        .docs-table th, .tasks-table th {
            text-align: left;
            padding: 10px 12px;
            color: #64748b;
            font-size: 0.76rem;
            font-weight: 700;
            border-bottom: 1px solid #e2e8f0;
        }
        .docs-table td, .tasks-table td {
            padding: 12px;
            border-bottom: 1px solid #f1f5f9;
            color: #1e293b;
            vertical-align: middle;
        }
        .docs-table tr:hover td, .tasks-table tr:hover td { background: #f8fafc; }

        /* ===== MODAL CLIENT SUMMARY ===== */
        .legal-modal-overlay {
            display: none;
            position: fixed;
            inset: 0;
            z-index: 99999;
            background: rgba(15, 23, 42, 0.6);
            backdrop-filter: blur(4px);
            align-items: center;
            justify-content: center;
            padding: 20px;
        }
        .legal-modal-overlay.is-active { display: flex; }
        .legal-modal-card {
            background: #ffffff;
            border-radius: 14px;
            max-width: 680px;
            width: 100%;
            max-height: 90vh;
            overflow-y: auto;
            box-shadow: 0 25px 50px -12px rgba(15, 23, 42, 0.25);
            border: 1px solid #cbd5e1;
            display: flex;
            flex-direction: column;
        }
        .legal-modal-header {
            padding: 18px 24px;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #f8fafc;
        }
        .legal-modal-header h3 {
            margin: 0;
            font-size: 1.1rem;
            font-weight: 800;
            color: #0f172a;
        }
        .legal-modal-close {
            background: transparent;
            border: none;
            font-size: 1.3rem;
            color: #64748b;
            cursor: pointer;
            padding: 0;
            line-height: 1;
        }
        .legal-modal-body {
            padding: 24px;
            font-size: 0.85rem;
            line-height: 1.5;
            color: #1e293b;
        }
        .client-report-sheet {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 22px;
            box-shadow: 0 1px 3px rgba(0,0,0,0.03);
        }
        .client-report-head {
            border-bottom: 2px solid #0f172a;
            padding-bottom: 14px;
            margin-bottom: 18px;
            display: flex;
            justify-content: space-between;
            align-items: flex-end;
        }
        .client-report-title {
            font-size: 1.15rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 4px 0;
        }
        .client-report-sub {
            font-size: 0.78rem;
            color: #64748b;
            margin: 0;
        }
        .client-report-section-title {
            font-size: 0.85rem;
            font-weight: 800;
            color: #0f172a;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            margin: 16px 0 8px 0;
        }
        .client-notice-badge {
            background: #dcfce7;
            border: 1px solid #86efac;
            color: #166534;
            padding: 6px 12px;
            border-radius: 6px;
            font-size: 0.76rem;
            font-weight: 700;
            margin-bottom: 14px;
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .legal-modal-footer {
            padding: 14px 24px;
            border-top: 1px solid #e2e8f0;
            background: #f8fafc;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
        }

        @media (max-width: 1024px) {
            .ficha-main-grid { grid-template-columns: 1fr; }
        }

        /* ===== ESTILOS EXCLUSIVOS DE IMPRESION (PDF / PAPEL) ===== */
        @media print {
            @page {
                size: A4 portrait;
                margin: 12mm 15mm;
            }
            html, body {
                background: #ffffff !important;
                color: #0f172a !important;
                margin: 0 !important;
                padding: 0 !important;
                overflow: visible !important;
                -webkit-print-color-adjust: exact !important;
                print-color-adjust: exact !important;
            }
            .app-sidebar,
            .app-header,
            .home-topbar,
            .ficha-header,
            .ficha-tabs-nav,
            .tab-content,
            .legal-modal-header,
            .legal-modal-footer,
            .legal-modal-close,
            .client-notice-badge,
            #crm-return-alert-host,
            .btn-client-summary,
            .btn-secondary-action,
            .legal-container > *:not(#modalResumenCliente) {
                display: none !important;
            }
            .legal-modal-overlay {
                position: static !important;
                background: transparent !important;
                backdrop-filter: none !important;
                padding: 0 !important;
                margin: 0 !important;
                display: block !important;
                inset: auto !important;
            }
            .legal-modal-card {
                position: static !important;
                box-shadow: none !important;
                border: none !important;
                max-width: 100% !important;
                max-height: none !important;
                overflow: visible !important;
                padding: 0 !important;
                margin: 0 !important;
            }
            .legal-modal-body {
                padding: 0 !important;
            }
            .client-report-sheet {
                border: 1px solid #cbd5e1 !important;
                box-shadow: none !important;
                padding: 24px !important;
                margin: 0 auto !important;
                width: 100% !important;
                max-width: 760px !important;
                page-break-inside: avoid !important;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">

    <!-- TOPBAR / CABECERA DEL ASUNTO DINÁMICO -->
    <div class="ficha-header">
        <div class="ficha-title-wrap">
            <div class="ficha-title-row">
                <a href="Asuntos.aspx" class="btn-back-link" title="Volver al listado de asuntos">←</a>
                <h1 class="ficha-title" id="lblTituloAsunto">A-008 - Escrito de contestación de demanda</h1>
                <span class="badge-estado badge-urgente" id="lblBadgeEstado">Urgente</span>
                <!-- Selector rápido para navegar entre asuntos -->
                <select id="selCambiarAsunto" class="select-filter" style="font-size:0.78rem; padding:4px 8px; margin-left:6px;" title="Ver otro asunto directamente">
                    <option value="A-008" selected>A-008 · Contestación demanda (Pérez &amp; Asociados - Ecuador)</option>
                    <option value="A-001">A-001 · Arrendamiento (Nipponflex - Perú)</option>
                    <option value="A-002">A-002 · Poderes (Nipponflex - Chile)</option>
                    <option value="A-003">A-003 · Tributario (Nipponflex - México)</option>
                    <option value="A-004">A-004 · Juicio de alimentos (Mendoza - Ecuador)</option>
                    <option value="A-005">A-005 · Devolución IVA (Cliente Local - Ecuador)</option>
                    <option value="A-006">A-006 · Constitución S.A.S. (Grupo Andino - Ecuador)</option>
                    <option value="A-007">A-007 · Contrato regional (Proveedor Global - Colombia)</option>
                </select>
            </div>
            <p class="ficha-subtitle" id="lblSubtituloAsunto">
                <span>🇪🇨 <strong>Local · Ecuador</strong></span>
                <span>•</span>
                <span>Entidad / Judicatura: <strong id="lblSubEntidad">Unidad Judicial Civil de Pichincha</strong></span>
                <span>•</span>
                <span>N° Trámite / Proceso: <strong id="lblSubProceso">CIV-17304-2026-0881</strong></span>
            </p>
        </div>
        <div class="ficha-actions">
            <button type="button" class="btn-client-summary" onclick="abrirModalResumenCliente()" title="Generar resumen de estado para el cliente excluyendo notas internas">
                📄 Generar resumen cliente
            </button>
            <button type="button" class="btn-secondary-action">✏️ Editar</button>
            <button type="button" class="btn-secondary-action" onclick="abrirModalVincular()">＋ Vincular</button>
        </div>
    </div>

    <!-- NAVEGACIÓN POR PESTAÑAS (PUNTO 2.2) -->
    <div class="ficha-tabs-nav" id="fichaTabs">
        <button type="button" class="ficha-tab-btn active" data-tab="tab-resumen">Resumen</button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-documentos">Documentos <span class="tab-badge" id="badgeDocs">2</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-tareas">Tareas <span class="tab-badge" id="badgeTareas">1</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-bitacora">Bitácora <span class="tab-badge" id="badgeBitacora">2</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-correos">Correos <span class="tab-badge" id="badgeCorreos">0</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-reuniones">Reuniones <span class="tab-badge" id="badgeReuniones">0</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-relacionados">Relacionados <span class="tab-badge" id="badgeRelacionados">1</span></button>
    </div>

    <!-- ================= PESTAÑA 1: RESUMEN ================= -->
    <div id="tab-resumen" class="tab-pane active">
        <div class="ficha-main-grid">

            <!-- COLUMNA IZQUIERDA: INFORMACIÓN GENERAL -->
            <div class="panel-card">
                <div class="panel-card-header">
                    <h2>Información general</h2>
                    <span class="badge-estado badge-urgente" id="cardBadgeEstado">Urgente</span>
                </div>
                <div class="panel-card-body">
                    <div class="info-grid">
                        <span class="info-label">Cliente</span>
                        <span class="info-val" id="valCliente">Pérez &amp; Asociados</span>

                        <span class="info-label">Contraparte</span>
                        <span class="info-val" id="valContraparte">Constructora del Pacífico Cía. Ltda.</span>

                        <span class="info-label">Entidad / Judicatura</span>
                        <span class="info-val" id="valEntidad">Unidad Judicial Civil de Pichincha</span>

                        <span class="info-label">N° de proceso / trámite</span>
                        <span class="info-val"><code id="valProceso">CIV-17304-2026-0881</code></span>

                        <span class="info-label">Ámbito y País</span>
                        <span class="info-val" id="valAmbitoPais">🇪🇨 Ecuador (Local)</span>

                        <span class="info-label">Tipo de asunto</span>
                        <span class="info-val" id="valTipo">Judicial</span>

                        <span class="info-label">Materia</span>
                        <span class="info-val" id="valMateria">Civil y Mercantil / Cobro de pagaré</span>

                        <span class="info-label">Responsable</span>
                        <span class="info-val info-val-user">
                            <span class="user-dot-avatar" id="valAvatar" style="background:#1e3a8a;">A1</span>
                            <span id="valResponsable">Abogada 1</span>
                        </span>

                        <span class="info-label">Estado</span>
                        <span class="info-val" id="valEstadoBox"><span class="badge-estado badge-urgente">Urgente</span></span>

                        <span class="info-label">Fecha inicio</span>
                        <span class="info-val" id="valFechaInicio">18/10/2026</span>

                        <span class="info-label">Fecha límite</span>
                        <span class="info-val" id="valFechaLimite" style="color:#dc2626; font-weight:700;">03/11/2026</span>

                        <span class="info-label">Descripción</span>
                        <span class="info-val" id="valDescripcion" style="font-weight:400; color:#334155; line-height:1.45;">
                            Formulación de excepciones de prescripción y nulidad formal en juicio ordinario de cobro. Término judicial improrrogable.
                        </span>
                    </div>
                </div>
            </div>

            <!-- COLUMNA DERECHA: CONTRAPARTES + ASUNTOS RELACIONADOS -->
            <div>
                <!-- CONTRAPARTES Y CONTACTOS -->
                <div class="panel-card">
                    <div class="panel-card-header">
                        <h2>Contrapartes y contactos</h2>
                        <button type="button" class="btn-card-action">＋ Agregar</button>
                    </div>
                    <div class="panel-card-body" id="containerContactos">
                        <!-- Llenado dinámico -->
                    </div>
                </div>

                <!-- ASUNTOS RELACIONADOS -->
                <div class="panel-card">
                    <div class="panel-card-header">
                        <h2>Asuntos relacionados</h2>
                        <button type="button" class="btn-card-action" onclick="abrirModalVincular()">＋ Vincular</button>
                    </div>
                    <div class="panel-card-body" style="padding: 6px 14px 14px;" id="containerRelacionados">
                        <!-- Llenado dinámico -->
                    </div>
                </div>
            </div>

        </div>
    </div>

    <!-- ================= PESTAÑA 2: DOCUMENTOS ================= -->
    <div id="tab-documentos" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Expediente documental y archivos del asunto</h2>
                <div style="display:flex; gap:8px;">
                    <a href="Contratos.aspx" class="btn-card-action">Ir al flujo de contratos</a>
                    <button type="button" class="btn-client-summary">＋ Subir documento</button>
                </div>
            </div>
            <div class="panel-card-body" style="padding:0;">
                <table class="docs-table">
                    <thead>
                        <tr>
                            <th>Nombre del archivo</th>
                            <th>Versión / Tipo</th>
                            <th>Subido por</th>
                            <th>Fecha</th>
                            <th>Tamaño</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="containerDocumentos">
                        <!-- Llenado dinámico -->
                    </tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 3: TAREAS ================= -->
    <div id="tab-tareas" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Tareas pendientes del asunto</h2>
                <button type="button" class="btn-card-action" onclick="window.location.href='Tareas.aspx'">＋ Gestionar en Tareas</button>
            </div>
            <div class="panel-card-body" style="padding:0;">
                <table class="tasks-table">
                    <thead>
                        <tr>
                            <th style="width:30px;"></th>
                            <th>Tarea</th>
                            <th>Responsable</th>
                            <th>Vencimiento</th>
                            <th>Estado</th>
                        </tr>
                    </thead>
                    <tbody id="containerTareas">
                        <!-- Llenado dinámico -->
                    </tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 4: BITÁCORA CRONOLÓGICA ================= -->
    <div id="tab-bitacora" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header" style="background: linear-gradient(180deg, #ffffff 0%, #f8fafc 100%);">
                <div>
                    <h2 style="display:flex; align-items:center; gap:8px;">
                        <span style="display:inline-flex; align-items:center; justify-content:center; width:28px; height:28px; border-radius:8px; background:#eff6ff; color:#2563eb;">📋</span>
                        Bitácora Cronológica del Asunto
                    </h2>
                    <p style="font-size:0.78rem; color:#64748b; margin:3px 0 0;">Trazabilidad legal integral: qué se hizo, quién intervino y acuerdos alcanzados</p>
                </div>
                <button type="button" class="btn-client-summary" onclick="abrirModalResumenCliente()" style="border-radius:10px; font-weight:700;">
                    📄 Ver Resumen para Cliente (Excluye Notas Privadas)
                </button>
            </div>
            <div class="panel-card-body">

                <!-- CAJA DE NUEVO APUNTE EN BITÁCORA -->
                <div class="new-entry-box">
                    <div class="new-entry-box-header">
                        <span class="plus-icon">＋</span>
                        <span>Registrar Actuación, Llamada o Reunión</span>
                    </div>
                    <textarea id="txtNuevaBitacora" rows="3" placeholder="Describe la actuación procesal, acuerdo con contraparte, llamada con corresponsal o nota confidencial..."></textarea>
                    
                    <div class="new-entry-actions">
                        <label class="privacy-toggle-label">
                            <input type="checkbox" id="chkNotaInterna" style="accent-color:#ef4444; width:16px; height:16px; cursor:pointer;" />
                            <span>🔒 Marcar como Nota Interna (oculta en el informe del cliente)</span>
                        </label>
                        <div style="display:flex; gap:10px; align-items:center;">
                            <select id="selTipoActuacion" class="select-filter" style="font-size:0.82rem; border-radius:8px; padding:7px 12px; border:1.5px solid #cbd5e1; outline:none; background:#ffffff; font-weight:600;">
                                <option value="llamada">📞 Llamada telefónica</option>
                                <option value="reunion">🤝 Reunión / Audiencia</option>
                                <option value="gestion">📄 Gestión / Escrito</option>
                                <option value="correo">✉️ Correo enviado</option>
                            </select>
                            <button type="button" class="btn-bitacora-save" onclick="agregarEntradaBitacora()">
                                💾 Guardar en Bitácora
                            </button>
                        </div>
                    </div>
                </div>

                <!-- TIMELINE CRONOLÓGICO DINÁMICO -->
                <div class="bitacora-timeline" id="timelineList">
                    <!-- Llenado dinámico -->
                </div>

            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 5: CORREOS ================= -->
    <div id="tab-correos" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Historial de correos vinculados</h2>
                <button type="button" class="btn-card-action">✉️ Redactar correo</button>
            </div>
            <div class="panel-card-body" style="padding:0;">
                <table class="docs-table">
                    <thead>
                        <tr>
                            <th>De / Para</th>
                            <th>Asunto</th>
                            <th>Fecha</th>
                            <th>Adjuntos</th>
                        </tr>
                    </thead>
                    <tbody id="containerCorreos">
                        <!-- Llenado dinámico -->
                    </tbody>
                </table>
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 6: REUNIONES ================= -->
    <div id="tab-reuniones" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Reuniones y audiencias agendadas</h2>
                <button type="button" class="btn-card-action">＋ Agendar reunión</button>
            </div>
            <div class="panel-card-body" id="containerReuniones">
                <!-- Llenado dinámico -->
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 7: RELACIONADOS ================= -->
    <div id="tab-relacionados" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Vincular y gestionar asuntos relacionados</h2>
                <button type="button" class="btn-client-summary" onclick="abrirModalVincular()">＋ Vincular nuevo asunto</button>
            </div>
            <div class="panel-card-body" id="containerRelacionadosTab">
                <!-- Llenado dinámico -->
            </div>
        </div>
    </div>

</div>

<!-- ================= MODAL: RESUMEN DE ESTADO PARA EL CLIENTE (Sin notas internas) ================= -->
<div id="modalResumenCliente" class="legal-modal-overlay">
    <div class="legal-modal-card">
        <div class="legal-modal-header">
            <h3>Informe de Estado para el Cliente</h3>
            <button type="button" class="legal-modal-close" onclick="cerrarModalResumenCliente()">&times;</button>
        </div>
        <div class="legal-modal-body" id="areaImpresionCliente">

            <div class="client-notice-badge">
                <span>🛡️</span>
                <span>Filtro de confidencialidad activo: Las notas internas y análisis reservados del equipo han sido excluidos automáticamente de este reporte.</span>
            </div>

            <div class="client-report-sheet">
                <div class="client-report-head">
                    <div>
                        <div style="font-weight:800; color:#2563eb; font-size:0.78rem; text-transform:uppercase;">Números One · Área Legal</div>
                        <h2 class="client-report-title" id="rptTituloAsunto">Estado del Asunto</h2>
                        <p class="client-report-sub" id="rptSubtitulo">Operación Legal</p>
                    </div>
                    <div style="text-align:right;">
                        <div style="font-size:0.75rem; color:#64748b;">Fecha de emisión</div>
                        <div style="font-weight:700; color:#0f172a;" id="rptFechaEmision">09 Noviembre 2026</div>
                    </div>
                </div>

                <div class="client-report-section-title">Datos del caso</div>
                <div class="info-grid" style="margin-bottom:16px;">
                    <span class="info-label">Cliente</span>
                    <span class="info-val" id="rptCliente">-</span>

                    <span class="info-label">Contraparte</span>
                    <span class="info-val" id="rptContraparte">-</span>

                    <span class="info-label">País / Ámbito</span>
                    <span class="info-val" id="rptPais">-</span>

                    <span class="info-label">Abogada a cargo</span>
                    <span class="info-val" id="rptResponsable">-</span>

                    <span class="info-label">Estado actual</span>
                    <span class="info-val"><strong style="color:#1d4ed8;" id="rptEstado">-</strong></span>

                    <span class="info-label">Próximo hito</span>
                    <span class="info-val" id="rptProximoHito">-</span>
                </div>

                <div class="client-report-section-title">Resumen de actuaciones recientes (Públicas)</div>
                <div style="display:flex; flex-direction:column; gap:10px; margin-top:8px;" id="rptBitacoraPublica">
                    <!-- Llenado dinámico -->
                </div>

                <div style="margin-top:20px; padding-top:14px; border-top:1px solid #e2e8f0; font-size:0.76rem; color:#64748b; text-align:center;">
                    Documento generado por Números One Legal para uso informativo exclusivo del cliente.
                </div>
            </div>

        </div>
        <div class="legal-modal-footer">
            <button type="button" class="btn-secondary-action" onclick="copiarResumenCliente()">📋 Copiar para correo</button>
            <button type="button" class="btn-client-summary" onclick="imprimirResumenClientePDF()">&#128438;&#65039; Imprimir / Guardar PDF</button>
            <button type="button" class="btn-secondary-action" onclick="cerrarModalResumenCliente()">Cerrar</button>
        </div>
    </div>
</div>

<!-- ================= MODAL: VINCULAR ASUNTO ================= -->
<div id="modalVincular" class="legal-modal-overlay">
    <div class="legal-modal-card" style="max-width:520px;">
        <div class="legal-modal-header">
            <h3>Vincular Asunto Relacionado</h3>
            <button type="button" class="legal-modal-close" onclick="cerrarModalVincular()">&times;</button>
        </div>
        <div class="legal-modal-body">
            <div style="margin-bottom:14px;">
                <label style="display:block; font-size:0.82rem; font-weight:700; color:#334155; margin-bottom:6px;">
                    Tipo de vinculación (Punto 2.2):
                </label>
                <select id="selTipoVinculo" class="select-filter" style="width:100% !important;">
                    <option value="incidente">Incidente / Recurso (Juicio e incidentes)</option>
                    <option value="compania">Trámite de la misma compañía cliente</option>
                    <option value="multipais">Mismo contrato revisado en varios países</option>
                    <option value="accesorio">Trámite complementario / Adenda</option>
                </select>
            </div>

            <div style="margin-bottom:14px;">
                <label style="display:block; font-size:0.82rem; font-weight:700; color:#334155; margin-bottom:6px;">
                    Buscar asunto existente:
                </label>
                <select id="selAsuntoDestino" class="select-filter" style="width:100% !important;">
                    <option value="A-001">A-001 · Arrendamiento (Perú)</option>
                    <option value="A-002">A-002 · Poderes (Chile)</option>
                    <option value="A-003">A-003 · Tributario (México)</option>
                    <option value="A-004">A-004 · Juicio de alimentos (Ecuador)</option>
                    <option value="A-005">A-005 · Devolución IVA (Ecuador)</option>
                    <option value="A-006">A-006 · Constitución S.A.S. (Ecuador)</option>
                    <option value="A-007">A-007 · Contrato regional (Colombia)</option>
                    <option value="A-008">A-008 · Contestación demanda (Ecuador)</option>
                </select>
            </div>

            <div>
                <label style="display:block; font-size:0.82rem; font-weight:700; color:#334155; margin-bottom:6px;">
                    Nota o motivo del vínculo:
                </label>
                <input type="text" id="txtNotaVinculo" class="select-filter" style="width:100% !important;" placeholder="Ej: Homologación local de cláusulas o trámite dependiente" />
            </div>
        </div>
        <div class="legal-modal-footer">
            <button type="button" class="btn-secondary-action" onclick="cerrarModalVincular()">Cancelar</button>
            <button type="button" class="btn-client-summary" onclick="confirmarVinculacion()">＋ Enlazar asunto</button>
        </div>
    </div>
</div>

<script>
    // ===== BASE DE DATOS DE ASUNTOS (DATOS ESPECÍFICOS PARA CADA ASUNTO) =====
    var ASUNTOS_DB = {
        "A-001": {
            id: "A-001",
            titulo: "Contrato de arrendamiento",
            estado: "En revisión",
            estadoClass: "badge-revision",
            ambito: "Internacional",
            pais: "Perú",
            bandera: "🇵🇪",
            cliente: "Nipponflex",
            contraparte: "Inmobiliaria Andina S.A.",
            entidad: "Notaría 14 de Lima",
            proceso: "EXP-NOT-2026-8812",
            tipo: "Contrato",
            materia: "Arrendamiento comercial de oficinas",
            responsable: "Abogada 1",
            avatar: "A1",
            avatarColor: "#1e3a8a",
            inicio: "01/10/2026",
            limite: "05/11/2026",
            descripcion: "Contrato de arrendamiento de oficina para operaciones en Lima. Revisión de cláusulas de penalidad, canon en USD, garantías y jurisdicción notarial/arbitral.",
            contactos: [
                { icon: "🏢", nombre: "Inmobiliaria Andina S.A.", rol: "Contraparte comercial", email: "abogado@andina.pe · +51 1 455-8900" },
                { icon: "⚖️", nombre: "Estudio Torres", rol: "Abogado local - Perú (Dr. Carlos Torres)", email: "torres@estudio.pe · +51 987 654 321" }
            ],
            relacionados: [
                { id: "A-001-1", titulo: "Adenda de plazo", tipo: "Incidente / Adenda", estado: "En proceso", estadoClass: "badge-proceso", dot: "#f59e0b" },
                { id: "A-001-2", titulo: "Garantías y depósitos", tipo: "Trámite", estado: "Pendiente", estadoClass: "badge-pendiente", dot: "#16a34a" },
                { id: "A-001-EC", titulo: "Matriz comparativa Ecuador", tipo: "Mismo contrato multipaís", estado: "En revisión", estadoClass: "badge-revision", dot: "#2563eb" }
            ],
            documentos: [
                { nombre: "Contrato_Oficina_Lima_v4.docx", tipo: "Versión 4 · Última", autor: "Abogada 1", fecha: "20/10/2026", peso: "245 KB" },
                { nombre: "Observaciones_Estudio_Torres.pdf", tipo: "Comentarios legales Perú", autor: "Estudio Torres", fecha: "15/10/2026", peso: "1.2 MB" },
                { nombre: "Poder_Representante_Legal.pdf", tipo: "Poder notarial registrado", autor: "Nipponflex", fecha: "05/10/2026", peso: "890 KB" },
                { nombre: "Contrato_Oficina_Lima_v1.docx", tipo: "Versión 1 inicial", autor: "Abogada 1", fecha: "01/10/2026", peso: "230 KB" }
            ],
            tareas: [
                { desc: "Recibir borrador inicial de la contraparte", resp: "Abogada 1", vence: "15/10/2026", estado: "Completada", check: true },
                { desc: "Enviar contrapropuesta con adenda de plazo a contraparte", resp: "Abogada 1", vence: "Hoy (18:00)", estado: "Urgente", check: false },
                { desc: "Firma electrónica final con representante legal", resp: "Abogada 2", vence: "05/11/2026", estado: "Programado", check: false }
            ],
            bitacora: [
                { node: "📞", autor: "Abogada 1", contra: "Dr. Carlos Torres (Estudio Torres)", badge: "tb-call", badgeText: "📞 Llamada", visible: true, fecha: "04 Nov 2026, 16:30", desc: "Llamada con abogado contraparte para negociar cláusula 8 de terminación anticipada fijando 30 días de notificación." },
                { node: "🔒", autor: "Abogada 1", contra: "", badge: "tb-internal", badgeText: "🔒 Nota interna", visible: false, fecha: "02 Nov 2026, 11:15", desc: "Análisis de riesgo cambiario y penalidades. Insistir en canon congelado antes de firmar." },
                { node: "🤝", autor: "Abogada 1 & 2", contra: "Nipponflex", badge: "tb-meeting", badgeText: "🤝 Reunión", visible: true, fecha: "28 Oct 2026, 10:00", desc: "Sesión de revisión con gerencia de Nipponflex validando adenda de plazo y presupuesto notarial." },
                { node: "📄", autor: "Abogada 1", contra: "", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "20 Oct 2026, 09:30", desc: "Remisión formal del borrador v4 a Inmobiliaria Andina S.A. con copia al cliente." }
            ],
            correos: [
                { de: "Abogada 1 <legal@firma.com>", para: "abogado@andina.pe", asunto: "Remisión de borrador v4 arrendamiento Lima", fecha: "20/10/2026 09:32", adj: "📎 Contrato_v4.docx" },
                { de: "Dr. Carlos Torres <torres@estudio.pe>", para: "legal@firma.com", asunto: "Observaciones a cláusula penal y poderes notariales", fecha: "15/10/2026 17:40", adj: "📎 Observaciones.pdf" }
            ],
            reuniones: [
                { tit: "Reunión de cierre y revisión de firma notarial", partes: "Abogada 1, Dr. Carlos Torres, Nipponflex", fecha: "📅 05 Nov 2026 · 11:00 AM · Plataforma Zoom / Notaría 14 Lima", estado: "Próxima", estadoClass: "badge-revision" }
            ]
        },

        "A-002": {
            id: "A-002",
            titulo: "Renovación de poderes notariales",
            estado: "En proceso",
            estadoClass: "badge-proceso",
            ambito: "Internacional",
            pais: "Chile",
            bandera: "🇨🇱",
            cliente: "Nipponflex",
            contraparte: "Conservador de Bienes Raíces de Santiago",
            entidad: "34° Notaría de Santiago (Patricio Raby)",
            proceso: "POD-SNT-2026-4412",
            tipo: "Notarial",
            materia: "Poderes y personerías societarias",
            responsable: "Abogada 2",
            avatar: "A2",
            avatarColor: "#d97706",
            inicio: "15/10/2026",
            limite: "10/11/2026",
            descripcion: "Renovación de poderes generales y facultades bancarias para el representante legal de Nipponflex en Chile. Minuta y protocolo notarial.",
            contactos: [
                { icon: "🏛️", nombre: "34° Notaría de Santiago", rol: "Notaría actuante (Patricio Raby)", email: "contacto@notariaraby.cl · +56 2 2334-5500" },
                { icon: "⚖️", nombre: "Estudio Morales & Besa", rol: "Corresponsal legal en Chile", email: "abogados@moralesbesa.cl · +56 9 8812-3344" }
            ],
            relacionados: [
                { id: "A-002-1", titulo: "Apostilla de La Haya en Ministerio RREE", tipo: "Trámite legalización", estado: "En proceso", estadoClass: "badge-proceso", dot: "#f59e0b" },
                { id: "A-003", titulo: "Obligaciones fiscales Nipponflex México", tipo: "Misma compañía cliente", estado: "Pendiente", estadoClass: "badge-pendiente", dot: "#16a34a" }
            ],
            documentos: [
                { nombre: "Minuta_Poder_General_Nipponflex_Chile.docx", tipo: "Borrador de minuta", autor: "Abogada 2", fecha: "25/10/2026", peso: "140 KB" },
                { nombre: "Certificado_Vigencia_Sociedad.pdf", tipo: "Certificado oficial", autor: "Nipponflex", fecha: "18/10/2026", peso: "650 KB" }
            ],
            tareas: [
                { desc: "Redactar minuta de poder general con facultades bancarias", resp: "Abogada 2", vence: "22/10/2026", estado: "Completada", check: true },
                { desc: "Ingreso a notaría y seguimiento de firma de apoderado", resp: "Abogada 2", vence: "10/11/2026", estado: "En proceso", check: false }
            ],
            bitacora: [
                { node: "📄", autor: "Abogada 2", contra: "Notaría Raby", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "03 Nov 2026, 11:00", desc: "Ingreso de la minuta aprobada a la 34° Notaría de Santiago para protocolización." },
                { node: "🔒", autor: "Abogada 2", contra: "", badge: "tb-internal", badgeText: "🔒 Nota interna", visible: false, fecha: "29 Oct 2026, 15:30", desc: "El apoderado solicita limitar facultades de endeudamiento a 50k USD. Se incorporó restricción en cláusula 4." },
                { node: "📞", autor: "Abogada 2", contra: "Estudio Morales", badge: "tb-call", badgeText: "📞 Llamada", visible: true, fecha: "22 Oct 2026, 16:00", desc: "Coordinación de requisitos de apostilla con corresponsal en Santiago." }
            ],
            correos: [
                { de: "Abogada 2 <legal@firma.com>", para: "contacto@notariaraby.cl", asunto: "Protocolo poder especial Nipponflex", fecha: "03/11/2026 11:05", adj: "📎 Minuta_Final.docx" }
            ],
            reuniones: [
                { tit: "Firma notarial con apoderado en Santiago", partes: "Apoderado Nipponflex, Notaría Raby", fecha: "📅 10 Nov 2026 · 10:00 AM · Santiago de Chile", estado: "Programada", estadoClass: "badge-proceso" }
            ]
        },

        "A-003": {
            id: "A-003",
            titulo: "Obligación tributaria anual",
            estado: "Pendiente",
            estadoClass: "badge-pendiente",
            ambito: "Internacional",
            pais: "México",
            bandera: "🇲🇽",
            cliente: "Nipponflex",
            contraparte: "Servicio de Administración Tributaria (SAT)",
            entidad: "SAT - Administración Desconcentrada CDMX",
            proceso: "SAT-MX-2026-9921",
            tipo: "Tributario",
            materia: "Declaración anual corporativa y retenciones",
            responsable: "Abogada 1",
            avatar: "A1",
            avatarColor: "#1e3a8a",
            inicio: "01/09/2026",
            limite: "01/10/2026",
            descripcion: "Regularización y presentación de declaración tributaria anual de la subsidiaria en México con cálculo de retenciones a no residentes.",
            contactos: [
                { icon: "🏛️", nombre: "SAT Módulo Central CDMX", rol: "Autoridad tributaria", email: "atencion@sat.gob.mx · +52 55 6272-2728" },
                { icon: "📊", nombre: "Contadores Pérez-Gómez México", rol: "Auditor tributario local", email: "fiscal@perezgomez.mx · +52 55 4123-9900" }
            ],
            relacionados: [
                { id: "A-003-1", titulo: "Recurso de revocación por recargos", tipo: "Incidente tributario", estado: "Pendiente", estadoClass: "badge-pendiente", dot: "#dc2626" }
            ],
            documentos: [
                { nombre: "Liquidacion_Tributaria_SAT_2026.pdf", tipo: "Informe fiscal", autor: "Contadores Pérez-Gómez", fecha: "28/09/2026", peso: "1.4 MB" }
            ],
            tareas: [
                { desc: "Revisión de anexos de retenciones en la fuente", resp: "Abogada 1", vence: "01/10/2026", estado: "Vencida", check: false },
                { desc: "Generación de línea de captura bancaria para pago", resp: "Colaborador", vence: "11/11/2026", estado: "Pendiente", check: false }
            ],
            bitacora: [
                { node: "📄", autor: "Abogada 1", contra: "SAT", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "01 Nov 2026, 10:00", desc: "Validación de diferencias en retenciones con el equipo de auditoría de México." },
                { node: "🔒", autor: "Abogada 1", contra: "", badge: "tb-internal", badgeText: "🔒 Nota interna", visible: false, fecha: "25 Oct 2026, 17:00", desc: "El SAT impuso recargos por extemporaneidad; se preparará recurso administrativo si se confirma error en su sistema." }
            ],
            correos: [
                { de: "fiscal@perezgomez.mx", para: "legal@firma.com", asunto: "Conciliación retenciones SAT", fecha: "30/10/2026 14:15", adj: "📎 Conciliacion.xlsx" }
            ],
            reuniones: []
        },

        "A-004": {
            id: "A-004",
            titulo: "Juicio de alimentos y fijación de pensión",
            estado: "Audiencia",
            estadoClass: "badge-audiencia",
            ambito: "Local",
            pais: "Ecuador",
            bandera: "🇪🇨",
            cliente: "Mendoza",
            contraparte: "Sra. Carmen Villavicencio",
            entidad: "Unidad Judicial de Familia, Mujer, Niñez y Adolescencia - Quito",
            proceso: "JUIC-FAM-17203-2026-00412",
            tipo: "Judicial",
            materia: "Derecho de Familia / Fijación de pensión alimenticia",
            responsable: "Abogada 2",
            avatar: "A2",
            avatarColor: "#d97706",
            inicio: "20/09/2026",
            limite: "06/11/2026",
            descripcion: "Patrocinio y defensa en juicio de fijación de pensión alimenticia. Presentación de tabla de gastos, ingresos reales y preparación de audiencia única.",
            contactos: [
                { icon: "⚖️", nombre: "Dra. Elena Salazar", rol: "Abogada patrocinante contraparte", email: "elena@salazarlegal.ec · +593 99 876 5432" },
                { icon: "🏛️", nombre: "Secretaría Sala Familia 3", rol: "Judicatura Quito", email: "unidadfamilia.quito@funcionjudicial.gob.ec" }
            ],
            relacionados: [
                { id: "A-004-1", titulo: "Incidente de rebaja de pensión provisional", tipo: "Incidente judicial", estado: "En proceso", estadoClass: "badge-proceso", dot: "#f59e0b" },
                { id: "A-004-2", titulo: "Régimen de visitas y tenencia", tipo: "Asunto conexo", estado: "Pendiente", estadoClass: "badge-pendiente", dot: "#16a34a" }
            ],
            documentos: [
                { nombre: "Contestacion_Demanda_Alimentos_Mendoza.pdf", tipo: "Escrito judicial", autor: "Abogada 2", fecha: "25/10/2026", peso: "850 KB" },
                { nombre: "Tabla_Gastos_Ingresos_Certificados.pdf", tipo: "Prueba documental", autor: "Mendoza", fecha: "15/10/2026", peso: "1.1 MB" },
                { nombre: "Convocatoria_Audiencia_Unica.pdf", tipo: "Providencia judicial", autor: "Judicatura", fecha: "28/10/2026", peso: "320 KB" }
            ],
            tareas: [
                { desc: "Preparación de alegato inicial de audiencia", resp: "Abogada 2", vence: "04/11/2026", estado: "Completada", check: true },
                { desc: "Asistencia a audiencia única en complejo judicial", resp: "Abogada 2", vence: "06/11/2026", estado: "Audiencia", check: false }
            ],
            bitacora: [
                { node: "🤝", autor: "Abogada 2", contra: "Mendoza (Cliente)", badge: "tb-meeting", badgeText: "🤝 Reunión", visible: true, fecha: "03 Nov 2026, 15:00", desc: "Simulación de audiencia y repaso de preguntas con el señor Mendoza." },
                { node: "🔒", autor: "Abogada 2", contra: "", badge: "tb-internal", badgeText: "🔒 Nota interna", visible: false, fecha: "28 Oct 2026, 12:00", desc: "La contraparte no justificó pensiones escolares en colegio privado. Atacar ese rubro en la fase de prueba." },
                { node: "📄", autor: "Abogada 2", contra: "Judicatura", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "25 Oct 2026, 16:30", desc: "Presentación formal del escrito de excepciones previas en ventanilla electrónica SATJE." }
            ],
            correos: [
                { de: "Abogada 2 <legal@firma.com>", para: "mendoza@cliente.com", asunto: "Guía preparatoria para audiencia del 06 nov", fecha: "03/11/2026 17:00", adj: "📎 Guia_Audiencia.pdf" }
            ],
            reuniones: [
                { tit: "Audiencia Única de Alimentos", partes: "Jueza de Familia, Abogada 2, Dra. Salazar, Partes", fecha: "📅 06 Nov 2026 · 09:30 AM · Complejo Judicial Norte - Sala 12", estado: "Audiencia", estadoClass: "badge-audiencia" }
            ]
        },

        "A-005": {
            id: "A-005",
            titulo: "Devolución de IVA a exportadores",
            estado: "En trámite",
            estadoClass: "badge-tramite",
            ambito: "Local",
            pais: "Ecuador",
            bandera: "🇪🇨",
            cliente: "Cliente Local",
            contraparte: "Servicio de Rentas Internas (SRI)",
            entidad: "Dirección Zonal 9 del SRI - Pichincha",
            proceso: "SRI-DEV-IVA-2026-118",
            tipo: "SRI",
            materia: "Tributario / Recuperación de saldo a favor",
            responsable: "Colaborador",
            avatar: "CO",
            avatarColor: "#0f766e",
            inicio: "05/10/2026",
            limite: "12/11/2026",
            descripcion: "Trámite de devolución de crédito tributario de IVA generado en adquisiciones para producción exportable.",
            contactos: [
                { icon: "🏛️", nombre: "Ventanilla SRI Zonal 9", rol: "Autoridad fiscal", email: "devoluciones.pichincha@sri.gob.ec" },
                { icon: "📊", nombre: "Ing. Mario Dávila", rol: "Auditor tributario del cliente", email: "auditoria@davila.ec · +593 98 112 3344" }
            ],
            relacionados: [
                { id: "A-005-1", titulo: "Cruce de retenciones en la fuente", tipo: "Trámite complementario", estado: "En trámite", estadoClass: "badge-tramite", dot: "#0369a1" }
            ],
            documentos: [
                { nombre: "Solicitud_Devolucion_IVA_Q1_Q2.pdf", tipo: "Formulario oficial SRI", autor: "Colaborador", fecha: "10/10/2026", peso: "780 KB" },
                { nombre: "Anexo_Facturas_Bancarizadas.xlsx", tipo: "Matriz de cruce", autor: "Ing. Dávila", fecha: "08/10/2026", peso: "3.2 MB" }
            ],
            tareas: [
                { desc: "Carga de matriz electrónica en aplicativo DIM", resp: "Colaborador", vence: "10/10/2026", estado: "Completada", check: true },
                { desc: "Monitoreo de notificación de resolución en buzón SRI", resp: "Colaborador", vence: "12/11/2026", estado: "En trámite", check: false }
            ],
            bitacora: [
                { node: "📄", autor: "Colaborador", contra: "SRI", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "10 Oct 2026, 14:00", desc: "Ingreso exitoso del trámite con número de trámite 1792348128001." }
            ],
            correos: [],
            reuniones: []
        },

        "A-006": {
            id: "A-006",
            titulo: "Constitución de sociedad y estatutos",
            estado: "En proceso",
            estadoClass: "badge-proceso",
            ambito: "Local",
            pais: "Ecuador",
            bandera: "🇪🇨",
            cliente: "Grupo Andino",
            contraparte: "Superintendencia de Compañías (SCVS)",
            entidad: "Notaría 28 de Guayaquil / Registro Mercantil",
            proceso: "SCVS-CONST-2026-302",
            tipo: "Societario",
            materia: "Estatutos y régimen especial de gobernanza S.A.S.",
            responsable: "Abogada 1",
            avatar: "A1",
            avatarColor: "#1e3a8a",
            inicio: "12/10/2026",
            limite: "08/11/2026",
            descripcion: "Estructuración de contrato de sociedad por acciones simplificada (S.A.S.) con cláusulas de tag-along, drag-along y restricciones a cesión de acciones.",
            contactos: [
                { icon: "🏢", nombre: "Grupo Andino S.A.", rol: "Cliente / Accionistas fundadores", email: "rnoboa@andino.com · +593 4 288-9900" },
                { icon: "📜", nombre: "Notaría 28 de Guayaquil", rol: "Despacho notarial", email: "notaria28gye@notarios.ec" }
            ],
            relacionados: [
                { id: "A-006-1", titulo: "Acuerdo de socios preliminar", tipo: "Pacto de sindicación", estado: "En proceso", estadoClass: "badge-proceso", dot: "#f59e0b" },
                { id: "A-006-2", titulo: "Apertura de RUC y cuentas bancarias", tipo: "Trámite posterior", estado: "Pendiente", estadoClass: "badge-pendiente", dot: "#16a34a" }
            ],
            documentos: [
                { nombre: "Estatutos_Grupo_Andino_SAS_Borrador_v2.docx", tipo: "Estatuto social", autor: "Abogada 1", fecha: "28/10/2026", peso: "210 KB" }
            ],
            tareas: [
                { desc: "Aprobación de denominación y reserva de nombre en SCVS", resp: "Colaborador", vence: "15/10/2026", estado: "Completada", check: true },
                { desc: "Envío de versión final de estatutos a socios para firma electrónica", resp: "Abogada 1", vence: "08/11/2026", estado: "En proceso", check: false }
            ],
            bitacora: [
                { node: "🤝", autor: "Abogada 1", contra: "Directorio Grupo Andino", badge: "tb-meeting", badgeText: "🤝 Reunión", visible: true, fecha: "02 Nov 2026, 16:00", desc: "Reunión de ajuste sobre la cláusula de quórum calificado para aumentos de capital." }
            ],
            correos: [],
            reuniones: []
        },

        "A-007": {
            id: "A-007",
            titulo: "Revisión de contrato regional",
            estado: "En revisión",
            estadoClass: "badge-revision",
            ambito: "Internacional",
            pais: "Colombia / Perú",
            bandera: "🇨🇴",
            cliente: "Proveedor Global",
            contraparte: "Distribuidora Continental S.A.S.",
            entidad: "Cámara de Comercio de Bogotá",
            proceso: "CTR-REG-2026-554",
            tipo: "Contrato",
            materia: "Distribución comercial con exclusividad",
            responsable: "Abogada 2",
            avatar: "A2",
            avatarColor: "#d97706",
            inicio: "25/10/2026",
            limite: "15/11/2026",
            descripcion: "Contrato marco regional de distribución mayorista en Colombia y Perú. Arbitraje internacional y protección de marca.",
            contactos: [
                { icon: "🏢", nombre: "Distribuidora Continental", rol: "Contraparte distribuidor", email: "gerencia@continental.com.co" },
                { icon: "⚖️", nombre: "Dr. Felipe Restrepo", rol: "Abogado corresponsal Bogotá", email: "felipe@restrepo.co" }
            ],
            relacionados: [
                { id: "A-007-COL", titulo: "Anexo regulatorio Colombia", tipo: "Mismo contrato multipaís", estado: "En revisión", estadoClass: "badge-revision", dot: "#2563eb" }
            ],
            documentos: [
                { nombre: "Contrato_Distribucion_Regional_v1.docx", tipo: "Borrador marco", autor: "Abogada 2", fecha: "26/10/2026", peso: "310 KB" }
            ],
            tareas: [
                { desc: "Revisión de leyes antimonopolio y exclusividad en Colombia", resp: "Abogada 2", vence: "15/11/2026", estado: "En revisión", check: false }
            ],
            bitacora: [
                { node: "📄", autor: "Abogada 2", contra: "Proveedor Global", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "27 Oct 2026, 11:30", desc: "Recepción de términos de referencia y matriz de distribución." }
            ],
            correos: [],
            reuniones: []
        },

        "A-008": {
            id: "A-008",
            titulo: "Escrito de contestación de demanda",
            estado: "Urgente",
            estadoClass: "badge-urgente",
            ambito: "Local",
            pais: "Ecuador",
            bandera: "🇪🇨",
            cliente: "Pérez & Asociados",
            contraparte: "Constructora del Pacífico Cía. Ltda.",
            entidad: "Unidad Judicial Civil de Pichincha",
            proceso: "CIV-17304-2026-0881",
            tipo: "Judicial",
            materia: "Civil y Mercantil / Cobro de pagaré",
            responsable: "Abogada 1",
            avatar: "A1",
            avatarColor: "#1e3a8a",
            inicio: "18/10/2026",
            limite: "03/11/2026",
            descripcion: "Formulación de excepciones de prescripción y nulidad formal en juicio ordinario de cobro. Término judicial improrrogable.",
            contactos: [
                { icon: "⚖️", nombre: "Dr. Santiago Ramos", rol: "Abogado demandante", email: "sramos@ramosabogados.ec · +593 2 245-8811" },
                { icon: "🏛️", nombre: "Secretaría Sala Civil 2", rol: "Judicatura Civil Quito", email: "sala2civil.pichincha@funcionjudicial.gob.ec" }
            ],
            relacionados: [
                { id: "A-008-1", titulo: "Reconvención por daños y perjuicios", tipo: "Incidente conexo", estado: "En proceso", estadoClass: "badge-proceso", dot: "#f59e0b" }
            ],
            documentos: [
                { nombre: "Escrito_Contestacion_Demanda_Perez.pdf", tipo: "Escrito procesal", autor: "Abogada 1", fecha: "01/11/2026", peso: "620 KB" },
                { nombre: "Copia_Pagare_Impugnado.pdf", tipo: "Prueba instrumental", autor: "Pérez & Asoc", fecha: "20/10/2026", peso: "410 KB" }
            ],
            tareas: [
                { desc: "Ingreso de escrito con firma electrónica en SATJE", resp: "Abogada 1", vence: "03/11/2026", estado: "Urgente", check: false }
            ],
            bitacora: [
                { node: "📄", autor: "Abogada 1", contra: "Judicatura", badge: "tb-public", badgeText: "Visible cliente", visible: true, fecha: "02 Nov 2026, 17:15", desc: "Finalización de redacción del escrito de excepciones previas por falta de legitimación." },
                { node: "🔒", autor: "Abogada 1", contra: "", badge: "tb-internal", badgeText: "🔒 Nota interna", visible: false, fecha: "29 Oct 2026, 14:00", desc: "El título ejecutivo carece de protesto oportuno; la excepción de prescripción tiene 90% de viabilidad." }
            ],
            correos: [],
            reuniones: []
        }
    };

    // Función principal para cargar datos del asunto
    function cargarAsunto(id) {
        var asunto = ASUNTOS_DB[id] || ASUNTOS_DB["A-001"];

        // Topbar
        document.getElementById('lblTituloAsunto').textContent = (asunto.codigo || asunto.id) + " - " + asunto.titulo;
        var badge = document.getElementById('lblBadgeEstado');
        badge.className = "badge-estado " + asunto.estadoClass;
        badge.textContent = asunto.estado;

        var cardBadge = document.getElementById('cardBadgeEstado');
        if (cardBadge) {
            cardBadge.className = "badge-estado " + asunto.estadoClass;
            cardBadge.textContent = asunto.estado;
        }

        // Subtítulo
        document.getElementById('lblSubtituloAsunto').innerHTML =
            '<span>' + (window.getLegalFlagHtml ? window.getLegalFlagHtml(asunto.pais) : '') + ' <strong>' + asunto.ambito + ' · ' + asunto.pais + '</strong></span>' +
            '<span>•</span>' +
            '<span>Entidad / Judicatura: <strong>' + asunto.entidad + '</strong></span>' +
            '<span>•</span>' +
            '<span>N° Trámite / Proceso: <strong>' + asunto.proceso + '</strong></span>';

        // Selector rápido
        var sel = document.getElementById('selCambiarAsunto');
        if (sel) sel.value = asunto.id;

        // Info General
        document.getElementById('valCliente').textContent = asunto.cliente;
        document.getElementById('valContraparte').textContent = asunto.contraparte;
        document.getElementById('valEntidad').textContent = asunto.entidad;
        document.getElementById('valProceso').textContent = asunto.proceso;
        document.getElementById('valAmbitoPais').innerHTML = (window.getLegalFlagHtml ? window.getLegalFlagHtml(asunto.pais) : '') + ' ' + asunto.pais + ' (' + asunto.ambito + ')';
        document.getElementById('valTipo').textContent = asunto.tipo;
        document.getElementById('valMateria').textContent = asunto.materia;
        document.getElementById('valResponsable').textContent = asunto.responsable;
        var avatar = document.getElementById('valAvatar');
        avatar.textContent = asunto.avatar;
        avatar.style.background = asunto.avatarColor;
        document.getElementById('valEstadoBox').innerHTML = '<span class="badge-estado ' + asunto.estadoClass + '">' + asunto.estado + '</span>';
        document.getElementById('valFechaInicio').textContent = asunto.inicio;
        document.getElementById('valFechaLimite').textContent = asunto.limite;
        document.getElementById('valDescripcion').textContent = asunto.descripcion;

        // Badges contadores de pestañas
        document.getElementById('badgeDocs').textContent = asunto.documentos.length;
        document.getElementById('badgeTareas').textContent = asunto.tareas.length;
        document.getElementById('badgeBitacora').textContent = asunto.bitacora.length;
        document.getElementById('badgeCorreos').textContent = asunto.correos.length;
        document.getElementById('badgeReuniones').textContent = asunto.reuniones.length;
        document.getElementById('badgeRelacionados').textContent = asunto.relacionados.length;

        // Contactos
        var contC = document.getElementById('containerContactos');
        contC.innerHTML = '';
        for (var i = 0; i < asunto.contactos.length; i++) {
            var c = asunto.contactos[i];
            contC.innerHTML +=
                '<div class="contact-card-item">' +
                '  <div class="contact-icon-box">' + c.icon + '</div>' +
                '  <div class="contact-info">' +
                '    <div class="contact-name">' + c.nombre + '</div>' +
                '    <div class="contact-role">' + c.rol + '</div>' +
                '    <div class="contact-email">' + c.email + '</div>' +
                '  </div>' +
                '</div>';
        }

        // Relacionados
        var relC = document.getElementById('containerRelacionados');
        relC.innerHTML = '';
        for (var j = 0; j < asunto.relacionados.length; j++) {
            var r = asunto.relacionados[j];
            relC.innerHTML +=
                '<div class="related-item">' +
                '  <div class="related-left">' +
                '    <span class="related-dot" style="background:' + r.dot + ';"></span>' +
                '    <div>' +
                '      <span class="related-code">' + r.id + '</span>' +
                '      <span class="related-title">' + r.titulo + '</span>' +
                '      <span class="related-tag">' + r.tipo + '</span>' +
                '    </div>' +
                '  </div>' +
                '  <span class="badge-estado ' + r.estadoClass + '">' + r.estado + '</span>' +
                '</div>';
        }

        // Documentos
        var docC = document.getElementById('containerDocumentos');
        docC.innerHTML = '';
        for (var k = 0; k < asunto.documentos.length; k++) {
            var d = asunto.documentos[k];
            docC.innerHTML +=
                '<tr>' +
                '  <td><strong>📄 ' + d.nombre + '</strong></td>' +
                '  <td><span class="badge-estado badge-revision">' + d.tipo + '</span></td>' +
                '  <td>' + d.autor + '</td>' +
                '  <td>' + d.fecha + '</td>' +
                '  <td>' + d.peso + '</td>' +
                '  <td><a href="#" style="color:#2563eb;font-weight:700;">Descargar</a></td>' +
                '</tr>';
        }

        // Tareas
        var tarC = document.getElementById('containerTareas');
        tarC.innerHTML = '';
        for (var m = 0; m < asunto.tareas.length; m++) {
            var t = asunto.tareas[m];
            tarC.innerHTML +=
                '<tr>' +
                '  <td><input type="checkbox" ' + (t.check ? 'checked disabled' : '') + ' /></td>' +
                '  <td>' + (t.check ? '<del style="color:#94a3b8;">' + t.desc + '</del>' : '<strong>' + t.desc + '</strong>') + '</td>' +
                '  <td>' + t.resp + '</td>' +
                '  <td>' + t.vence + '</td>' +
                '  <td><span class="badge-estado badge-revision">' + t.estado + '</span></td>' +
                '</tr>';
        }

        // Bitácora
        renderBitacoraTimeline(asunto.bitacora);

        // Correos
        var corC = document.getElementById('containerCorreos');
        corC.innerHTML = '';
        if (asunto.correos.length === 0) {
            corC.innerHTML = '<tr><td colspan="4" style="text-align:center;color:#94a3b8;padding:18px;">No hay correos registrados para este asunto.</td></tr>';
        } else {
            for (var n = 0; n < asunto.correos.length; n++) {
                var cr = asunto.correos[n];
                corC.innerHTML +=
                    '<tr>' +
                    '  <td><strong>De: ' + cr.de + '</strong><br /><small style="color:#64748b;">Para: ' + cr.para + '</small></td>' +
                    '  <td><strong>' + cr.asunto + '</strong></td>' +
                    '  <td>' + cr.fecha + '</td>' +
                    '  <td>' + cr.adj + '</td>' +
                    '</tr>';
            }
        }

        // Reuniones
        var reuC = document.getElementById('containerReuniones');
        reuC.innerHTML = '';
        if (asunto.reuniones.length === 0) {
            reuC.innerHTML = '<p style="color:#94a3b8;text-align:center;padding:14px;">No hay audiencias o reuniones agendadas.</p>';
        } else {
            for (var x = 0; x < asunto.reuniones.length; x++) {
                var re = asunto.reuniones[x];
                reuC.innerHTML +=
                    '<div class="contact-card-item">' +
                    '  <div class="contact-icon-box">🤝</div>' +
                    '  <div class="contact-info">' +
                    '    <div class="contact-name">' + re.tit + '</div>' +
                    '    <div class="contact-role">' + re.partes + '</div>' +
                    '    <div class="contact-email">' + re.fecha + '</div>' +
                    '  </div>' +
                    '  <span class="badge-estado ' + re.estadoClass + '">' + re.estado + '</span>' +
                    '</div>';
            }
        }

        // Relacionados en pestaña tab-relacionados también
        var relCTab = document.getElementById('containerRelacionadosTab');
        if (relCTab) relCTab.innerHTML = relC.innerHTML;
    }

    function renderBitacoraTimeline(bitacora) {
        var tl = document.getElementById('timelineList');
        tl.innerHTML = '';
        for (var i = 0; i < bitacora.length; i++) {
            var b = bitacora[i];
            var isInternal = !b.visible;
            tl.innerHTML +=
                '<div class="timeline-entry' + (isInternal ? ' internal' : '') + '">' +
                '  <div class="timeline-entry-node">' + b.node + '</div>' +
                '  <div class="timeline-card' + (isInternal ? ' is-internal' : '') + '">' +
                '    <div class="timeline-meta">' +
                '      <div>' +
                '        <span class="timeline-author"><span class="author-dot"></span>' + b.autor + '</span> ' +
                '        ' + (b.contra ? '<span style="color:#64748b;margin-left:4px;">con <strong style="color:#1e293b;">' + b.contra + '</strong></span>' : (isInternal ? '<span style="color:#b91c1c;font-weight:700;margin-left:6px;">🔒 Nota interna del equipo</span>' : '')) +
                '      </div>' +
                '      <div style="display:flex; gap:8px; align-items:center;">' +
                '        <span class="timeline-badge ' + b.badge + '">' + b.badgeText + '</span> ' +
                '        <span style="font-size:0.75rem; color:#94a3b8; font-weight:600;">' + b.fecha + '</span>' +
                '      </div>' +
                '    </div>' +
                '    <p class="timeline-desc"' + (isInternal ? ' style="color:#7f1d1d;font-weight:500;"' : '') + '>' + b.desc + '</p>' +
                '  </div>' +
                '</div>';
        }
    }

    // Modal de Resumen Cliente (Sin notas internas)
    function abrirModalResumenCliente() {
        var id = new URLSearchParams(window.location.search).get('id') || 'A-001';
        var a = ASUNTOS_DB[id] || ASUNTOS_DB["A-001"];

        document.getElementById('rptTituloAsunto').textContent = "Estado del Asunto " + a.id;
        document.getElementById('rptSubtitulo').textContent = a.titulo + " · Operación " + a.pais;
        document.getElementById('rptCliente').textContent = a.cliente;
        document.getElementById('rptContraparte').textContent = a.contraparte;
        document.getElementById('rptPais').textContent = a.pais + " (" + a.ambito + ")";
        document.getElementById('rptResponsable').textContent = a.responsable;
        document.getElementById('rptEstado').textContent = a.estado;
        document.getElementById('rptProximoHito').textContent = a.limite;

        // Bitácora pública depurada (Oculta estrictamente las notas internas)
        var bitC = document.getElementById('rptBitacoraPublica');
        bitC.innerHTML = '';
        for (var i = 0; i < a.bitacora.length; i++) {
            var b = a.bitacora[i];
            if (!b.visible) continue; // EXCLUIDO: Nota interna confidencial

            bitC.innerHTML +=
                '<div style="padding:10px; border-left:3px solid #2563eb; background:#f8fafc; border-radius:0 6px 6px 0;">' +
                '  <div style="display:flex; justify-content:space-between; font-size:0.76rem; color:#64748b;">' +
                '    <strong>' + b.badgeText + ' · ' + b.autor + '</strong>' +
                '    <span>' + b.fecha + '</span>' +
                '  </div>' +
                '  <div style="font-size:0.82rem; color:#1e293b; margin-top:2px;">' + b.desc + '</div>' +
                '</div>';
        }

        document.getElementById('modalResumenCliente').classList.add('is-active');
    }

    function imprimirResumenClientePDF() {
        var id = new URLSearchParams(window.location.search).get('id') || 'A-001';
        var a = ASUNTOS_DB[id] || ASUNTOS_DB["A-001"];
        var hoy = new Date();
        var meses = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
        var fechaStr = hoy.getDate() + " de " + meses[hoy.getMonth()] + " de " + hoy.getFullYear();

        var actuacionesHtml = '';
        for (var i = 0; i < a.bitacora.length; i++) {
            var b = a.bitacora[i];
            if (!b.visible) continue;
            actuacionesHtml +=
                '<div style="margin-bottom:8px; padding:9px 12px; border-left:3.5px solid #1d4ed8; background:#f8fafc; border-radius:0 6px 6px 0; page-break-inside:avoid;">' +
                '  <div style="display:flex; justify-content:space-between; font-size:11px; color:#475569; font-weight:700; margin-bottom:3px;">' +
                '    <span style="color:#1d4ed8; text-transform:uppercase; letter-spacing:0.04em;">' + b.badgeText + ' &middot; ' + b.autor + '</span>' +
                '    <span>' + b.fecha + '</span>' +
                '  </div>' +
                '  <div style="font-size:12.5px; color:#0f172a; line-height:1.45;">' + b.desc + '</div>' +
                '</div>';
        }
        if (!actuacionesHtml) {
            actuacionesHtml = '<p style="color:#64748b; font-size:12px; font-style:italic;">No hay actuaciones registradas recientemente.</p>';
        }

        var printDocHtml = '<!DOCTYPE html>' +
            '<html><head><meta charset="utf-8" />' +
            '<title>Estado del Asunto ' + a.id + ' - ' + a.cliente + '</title>' +
            '<style>' +
            '  @page { size: A4 portrait; margin: 15mm 18mm; }' +
            '  * { box-sizing: border-box; }' +
            '  body { font-family: "Segoe UI", -apple-system, BlinkMacSystemFont, Arial, sans-serif; color: #0f172a; margin: 0; padding: 0; background: #ffffff; -webkit-print-color-adjust: exact; print-color-adjust: exact; }' +
            '  .container { width: 100%; max-width: 720px; margin: 0 auto; background: #ffffff; }' +
            '  .topbar-table { width: 100%; border-bottom: 2px solid #0f172a; padding-bottom: 12px; margin-bottom: 16px; }' +
            '  .brand-eyebrow { font-size: 11px; font-weight: 800; color: #1d4ed8; text-transform: uppercase; letter-spacing: 0.06em; margin-bottom: 3px; }' +
            '  .title { font-size: 20px; font-weight: 800; color: #0f172a; margin: 0 0 3px 0; }' +
            '  .subtitle { font-size: 12.5px; color: #475569; margin: 0; font-weight: 500; }' +
            '  .date-label { font-size: 11px; color: #64748b; text-transform: uppercase; letter-spacing: 0.04em; }' +
            '  .date-val { font-size: 13px; font-weight: 700; color: #0f172a; margin-top: 2px; }' +
            '  .section-title { font-size: 11.5px; font-weight: 800; color: #0f172a; text-transform: uppercase; letter-spacing: 0.06em; border-bottom: 1px solid #cbd5e1; padding-bottom: 4px; margin: 14px 0 8px 0; }' +
            '  .table-data { width: 100%; border-collapse: collapse; margin-bottom: 14px; }' +
            '  .table-data td { padding: 6px 8px; font-size: 12px; vertical-align: top; border-bottom: 1px solid #f1f5f9; }' +
            '  .label-cell { width: 22%; color: #64748b; font-weight: 600; }' +
            '  .value-cell { width: 28%; color: #0f172a; font-weight: 700; }' +
            '  .badge { display: inline-block; padding: 2px 8px; border-radius: 4px; font-size: 11px; font-weight: 800; background: #dbeafe; color: #1d4ed8; }' +
            '  .footer { margin-top: 22px; padding-top: 10px; border-top: 1px solid #e2e8f0; font-size: 10.5px; color: #64748b; text-align: center; }' +
            '</style>' +
            '</head><body>' +
            '<div class="container">' +
            '  <table class="topbar-table" cellpadding="0" cellspacing="0">' +
            '    <tr>' +
            '      <td style="vertical-align:bottom;">' +
            '        <div class="brand-eyebrow">N&uacute;meros One &middot; &Aacute;rea Legal</div>' +
            '        <h1 class="title">Estado del Asunto ' + a.id + '</h1>' +
            '        <p class="subtitle">' + a.titulo + ' &middot; Operaci&oacute;n ' + a.pais + '</p>' +
            '      </td>' +
            '      <td style="text-align:right; vertical-align:bottom; width:220px;">' +
            '        <div class="date-label">Fecha de emisi&oacute;n</div>' +
            '        <div class="date-val">' + fechaStr + '</div>' +
            '      </td>' +
            '    </tr>' +
            '  </table>' +
            '  <div class="section-title">Datos del Asunto</div>' +
            '  <table class="table-data" cellpadding="0" cellspacing="0">' +
            '    <tr>' +
            '      <td class="label-cell">Cliente:</td><td class="value-cell">' + a.cliente + '</td>' +
            '      <td class="label-cell">Contraparte:</td><td class="value-cell">' + a.contraparte + '</td>' +
            '    </tr>' +
            '    <tr>' +
            '      <td class="label-cell">Pa&iacute;s / &Aacute;mbito:</td><td class="value-cell">' + a.pais + ' (' + a.ambito + ')</td>' +
            '      <td class="label-cell">Abogada a cargo:</td><td class="value-cell">' + a.responsable + '</td>' +
            '    </tr>' +
            '    <tr>' +
            '      <td class="label-cell">Entidad / Sede:</td><td class="value-cell">' + a.entidad + '</td>' +
            '      <td class="label-cell">N&deg; Tr&aacute;mite / Proceso:</td><td class="value-cell">' + a.proceso + '</td>' +
            '    </tr>' +
            '    <tr>' +
            '      <td class="label-cell">Materia:</td><td class="value-cell">' + a.materia + '</td>' +
            '      <td class="label-cell">Tipo de asunto:</td><td class="value-cell">' + a.tipo + '</td>' +
            '    </tr>' +
            '    <tr>' +
            '      <td class="label-cell">Estado actual:</td><td class="value-cell"><span class="badge">' + a.estado + '</span></td>' +
            '      <td class="label-cell">Pr&oacute;ximo hito / Vence:</td><td class="value-cell">' + a.limite + '</td>' +
            '    </tr>' +
            '  </table>' +
            '  <div class="section-title">Resumen de Actuaciones Recientes (P&uacute;blicas)</div>' +
            '  <div style="margin-top:6px;">' + actuacionesHtml + '</div>' +
            '  <div class="footer">Documento informativo generado para uso exclusivo del cliente &middot; N&uacute;meros One Legal</div>' +
            '</div>' +
            '</body></html>';

        var printFrame = document.getElementById('printClientReportFrame');
        if (!printFrame) {
            printFrame = document.createElement('iframe');
            printFrame.id = 'printClientReportFrame';
            printFrame.style.position = 'fixed';
            printFrame.style.right = '0';
            printFrame.style.bottom = '0';
            printFrame.style.width = '0';
            printFrame.style.height = '0';
            printFrame.style.border = '0';
            printFrame.style.visibility = 'hidden';
            document.body.appendChild(printFrame);
        }

        var fDoc = printFrame.contentWindow || printFrame.contentDocument;
        if (fDoc.document) fDoc = fDoc.document;
        fDoc.open();
        fDoc.write(printDocHtml);
        fDoc.close();

        setTimeout(function () {
            printFrame.contentWindow.focus();
            printFrame.contentWindow.print();
        }, 300);
    }

    function cerrarModalResumenCliente() {
        document.getElementById('modalResumenCliente').classList.remove('is-active');
    }

    function abrirModalVincular() {
        document.getElementById('modalVincular').classList.add('is-active');
    }
    function cerrarModalVincular() {
        document.getElementById('modalVincular').classList.remove('is-active');
    }

    function confirmarVinculacion() {
        var selAsunto = document.getElementById('selAsuntoDestino');
        var selTipo = document.getElementById('selTipoVinculo');
        alert('Asunto ' + selAsunto.value + ' vinculado exitosamente bajo la modalidad: ' + selTipo.options[selTipo.selectedIndex].text);
        cerrarModalVincular();
    }

    function copiarResumenCliente() {
        var id = new URLSearchParams(window.location.search).get('id') || 'A-001';
        var a = ASUNTOS_DB[id] || ASUNTOS_DB["A-001"];
        var texto = "INFORME DE ESTADO LEGAL - " + a.cliente.toUpperCase() + "\n" +
            "Asunto: " + a.id + " " + a.titulo + " (" + a.pais + ")\n" +
            "Abogada Responsable: " + a.responsable + "\n" +
            "Estado Actual: " + a.estado + "\n" +
            "Fecha Límite / Próximo Hito: " + a.limite + "\n\n" +
            "Resumen: " + a.descripcion;
        if (navigator.clipboard) {
            navigator.clipboard.writeText(texto).then(function () {
                alert('Resumen para el cliente copiado al portapapeles.');
            });
        } else {
            alert('Texto copiado.');
        }
    }

    function agregarEntradaBitacora() {
        var texto = document.getElementById('txtNuevaBitacora').value.trim();
        if (!texto) {
            alert('Por favor ingrese el detalle de la actuación o nota.');
            return;
        }
        var esInterna = document.getElementById('chkNotaInterna').checked;
        var tipo = document.getElementById('selTipoActuacion').value;
        var timeline = document.getElementById('timelineList');

        var entryDiv = document.createElement('div');
        entryDiv.className = 'timeline-entry' + (esInterna ? ' internal' : '');

        var icono = esInterna ? '🔒' : (tipo === 'llamada' ? '📞' : (tipo === 'reunion' ? '🤝' : (tipo === 'correo' ? '✉️' : '📄')));
        var badgeHtml = esInterna
            ? '<span class="timeline-badge tb-internal">🔒 Nota interna</span>'
            : (tipo === 'llamada' 
                ? '<span class="timeline-badge tb-call">📞 Llamada</span>'
                : (tipo === 'reunion'
                    ? '<span class="timeline-badge tb-meeting">🤝 Reunión</span>'
                    : '<span class="timeline-badge tb-public">👁️ Visible cliente</span>'));

        var now = new Date();
        var meses = ['Ene','Feb','Mar','Abr','May','Jun','Jul','Ago','Sep','Oct','Nov','Dic'];
        var fechaStr = now.getDate() + ' ' + meses[now.getMonth()] + ' ' + now.getFullYear() + ', ' + 
                       ('0' + now.getHours()).slice(-2) + ':' + ('0' + now.getMinutes()).slice(-2);

        entryDiv.innerHTML = '<div class="timeline-entry-node">' + icono + '</div>' +
            '<div class="timeline-card' + (esInterna ? ' is-internal' : '') + '">' +
            '  <div class="timeline-meta">' +
            '    <div><span class="timeline-author"><span class="author-dot"></span>Abogada Actuante</span> <span style="color:#64748b;margin-left:4px;">' + (esInterna ? '<strong style="color:#b91c1c;">🔒 Nota interna del equipo</strong>' : '<span>ha registrado una actuación</span>') + '</span></div>' +
            '    <div style="display:flex; gap:8px; align-items:center;">' + badgeHtml + ' <span style="font-size:0.75rem; color:#94a3b8; font-weight:600;">' + fechaStr + '</span></div>' +
            '  </div>' +
            '  <p class="timeline-desc"' + (esInterna ? ' style="color:#7f1d1d;font-weight:500;"' : '') + '>' + texto + '</p>' +
            '</div>';

        timeline.insertBefore(entryDiv, timeline.firstChild);
        document.getElementById('txtNuevaBitacora').value = '';
        document.getElementById('chkNotaInterna').checked = false;

        // Persistir en base de datos SQL Server SistemaJuridicoLocal
        var paramsUrl = new URLSearchParams(window.location.search);
        var currentExpKey = paramsUrl.get('id') || 'EXP-1';

        fetch('FichaAsunto.aspx/GuardarBitacoraEnSql', {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json; charset=utf-8'
            },
            body: JSON.stringify({
                expedienteKey: currentExpKey,
                tipoActuacion: tipo,
                descripcion: texto,
                esNotaInterna: esInterna,
                usuario: 'Abogada'
            })
        }).then(function (resp) {
            return resp.json();
        }).then(function (data) {
            console.log('Bitácora guardada en SQL Server:', data);
        }).catch(function (err) {
            console.warn('Registro local creado. Error enviando a SQL:', err);
        });
    }

    // Inyectar expedientes reales desde SistemaJuridicoLocal en ASUNTOS_DB
    var EXPEDIENTES_SQL = <%= ObtenerExpedientesSqlJson() %>;
    if (EXPEDIENTES_SQL) {
        var selCambiar = document.getElementById('selCambiarAsunto');
        for (var k in EXPEDIENTES_SQL) {
            if (Object.prototype.hasOwnProperty.call(EXPEDIENTES_SQL, k)) {
                ASUNTOS_DB[k] = EXPEDIENTES_SQL[k];
                if (selCambiar) {
                    var opt = document.createElement('option');
                    opt.value = k;
                    opt.textContent = (EXPEDIENTES_SQL[k].codigo || k) + ' · ' + EXPEDIENTES_SQL[k].titulo + ' (' + EXPEDIENTES_SQL[k].cliente + ' - ' + EXPEDIENTES_SQL[k].pais + ')';
                    selCambiar.appendChild(opt);
                }
            }
        }
    }

    // Inicialización y manejo de navegación
    (function () {
        var tabs = document.querySelectorAll('#fichaTabs .ficha-tab-btn');
        var panes = document.querySelectorAll('.tab-pane');

        for (var i = 0; i < tabs.length; i++) {
            tabs[i].addEventListener('click', function () {
                var targetId = this.getAttribute('data-tab');
                for (var j = 0; j < tabs.length; j++) tabs[j].classList.remove('active');
                for (var k = 0; k < panes.length; k++) panes[k].classList.remove('active');

                this.classList.add('active');
                var targetPane = document.getElementById(targetId);
                if (targetPane) targetPane.classList.add('active');
            });
        }

        // Obtener ID de la URL
        var params = new URLSearchParams(window.location.search);
        var currentId = params.get('id');
        if (!currentId && window.parent && window.parent !== window) {
            try {
                currentId = new URLSearchParams(window.parent.location.search).get('id');
            } catch (e) { }
        }
        if (!currentId) currentId = 'A-008';
        cargarAsunto(currentId);

        // Selector rápido para cambiar entre asuntos
        var sel = document.getElementById('selCambiarAsunto');
        if (sel) {
            sel.addEventListener('change', function () {
                var newId = this.value;
                if (history.pushState) {
                    var newUrl = window.location.protocol + "//" + window.location.host + window.location.pathname + '?id=' + encodeURIComponent(newId);
                    window.history.pushState({ path: newUrl }, '', newUrl);
                }
                cargarAsunto(newId);
            });
        }
    })();
</script>
</asp:Content>
