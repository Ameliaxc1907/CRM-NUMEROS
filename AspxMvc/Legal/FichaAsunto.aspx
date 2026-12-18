<%@ Page Title="Ficha de Asunto - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Import Namespace="System.Data" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Collections.Generic" %>
<%@ Import Namespace="System.Web.Services" %>
<%@ Import Namespace="System.Web.Script.Serialization" %>
<script runat="server">
    protected string ObtenerResponsablesJson()
    {
        var lista = new List<string>();
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                        lista.Add(Convert.ToString(r["Nombre"]));
                }
            }
        }
        catch { }
        return new JavaScriptSerializer().Serialize(lista);
    }

    protected string ObtenerCatalogosEdicionJson()
    {
        var clientes = new List<object>();
        var paises = new List<object>();
        var responsables = new List<string>();
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand("SELECT ClienteId, NombreRazonSocial FROM dbo.LegalClientes WHERE ISNULL(Activo, 1) = 1 ORDER BY NombreRazonSocial", con))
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

    [WebMethod]
    public static object GuardarBitacoraEnSql(string expedienteKey, string tipoActuacion, string descripcion, bool esNotaInterna, string usuario)
    {
        try
        {
            var ctx = HttpContext.Current;
            bool autenticado = ctx != null && (
                (ctx.User != null && ctx.User.Identity != null && ctx.User.Identity.IsAuthenticated) ||
                (ctx.Session != null && (ctx.Session["userName"] != null || ctx.Session["usuario"] != null))
            );
            if (!autenticado)
                return new { success = false, mensaje = "Sesión no iniciada o expirada." };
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
                VALUES (@ExpedienteId, @TipoActuacion, @Descripcion, @EsNotaInterna, @UsuarioResponsable, DATEADD(hour, -5, GETUTCDATE()), DATEADD(hour, -5, GETUTCDATE()))";

            using (SqlConnection con = LegalConexion.ObtenerConexion())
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

            return new { success = true, mensaje = "Guardado con éxito." };
        }
        catch (Exception)
        {
            return new { success = false, mensaje = "Ocurrió un error al procesar la solicitud." };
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
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                string sqlExp = @"
                    SELECT
                        e.ExpedienteId,
                        e.CodigoIdentificador,
                        e.Titulo,
                        e.ClienteId,
                        e.PaisId,
                        e.Ambito,
                        e.Materia,
                        e.EntidadJudicatura,
                        e.NumeroProceso,
                        e.Estado,
                        e.AbogadaResponsable,
                        e.ExpedientePadreId,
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
                    SELECT BitacoraId, ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion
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
                        string badgeText = esInterna ? "🔒 Nota interna" : (tipoAct == "LLAMADA" ? "📞 Llamada" : (tipoAct == "REUNION" ? "🤝 Reunión" : (tipoAct == "CORREO" ? "✉️ Correo enviado" : "📄 Gestión / Asunto")));
                        DateTime fAct = rBit["FechaActuacion"] != DBNull.Value ? Convert.ToDateTime(rBit["FechaActuacion"]) : DateTime.Now;

                        bitacorasPorExp[expId].Add(new
                        {
                            bitacoraId = Convert.ToInt32(rBit["BitacoraId"]),
                            tipoActuacion = tipoAct.ToLowerInvariant(),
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

                var reunionesPorCodigo = new Dictionary<string, List<object>>(StringComparer.OrdinalIgnoreCase);
                var plazosPorCodigo = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                if (new SqlCommand("SELECT OBJECT_ID('dbo.Legal_CalendarioEventos','U')", con).ExecuteScalar() != DBNull.Value)
                {
                    using (SqlCommand cmdReu = new SqlCommand(@"
                        SELECT CodigoExpediente, Titulo, TipoActuacion, FechaEvento,
                               ISNULL(HoraInicioTexto, RIGHT('0' + CAST(HoraInicio AS VARCHAR(2)), 2) + ':00') AS HIni,
                               ISNULL(HoraFinTexto, RIGHT('0' + CAST(HoraFin AS VARCHAR(2)), 2) + ':00') AS HFin,
                               ISNULL(Modalidad,'NINGUNA') AS Modalidad,
                               ISNULL(EnlaceODireccion,'') AS Enlace,
                               ISNULL(ResumenHorasLocales,'') AS Zonas
                        FROM dbo.Legal_CalendarioEventos
                        WHERE NULLIF(LTRIM(RTRIM(ISNULL(CodigoExpediente,''))),'') IS NOT NULL
                        ORDER BY FechaEvento DESC, HoraInicio DESC", con))
                    using (SqlDataReader rReu = cmdReu.ExecuteReader())
                    {
                        while (rReu.Read())
                        {
                            string cExp = Convert.ToString(rReu["CodigoExpediente"] ?? "").Trim();
                            if (string.IsNullOrEmpty(cExp)) continue;
                            if (!reunionesPorCodigo.ContainsKey(cExp)) reunionesPorCodigo[cExp] = new List<object>();
                            DateTime fEv = Convert.ToDateTime(rReu["FechaEvento"]);
                            string mod = Convert.ToString(rReu["Modalidad"] ?? "NINGUNA");
                            string tip = Convert.ToString(rReu["TipoActuacion"] ?? "REUNION");
                            string zonas = Convert.ToString(rReu["Zonas"] ?? "");
                            string enl = Convert.ToString(rReu["Enlace"] ?? "");
                            bool pasada = fEv.Date < DateTime.Today;
                            reunionesPorCodigo[cExp].Add(new
                            {
                                tit = Convert.ToString(rReu["Titulo"] ?? ""),
                                partes = (mod != "NINGUNA" ? mod : tip) + (string.IsNullOrEmpty(zonas) ? "" : " · " + zonas),
                                fecha = fEv.ToString("dd/MM/yyyy") + " · " + Convert.ToString(rReu["HIni"]) + " - " + Convert.ToString(rReu["HFin"]),
                                estado = pasada ? "Realizada" : "Programada",
                                estadoClass = pasada ? "badge-proceso" : "badge-activo",
                                enlace = enl
                            });
                        }
                    }
                    using (var plazos = new SqlCommand(@"
                        SELECT e.IdEvento, e.CodigoExpediente, e.Titulo, e.FechaEvento, e.ConfirmadoPorAbogada,
                               titular.Nombre AS Titular, suplente.Nombre AS Suplente
                        FROM dbo.Legal_CalendarioEventos e
                        LEFT JOIN dbo.LegalResponsables titular ON titular.ResponsableId = e.IdResponsableTitular
                        LEFT JOIN dbo.LegalResponsables suplente ON suplente.ResponsableId = e.IdResponsableSuplente
                        WHERE e.TipoActuacion = 'PLAZO' AND ISNULL(e.EstadoEvento,'PENDIENTE') = 'PENDIENTE'
                          AND NULLIF(LTRIM(RTRIM(e.CodigoExpediente)), '') IS NOT NULL
                        ORDER BY e.FechaEvento, e.HoraInicio, e.IdEvento", con))
                    using (var filas = plazos.ExecuteReader())
                    {
                        while (filas.Read())
                        {
                            string codigoPlazo = Convert.ToString(filas["CodigoExpediente"]).Trim();
                            if (plazosPorCodigo.ContainsKey(codigoPlazo)) continue;
                            DateTime fecha = Convert.ToDateTime(filas["FechaEvento"]);
                            plazosPorCodigo[codigoPlazo] = new
                            {
                                id = Convert.ToInt32(filas["IdEvento"]),
                                titulo = Convert.ToString(filas["Titulo"]),
                                fecha = fecha.ToString("dd/MM/yyyy"),
                                confirmado = filas["ConfirmadoPorAbogada"] != DBNull.Value && Convert.ToBoolean(filas["ConfirmadoPorAbogada"]),
                                titular = Convert.ToString(filas["Titular"]),
                                suplente = Convert.ToString(filas["Suplente"])
                            };
                        }
                    }
                }

                var rawExps = new List<Tuple<int, int, string, string, string, string>>();
                var relPorExp = new Dictionary<int, List<object>>();

                using (SqlCommand cmdExp = new SqlCommand(sqlExp, con))
                using (SqlDataReader r = cmdExp.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int expId = Convert.ToInt32(r["ExpedienteId"]);
                        int padreId = r["ExpedientePadreId"] != DBNull.Value ? Convert.ToInt32(r["ExpedientePadreId"]) : 0;
                        string codigo = Convert.ToString(r["CodigoIdentificador"] ?? ("EXP-" + expId));
                        string titulo = Convert.ToString(r["Titulo"] ?? "Sin título");
                        string estado = Convert.ToString(r["Estado"] ?? "Activo");
                        string estadoClass = estado.ToUpperInvariant().Contains("REVIS") ? "badge-revision" : "badge-proceso";
                        rawExps.Add(Tuple.Create(expId, padreId, codigo, titulo, estado, estadoClass));
                    }
                }

                foreach (var child in rawExps)
                {
                    if (child.Item2 <= 0) continue;
                    foreach (var parent in rawExps)
                    {
                        if (parent.Item1 != child.Item2) continue;
                        if (!relPorExp.ContainsKey(parent.Item1)) relPorExp[parent.Item1] = new List<object>();
                        relPorExp[parent.Item1].Add(new { dot = "#2563eb", id = child.Item3, titulo = child.Item4, tipo = "Asunto vinculado", estado = child.Item5, estadoClass = child.Item6 });
                        if (!relPorExp.ContainsKey(child.Item1)) relPorExp[child.Item1] = new List<object>();
                        relPorExp[child.Item1].Add(new { dot = "#0f766e", id = parent.Item3, titulo = parent.Item4, tipo = "Expediente principal", estado = parent.Item5, estadoClass = parent.Item6 });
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
                        string estado = estadoRaw == "ACTIVO" ? "ACTIVO" : (estadoRaw == "URGENTE" ? "Urgente" : estadoRaw);
                        string estadoClass = estadoRaw == "ACTIVO" ? "badge-activo" : (estadoRaw.Contains("URGEN") ? "badge-urgente" : (estadoRaw.Contains("PEND") ? "badge-pendiente" : (estadoRaw.Contains("REVIS") ? "badge-revision" : "badge-proceso")));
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
                            contactos.Add(new { icon = "⚖️", nombre = contraparte, rol = "Contraparte", email = contactoContra, abogado = abogadoContra });

                        var bitacora = bitacorasPorExp.ContainsKey(expId) ? bitacorasPorExp[expId] : new List<object>();

                        dict[key] = new
                        {
                            id = key,
                            codigo = codigo,
                            titulo = titulo,
                            estado = estado,
                            estadoClass = estadoClass,
                            ambito = ambito,
                            paisId = r["PaisId"] == DBNull.Value ? 1 : Convert.ToInt32(r["PaisId"]),
                            pais = pais,
                            bandera = "",
                            clienteId = r["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(r["ClienteId"]),
                            cliente = cliente,
                            contraparte = contraparte,
                            abogadoContra = abogadoContra,
                            entidad = string.IsNullOrWhiteSpace(entidad) ? "Por definir" : entidad,
                            proceso = string.IsNullOrWhiteSpace(proceso) ? codigo : proceso,
                            tipo = materia,
                            materia = materia,
                            responsable = resp,
                            avatar = avatar,
                            avatarColor = ambito == "Internacional" ? "#1e3a8a" : "#0f766e",
                            inicio = fAp.ToString("dd/MM/yyyy"),
                            limite = fLimite,
                            plazoPendiente = plazosPorCodigo.ContainsKey(codigo) ? plazosPorCodigo[codigo] : null,
                            descripcion = string.Format("Expediente {0} ({1} · {2}) gestionado para {3}. Entidad/Judicatura: {4}.", codigo, ambito, pais, cliente, entidad),
                            contactos = contactos,
                            relacionados = relPorExp.ContainsKey(expId) ? relPorExp[expId].ToArray() : new object[0],
                            documentos = new object[0],
                            tareas = new object[0],
                            bitacora = bitacora,
                            correos = new object[0],
                            reuniones = reunionesPorCodigo.ContainsKey(codigo) ? reunionesPorCodigo[codigo].ToArray() : new object[0]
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
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <style>
        .legal-container {
            padding: 20px 24px 32px;
            max-width: 100%;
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
            align-items: flex-start;
            margin-bottom: 18px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .ficha-title-wrap {
            display: flex;
            flex-direction: column;
            gap: 5px;
            flex: 1 1 520px;
            min-width: 0;
        }
        .ficha-title-row .rfdSelect,
        #selCambiarAsunto {
            max-width: 280px !important;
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
        .badge-activo { background: #dcfce7; color: #15803d; }
        .badge-revision { background: #dbeafe; color: #1d4ed8; }
        .badge-proceso { background: #fef3c7; color: #b45309; }
        .badge-pendiente { background: #fef3c7; color: #b45309; }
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
            align-items: stretch;
        }
        .ficha-main-grid > div {
            display: flex;
            flex-direction: column;
            gap: 18px;
        }
        .ficha-main-grid > div > .panel-card {
            margin-bottom: 0;
        }
        .ficha-main-grid > div:first-child > .panel-card,
        .ficha-main-grid > div:last-child > .panel-card:last-child {
            flex: 1;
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
        .contact-icon-box.is-avatar {
            border-radius: 50%;
            background: linear-gradient(135deg, #2563eb 0%, #1d4ed8 100%);
            color: #ffffff;
            font-size: 0.82rem;
            font-weight: 800;
            letter-spacing: 0.03em;
            border: none;
            box-shadow: 0 2px 6px rgba(37, 99, 235, 0.25);
        }
        .contact-icon-box.is-avatar.is-client {
            background: linear-gradient(135deg, #0f766e 0%, #0d9488 100%);
            box-shadow: 0 2px 6px rgba(15, 118, 110, 0.25);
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
            gap: 9px;
            font-size: 0.79rem;
            font-weight: 600;
            color: #475569;
            cursor: pointer;
            padding: 6px 12px;
            border-radius: 10px;
            background: #ffffff;
            border: 1.5px solid #e2e8f0;
            user-select: none;
            transition: all 0.15s ease;
        }
        .privacy-toggle-label:hover {
            background: #f8fafc;
            border-color: #cbd5e1;
        }
        .privacy-toggle-label.is-checked {
            background: #fef2f2;
            border-color: #fca5a5;
            color: #b91c1c;
        }
        .privacy-box {
            width: 17px;
            height: 17px;
            border-radius: 5px;
            background: #ffffff;
            border: 1.5px solid #94a3b8;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
            transition: all 0.15s ease;
        }
        .privacy-box svg {
            width: 12px;
            height: 12px;
            stroke: #475569;
            stroke-width: 2.8;
            fill: none;
            opacity: 0;
            transform: scale(0.7);
            transition: all 0.12s ease;
        }
        .privacy-toggle-label.is-checked .privacy-box {
            border-color: #64748b;
            background: #ffffff;
        }
        .privacy-toggle-label.is-checked .privacy-box svg {
            opacity: 1;
            transform: scale(1);
        }
        .timeline-actions {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            margin-left: 4px;
        }
        .timeline-action-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 28px;
            height: 28px;
            padding: 0;
            border-radius: 50%;
            color: #64748b;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            cursor: pointer;
            user-select: none;
            transition: all 0.15s ease;
        }
        .timeline-action-btn svg {
            width: 13px;
            height: 13px;
            stroke: currentColor;
            stroke-width: 1.9;
            fill: none;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        .timeline-action-btn:hover {
            background: #eff6ff;
            border-color: #bfdbfe;
            color: #1d4ed8;
        }
        .timeline-action-btn.is-delete:hover {
            background: #fef2f2;
            border-color: #fecaca;
            color: #dc2626;
        }
        .tipo-act-group {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            flex-wrap: wrap;
        }
        .tipo-act-chip {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            padding: 6px 12px;
            border-radius: 999px;
            border: 1.5px solid #cbd5e1;
            background: #ffffff;
            color: #475569;
            font-size: 0.78rem;
            font-weight: 700;
            cursor: pointer;
            user-select: none;
            transition: all 0.15s ease;
        }
        .tipo-act-chip:hover {
            border-color: #94a3b8;
            background: #f1f5f9;
        }
        .tipo-act-chip.is-active[data-tipo="llamada"] {
            background: #db2777;
            border-color: #be185d;
            color: #ffffff;
            box-shadow: 0 2px 8px rgba(219, 39, 119, 0.32);
        }
        .tipo-act-chip.is-active[data-tipo="reunion"] {
            background: #d97706;
            border-color: #b45309;
            color: #ffffff;
            box-shadow: 0 2px 8px rgba(217, 119, 6, 0.32);
        }
        .tipo-act-chip.is-active[data-tipo="gestion"] {
            background: #2563eb;
            border-color: #1d4ed8;
            color: #ffffff;
            box-shadow: 0 2px 8px rgba(37, 99, 235, 0.32);
        }
        .tipo-act-chip.is-active[data-tipo="correo"] {
            background: #4f46e5;
            border-color: #4338ca;
            color: #ffffff;
            box-shadow: 0 2px 8px rgba(79, 70, 229, 0.32);
        }
        .btn-bitacora-save:disabled,
        .btn-bitacora-save.is-disabled {
            opacity: 0.45 !important;
            filter: grayscale(60%) !important;
            cursor: not-allowed !important;
            pointer-events: none !important;
            box-shadow: none !important;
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
            border-radius: 16px;
            max-width: 740px;
            width: 100%;
            max-height: 90vh;
            overflow: hidden;
            box-shadow: 0 25px 50px -12px rgba(15, 23, 42, 0.28);
            border: 1px solid #cbd5e1;
            display: flex;
            flex-direction: column;
        }
        .legal-modal-header {
            padding: 16px 24px;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #ffffff;
            flex-shrink: 0;
        }
        .legal-modal-header h3 {
            margin: 0;
            font-size: 1.05rem;
            font-weight: 800;
            color: #0f172a;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .legal-modal-close {
            width: 32px;
            height: 32px;
            border-radius: 8px;
            background: #f1f5f9;
            border: 1px solid #e2e8f0;
            font-size: 1.2rem;
            color: #475569;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            line-height: 1;
            transition: all 0.15s ease;
        }
        .legal-modal-close:hover {
            background: #e2e8f0;
            color: #0f172a;
        }
        .legal-modal-body {
            padding: 20px 24px;
            font-size: 0.85rem;
            line-height: 1.5;
            color: #1e293b;
            overflow-y: auto;
            flex: 1;
            background: #f8fafc;
        }
        .client-report-sheet {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-top: 4px solid #1e3a8a;
            border-radius: 12px;
            padding: 24px 28px;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
        }
        .client-report-head {
            border-bottom: 1px solid #e2e8f0;
            padding-bottom: 16px;
            margin-bottom: 20px;
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 16px;
        }
        .client-report-brand {
            font-weight: 800;
            color: #1e40af;
            font-size: 0.72rem;
            letter-spacing: 0.08em;
            text-transform: uppercase;
            margin-bottom: 4px;
        }
        .client-report-title {
            font-size: 1.25rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 4px 0;
            letter-spacing: -0.01em;
        }
        .client-report-sub {
            font-size: 0.82rem;
            color: #64748b;
            margin: 0;
        }
        .client-report-date-box {
            text-align: right;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 8px 12px;
            flex-shrink: 0;
        }
        .client-report-section-title {
            font-size: 0.75rem;
            font-weight: 800;
            color: #475569;
            text-transform: uppercase;
            letter-spacing: 0.06em;
            margin: 18px 0 10px 0;
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .client-report-section-title::after {
            content: '';
            flex: 1;
            height: 1px;
            background: #e2e8f0;
        }
        .client-datos-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px 20px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 14px 18px;
            margin-bottom: 18px;
        }
        .client-dato-item {
            display: flex;
            flex-direction: column;
            gap: 2px;
        }
        .client-dato-label {
            font-size: 0.7rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            color: #64748b;
        }
        .client-dato-val {
            font-size: 0.85rem;
            font-weight: 600;
            color: #0f172a;
        }
        .client-act-card {
            padding: 12px 14px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-left: 3px solid #2563eb;
            border-radius: 8px;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.02);
        }
        .client-act-head {
            display: flex;
            justify-content: space-between;
            align-items: center;
            gap: 10px;
            margin-bottom: 6px;
        }
        .client-act-meta {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            font-size: 0.78rem;
            font-weight: 700;
            color: #1e293b;
        }
        .client-act-pill {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            padding: 2px 9px;
            border-radius: 999px;
            font-size: 0.71rem;
            font-weight: 700;
            background: #eff6ff;
            color: #1d4ed8;
            border: 1px solid #bfdbfe;
        }
        .client-act-pill--llamada {
            background: #fdf2f8;
            color: #be185d;
            border-color: #fbcfe8;
        }
        .client-act-pill--reunion {
            background: #fffbeb;
            color: #b45309;
            border-color: #fde68a;
        }
        .client-act-pill--correo {
            background: #eef2ff;
            color: #4338ca;
            border-color: #c7d2fe;
        }
        .client-act-date {
            font-size: 0.74rem;
            color: #64748b;
            font-weight: 500;
            white-space: nowrap;
        }
        .client-act-desc {
            font-size: 0.84rem;
            color: #334155;
            line-height: 1.5;
            margin: 0;
        }
        .client-notice-badge {
            background: #ecfdf5;
            border: 1px solid #a7f3d0;
            color: #065f46;
            padding: 10px 14px;
            border-radius: 10px;
            font-size: 0.78rem;
            font-weight: 600;
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .legal-modal-footer {
            padding: 14px 24px;
            border-top: 1px solid #e2e8f0;
            background: #ffffff;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
            flex-shrink: 0;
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
<script>
    function obtenerExpIdDoc() {
        var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search || '').get('id') || '';
        if (typeof ASUNTOS_DB === 'object' && ASUNTOS_DB) {
            if (cur && ASUNTOS_DB[cur]) return parseInt(String(cur).replace(/^EXP-/i, ''), 10) || 0;
            for (var k in ASUNTOS_DB) {
                if (Object.prototype.hasOwnProperty.call(ASUNTOS_DB, k) && ASUNTOS_DB[k] && ASUNTOS_DB[k].codigo === cur)
                    return parseInt(String(k).replace(/^EXP-/i, ''), 10) || 0;
            }
            var keys = Object.keys(ASUNTOS_DB);
            if (!cur && keys.length) return parseInt(String(keys[0]).replace(/^EXP-/i, ''), 10) || 0;
        }
        var m = String(cur).match(/^EXP-(\d+)$/i);
        if (m) return parseInt(m[1], 10) || 0;
        return parseInt(String(cur).replace(/\D+/g, ''), 10) || 0;
    }

    function asegurarModalSubirDoc() {
        if (document.getElementById('modalSubirDocBg')) return;
        var d = document.createElement('div');
        d.id = 'modalSubirDocBg';
        d.className = 'legal-modal-overlay';
        d.style.zIndex = '99999';
        d.innerHTML =
            '<div class="legal-modal-card" style="max-width:460px;">' +
            '<div class="legal-modal-header"><h3>Subir documento al expediente</h3>' +
            '<button type="button" class="legal-modal-close" onclick="cerrarModalSubirDoc()">&times;</button></div>' +
            '<div class="legal-modal-body">' +
            '<div style="margin-bottom:12px;"><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Archivo (máx. 15 MB) *</label>' +
            '<input type="file" id="inpDocArchivo" style="width:100%;font-size:13px;" /></div>' +
            '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
            '<div><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Tipo de documento</label>' +
            '<select id="selDocTipo" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:8px;font-size:13px;">' +
            '<option value="Escrito">Escrito</option><option value="Contrato">Contrato</option><option value="Poder">Poder</option><option value="Resolución">Resolución</option><option value="Anexo">Anexo</option></select></div>' +
            '<div><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Versión</label>' +
            '<input type="text" id="txtDocVersion" value="v1.0" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:8px;font-size:13px;box-sizing:border-box;" /></div>' +
            '</div></div>' +
            '<div class="legal-modal-footer">' +
            '<button type="button" class="btn-secondary-action" onclick="cerrarModalSubirDoc()">Cancelar</button>' +
            '<button type="button" class="btn-client-summary" onclick="subirDocumentoExpediente()">Guardar documento</button>' +
            '</div></div>';
        d.addEventListener('click', function (e) { if (e.target === d) cerrarModalSubirDoc(); });
        document.body.appendChild(d);
    }

    function abrirModalSubirDoc() {
        asegurarModalSubirDoc();
        document.getElementById('inpDocArchivo').value = '';
        document.getElementById('txtDocVersion').value = 'v1.0';
        document.getElementById('modalSubirDocBg').style.display = 'flex';
    }

    function cerrarModalSubirDoc() {
        var d = document.getElementById('modalSubirDocBg');
        if (d) d.style.display = 'none';
    }

    function cargarDocumentosExpediente() {
        cargarPapelesPendientes();
        var expId = obtenerExpIdDoc();
        var tbody = document.getElementById('containerDocumentos');
        if (!expId || !tbody) return;
        fetch('DocumentoExpediente.ashx?accion=listar&expedienteId=' + expId)
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.success) return;
                var items = res.items || [];
                var badge = document.querySelector('[data-tab="documentos"] .tab-badge');
                if (badge) badge.textContent = items.length;
                if (!items.length) {
                    tbody.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:24px;">No hay documentos adjuntos en este expediente.</td></tr>';
                    return;
                }
                var h = '';
                for (var i = 0; i < items.length; i++) {
                    var d = items[i];
                    var nomEsc = String(d.nombre || '').replace(/</g, '&lt;');
                    h += '<tr>' +
                        '<td><strong>' + nomEsc + '</strong></td>' +
                        '<td>' + String(d.version || '') + ' · ' + String(d.tipo || '') + '</td>' +
                        '<td>' + String(d.subidoPor || '') + '</td>' +
                        '<td>' + String(d.fecha || '') + '</td>' +
                        '<td>' + String(d.tamano || '') + '</td>' +
                        '<td style="white-space:nowrap;">' +
                        '<a class="btn-card-action" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + d.id + '" target="_blank">Descargar</a> ' +
                        '<button type="button" class="btn-card-action" style="color:#dc2626;border-color:#fecaca;background:#fef2f2;" onclick="eliminarDocumentoExpediente(' + d.id + ')">Eliminar</button>' +
                        '</td></tr>';
                }
                tbody.innerHTML = h;
            });
    }

    function subirDocumentoExpediente() {
        var expId = obtenerExpIdDoc();
        var inp = document.getElementById('inpDocArchivo');
        var file = inp && inp.files && inp.files[0];
        if (!file) { if (window.Swal) Swal.fire({ icon: 'warning', title: 'Selecciona un archivo' }); return; }
        var fd = new FormData();
        fd.append('expedienteId', expId);
        fd.append('tipoDocumento', document.getElementById('selDocTipo').value);
        fd.append('version', (document.getElementById('txtDocVersion').value || 'v1.0').trim());
        fd.append('archivo', file);
        fetch('DocumentoExpediente.ashx', { method: 'POST', body: fd })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (res && res.success) {
                    cerrarModalSubirDoc();
                    cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: 'Documento subido', timer: 1300, showConfirmButton: false });
                } else if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo subir el documento.' });
                }
            });
    }

    function eliminarDocumentoExpediente(docId) {
        if (!window.Swal) return;
        Swal.fire({ icon: 'warning', title: '¿Eliminar documento?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626' })
            .then(function (r) {
                if (!r.isConfirmed) return;
                fetch('DocumentoExpediente.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ accion: 'eliminar', documentoId: docId })
                }).then(function (x) { return x.json(); }).then(function (res) {
                    if (res && res.success) cargarDocumentosExpediente();
                });
            });
    }

    (function () {
        if (window._fichaRedesignLoaded) return;
        window._fichaRedesignLoaded = true;

        var st = document.createElement('style');
        st.textContent =
            '.badge-materia-top{background:#fff;border:1px solid #cbd5e1;color:#334155;font-size:.75rem;font-weight:700;padding:3px 10px;border-radius:9999px;}' +
            '.swal2-container{z-index:200000 !important;}' +
            '.ficha-actions .btn-client-summary{background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%) !important;color:#fff !important;border:none !important;border-radius:9999px !important;padding:8px 16px !important;box-shadow:0 4px 12px rgba(10,84,169,.22);}' +
            '.ficha-actions .btn-client-summary svg{stroke:#fff !important;fill:rgba(255,255,255,.2) !important;}' +
            '.ficha-actions .btn-secondary-action{border-radius:9999px !important;padding:8px 16px !important;background:#fff !important;border:1px solid #cbd5e1 !important;color:#0f172a !important;font-weight:700 !important;}' +
            '.panel-card{border-radius:16px !important;border:1px solid #e2e8f0 !important;box-shadow:0 4px 16px rgba(15,23,42,.04) !important;}' +
            '.panel-card-header{position:relative;padding:16px 20px 14px !important;border-bottom:1px solid #f1f5f9 !important;}' +
            '.panel-card-header h2{position:relative;display:inline-block;}' +
            '.panel-card-header h2::after{content:"";position:absolute;left:0;bottom:-15px;width:88px;height:2.5px;background:#0A54A9;border-radius:2px;}' +
            '.panel-card-header .btn-card-action{border-radius:9999px !important;background:#fff !important;border:1px solid #cbd5e1 !important;color:#0F315F !important;padding:5px 12px !important;font-weight:700 !important;}' +
            '.info-grid{row-gap:0 !important;}' +
            '.info-grid > span{padding:10px 0;border-bottom:1px solid #f1f5f9;}' +
            '.link-bitacora-go{font-size:.78rem;font-weight:700;color:#0A54A9;cursor:pointer;user-select:none;}' +
            '.link-bitacora-go:hover{text-decoration:underline;}' +
            '.cp-card-v2{border:1px solid #e2e8f0;border-radius:12px;padding:12px 14px;margin-bottom:10px;background:#fff;}' +
            '.cp-card-v2.is-contra{border-color:#fecdd3;background:#fffafb;}' +
            '.cp-head-v2{display:flex;align-items:center;justify-content:space-between;gap:10px;}' +
            '.cp-left-v2{display:flex;align-items:center;gap:10px;min-width:0;}' +
            '.cp-av-v2{width:34px;height:34px;border-radius:9999px;color:#fff;font-size:.76rem;font-weight:800;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;}' +
            '.cp-pill-cli{background:#dcfce7;color:#15803d;font-size:.7rem;font-weight:800;padding:2px 9px;border-radius:9999px;}' +
            '.cp-pill-con{background:#ffe4e6;color:#be123c;font-size:.7rem;font-weight:800;padding:2px 9px;border-radius:9999px;}' +
            '.cp-abg-box{margin-top:8px;background:#fff1f2;border:1px solid #fecdd3;border-radius:8px;padding:8px 10px;font-size:.76rem;color:#334155;}' +
            '.rel-tag-pill{display:inline-block;margin-top:4px;background:#eff6ff;border:1px solid #bfdbfe;color:#0A54A9;font-size:.7rem;font-weight:700;padding:2px 8px;border-radius:6px;}' +
            '.fmodal-card{background:#fff;border-radius:16px;border-top:4px solid #0A54A9;box-shadow:0 24px 48px rgba(15,23,42,.28);width:92%;max-width:500px;overflow:hidden;font-family:"Segoe UI",system-ui,sans-serif;}' +
            '.fmodal-head{padding:18px 22px 14px;border-bottom:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;}' +
            '.fmodal-head h3{margin:0;font-size:1.05rem;font-weight:800;color:#0f172a;}' +
            '.fmodal-close{width:28px;height:28px;border-radius:9999px;border:1px solid #e2e8f0;background:#fff;color:#64748b;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;font-weight:700;}' +
            '.fmodal-body{padding:16px 22px;display:flex;flex-direction:column;gap:12px;}' +
            '.fmodal-lbl{display:block;font-size:.78rem;font-weight:700;color:#334155;margin-bottom:4px;}' +
            '.fmodal-inp{width:100%;box-sizing:border-box;padding:9px 12px;border:1px solid #cbd5e1;border-radius:9px;font-size:.84rem;color:#0f172a;background:#fff;outline:none;}' +
            '.fmodal-inp:focus{border-color:#0A54A9;}' +
            '.fmodal-foot{padding:12px 22px 16px;border-top:1px solid #f1f5f9;display:flex;justify-content:flex-end;gap:8px;}' +
            '.fmodal-btn-cancel{padding:8px 18px;border-radius:9999px;border:1px solid #cbd5e1;background:#fff;color:#334155;font-size:.82rem;font-weight:700;cursor:pointer;}' +
            '.fmodal-btn-save{padding:8px 20px;border-radius:9999px;border:none;background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%);color:#fff;font-size:.82rem;font-weight:700;cursor:pointer;box-shadow:0 4px 12px rgba(10,84,169,.25);}';
        document.head.appendChild(st);

        function escH(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        /* ===== MÓDULO 2.10: CORREOS DEL EXPEDIENTE (SMTP + ARCHIVAR EXTERNO) ===== */
        var CORREOS_STATE = { items: [], filtro: 'ALL', bus: '', selId: 0, smtpOk: false, remCorreo: '', remNombre: 'Numeros-Asesoría Legal y Tributaria', docsExp: [] };

        function estilosCorreos() {
            if (document.getElementById('corV2Style')) return;
            var s = document.createElement('style');
            s.id = 'corV2Style';
            s.textContent =
                '.cor-bar{background:#fff;border:1px solid #e2e8f0;border-radius:14px;padding:10px 14px;display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:14px;}' +
                '.cor-pills{display:flex;gap:6px;flex-wrap:wrap;align-items:center;}' +
                '.cor-pill{padding:6px 13px;border-radius:9999px;font-size:12px;font-weight:700;cursor:pointer;border:1px solid #e2e8f0;background:#f8fafc;color:#475569;user-select:none;}' +
                '.cor-pill.active{background:#0F315F;border-color:#0F315F;color:#fff;}' +
                '.cor-search{border:1px solid #cbd5e1;border-radius:9999px;padding:6px 14px;font-size:12px;min-width:210px;outline:none;background:#f8fafc;}' +
                '.cor-grid{display:grid;grid-template-columns:1fr 1.3fr;gap:14px;align-items:start;}' +
                '@media(max-width:960px){.cor-grid{grid-template-columns:1fr;}}' +
                '.cor-list-card,.cor-view-card{background:#fff;border:1px solid #e2e8f0;border-radius:16px;overflow:hidden;box-shadow:0 4px 16px rgba(15,23,42,.04);}' +
                '.cor-list-head{padding:12px 16px;border-bottom:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;font-size:11px;font-weight:800;color:#64748B;letter-spacing:.05em;text-transform:uppercase;}' +
                '.cor-item{padding:12px 14px;border-bottom:1px solid #f1f5f9;cursor:pointer;transition:background .12s;border-left:4px solid transparent;display:flex;gap:11px;align-items:flex-start;}' +
                '.cor-item:hover{background:#f8fafc;}' +
                '.cor-item.active{background:#F0F7FF;border-left:4px solid #0A54A9;}' +
                '.cor-av{width:36px;height:36px;border-radius:9999px;display:inline-flex;align-items:center;justify-content:center;font-size:12px;font-weight:800;flex-shrink:0;position:relative;}' +
                '.cor-av--rec{background:#ECFDF5;color:#047857;border:1px solid #A7F3D0;}' +
                '.cor-av--env{background:#EFF6FF;color:#0A54A9;border:1px solid #BFDBFE;}' +
                '.cor-av--lg{width:42px;height:42px;font-size:14px;}' +
                '.cor-av-dir{position:absolute;right:-3px;bottom:-3px;width:16px;height:16px;border-radius:9999px;display:flex;align-items:center;justify-content:center;background:#fff;border:1px solid #E2E8F0;box-shadow:0 1px 3px rgba(15,23,42,.12);}' +
                '.cor-dot-bit{width:7px;height:7px;border-radius:9999px;display:inline-block;flex-shrink:0;}' +
                '.cor-b-env{background:#EFF6FF;color:#0A54A9;padding:2px 9px;border-radius:9999px;font-size:10.5px;font-weight:800;}' +
                '.cor-b-rec{background:#ECFDF5;color:#047857;padding:2px 9px;border-radius:9999px;font-size:10.5px;font-weight:800;}' +
                '.cor-att-card{background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;display:flex;flex-direction:column;gap:8px;}' +
                '.cor-att-row{display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;background:#fff;border:1px solid #E2E8F0;border-radius:10px;padding:8px 12px;}' +
                '.cor-att-chip{display:inline-flex;align-items:center;gap:6px;font-size:12px;font-weight:700;color:#0F172A;text-decoration:none;}' +
                '.cor-att-chip:hover{color:#0A54A9;}' +
                '.cor-quote-btn{display:inline-flex;align-items:center;gap:6px;margin-top:10px;padding:4px 10px;border-radius:9999px;border:1px solid #CBD5E1;background:#F8FAFC;color:#475569;font-size:11px;font-weight:700;cursor:pointer;user-select:none;}' +
                '.cor-quote-btn:hover{border-color:#0A54A9;color:#0A54A9;}' +
                '.cor-quote-box{display:none;margin-top:10px;padding:10px 14px;border-left:3px solid #CBD5E1;background:#F8FAFC;color:#475569;font-size:12px;border-radius:0 8px 8px 0;white-space:pre-wrap;}' +
                '.cor-drw-bg{position:fixed;inset:0;background:rgba(15,23,42,.52);-webkit-backdrop-filter:blur(2px);backdrop-filter:blur(2px);z-index:99999;opacity:0;pointer-events:none;transition:opacity .25s ease;}' +
                '.cor-drw-bg.open{opacity:1;pointer-events:auto;}' +
                '.cor-drw{position:absolute;top:0;right:0;height:100%;width:480px;max-width:100%;background:#fff;box-shadow:-12px 0 40px rgba(15,23,42,.28);transform:translateX(100%);transition:transform .28s ease;display:flex;flex-direction:column;font-family:"Segoe UI",system-ui,sans-serif;}' +
                '.cor-drw-bg.open .cor-drw{transform:translateX(0);}' +
                '.cor-drw-head{padding:18px 22px;border-bottom:1px solid #E2E8F0;display:flex;justify-content:space-between;align-items:center;gap:12px;}' +
                '.cor-drw-body{flex:1;overflow-y:auto;padding:18px 22px;display:flex;flex-direction:column;gap:12px;}' +
                '.cor-drw-foot{padding:14px 22px;border-top:1px solid #E2E8F0;display:flex;justify-content:space-between;align-items:center;background:#fff;}' +
                '.chip-box{display:flex;flex-wrap:wrap;align-items:center;gap:6px;border:1px solid #cbd5e1;border-radius:10px;padding:6px 10px;background:#fff;min-height:38px;cursor:text;}' +
                '.chip-box:focus-within{border-color:#0A54A9;}' +
                '.mail-chip{display:inline-flex;align-items:center;gap:6px;background:#EFF6FF;border:1px solid #BFDBFE;color:#0F315F;font-size:12px;font-weight:700;padding:3px 9px;border-radius:8px;}' +
                '.mail-chip-x{cursor:pointer;color:#64748B;font-weight:800;}' +
                '.mail-chip-x:hover{color:#DC2626;}' +
                '.chip-inp{border:none !important;border-radius:0 !important;outline:none !important;box-shadow:none !important;flex:1;min-width:140px;font-size:12.5px;padding:3px 2px !important;background:transparent !important;}';
            document.head.appendChild(s);
        }

        function cargarCorreosExpediente() {
            var tab = document.getElementById('tab-correos');
            if (!tab) return;
            estilosCorreos();
            var expId = obtenerExpIdDoc();
            if (!expId) return;
            fetch('CorreoExpediente.ashx?accion=listar&expedienteId=' + expId + '&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    CORREOS_STATE.items = res.items || [];
                    CORREOS_STATE.smtpOk = !!res.smtpOk;
                    CORREOS_STATE.remCorreo = res.remitenteCorreo || '';
                    CORREOS_STATE.remNombre = res.remitenteNombre || 'Numeros-Asesoría Legal y Tributaria';
                    if (!CORREOS_STATE.selId && CORREOS_STATE.items.length) CORREOS_STATE.selId = CORREOS_STATE.items[0].id;
                    var badge = document.getElementById('badgeCorreos');
                    if (badge) badge.textContent = CORREOS_STATE.items.length;
                    renderBandejaCorreos();
                });
        }

        function nombrePersonaCorreo(raw) {
            var s = String(raw || '').trim();
            var m = s.match(/^"?([^"<]+?)"?\s*<[^>]+>$/);
            if (m && m[1].trim()) return m[1].trim();
            return s || 'Sin remitente';
        }
        function inicialesCorreo(nom) {
            var p = String(nom || '').replace(/[@.<>]/g, ' ').trim().split(/\s+/).filter(Boolean);
            if (p.length >= 2) return (p[0][0] + p[1][0]).toUpperCase();
            return p.length ? p[0].substring(0, 2).toUpperCase() : 'CR';
        }
        function limpiarAsuntoCorreo(asu) {
            return String(asu || '').replace(/^(\s*RE:\s*)?\[EXP-[^\]]+\]\s*/i, '$1').trim() || String(asu || '');
        }
        function separarCitasCorreo(cuerpo) {
            var txt = String(cuerpo || '');
            var rx = /\n(?=(?:El\s+.{5,60}\s+escribi[oó]:|On\s+.{5,60}\s+wrote:|-----+\s*Original Message|De:\s*[^\n]+\nEnviado|>))/i;
            var idx = txt.search(rx);
            if (idx > 0) return { main: txt.substring(0, idx).trim(), quoted: txt.substring(idx).trim() };
            return { main: txt, quoted: '' };
        }
        function renderAvatarCorreo(nombre, esEnv, grande) {
            var svgDir = esEnv
                ? '<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="#0A54A9" stroke-width="3"><line x1="7" y1="17" x2="17" y2="7"/><polyline points="7 7 17 7 17 17"/></svg>'
                : '<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="#047857" stroke-width="3"><line x1="17" y1="7" x2="7" y2="17"/><polyline points="17 17 7 17 7 7"/></svg>';
            return '<span class="cor-av ' + (esEnv ? 'cor-av--env' : 'cor-av--rec') + (grande ? ' cor-av--lg' : '') + '">' +
                escH(inicialesCorreo(nombre)) + '<span class="cor-av-dir">' + svgDir + '</span></span>';
        }

        function renderBandejaCorreos() {
            var tab = document.getElementById('tab-correos');
            if (!tab) return;
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asunto = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asunto ? (asunto.codigo || asunto.id) : ('EXP-' + obtenerExpIdDoc());

            var tot = CORREOS_STATE.items.length, env = 0, rec = 0;
            for (var i = 0; i < tot; i++) {
                if (CORREOS_STATE.items[i].direccion === 'ENVIADO') env++; else rec++;
            }
            var q = (CORREOS_STATE.bus || '').toLowerCase();
            var filtrados = CORREOS_STATE.items.filter(function (c) {
                if (CORREOS_STATE.filtro !== 'ALL' && c.direccion !== CORREOS_STATE.filtro) return false;
                if (q && (c.asunto + ' ' + c.de + ' ' + c.para + ' ' + c.cuerpo).toLowerCase().indexOf(q) < 0) return false;
                return true;
            });

            var selItem = null;
            for (var j = 0; j < filtrados.length; j++) if (filtrados[j].id === CORREOS_STATE.selId) { selItem = filtrados[j]; break; }
            if (!selItem && filtrados.length) { selItem = filtrados[0]; CORREOS_STATE.selId = selItem.id; }

            var svgClip = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="#64748B" stroke-width="2.2"><path d="M21.44 11.05l-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>';
            var listHtml = '';
            for (var k = 0; k < filtrados.length; k++) {
                var c = filtrados[k];
                var adjs = [];
                try { adjs = JSON.parse(c.adjuntosJson || '[]'); } catch (e) { }
                var esEnv = c.direccion === 'ENVIADO';
                var persona = nombrePersonaCorreo(esEnv ? c.para : c.de);
                var asuLimpio = limpiarAsuntoCorreo(c.asunto);
                var fCorta = String(c.fecha || '').replace(' · ', ' ');
                listHtml += '<div class="cor-item' + (selItem && selItem.id === c.id ? ' active' : '') + '" onclick="seleccionarCorreoExp(' + c.id + ')">' +
                    renderAvatarCorreo(persona, esEnv, false) +
                    '<div style="flex:1;min-width:0;">' +
                    '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
                    '<span style="font-size:12.5px;font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(persona) + '</span>' +
                    '<span style="font-size:10.5px;color:#64748B;white-space:nowrap;flex-shrink:0;">' + escH(fCorta) + '</span></div>' +
                    '<div style="display:flex;align-items:center;gap:6px;margin-top:3px;">' +
                    '<span style="font-size:12px;font-weight:600;color:#334155;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;flex:1;">' + escH(asuLimpio) + '</span>' +
                    (adjs.length ? '<span title="' + adjs.length + ' adjunto(s)" style="display:inline-flex;">' + svgClip + '</span>' : '') +
                    (c.enBitacora ? '<span class="cor-dot-bit" title="Registrado en Bitácora" style="background:' + (esEnv ? '#0A54A9' : '#059669') + ';"></span>' : '') +
                    '</div></div></div>';
            }

            var viewHtml = '<div style="padding:48px 24px;text-align:center;color:#64748B;font-size:13px;">Selecciona un correo de la lista o haz clic en <strong>Redactar correo</strong> para enviar el primero.</div>';
            if (selItem) {
                var esEnvS = selItem.direccion === 'ENVIADO';
                var personaS = nombrePersonaCorreo(esEnvS ? selItem.para : selItem.de);
                var partes = separarCitasCorreo(selItem.cuerpo);
                var adjsS = [];
                try { adjsS = JSON.parse(selItem.adjuntosJson || '[]'); } catch (e) { }
                var adjHtml = '';
                for (var a = 0; a < adjsS.length; a++) {
                    adjHtml += '<div class="cor-att-row">' +
                        '<a class="cor-att-chip" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + adjsS[a].id + '" target="_blank">' + svgClip + '<span>' + escH(adjsS[a].nombre) + '</span><span style="color:#64748B;font-weight:500;">(' + escH(adjsS[a].tamano || '') + ')</span></a>' +
                        '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:4px 10px;font-size:11px;" data-id="' + adjsS[a].id + '" data-nom="' + escH(adjsS[a].nombre) + '" onclick="guardarAdjuntoEnDocs(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Guardar adjunto en Documentos</span>' +
                        '</div>';
                }
                viewHtml =
                    '<div style="padding:18px 22px;border-bottom:1px solid #f1f5f9;">' +
                    '<div style="display:flex;align-items:flex-start;justify-content:space-between;gap:12px;">' +
                    '<div style="display:flex;align-items:center;gap:12px;min-width:0;">' +
                    renderAvatarCorreo(personaS, esEnvS, true) +
                    '<div style="min-width:0;">' +
                    '<h3 style="margin:0 0 3px;font-size:15.5px;font-weight:800;color:#0F172A;">' + escH(selItem.asunto) + '</h3>' +
                    '<div style="font-size:12px;color:#475569;"><strong>' + (esEnvS ? 'Para: ' : 'De: ') + '</strong>' + escH(esEnvS ? selItem.para : selItem.de) + '</div>' +
                    '</div></div>' +
                    '<div style="text-align:right;flex-shrink:0;">' +
                    '<div style="font-size:11px;color:#64748B;font-weight:600;margin-bottom:5px;">' + escH(selItem.fecha) + '</div>' +
                    (selItem.enBitacora ? '<span class="cor-b-rec">&#10003; En Bitácora</span>' : '') +
                    '</div></div></div>' +
                    '<div style="padding:18px 22px;font-size:13px;color:#1E293B;line-height:1.6;white-space:pre-wrap;">' + escH(partes.main) +
                    (partes.quoted ? '<div><span role="button" tabindex="0" class="cor-quote-btn" onclick="var q=this.nextElementSibling;q.style.display=q.style.display===\'block\'?\'none\':\'block\';">&bull;&bull;&bull; Ver mensaje anterior citado</span><div class="cor-quote-box">' + escH(partes.quoted) + '</div></div>' : '') +
                    '</div>' +
                    (adjHtml ? '<div style="padding:0 22px 16px;"><div class="cor-att-card"><div style="font-size:10.5px;font-weight:800;color:#64748B;text-transform:uppercase;">Adjuntos (' + adjsS.length + ')</div>' + adjHtml + '</div></div>' : '') +
                    '<div style="padding:12px 22px;border-top:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;background:#F8FAFC;">' +
                    '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:6px 13px;font-size:12px;display:inline-flex;align-items:center;gap:5px;" onclick="abrirModalCorreoATarea(' + selItem.id + ')">&#10003; Convertir en tarea</span>' +
                    '<span role="button" tabindex="0" class="fmodal-btn-save" style="padding:6px 14px;font-size:12px;display:inline-flex;align-items:center;gap:5px;" onclick="responderHiloCorreo(' + selItem.id + ')">&#8617; Responder</span></div>';
            }

            tab.innerHTML =
                '<div class="cor-bar">' +
                '<div class="cor-pills">' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'ALL' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'ALL\')">Todos (' + tot + ')</span>' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'ENVIADO' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'ENVIADO\')">Enviados (' + env + ')</span>' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'RECIBIDO' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'RECIBIDO\')">Recibidos (' + rec + ')</span>' +
                '<input type="text" class="cor-search" placeholder="Buscar por asunto, remitente..." value="' + escH(CORREOS_STATE.bus) + '" oninput="CORREOS_STATE.bus=this.value;renderBandejaCorreos();" />' +
                '</div>' +
                '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                '<span role="button" tabindex="0" id="btnSyncImap" class="fmodal-btn-cancel" style="padding:7px 14px;font-size:12px;" onclick="sincronizarCorreosImap()">Sincronizar bandeja</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:7px 14px;font-size:12px;" onclick="abrirModalArchivarCorreo()">Archivar desde Outlook / Gmail</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-save" style="padding:7px 16px;font-size:12px;" onclick="abrirModalRedactarCorreo()">Redactar correo</span>' +
                '</div></div>' +
                '<div class="cor-grid">' +
                '<div class="cor-list-card"><div class="cor-list-head"><span>Correos vinculados a [' + escH(cod) + ']</span><span>' + filtrados.length + ' mensaje(s)</span></div>' +
                (listHtml || '<div style="padding:28px;text-align:center;color:#94A3B8;font-size:12.5px;">No hay correos registrados aún.</div>') +
                '</div>' +
                '<div class="cor-view-card">' + viewHtml + '</div></div>';
        }

        window.setFiltroCorreoExp = function (f) { CORREOS_STATE.filtro = f; renderBandejaCorreos(); };

        window.sincronizarCorreosImap = function () {
            var expId = obtenerExpIdDoc();
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asuntoObj = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asuntoObj ? (asuntoObj.codigo || asuntoObj.id) : ('EXP-' + expId);
            var btn = document.getElementById('btnSyncImap');
            if (btn) {
                btn.innerHTML = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" style="vertical-align:-2px;margin-right:5px;animation:spin 1s linear infinite;"><path d="M21 12a9 9 0 1 1-6.219-8.56"/></svg>Sincronizando...';
                btn.style.pointerEvents = 'none';
                btn.style.opacity = '0.7';
            }
            fetch('CorreoExpediente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'sincronizar', expedienteId: expId, codigo: cod })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (btn) { btn.textContent = 'Sincronizar bandeja'; btn.style.pointerEvents = 'auto'; btn.style.opacity = '1'; }
                if (res && res.success) {
                    cargarCorreosExpediente();
                    if (res.nuevos > 0 && typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: res.nuevos > 0 ? (res.nuevos + ' correo(s) nuevo(s)') : 'Bandeja actualizada', text: res.nuevos > 0 ? 'Se importaron respuestas del expediente.' : 'No hay respuestas nuevas en los últimos 30 días.', timer: 1800, showConfirmButton: false });
                } else if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo sincronizar.' });
                }
            }).catch(function () {
                if (btn) { btn.textContent = 'Sincronizar bandeja'; btn.style.pointerEvents = 'auto'; btn.style.opacity = '1'; }
                if (window.Swal) Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo completar la acción, inténtalo nuevamente.' });
            });
        };
        window.seleccionarCorreoExp = function (id) { CORREOS_STATE.selId = id; renderBandejaCorreos(); };

        window.responderHiloCorreo = function (id) {
            var it = null;
            for (var i = 0; i < CORREOS_STATE.items.length; i++) if (CORREOS_STATE.items[i].id === id) { it = CORREOS_STATE.items[i]; break; }
            if (!it) return;
            var rawDest = String(it.direccion === 'ENVIADO' ? it.para : it.de || '');
            var emails = rawDest.match(/[^\s<>"',;]+@[^\s<>"',;]+\.[^\s<>"',;]{2,}/g);
            var dest = emails ? emails.join(', ') : rawDest.trim();
            var asu = /^\s*re\s*:/i.test(it.asunto || '') ? it.asunto : ('Re: ' + it.asunto);
            abrirModalRedactarCorreo(dest, asu);
        };

        window.abrirModalRedactarCorreo = function (paraPrefill, asuntoPrefill) {
            var expId = obtenerExpIdDoc();
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asuntoObj = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asuntoObj ? (asuntoObj.codigo || asuntoObj.id) : ('EXP-' + expId);
            var cliMail = '', contraMail = '';
            if (asuntoObj && asuntoObj.contactos) {
                for (var cx = 0; cx < asuntoObj.contactos.length; cx++) {
                    var cItem = asuntoObj.contactos[cx];
                    var m = String(cItem.email || '').match(/[^\s·]+@[^\s·]+/);
                    if (!m) continue;
                    if (cItem.rol && cItem.rol.indexOf('Cliente') === 0 && !cliMail) cliMail = m[0];
                    else if (!contraMail) contraMail = m[0];
                }
            }
            var paraDef = paraPrefill || cliMail;
            var asuDef = asuntoPrefill || ('[' + cod + '] ' + (asuntoObj ? asuntoObj.titulo : 'Comunicación del expediente'));

            fetch('DocumentoExpediente.ashx?accion=listar&expedienteId=' + expId)
                .then(function (r) { return r.json(); })
                .then(function (docRes) {
                    var docs = (docRes && docRes.success && docRes.items) ? docRes.items : [];
                    var old = document.getElementById('modalRedCorBg');
                    if (old && old.parentNode) old.parentNode.removeChild(old);

                    var docsHtml = '';
                    for (var i = 0; i < docs.length; i++) {
                        docsHtml += '<label style="display:flex;align-items:center;gap:8px;padding:7px 10px;border:1px solid #E2E8F0;border-radius:10px;background:#fff;cursor:pointer;font-size:12px;">' +
                            '<input type="checkbox" class="chk-doc-mail" value="' + docs[i].id + '" />' +
                            '<div style="min-width:0;flex:1;"><div style="font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(docs[i].nombre) + '</div>' +
                            '<div style="font-size:10.5px;color:#64748B;">' + escH(docs[i].tipo) + ' · ' + escH(docs[i].tamano) + '</div></div></label>';
                    }

                    var bg = document.createElement('div');
                    bg.id = 'modalRedCorBg';
                    bg.className = 'cor-drw-bg';
                    bg.innerHTML =
                        '<aside class="cor-drw">' +
                        '<div class="cor-drw-head">' +
                        '<div style="display:flex;align-items:center;gap:10px;">' +
                        '<span style="width:36px;height:36px;border-radius:10px;background:#0F315F;color:#fff;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="4" width="20" height="16" rx="2"/><polyline points="22 6 12 13 2 6"/></svg></span>' +
                        '<div><div style="display:flex;align-items:center;gap:8px;"><strong style="font-size:15.5px;color:#0F172A;">Redactar Correo</strong>' +
                        '<span style="font-family:monospace;font-size:11px;font-weight:700;background:#EFF6FF;color:#0A54A9;padding:2px 8px;border-radius:9999px;">' + escH(cod) + '</span></div>' +
                        '<div style="font-size:11.5px;color:#64748B;margin-top:2px;">Remitente: ' + escH(CORREOS_STATE.remCorreo || 'Sin configurar') + '</div></div></div>' +
                        '<span role="button" tabindex="0" class="fmodal-close" id="btnRedClose">&#10005;</span></div>' +
                        '<div class="cor-drw-body">' +
                        '<div><div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;"><label class="fmodal-lbl" style="margin:0;">PARA (DESTINATARIOS) *</label>' +
                        (contraMail ? '<span role="button" tabindex="0" id="btnAddContraChip" style="font-size:11.5px;font-weight:700;color:#0A54A9;cursor:pointer;">+ Contraparte</span>' : '') +
                        '</div><div id="paraChipsBox" class="chip-box" onclick="document.getElementById(\'mailParaInp\').focus()"><input id="mailParaInp" class="chip-inp" placeholder="Agregar correo y presionar Enter..." /></div><div id="errParaChip" style="display:none;color:#DC2626;font-size:11.5px;font-weight:600;margin-top:4px;"></div></div>' +
                        '<div><label class="fmodal-lbl">COPIA (CC)</label><input id="mailCc" class="fmodal-inp" placeholder="Copia (CC) opcional · ej. coordinacion@numerosasesores.com" /></div>' +
                        '<div><label class="fmodal-lbl">ASUNTO DEL CORREO *</label><input id="mailAsunto" class="fmodal-inp" value="' + escH(asuDef) + '" /></div>' +
                        '<div><label class="fmodal-lbl">MENSAJE *</label><textarea id="mailCuerpo" class="fmodal-inp" rows="7" style="width:100% !important;min-height:145px;resize:vertical;" placeholder="Estimado equipo..."></textarea></div>' +
                        '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px;">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;">' +
                        '<span style="font-size:11px;font-weight:800;color:#334155;">Documentos adjuntos (<span id="lblCntDocsMail">' + docs.length + '</span>)</span>' +
                        '<input type="file" id="inpAdjNuevoMail" style="display:none;" />' +
                        '<span role="button" tabindex="0" id="btnAdjNuevoMail" style="font-size:11.5px;font-weight:700;color:#0A54A9;cursor:pointer;">+ Agregar archivo</span></div>' +
                        '<div id="listaDocsMail" style="display:flex;flex-direction:column;gap:6px;max-height:130px;overflow-y:auto;">' + (docsHtml || '<div id="lblSinDocsMail" style="font-size:11.5px;color:#94A3B8;">Sin documentos en el expediente.</div>') + '</div></div>' +
                        '<label style="display:flex;align-items:center;gap:8px;font-size:12px;font-weight:600;color:#334155;cursor:pointer;">' +
                        '<input type="checkbox" id="mailEnBitacora" checked="checked" /> Guardar constancia automática en la Bitácora del expediente</label>' +
                        '</div>' +
                        '<div class="cor-drw-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnRedCancel">Cancelar</span>' +
                        '<span role="button" tabindex="0" class="fmodal-btn-save" id="btnRedEnviar">Enviar Correo</span></div></aside>';
                    document.body.appendChild(bg);
                    setTimeout(function () { bg.classList.add('open'); }, 10);

                    function cerrar() { bg.classList.remove('open'); setTimeout(function () { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }, 220); }
                    bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                    document.getElementById('btnRedClose').onclick = cerrar;
                    document.getElementById('btnRedCancel').onclick = cerrar;
                    document.getElementById('btnAdjNuevoMail').onclick = function () { document.getElementById('inpAdjNuevoMail').click(); };
                    document.getElementById('inpAdjNuevoMail').onchange = function () {
                        var file = this.files && this.files[0];
                        if (!file) return;
                        var fd = new FormData();
                        fd.append('expedienteId', expId);
                        fd.append('tipoDocumento', 'Adjunto Correo');
                        fd.append('version', 'v1.0');
                        fd.append('archivo', file);
                        var btnA = document.getElementById('btnAdjNuevoMail');
                        btnA.textContent = 'Subiendo...';
                        fetch('DocumentoExpediente.ashx', { method: 'POST', body: fd })
                            .then(function (r) { return r.json(); })
                            .then(function (res) {
                                btnA.textContent = '+ Agregar';
                                if (!res || !res.success) { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo subir.' }); return; }
                                var sin = document.getElementById('lblSinDocsMail');
                                if (sin && sin.parentNode) sin.parentNode.removeChild(sin);
                                var lista = document.getElementById('listaDocsMail');
                                var tam = file.size >= 1048576 ? (file.size / 1048576).toFixed(1) + ' MB' : Math.round(file.size / 1024) + ' KB';
                                var lbl = document.createElement('label');
                                lbl.style.cssText = 'display:flex;align-items:center;gap:8px;padding:7px 10px;border:1px solid #BFDBFE;border-radius:10px;background:#EFF6FF;cursor:pointer;font-size:12px;';
                                lbl.innerHTML = '<input type="checkbox" class="chk-doc-mail" value="' + res.documentoId + '" checked="checked" />' +
                                    '<div style="min-width:0;flex:1;"><div style="font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(file.name) + '</div>' +
                                    '<div style="font-size:10.5px;color:#0A54A9;">Adjunto Correo · ' + tam + '</div></div>';
                                lista.insertBefore(lbl, lista.firstChild);
                                var cnt = document.getElementById('lblCntDocsMail');
                                if (cnt) cnt.textContent = parseInt(cnt.textContent || '0', 10) + 1;
                                cargarDocumentosExpediente();
                            });
                        this.value = '';
                    };
                    var paraChipsArr = [];
                    var rxMail = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
                    function mostrarErrPara(msg) {
                        var err = document.getElementById('errParaChip');
                        var box = document.getElementById('paraChipsBox');
                        if (err) { err.textContent = msg || ''; err.style.display = msg ? 'block' : 'none'; }
                        if (box) box.style.borderColor = msg ? '#DC2626' : '#cbd5e1';
                    }
                    function agregarChipPara(email, etq) {
                        var em = String(email || '').trim();
                        if (!em) { mostrarErrPara(''); return true; }
                        if (!rxMail.test(em)) {
                            mostrarErrPara('"' + em + '" no es un correo válido (ej. nombre@dominio.com).');
                            return false;
                        }
                        for (var i = 0; i < paraChipsArr.length; i++) {
                            if (paraChipsArr[i].email.toLowerCase() === em.toLowerCase()) {
                                mostrarErrPara('El correo "' + em + '" ya fue agregado.');
                                return false;
                            }
                        }
                        mostrarErrPara('');
                        paraChipsArr.push({ email: em, etq: etq || '' });
                        renderParaChips();
                        return true;
                    }
                    function renderParaChips() {
                        var box = document.getElementById('paraChipsBox');
                        var inp = document.getElementById('mailParaInp');
                        if (!box || !inp) return;
                        var viejos = box.querySelectorAll('.mail-chip');
                        for (var i = 0; i < viejos.length; i++) box.removeChild(viejos[i]);
                        for (var j = 0; j < paraChipsArr.length; j++) {
                            (function (idx) {
                                var ch = document.createElement('span');
                                ch.className = 'mail-chip';
                                ch.style.cursor = 'pointer';
                                ch.title = 'Clic para editar';
                                ch.innerHTML = escH(paraChipsArr[idx].email + (paraChipsArr[idx].etq ? ' (' + paraChipsArr[idx].etq + ')' : '')) +
                                    ' <span class="mail-chip-x">&#10005;</span>';
                                ch.onclick = function (ev) {
                                    ev.stopPropagation();
                                    var item = paraChipsArr.splice(idx, 1)[0];
                                    renderParaChips();
                                    if (item) {
                                        inp.value = item.email;
                                        inp.focus();
                                        try { inp.setSelectionRange(item.email.length, item.email.length); } catch (ex) { }
                                    }
                                };
                                ch.querySelector('.mail-chip-x').onclick = function (ev) { ev.stopPropagation(); paraChipsArr.splice(idx, 1); renderParaChips(); };
                                box.insertBefore(ch, inp);
                            })(j);
                        }
                    }
                    if (paraDef) {
                        paraDef.split(/[,;]+/).forEach(function (p) { agregarChipPara(p, p.trim() === cliMail ? 'Cliente' : ''); });
                    }
                    var inpPara = document.getElementById('mailParaInp');
                    if (inpPara) {
                        inpPara.oninput = function () { mostrarErrPara(''); };
                        inpPara.onkeydown = function (e) {
                            if (e.key === 'Enter' || e.key === ',' || e.key === ';') {
                                e.preventDefault();
                                if (agregarChipPara(this.value.replace(/[,;]/g, ''), '')) this.value = '';
                            } else if (e.key === 'Backspace' && !this.value && paraChipsArr.length) {
                                paraChipsArr.pop();
                                renderParaChips();
                            }
                        };
                        inpPara.onblur = function () { if (this.value.trim() && agregarChipPara(this.value.replace(/[,;]/g, ''), '')) this.value = ''; };
                    }
                    var btnContra = document.getElementById('btnAddContraChip');
                    if (btnContra && contraMail) btnContra.onclick = function () { agregarChipPara(contraMail, 'Contraparte'); };

                    document.getElementById('btnRedEnviar').onclick = function () {
                        var inpP = document.getElementById('mailParaInp');
                        if (inpP && inpP.value.trim()) {
                            if (!agregarChipPara(inpP.value.replace(/[,;]/g, ''), '')) { inpP.focus(); return; }
                            inpP.value = '';
                        }
                        var para = paraChipsArr.map(function (c) { return c.email; }).join(', ');
                        var cc = document.getElementById('mailCc').value.trim();
                        var asu = document.getElementById('mailAsunto').value.trim();
                        var cue = document.getElementById('mailCuerpo').value.trim();
                        if (!para) { mostrarErrPara('Agrega al menos un destinatario válido.'); if (inpP) inpP.focus(); return; }
                        if (cc) {
                            var ccArr = cc.split(/[,;]+/);
                            for (var ci = 0; ci < ccArr.length; ci++) {
                                var cEm = ccArr[ci].trim();
                                if (cEm && !rxMail.test(cEm)) {
                                    Swal.fire({ icon: 'warning', title: 'Copia (CC) inválida', text: 'El correo "' + cEm + '" en CC no tiene formato válido.' });
                                    return;
                                }
                            }
                        }
                        if (!asu || !cue) {
                            Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa el Asunto y Contenido del mensaje.' });
                            return;
                        }
                        var cc = document.getElementById('mailCc').value.trim();
                        var asu = document.getElementById('mailAsunto').value.trim();
                        var cue = document.getElementById('mailCuerpo').value.trim();
                        if (!para || !asu || !cue) {
                            Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa Para, Asunto y Contenido.' });
                            return;
                        }
                        var docIds = [];
                        var chks = bg.querySelectorAll('.chk-doc-mail:checked');
                        for (var c = 0; c < chks.length; c++) docIds.push(parseInt(chks[c].value, 10));
                        var btnE = document.getElementById('btnRedEnviar');
                        btnE.textContent = 'Enviando...';
                        btnE.style.pointerEvents = 'none';
                        fetch('CorreoExpediente.ashx', {
                            method: 'POST',
                            headers: { 'Content-Type': 'application/json; charset=utf-8' },
                            body: JSON.stringify({ accion: 'enviar', expedienteId: expId, para: para, cc: cc, asunto: asu, cuerpo: cue, documentoIds: docIds, enBitacora: document.getElementById('mailEnBitacora').checked })
                        }).then(function (r) { return r.json(); }).then(function (res) {
                            btnE.textContent = 'Enviar Correo';
                            btnE.style.pointerEvents = 'auto';
                            if (res && res.success) {
                                cerrar();
                                CORREOS_STATE.selId = res.correoId;
                                cargarCorreosExpediente();
                                Swal.fire({ icon: 'success', title: 'Correo enviado con éxito', text: 'Correo enviado y registrado en el expediente.', timer: 1600, showConfirmButton: false });
                            } else {
                                Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo enviar.' });
                            }
                        }).catch(function () {
                            btnE.textContent = 'Enviar Correo';
                            btnE.style.pointerEvents = 'auto';
                            Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
                        });
                    };
                });
        };

        window.guardarAdjuntoEnDocs = function (docId, nombre) {
            var expId = obtenerExpIdDoc();
            fetch('CorreoExpediente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'guardaradjuntodoc', expedienteId: expId, documentoId: docId })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    if (typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: 'Documento guardado en el expediente', text: '"' + nombre + '" ya está disponible en la pestaña Documentos.', timer: 1600, showConfirmButton: false });
                } else if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        };

        window.abrirModalCorreoATarea = function (correoId) {
            var it = null;
            for (var i = 0; i < CORREOS_STATE.items.length; i++) if (CORREOS_STATE.items[i].id === correoId) { it = CORREOS_STATE.items[i]; break; }
            if (!it || !window.Swal) return;
            var expId = obtenerExpIdDoc();
            var d = new Date(); d.setDate(d.getDate() + 3);
            var defFec = d.toISOString().slice(0, 10);
            fetch('GuardarResponsable.ashx?accion=listar').then(function (r) { return r.json(); }).then(function (rRes) {
                var resps = (rRes && rRes.responsables) ? rRes.responsables : [];
                var respOpts = resps.map(function (x) { return '<option value="' + escH(x) + '">' + escH(x) + '</option>'; }).join('');
                Swal.fire({
                    title: 'Convertir correo en tarea',
                    html: '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Título de la tarea *</label><input id="swCorTit" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + escH(limpiarAsuntoCorreo(it.asunto)) + '" /></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Instrucción / Descripción</label><textarea id="swCorDesc" class="fmodal-inp" rows="3" style="width:100%;box-sizing:border-box;margin-top:3px;">' + escH((it.cuerpo || '').substring(0, 600)) + '</textarea></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Responsable</label><select id="swCorResp" class="fmodal-inp" style="width:100%;margin-top:3px;">' + (respOpts || '<option value="">Sin asignar</option>') + '</select></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha límite</label><input type="date" id="swCorFec" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defFec + '" /></div></div></div>',
                    showCancelButton: true,
                    confirmButtonText: 'Crear tarea',
                    cancelButtonText: 'Cancelar',
                    confirmButtonColor: '#0A54A9',
                    preConfirm: function () {
                        var t = (document.getElementById('swCorTit').value || '').trim();
                        if (!t) { Swal.showValidationMessage('Ingresa el título de la tarea'); return false; }
                        return {
                            titulo: t,
                            descripcion: document.getElementById('swCorDesc').value || '',
                            responsable: document.getElementById('swCorResp').value || '',
                            fechaLimite: document.getElementById('swCorFec').value || ''
                        };
                    }
                }).then(function (r) {
                    if (!r.isConfirmed || !r.value) return;
                    fetch('CorreoExpediente.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'convertirtarea', expedienteId: expId, titulo: r.value.titulo, descripcion: r.value.descripcion, responsable: r.value.responsable, prioridad: 'ALTA', fechaLimite: r.value.fechaLimite })
                    }).then(function (x) { return x.json(); }).then(function (res) {
                        if (res && res.success) Swal.fire({ icon: 'success', title: 'Tarea creada y registrada en Bitácora', timer: 1600, showConfirmButton: false });
                        else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo crear la tarea.' });
                    });
                });
            });
        };

        window.abrirModalArchivarCorreo = function () {
            var expId = obtenerExpIdDoc();
            var old = document.getElementById('modalArcCorBg');
            if (old && old.parentNode) old.parentNode.removeChild(old);
            var bg = document.createElement('div');
            bg.id = 'modalArcCorBg';
            bg.className = 'legal-modal-overlay is-active';
            bg.style.zIndex = '99999';
            bg.innerHTML =
                '<div class="fmodal-card">' +
                '<div class="fmodal-head"><h3>Archivar Correo Externo (Outlook / Gmail)</h3><button type="button" class="fmodal-close" id="btnArcClose">&times;</button></div>' +
                '<div class="fmodal-body">' +
                '<div style="background:#EFF6FF;border:1px dashed #93C5FD;border-radius:10px;padding:10px 12px;">' +
                '<label class="fmodal-lbl" style="color:#0F315F;margin-bottom:4px;">Importar archivo .eml / .msg (opcional, extrae datos y adjuntos en 1 clic)</label>' +
                '<input type="file" id="arcEmlFile" accept=".eml,.msg" class="fmodal-inp" style="background:#fff;" /></div>' +
                '<div><label class="fmodal-lbl">Categoría</label><select id="arcCat" class="fmodal-inp">' +
                '<option value="Notificación Judicial">Notificación Judicial</option><option value="Notificación SRI">Notificación SRI</option><option value="Avance Corresponsal">Avance Corresponsal</option><option value="Comunicación Cliente">Comunicación Cliente</option></select></div>' +
                '<div><label class="fmodal-lbl">De (Remitente externo)</label><input id="arcDe" class="fmodal-inp" placeholder="Ej. notificaciones@funcionjudicial.gob.ec" /></div>' +
                '<div><label class="fmodal-lbl">Asunto</label><input id="arcAsu" class="fmodal-inp" placeholder="Asunto del correo recibido" /></div>' +
                '<div><label class="fmodal-lbl">Contenido / Resumen del correo</label><textarea id="arcCue" class="fmodal-inp" rows="4" placeholder="Pega aquí el contenido del correo o sube un .eml arriba..."></textarea></div>' +
                '<div><label class="fmodal-lbl">Adjuntos adicionales (opcional)</label><input type="file" id="arcAdjs" multiple class="fmodal-inp" /></div>' +
                '<label style="display:flex;align-items:center;gap:8px;font-size:12px;font-weight:600;cursor:pointer;"><input type="checkbox" id="arcBit" checked="checked" /> Registrar también en Bitácora</label>' +
                '</div>' +
                '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnArcCancel">Cancelar</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-save" id="btnArcSave">Archivar correo</span></div></div>';
            document.body.appendChild(bg);
            function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
            bg.addEventListener('click', function (e) { if (e.target === bg) cerrar(); });
            document.getElementById('btnArcClose').onclick = cerrar;
            document.getElementById('btnArcCancel').onclick = cerrar;
            document.getElementById('btnArcSave').onclick = function () {
                var eml = document.getElementById('arcEmlFile').files[0];
                var de = document.getElementById('arcDe').value.trim();
                var asu = document.getElementById('arcAsu').value.trim();
                var cue = document.getElementById('arcCue').value.trim();
                if (!eml && (!de || !asu || !cue)) { Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Sube un .eml o completa Remitente, Asunto y Contenido.' }); return; }
                var fd = new FormData();
                fd.append('accion', 'archivarexterno');
                fd.append('expedienteId', expId);
                fd.append('categoria', document.getElementById('arcCat').value);
                fd.append('de', de);
                fd.append('asunto', asu);
                fd.append('cuerpo', cue);
                fd.append('enBitacora', document.getElementById('arcBit').checked ? 'true' : 'false');
                if (eml) fd.append('archivoEml', eml);
                var adjs = document.getElementById('arcAdjs').files;
                for (var i = 0; i < adjs.length; i++) fd.append('adj_' + i, adjs[i]);
                fetch('CorreoExpediente.ashx', { method: 'POST', body: fd })
                    .then(function (r) { return r.json(); }).then(function (res) {
                        if (res && res.success) {
                            cerrar();
                            CORREOS_STATE.selId = res.correoId;
                            cargarCorreosExpediente();
                            if (typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                            Swal.fire({ icon: 'success', title: 'Correo archivado', timer: 1400, showConfirmButton: false });
                        } else { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo archivar.' }); }
                    });
            };
        };

        setTimeout(cargarCorreosExpediente, 300);

        window.cargarPapelesPendientes = function () {
            var expId = obtenerExpIdDoc();
            var tb = document.getElementById('containerPapelesPendientes');
            var b = document.getElementById('badgePapelesPend');
            if (!tb) return;
            if (!expId) {
                if (b) { b.textContent = '0'; b.style.display = 'none'; }
                tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:20px;">Selecciona un expediente para ver sus papeles pendientes.</td></tr>';
                return;
            }
            if (b) { b.textContent = '0'; b.style.display = 'none'; }
            tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#94a3b8;padding:18px;">Cargando...</td></tr>';
            fetch('DocumentoPendiente.ashx?accion=listar&asuntoId=' + expId + '&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    var items = res.items || [];
                    var pendCount = items.filter(function (x) { return x.estado !== 'Recibido'; }).length;
                    if (b) { b.textContent = pendCount; b.style.display = pendCount > 0 ? 'inline-block' : 'none'; }
                    if (!items.length) {
                        tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:20px;">No hay papeles pendientes de terceros en este expediente.</td></tr>';
                        return;
                    }
                    var html = '';
                    for (var i = 0; i < items.length; i++) {
                        var p = items[i];
                        var badge = '<span style="background:#EFF6FF;color:#0A54A9;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Pendiente</span>';
                        if (p.semaforo === 'ROJO') badge = '<span style="background:#FEF2F2;color:#DC2626;border:1px solid #FECACA;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Insistir hoy / Vencido</span>';
                        else if (p.semaforo === 'AMBAR') badge = '<span style="background:#FEF3C7;color:#B45309;border:1px solid #FDE68A;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Próximo a insistir</span>';
                        else if (p.semaforo === 'VERDE') badge = '<span style="background:#ECFDF5;color:#047857;border:1px solid #A7F3D0;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Recibido</span>';

                        var acc = p.estado === 'Recibido'
                            ? ('<a class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap" style="display:inline-flex;align-items:center;padding:6px 11px;border-radius:10px;font-size:11.5px;font-weight:700;background:#F1F5F9;color:#0F315F;border:1px solid #CBD5E1;text-decoration:none;white-space:nowrap;" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + p.documentoRecibidoId + '" target="_blank">Ver recibido</a>')
                            : ('<div class="flex justify-end gap-1.5 flex-wrap" style="display:inline-flex;justify-content:flex-end;gap:6px;flex-wrap:wrap;">' +
                               '<button type="button" class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap bg-amber-50 hover:bg-amber-100 text-amber-800 border border-amber-200" style="padding:6px 10px;border-radius:10px;font-size:11.5px;font-weight:700;background:#FFFBEB;color:#92400E;border:1px solid #FDE68A;cursor:pointer;box-shadow:none;white-space:nowrap;" data-id="' + p.id + '" data-nom="' + escH(p.documento) + '" onclick="registrarInsistenciaPapel(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Registrar insistencia</button>' +
                               '<button type="button" class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap bg-[#0A54A9] hover:bg-[#0F315F] text-white border-0" style="padding:6px 10px;border-radius:10px;font-size:11.5px;font-weight:700;background:#0A54A9;color:#FFFFFF;border:none;cursor:pointer;box-shadow:none;white-space:nowrap;" data-id="' + p.id + '" data-nom="' + escH(p.documento) + '" onclick="recibirPapelTercero(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Recibido y adjuntar</button>' +
                               '</div>');

                        html += '<tr>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;"><strong>' + escH(p.documento) + '</strong>' + (p.ultimaInsistencia ? '<div style="font-size:10.5px;color:#64748B;">Última gestión: ' + escH(p.ultimaInsistencia) + '</div>' : '') + '</td>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;"><span style="font-size:11px;color:#64748B;font-weight:700;">' + escH(p.terceroTipo) + '</span><br/><strong>' + escH(p.terceroNombre) + '</strong></td>' +
                            '<td class="px-3 py-2.5 whitespace-nowrap" style="padding:10px 10px;white-space:nowrap;">' + escH(p.fechaInsistirFmt) + '</td>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;">' + escH(p.responsable) + '</td>' +
                            '<td class="px-3 py-2.5 whitespace-nowrap" style="padding:10px 10px;white-space:nowrap;">' + badge + '</td>' +
                            '<td class="px-3 py-2.5 text-right" style="padding:10px 10px;text-align:right;">' + acc + '</td></tr>';
                    }
                    tb.innerHTML = html;
                });
        };

        window.abrirModalPapelPendiente = function () {
            var expId = obtenerExpIdDoc();
            if (!expId || !window.Swal) return;
            var hoy = new Date().toISOString().slice(0, 10);
            var dIns = new Date(); dIns.setDate(dIns.getDate() + 3);
            var defIns = dIns.toISOString().slice(0, 10);
            fetch('GuardarResponsable.ashx?accion=listar').then(function (r) { return r.json(); }).then(function (rRes) {
                var resps = (rRes && rRes.responsables) ? rRes.responsables : [];
                var respOpts = resps.map(function (x) { return '<option value="' + escH(x) + '">' + escH(x) + '</option>'; }).join('');
                Swal.fire({
                    title: 'Solicitar papel a tercero',
                    html: '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Documento requerido *</label><input id="swPapDoc" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Poder apostillado / Partida certificada" /></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1.3fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Tipo de tercero *</label><select id="swPapTip" class="fmodal-inp" style="width:100%;margin-top:3px;"><option value="Cliente">Cliente</option><option value="Juzgado / Entidad">Juzgado / Entidad</option><option value="Notaría">Notaría</option><option value="Corresponsal País">Corresponsal País</option></select></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Nombre del tercero *</label><input id="swPapNom" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Notaría 14 / Corresponsal Perú" /></div></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha solicitud</label><input type="date" id="swPapFSol" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + hoy + '" /></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha para insistir *</label><input type="date" id="swPapFIns" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defIns + '" /></div></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Responsable de seguimiento</label><select id="swPapResp" class="fmodal-inp" style="width:100%;margin-top:3px;">' + (respOpts || '<option value="">Sin asignar</option>') + '</select></div>' +
                        '<label style="display:flex;align-items:center;gap:8px;font-weight:600;color:#334155;margin-top:2px;"><input type="checkbox" id="swPapRec" checked="checked" /> Crear recordatorio automático en Calendario / Tareas</label></div>',
                    showCancelButton: true,
                    confirmButtonText: 'Registrar solicitud',
                    cancelButtonText: 'Cancelar',
                    confirmButtonColor: '#0A54A9',
                    preConfirm: function () {
                        var d = (document.getElementById('swPapDoc').value || '').trim();
                        var n = (document.getElementById('swPapNom').value || '').trim();
                        var fi = (document.getElementById('swPapFIns').value || '').trim();
                        if (!d || !n || !fi) { Swal.showValidationMessage('Completa documento, tercero y fecha para insistir.'); return false; }
                        return { documentoRequerido: d, terceroTipo: document.getElementById('swPapTip').value, terceroNombre: n, fechaSolicitud: document.getElementById('swPapFSol').value, fechaInsistir: fi, responsable: document.getElementById('swPapResp').value, crearRecordatorio: document.getElementById('swPapRec').checked };
                    }
                }).then(function (r) {
                    if (!r.isConfirmed || !r.value) return;
                    var p = r.value; p.accion = 'crear'; p.asuntoId = expId;
                    fetch('DocumentoPendiente.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' }, body: JSON.stringify(p) })
                        .then(function (x) { return x.json(); }).then(function (res) {
                            if (res && res.success) { cargarPapelesPendientes(); Swal.fire({ icon: 'success', title: 'Registro guardado correctamente', timer: 1400, showConfirmButton: false }); }
                            else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                        });
                });
            });
        };

        window.registrarInsistenciaPapel = function (pendId, docNombre) {
            var expId = obtenerExpIdDoc();
            var d = new Date(); d.setDate(d.getDate() + 3);
            var defFec = d.toISOString().slice(0, 10);
            Swal.fire({
                title: 'Registrar insistencia',
                html: '<p style="font-size:12.5px;color:#475569;margin:0 0 10px;"><strong>' + escH(docNombre) + '</strong></p>' +
                    '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                    '<div><label style="font-weight:700;">Nueva fecha para volver a insistir *</label><input type="date" id="swInsFec" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defFec + '" /></div>' +
                    '<div><label style="font-weight:700;">Detalle de la gestión (se guarda en Bitácora)</label><input id="swInsNota" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Se llamó a notaría, prometieron entrega el viernes" /></div></div>',
                showCancelButton: true,
                confirmButtonText: 'Guardar insistencia',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0A54A9',
                preConfirm: function () {
                    var nf = (document.getElementById('swInsFec').value || '').trim();
                    if (!nf) { Swal.showValidationMessage('Selecciona la nueva fecha para insistir'); return false; }
                    return { nuevaFechaInsistir: nf, nota: document.getElementById('swInsNota').value || '' };
                }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                fetch('DocumentoPendiente.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ accion: 'insistir', asuntoId: expId, pendienteId: pendId, nuevaFechaInsistir: r.value.nuevaFechaInsistir, nota: r.value.nota })
                }).then(function (x) { return x.json(); }).then(function (res) {
                    if (res && res.success) { cargarPapelesPendientes(); Swal.fire({ icon: 'success', title: 'Insistencia registrada en Bitácora', timer: 1500, showConfirmButton: false }); }
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                });
            });
        };

        window.recibirPapelTercero = function (pendId, docNombre) {
            var expId = obtenerExpIdDoc();
            Swal.fire({
                title: 'Recibir y adjuntar documento',
                html: '<p style="font-size:12.5px;color:#475569;margin:0 0 10px;">Sube el archivo recibido para <strong>' + escH(docNombre) + '</strong>. Se guardará en Documentos y se registrará en la Bitácora.</p>' +
                    '<input type="file" id="swRecFile" class="fmodal-inp" style="width:100%;box-sizing:border-box;" />',
                showCancelButton: true,
                confirmButtonText: 'Recibir y guardar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#047857',
                preConfirm: function () {
                    var f = document.getElementById('swRecFile').files[0];
                    if (!f) { Swal.showValidationMessage('Selecciona el archivo recibido'); return false; }
                    return f;
                }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                var fd = new FormData();
                fd.append('pendienteId', pendId);
                fd.append('asuntoId', expId);
                fd.append('archivo', r.value);
                fetch('DocumentoPendiente.ashx', { method: 'POST', body: fd })
                    .then(function (x) { return x.json(); }).then(function (res) {
                        if (res && res.success) { cargarDocumentosExpediente(); Swal.fire({ icon: 'success', title: 'Documento guardado en el expediente', timer: 1600, showConfirmButton: false }); }
                        else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                    });
            });
        };
        setTimeout(function () {
            if ((new URLSearchParams(window.location.search || '')).get('tab') === 'correos') {
                var bt = document.querySelector('.ficha-tab-btn[data-tab="tab-correos"]');
                if (bt) bt.click();
            }
        }, 150);

        window.irAPestanaBitacora = function () {
            var btn = document.querySelector('.ficha-tab-btn[data-tab="tab-bitacora"]');
            if (btn) btn.click();
        };

        function calcularTextoPlazo(limiteStr) {
            if (!limiteStr || !/^\d{2}\/\d{2}\/\d{4}$/.test(limiteStr)) return escH(limiteStr || 'Por definir');
            var p = limiteStr.split('/');
            var fLim = new Date(parseInt(p[2], 10), parseInt(p[1], 10) - 1, parseInt(p[0], 10));
            var hoy = new Date(); hoy.setHours(0, 0, 0, 0);
            var diff = Math.round((fLim - hoy) / 86400000);
            var extra = diff > 0 ? ' (En ' + diff + ' días)' : (diff === 0 ? ' (Vence hoy)' : ' (Hace ' + Math.abs(diff) + ' días)');
            return escH(limiteStr + extra);
        }

        function enriquecerVistaResumen(asunto) {
            if (!asunto) return;
            var matTop = document.getElementById('lblBadgeMateriaTop');
            if (matTop) matTop.textContent = 'Materia: ' + (asunto.materia || 'General');

            var valCp = document.getElementById('valContraparte');
            if (valCp) {
                var htmlCp = '<div>' + escH(asunto.contraparte || 'No aplica / Sin contraparte') + '</div>';
                if (asunto.abogadoContra) {
                    var partesAbg = String(asunto.abogadoContra).split('|');
                    htmlCp += '<div style="font-size:.76rem;color:#0A54A9;font-weight:700;margin-top:2px;">Abg. Patrocinador: ' + escH(partesAbg[0].trim()) + '</div>';
                }
                valCp.innerHTML = htmlCp;
            }

            var contC = document.getElementById('containerContactos');
            if (contC && Array.isArray(asunto.contactos)) {
                var hc = '';
                for (var i = 0; i < asunto.contactos.length; i++) {
                    var c = asunto.contactos[i];
                    var esCli = (c.rol && c.rol.indexOf('Cliente') === 0);
                    var ini = obtenerInicialesContraparte(c.nombre);
                    var abgRaw = c.abogado || (!esCli ? (asunto.abogadoContra || '') : '');
                    var abgNom = '', abgEst = '';
                    if (abgRaw) {
                        var sp = String(abgRaw).split('|');
                        abgNom = (sp[0] || '').trim();
                        abgEst = (sp[1] || '').trim();
                    }
                    hc += '<div class="cp-card-v2' + (esCli ? '' : ' is-contra') + '">' +
                        '<div class="cp-head-v2"><div class="cp-left-v2">' +
                        '<span class="cp-av-v2" style="background:' + (esCli ? '#0f766e' : '#e11d48') + ';">' + escH(ini) + '</span>' +
                        '<div style="min-width:0;"><div style="font-weight:800;font-size:.84rem;color:#0f172a;">' + escH(c.nombre) + '</div>' +
                        '<div style="font-size:.75rem;color:#0A54A9;">' + escH(c.email || 'Sin datos de contacto') + '</div></div></div>' +
                        '<div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">' +
                        '<span class="' + (esCli ? 'cp-pill-cli' : 'cp-pill-con') + '">' + (esCli ? 'Cliente' : escH(c.rol || 'Contraparte')) + '</span>' +
                        (!esCli ? '<span role="button" tabindex="0" onclick="abrirModalAgregarContraparte(true)" style="background:#ffffff;color:#0f4c81;border:1px solid #cbd5e1;border-radius:9999px;padding:2px 9px;font-size:.7rem;font-weight:700;cursor:pointer;">Editar</span>' : '') +
                        '</div></div>' +
                        (!esCli && abgNom ? '<div class="cp-abg-box"><div style="font-size:.7rem;color:#64748b;">Abogado contraparte:</div><div style="font-weight:800;color:#0f172a;">' + escH(abgNom) + '</div>' + (abgEst ? '<div style="font-size:.72rem;color:#64748b;">' + escH(abgEst) + '</div>' : '') + '</div>' : '') +
                        '</div>';
                }
                contC.innerHTML = hc || '<div style="color:#94a3b8;font-size:.82rem;">Sin contactos registrados.</div>';
            }

            var relC = document.getElementById('containerRelacionados');
            if (relC && Array.isArray(asunto.relacionados)) {
                var hr = '';
                for (var j = 0; j < asunto.relacionados.length; j++) {
                    var r = asunto.relacionados[j];
                    hr += '<div class="related-item" style="padding:10px 6px;border-bottom:1px solid #f1f5f9;">' +
                        '<div class="related-left"><span class="related-dot" style="background:' + (r.dot || '#2563eb') + ';"></span>' +
                        '<div><div><strong style="font-size:.8rem;color:#0f172a;">' + escH(r.id) + '</strong> <span style="font-size:.8rem;color:#334155;">' + escH(r.titulo) + '</span></div>' +
                        '<span class="rel-tag-pill">' + escH(r.tipo || 'Asunto vinculado') + '</span></div></div>' +
                        '<span class="badge-estado ' + (r.estadoClass || 'badge-activo') + '">' + escH(r.estado || 'ACTIVO') + '</span></div>';
                }
                relC.innerHTML = hr || '<div style="color:#94a3b8;font-size:.82rem;padding:8px 4px;">No hay asuntos vinculados.</div>';
                var relTab = document.getElementById('containerRelacionadosTab');
                if (relTab) relTab.innerHTML = relC.innerHTML;
            }

            var ultC = document.getElementById('containerUltimaActividad');
            if (ultC) {
                var b0 = (asunto.bitacora && asunto.bitacora.length) ? asunto.bitacora[0] : null;
                var boxAct = b0
                    ? '<div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:12px 14px;margin-bottom:12px;">' +
                      '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;">' +
                      '<span style="font-size:.72rem;font-weight:800;color:#0A54A9;">Actuación ' + escH(asunto.materia || 'Legal') + '</span>' +
                      '<span style="font-size:.72rem;color:#64748b;font-weight:600;">' + escH(b0.fecha || '') + '</span></div>' +
                      '<div style="font-size:.82rem;font-weight:800;color:#0f172a;margin-bottom:3px;">' + escH((b0.desc || '').substring(0, 72)) + '</div>' +
                      '<div style="font-size:.76rem;color:#475569;line-height:1.4;">' + escH(b0.desc || '') + '</div></div>'
                    : '<div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:12px 14px;margin-bottom:12px;font-size:.8rem;color:#64748b;">Sin actuaciones registradas en bitácora.</div>';
                ultC.innerHTML = boxAct +
                    '<div style="display:flex;justify-content:space-between;align-items:center;">' +
                    '<span style="font-size:.78rem;color:#64748b;font-weight:600;">Próximo plazo de entrega:</span>' +
                    '<span style="background:#fff1f2;border:1px solid #fecdd3;color:#be123c;font-size:.75rem;font-weight:800;padding:4px 10px;border-radius:8px;">' + calcularTextoPlazo(asunto.limite) + '</span></div>';
            }
        }

        window.addEventListener('DOMContentLoaded', function () {
            if (typeof window.cargarAsunto === 'function') {
                var _origCargar = window.cargarAsunto;
                window.cargarAsunto = function (id) {
                    window.CURRENT_ASUNTO_ID = id;
                    _origCargar(id);
                    var fk = Object.keys(ASUNTOS_DB)[0];
                    var a = ASUNTOS_DB[id] || (fk ? ASUNTOS_DB[fk] : null);
                    enriquecerVistaResumen(a);
                    CORREOS_STATE.selId = 0;
                    CORREOS_STATE.items = [];
                    cargarCorreosExpediente();
                    cargarDocumentosExpediente();
                    cargarPapelesPendientes();
                };
                var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
                var fk0 = Object.keys(ASUNTOS_DB)[0];
                enriquecerVistaResumen(ASUNTOS_DB[cur] || (fk0 ? ASUNTOS_DB[fk0] : null));
            }

            window.abrirModalAgregarContraparte = function (esEdicion) {
                var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
                var asuntoAct = ASUNTOS_DB[currentExpKey] || null;
                var old = document.getElementById('modalCpV2Bg');
                if (old && old.parentNode) old.parentNode.removeChild(old);
                var bg = document.createElement('div');
                bg.id = 'modalCpV2Bg';
                bg.className = 'legal-modal-overlay is-active';
                bg.style.zIndex = '99999';
                bg.innerHTML =
                    '<div class="fmodal-card">' +
                    '<div class="fmodal-head"><h3>' + (esEdicion ? 'Editar Contraparte / Contacto' : 'Agregar Contraparte / Contacto') + '</h3><button type="button" class="fmodal-close" id="btnCpV2Close">&times;</button></div>' +
                    '<div class="fmodal-body">' +
                    '<div><label class="fmodal-lbl">Tipo de participación</label>' +
                    '<input type="hidden" id="cpV2Tipo" value="Contraparte" />' +
                    '<div id="cpV2TipoWrap" style="position:relative;">' +
                    '  <div id="cpV2TipoBtn" class="fmodal-inp" role="button" tabindex="0" style="display:flex;align-items:center;justify-content:space-between;cursor:pointer;background:#fff;"><span id="cpV2TipoLbl">Contraparte</span><span style="font-size:10px;color:#64748b;">▼</span></div>' +
                    '  <div id="cpV2TipoMenu" style="display:none;position:absolute;left:0;right:0;top:42px;background:#fff;border:1px solid #cbd5e1;border-radius:10px;box-shadow:0 10px 25px rgba(15,23,42,.16);z-index:200;padding:6px;max-height:210px;overflow-y:auto;">' +
                    '    <input type="text" id="cpV2TipoBusca" class="fmodal-inp" style="height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar participación..." />' +
                    '    <div id="cpV2TipoItems">' +
                    ['Contraparte', 'Tercero / Corresponsal', 'Otro (especificar...)'].map(function (op) {
                        return '<div class="cpv2-opt" data-val="' + op + '" style="padding:7px 10px;border-radius:7px;font-size:12.5px;font-weight:600;color:#0f172a;cursor:pointer;">' + op + '</div>';
                    }).join('') +
                    '    </div>' +
                    '  </div>' +
                    '</div>' +
                    '<input id="cpV2TipoOtro" class="fmodal-inp" style="margin-top:6px;display:none;" placeholder="Especificar tipo de participación..." /></div>' +
                    '<div><label class="fmodal-lbl">Nombre o Razón Social *</label><input id="cpV2Nombre" class="fmodal-inp" placeholder="Ej. Comercializadora Centroamericana S.A." /></div>' +
                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                    '<div><label class="fmodal-lbl">Correo electrónico</label><input id="cpV2Correo" type="email" class="fmodal-inp" placeholder="legal@contraparte.cr" /></div>' +
                    '<div><label class="fmodal-lbl">Teléfono *</label><input id="cpV2Tel" class="fmodal-inp" placeholder="+506 2200-1122" /></div></div>' +
                    '<div style="background:#fff1f2;border:1px solid #fecdd3;border-radius:12px;padding:12px 14px;display:flex;flex-direction:column;gap:8px;">' +
                    '<div style="font-size:.68rem;font-weight:800;color:#be123c;letter-spacing:.04em;">ABOGADO DE LA CONTRAPARTE (REQUERIDO EN LITIGIOS/NEGOCIACIÓN)</div>' +
                    '<input id="cpV2Abogado" class="fmodal-inp" placeholder="Nombre del abogado patrocinador (ej. Lic. Andrés Castro)" />' +
                    '<input id="cpV2Estudio" class="fmodal-inp" placeholder="Estudio jurídico / Matrícula profesional" /></div>' +
                    '</div>' +
                    '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnCpV2Cancel">Cancelar</span><span role="button" tabindex="0" class="fmodal-btn-save" id="btnCpV2Save">Guardar</span></div></div>';
                document.body.appendChild(bg);
                function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                document.getElementById('btnCpV2Close').onclick = cerrar;
                document.getElementById('btnCpV2Cancel').onclick = cerrar;
                var tipoBtn = document.getElementById('cpV2TipoBtn');
                var tipoMenu = document.getElementById('cpV2TipoMenu');
                var tipoBusca = document.getElementById('cpV2TipoBusca');
                var tipoOtro = document.getElementById('cpV2TipoOtro');
                tipoBtn.onclick = function (ev) {
                    ev.stopPropagation();
                    var open = tipoMenu.style.display === 'block';
                    tipoMenu.style.display = open ? 'none' : 'block';
                    if (!open) { tipoBusca.value = ''; tipoBusca.dispatchEvent(new Event('input')); tipoBusca.focus(); }
                };
                tipoMenu.onclick = function (ev) { ev.stopPropagation(); };
                tipoBusca.oninput = function () {
                    var q = (tipoBusca.value || '').trim().toLowerCase();
                    tipoMenu.querySelectorAll('.cpv2-opt').forEach(function (el) {
                        el.style.display = (!q || el.textContent.toLowerCase().indexOf(q) >= 0) ? 'block' : 'none';
                    });
                };
                tipoMenu.querySelectorAll('.cpv2-opt').forEach(function (el) {
                    el.onmouseenter = function () { el.style.background = '#f1f5f9'; };
                    el.onmouseleave = function () { el.style.background = ''; };
                    el.onclick = function () {
                        var v = el.getAttribute('data-val');
                        document.getElementById('cpV2Tipo').value = v;
                        document.getElementById('cpV2TipoLbl').textContent = v;
                        tipoOtro.style.display = (v.indexOf('Otro') === 0) ? '' : 'none';
                        if (v.indexOf('Otro') === 0) tipoOtro.focus();
                        tipoMenu.style.display = 'none';
                    };
                });
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                if (esEdicion && asuntoAct) {
                    var cpCard = (asuntoAct.contactos || []).find(function (x) { return !x.rol || x.rol.indexOf('Cliente') !== 0; });
                    document.getElementById('cpV2Nombre').value = (cpCard && cpCard.nombre) || asuntoAct.contraparte || '';
                    var rawEmailTel = (cpCard && cpCard.email) ? String(cpCard.email) : '';
                    var partesEt = rawEmailTel.split('·').map(function (p) { return p.trim(); }).filter(Boolean);
                    var corPre = '', telPre = '';
                    partesEt.forEach(function (p) { if (p.indexOf('@') >= 0 && !corPre) corPre = p; else if (!telPre) telPre = p; });
                    document.getElementById('cpV2Correo').value = corPre;
                    document.getElementById('cpV2Tel').value = telPre;
                    var rawAbg = (cpCard && cpCard.abogado) || asuntoAct.abogadoContra || '';
                    var partesAbg = String(rawAbg).split('|');
                    document.getElementById('cpV2Abogado').value = (partesAbg[0] || '').trim();
                    document.getElementById('cpV2Estudio').value = (partesAbg[1] || '').trim();
                    var rolPre = (cpCard && cpCard.rol) ? cpCard.rol : 'Contraparte';
                    if (rolPre === 'Contraparte' || rolPre === 'Tercero / Corresponsal') {
                        document.getElementById('cpV2Tipo').value = rolPre;
                        document.getElementById('cpV2TipoLbl').textContent = rolPre;
                    } else {
                        document.getElementById('cpV2Tipo').value = 'Otro (especificar...)';
                        document.getElementById('cpV2TipoLbl').textContent = 'Otro (especificar...)';
                        tipoOtro.style.display = '';
                        tipoOtro.value = rolPre;
                    }
                }
                document.getElementById('btnCpV2Save').onclick = function () {
                    var tipoSel = document.getElementById('cpV2Tipo').value;
                    var tipoFinal = (tipoSel.indexOf('Otro') === 0) ? tipoOtro.value.trim() : tipoSel;
                    var nom = document.getElementById('cpV2Nombre').value.trim();
                    var cor = document.getElementById('cpV2Correo').value.trim();
                    var tel = document.getElementById('cpV2Tel').value.trim();
                    var abg = document.getElementById('cpV2Abogado').value.trim();
                    var est = document.getElementById('cpV2Estudio').value.trim();
                    if (tipoSel.indexOf('Otro') === 0 && tipoFinal.length < 2) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Tipo requerido', text: 'Especifica el tipo de participación (mínimo 2 caracteres).' });
                        return;
                    }
                    if (nom.length < 3) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Nombre inválido', text: 'Ingresa el nombre o razón social (mínimo 3 caracteres).' });
                        return;
                    }
                    if (cor && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(cor)) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'Ingresa un correo electrónico válido (ej. nombre@dominio.com).' });
                        return;
                    }
                    if (!tel || !/^[+\d\s()#-]{7,20}$/.test(tel)) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Teléfono inválido', text: 'Ingresa un número de teléfono válido (7 a 20 dígitos/caracteres).' });
                        return;
                    }
                    if (abg.length < 3) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Abogado requerido', text: 'Ingresa el nombre del abogado patrocinador (mínimo 3 caracteres).' });
                        return;
                    }
                    var abgFull = abg + (est ? ' | ' + est : '');
                    var contacto = (cor ? cor + ' · ' : '') + tel;
                    fetch('GuardarFichaRelacion.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: esEdicion ? 'editar_contraparte' : 'contraparte', expedienteKey: currentExpKey, nombre: nom, identificacion: 'N/A', abogado: abgFull, contacto: contacto })
                    }).then(function (r) { return r.json(); }).then(function (d) {
                        if (!d || !d.success) {
                            if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo guardar.' });
                            return;
                        }
                        var a = ASUNTOS_DB[currentExpKey];
                        if (a) {
                            a.contraparte = nom;
                            a.abogadoContra = abgFull;
                            a.contactos = a.contactos.filter(function (x) { return x.rol && x.rol.indexOf('Cliente') === 0; });
                            a.contactos.push({ icon: '⚖️', nombre: nom, rol: tipoFinal, email: contacto, abogado: abgFull });
                            window.cargarAsunto(currentExpKey);
                        }
                        cerrar();
                        if (window.Swal) Swal.fire({ icon: 'success', title: 'Contraparte guardada', timer: 1400, showConfirmButton: false });
                    });
                };
            };

            window.abrirModalVincular = function () {
                var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
                var old = document.getElementById('modalVincV2Bg');
                if (old && old.parentNode) old.parentNode.removeChild(old);
                var opts = '';
                var firstItem = null;
                for (var k in ASUNTOS_DB) {
                    if (!Object.prototype.hasOwnProperty.call(ASUNTOS_DB, k) || k === currentExpKey) continue;
                    var it = ASUNTOS_DB[k];
                    if (!firstItem) firstItem = it;
                    opts += '<option value="' + escH(k) + '">' + escH((it.codigo || k) + ' · ' + it.titulo + ' (' + it.pais + ')') + '</option>';
                }
                var bg = document.createElement('div');
                bg.id = 'modalVincV2Bg';
                bg.className = 'legal-modal-overlay is-active';
                bg.style.zIndex = '99999';
                bg.innerHTML =
                    '<div class="fmodal-card">' +
                    '<div class="fmodal-head"><h3>Vincular Asunto Relacionado</h3><button type="button" class="fmodal-close" id="btnVincV2Close">&times;</button></div>' +
                    '<div class="fmodal-body">' +
                    '<div><label class="fmodal-lbl">Motivo del vínculo *</label><input type="text" id="vincV2Motivo" class="fmodal-inp" maxlength="150" autocomplete="off" placeholder="Ej. Juicio e incidente procesal, misma compañía, adenda..." /></div>' +
                    '<div><label class="fmodal-lbl">Seleccionar expediente existente</label><select id="vincV2Sel" class="fmodal-inp">' + opts + '</select></div>' +
                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                    '<div><label class="fmodal-lbl">Código Expediente</label><input id="vincV2Cod" class="fmodal-inp" readonly value="' + escH(firstItem ? (firstItem.codigo || firstItem.id) : '') + '" style="background:#f8fafc;" /></div>' +
                    '<div><label class="fmodal-lbl">País</label><input id="vincV2Pais" class="fmodal-inp" readonly value="' + escH(firstItem ? firstItem.pais : '') + '" style="background:#f8fafc;" /></div></div>' +
                    '<div><label class="fmodal-lbl">Título del Expediente *</label><input id="vincV2Tit" class="fmodal-inp" readonly value="' + escH(firstItem ? firstItem.titulo : '') + '" style="background:#f8fafc;" /></div>' +
                    '</div>' +
                    '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnVincV2Cancel">Cancelar</span><span role="button" tabindex="0" class="fmodal-btn-save" id="btnVincV2Save">Vincular</span></div></div>';
                document.body.appendChild(bg);
                var selEl = document.getElementById('vincV2Sel');
                if (selEl) {
                    selEl.onchange = function () {
                        var d = ASUNTOS_DB[this.value];
                        if (!d) return;
                        document.getElementById('vincV2Cod').value = d.codigo || d.id;
                        document.getElementById('vincV2Pais').value = d.pais || '';
                        document.getElementById('vincV2Tit').value = d.titulo || '';
                    };
                }
                function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                document.getElementById('btnVincV2Close').onclick = cerrar;
                document.getElementById('btnVincV2Cancel').onclick = cerrar;
                document.getElementById('btnVincV2Save').onclick = function () {
                    var destKey = selEl ? selEl.value : '';
                    if (!destKey) { cerrar(); return; }
                    var dest = ASUNTOS_DB[destKey];
                    var motTxt = (document.getElementById('vincV2Motivo').value || '').trim();
                    if (!motTxt) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Motivo requerido', text: 'Escribe el motivo del vínculo.' });
                        return;
                    }
                    var mot = motTxt + (dest && dest.pais ? ' · ' + dest.pais : '');
                    fetch('GuardarFichaRelacion.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'vincular', expedienteKey: currentExpKey, destinoKey: destKey, tipoVinculo: mot, nota: mot })
                    }).then(function (r) { return r.json(); }).then(function (d) {
                        cerrar();
                        if (!d || !d.success) {
                            if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo vincular.' });
                            return;
                        }
                        var a = ASUNTOS_DB[currentExpKey];
                        if (a && dest) {
                            a.relacionados.push({ dot: '#2563eb', id: dest.codigo || destKey, titulo: dest.titulo, tipo: mot, estado: dest.estado, estadoClass: dest.estadoClass });
                            window.cargarAsunto(currentExpKey);
                        }
                        if (window.Swal) Swal.fire({ icon: 'success', title: 'Asunto vinculado', timer: 1400, showConfirmButton: false });
                    });
                };
            };
        });
    })();

    setTimeout(cargarDocumentosExpediente, 250);

    var CC_ASUNTO_STATE = { rutaBase: '', rutaActual: '' };

    function ccAsuntoEsc(s) {
        return String(s || '').replace(/[&<>"']/g, function (m) {
            return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m];
        });
    }

    function obtenerClienteAsuntoActual() {
        var expId = obtenerExpIdDoc();
        var key = 'EXP-' + expId;
        if (typeof ASUNTOS_DB === 'object' && ASUNTOS_DB && ASUNTOS_DB[key]) {
            return ASUNTOS_DB[key].cliente || ASUNTOS_DB[key].titulo || '';
        }
        return '';
    }

    function cargarCarpetaVinculadaAsunto(subRuta) {
        var expId = obtenerExpIdDoc();
        var body = document.getElementById('ccAsuntoBody');
        var badge = document.getElementById('ccAsuntoBadge');
        var acc = document.getElementById('ccAsuntoAcciones');
        if (!expId || !body) return;

        var url = subRuta
            ? ('CarpetasCompartidasOperacion.ashx?accion=listar&ruta=' + encodeURIComponent(subRuta))
            : ('CarpetasCompartidasOperacion.ashx?accion=listar_por_asunto&expedienteId=' + expId);

        fetch(url, { credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) return;
                if (!subRuta && !res.vinculada) {
                    CC_ASUNTO_STATE.rutaBase = '';
                    CC_ASUNTO_STATE.rutaActual = '';
                    if (badge) badge.style.display = 'none';
                    if (acc) acc.innerHTML = '<button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta compartida</button>';
                    body.innerHTML = '<div style="text-align:center; padding:12px; font-size:13px; color:#64748b;">Este asunto aún no tiene una carpeta compartida vinculada. Haz clic en <strong>🔗 Vincular carpeta compartida</strong> para asociar la carpeta del cliente.</div>';
                    return;
                }

                if (!subRuta) {
                    CC_ASUNTO_STATE.rutaBase = res.rutaVinculada || '';
                    CC_ASUNTO_STATE.rutaActual = res.rutaVinculada || '';
                } else {
                    CC_ASUNTO_STATE.rutaActual = res.rutaActual || subRuta;
                }

                if (badge) badge.style.display = 'inline-flex';
                if (acc) {
                    acc.innerHTML =
                        '<button type="button" class="btn-card-action" onclick="document.getElementById(\'ccAsuntoFileInp\').click()">＋ Subir aquí</button>' +
                        '<input id="ccAsuntoFileInp" type="file" multiple style="display:none" onchange="subirArchivoCarpetaVinculada(this.files); this.value=\'\';" />' +
                        '<button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">Cambiar carpeta</button>' +
                        '<button type="button" class="btn-card-action" style="color:#dc2626 !important; border-color:#fecaca !important;" onclick="desvincularCarpetaAsunto()">Desvincular</button>';
                }

                if (res.noEncontrada) {
                    body.innerHTML = '<div style="font-size:13px; color:#b45309;">La carpeta vinculada (<strong>' + ccAsuntoEsc(CC_ASUNTO_STATE.rutaBase) + '</strong>) aún no existe o no está sincronizada.</div>';
                    return;
                }

                var html = '<div style="display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:8px; margin-bottom:10px; font-size:12.5px;">' +
                    '<div>📁 <strong>' + ccAsuntoEsc(CC_ASUNTO_STATE.rutaActual) + '</strong></div>' +
                    (CC_ASUNTO_STATE.rutaActual !== CC_ASUNTO_STATE.rutaBase
                        ? '<button type="button" class="btn-card-action" onclick="cargarCarpetaVinculadaAsunto(\'\')">← Volver a carpeta vinculada</button>'
                        : '') +
                    '</div>';

                var carpetas = res.carpetas || [];
                var archivos = res.archivos || [];
                if (!carpetas.length && !archivos.length) {
                    html += '<div style="text-align:center; padding:18px; font-size:13px; color:#64748b; border:1px dashed #cbd5e1; border-radius:10px;">Esta carpeta está vacía.</div>';
                    body.innerHTML = html;
                    return;
                }

                html += '<table class="docs-table"><thead><tr><th>Nombre</th><th>Modificado</th><th>Tamaño</th><th>Acciones</th></tr></thead><tbody>';
                carpetas.forEach(function (c) {
                    var rEsc = ccAsuntoEsc(c.ruta).replace(/'/g, "\\'");
                    html += '<tr><td><a href="javascript:void(0)" style="font-weight:600; color:#0f172a; text-decoration:none;" onclick="cargarCarpetaVinculadaAsunto(\'' + rEsc + '\')">📁 ' + ccAsuntoEsc(c.nombre) + '</a></td>' +
                        '<td>' + ccAsuntoEsc(c.modificado) + '</td><td>—</td>' +
                        '<td><button type="button" class="btn-card-action" onclick="cargarCarpetaVinculadaAsunto(\'' + rEsc + '\')">Abrir</button></td></tr>';
                });
                archivos.forEach(function (a) {
                    var urlDesc = 'CarpetasCompartidasOperacion.ashx?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
                    var urlVer = 'CarpetasCompartidasOperacion.ashx?accion=descargar&inline=1&ruta=' + encodeURIComponent(a.ruta);
                    var esPdfImg = (a.extension === '.pdf' || a.extension === '.png' || a.extension === '.jpg' || a.extension === '.jpeg');
                    html += '<tr><td>' + ccAsuntoEsc(a.nombre) + '</td><td>' + ccAsuntoEsc(a.modificado) + '</td><td>' + ccAsuntoEsc(a.tamanoTexto) + '</td>' +
                        '<td style="white-space:nowrap;">' +
                        (esPdfImg ? '<a class="btn-card-action" href="' + urlVer + '" target="_blank">Ver</a> ' : '') +
                        '<a class="btn-card-action" href="' + urlDesc + '">Descargar</a>' +
                        '</td></tr>';
                });
                html += '</tbody></table>';
                body.innerHTML = html;
            });
    }

    function abrirModalVincularCarpeta() {
        var old = document.getElementById('modalVincularCarpetaBg');
        if (old) old.remove();
        var cliente = obtenerClienteAsuntoActual();

        var modal = document.createElement('div');
        modal.id = 'modalVincularCarpetaBg';
        modal.style.cssText = 'position:fixed;inset:0;background:rgba(15,23,42,.55);display:flex;align-items:center;justify-content:center;padding:18px;z-index:10050;';
        modal.innerHTML =
            '<div style="background:#fff;border-radius:16px;width:100%;max-width:580px;padding:18px 20px;box-shadow:0 20px 50px rgba(15,23,42,.25);">' +
            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;">' +
            '<div><h3 style="margin:0;font-size:16px;font-weight:800;color:#0F315F;">Vincular carpeta compartida</h3>' +
            '<div style="font-size:12px;color:#64748b;">Cliente actual: <strong>' + ccAsuntoEsc(cliente || 'Sin cliente') + '</strong></div></div>' +
            '<button type="button" class="btn-card-action" onclick="document.getElementById(\'modalVincularCarpetaBg\').remove()">Cerrar</button>' +
            '</div>' +
            '<input id="inpBuscarCarpetaAsunto" type="text" placeholder="Buscar carpeta en \\\\servidor\\\\servidor..." style="width:100%;box-sizing:border-box;padding:8px 12px;border:1px solid #cbd5e1;border-radius:10px;font-size:13px;margin-bottom:10px;" />' +
            '<div id="listaCarpetasVincular" style="max-height:320px;overflow-y:auto;border:1px solid #e2e8f0;border-radius:10px;">' +
            '<div style="padding:20px;text-align:center;font-size:13px;color:#64748b;">Buscando carpetas...</div></div></div>';
        modal.onclick = function (e) { if (e.target === modal) modal.remove(); };
        document.body.appendChild(modal);

        var timer = null;
        var cargarLista = function () {
            var q = (document.getElementById('inpBuscarCarpetaAsunto').value || '').trim();
            fetch('CarpetasCompartidasOperacion.ashx?accion=buscar_carpetas&q=' + encodeURIComponent(q) + '&cliente=' + encodeURIComponent(cliente), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    var box = document.getElementById('listaCarpetasVincular');
                    if (!box) return;
                    if (!res || !res.ok || !res.carpetas || !res.carpetas.length) {
                        box.innerHTML = '<div style="padding:20px;text-align:center;font-size:13px;color:#64748b;">No se encontraron carpetas coincidentes.</div>';
                        return;
                    }
                    box.innerHTML = res.carpetas.map(function (c) {
                        var rEsc = ccAsuntoEsc(c.ruta).replace(/'/g, "\\'");
                        return '<div style="display:flex;justify-content:space-between;align-items:center;gap:10px;padding:9px 12px;border-bottom:1px solid #f1f5f9;">' +
                            '<div style="min-width:0;">' +
                            (c.sugerida ? '<span style="display:inline-block;margin-bottom:2px;padding:1px 7px;border-radius:9999px;font-size:10.5px;font-weight:700;background:#fef3c7;color:#92400e;">Sugerida para este cliente</span><br/>' : '') +
                            '<span style="font-size:12.5px;font-weight:600;color:#0f172a;word-break:break-word;">📁 ' + ccAsuntoEsc(c.ruta) + '</span>' +
                            '</div>' +
                            '<button type="button" class="btn-card-action" style="flex-shrink:0;" onclick="vincularCarpetaAlAsunto(\'' + rEsc + '\')">Vincular</button>' +
                            '</div>';
                    }).join('');
                });
        };
        document.getElementById('inpBuscarCarpetaAsunto').oninput = function () {
            clearTimeout(timer);
            timer = setTimeout(cargarLista, 220);
        };
        cargarLista();
    }

    function vincularCarpetaAlAsunto(rutaRelativa) {
        var expId = obtenerExpIdDoc();
        fetch('CarpetasCompartidasOperacion.ashx', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json; charset=utf-8' },
            credentials: 'same-origin',
            body: JSON.stringify({ accion: 'vincular_asunto', expedienteId: expId, rutaRelativa: rutaRelativa })
        }).then(function (r) { return r.json(); }).then(function (res) {
            if (!res || !res.ok) {
                Swal.fire('Error', (res && res.mensaje) ? res.mensaje : 'No se pudo vincular.', 'error');
                return;
            }
            var m = document.getElementById('modalVincularCarpetaBg');
            if (m) m.remove();
            Swal.fire({ icon: 'success', title: 'Carpeta vinculada', timer: 1400, showConfirmButton: false });
            cargarCarpetaVinculadaAsunto('');
        });
    }

    function desvincularCarpetaAsunto() {
        Swal.fire({
            icon: 'warning',
            title: '¿Desvincular carpeta compartida?',
            text: 'Los archivos en \\\\servidor\\\\servidor no se eliminarán.',
            showCancelButton: true,
            confirmButtonText: 'Sí, desvincular',
            cancelButtonText: 'Cancelar'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch('CarpetasCompartidasOperacion.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'desvincular_asunto', expedienteId: obtenerExpIdDoc() })
            }).then(function (x) { return x.json(); }).then(function (res) {
                if (res && res.ok) cargarCarpetaVinculadaAsunto('');
            });
        });
    }

    function subirArchivoCarpetaVinculada(files) {
        if (!files || !files.length || !CC_ASUNTO_STATE.rutaActual) return;
        var fd = new FormData();
        fd.append('ruta', CC_ASUNTO_STATE.rutaActual);
        for (var i = 0; i < files.length; i++) fd.append('archivos', files[i]);
        Swal.fire({ title: 'Subiendo archivo(s)...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
        fetch('CarpetasCompartidasOperacion.ashx?accion=subir', { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) { Swal.fire('Error', (res && res.mensaje) || 'No se pudo subir.', 'error'); return; }
                Swal.fire({ icon: 'success', title: 'Archivo subido y listo para sincronizar', timer: 1400, showConfirmButton: false });
                cargarCarpetaVinculadaAsunto(CC_ASUNTO_STATE.rutaActual);
            });
    }

    setTimeout(function () { cargarCarpetaVinculadaAsunto(''); }, 350);
</script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container crm-pilot-case">

    <!-- TOPBAR / CABECERA DEL ASUNTO DINÁMICO -->
    <div class="ficha-header">
        <div class="ficha-title-wrap">
            <div class="ficha-title-row">
                <a href="Asuntos.aspx" class="btn-back-link" title="Volver al listado de asuntos">←</a>
                <h1 class="ficha-title" id="lblTituloAsunto">A-008 - Escrito de contestación de demanda</h1>
                <span class="badge-estado badge-urgente" id="lblBadgeEstado">Urgente</span>
                <span class="badge-materia-top" id="lblBadgeMateriaTop">Materia: General</span>
            </div>
            <p class="ficha-subtitle" id="lblSubtituloAsunto">
                <span>🇪🇨 <strong>Local · Ecuador</strong></span>
                <span>•</span>
                <span>Entidad / Judicatura: <strong id="lblSubEntidad">Unidad Judicial Civil de Pichincha</strong></span>
                <span>•</span>
                <span>N° Trámite / Proceso: <strong id="lblSubProceso">CIV-17304-2026-0881</strong></span>
            </p>
            <div class="ficha-selector-asunto">
                <label for="selCambiarAsunto">Cambiar de asunto</label>
                <select id="selCambiarAsunto" class="select-filter"></select>
            </div>
        </div>
        <div class="ficha-actions">
            <button type="button" class="btn-secondary-action" onclick="var k=window.CURRENT_ASUNTO_ID||'';var a=ASUNTOS_DB[k];window.location.href='Calendario.aspx?asunto='+encodeURIComponent(a?a.codigo:'')+'&abrir=MEETING';"><svg width="14" height="14" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;margin-right:5px;"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>Agendar Reunión / Plazo</button>
            <button type="button" class="btn-client-summary" onclick="abrirModalResumenCliente()" title="Generar resumen para cliente">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>Generar resumen cliente
            </button>
            <button type="button" class="btn-secondary-action" onclick="exportarExpedienteZip()" title="Descargar expediente completo en ZIP (documentos, bitácora, tareas y correos)"><svg width="14" height="14" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;margin-right:5px;"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>Exportar ZIP</button>
            <button type="button" class="btn-secondary-action" onclick="abrirModalEditarAsunto()"><svg width="14" height="14" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg>Editar</button>
        </div>
    </div>

    <!-- NAVEGACIÓN POR PESTAÑAS (PUNTO 2.2) -->
    <div class="ficha-tabs-nav" id="fichaTabs">
        <button type="button" class="ficha-tab-btn active" data-tab="tab-resumen"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/></svg>Resumen</button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-documentos"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/></svg>Documentos <span class="tab-badge" id="badgeDocs">2</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-tareas"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><rect x="3" y="4" width="18" height="16" rx="2"/><polyline points="8 12 11 15 16 9"/></svg>Tareas <span class="tab-badge" id="badgeTareas">1</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-bitacora"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"/></svg>Bitácora <span class="tab-badge" id="badgeBitacora">2</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-correos"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><rect x="2" y="4" width="20" height="16" rx="2"/><polyline points="22 6 12 13 2 6"/></svg>Correos <span class="tab-badge" id="badgeCorreos">0</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-reuniones"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg>Reuniones <span class="tab-badge" id="badgeReuniones">0</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-relacionados"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><circle cx="8" cy="12" r="4"/><circle cx="16" cy="12" r="4"/></svg>Relacionados <span class="tab-badge" id="badgeRelacionados">1</span></button>
        <button type="button" class="ficha-tab-btn" data-tab="tab-biblioteca" onclick="cargarBibliotecaAsunto()"><svg width="15" height="15" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-2px;margin-right:5px;"><path d="M12 3v18"/><path d="M5 7h14"/><path d="M3 14l2-7 2 7a2 2 0 0 1-4 0z"/><path d="M17 14l2-7 2 7a2 2 0 0 1-4 0z"/></svg>Biblioteca Jurídica <span class="tab-badge" id="badgeBiblioteca">0</span></button>
    </div>

    <!-- ================= PESTAÑA 1: RESUMEN ================= -->
    <div id="tab-resumen" class="tab-pane active">
        <div class="ficha-main-grid">

            <!-- COLUMNA IZQUIERDA: INFORMACIÓN GENERAL -->
            <div class="panel-card">
                <div class="panel-card-header">
                    <h2><svg width="16" height="16" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-3px;margin-right:6px;"><circle cx="12" cy="12" r="10"/><line x1="12" y1="16" x2="12" y2="12"/><line x1="12" y1="8" x2="12.01" y2="8"/></svg>Información general</h2>
                    <span class="badge-estado badge-urgente" id="cardBadgeEstado">Urgente</span>
                </div>
                <div class="panel-card-body">
                    <div class="info-grid">
                        <span class="info-label">Cliente</span>
                        <span class="info-val" id="valCliente">Pérez &amp; Asociados</span>

                        <span class="info-label">Contraparte y defensa</span>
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
                            <span role="button" tabindex="0" onclick="abrirModalCambiarResponsable()" title="Cambiar responsable" style="margin-left:8px;display:inline-flex;align-items:center;gap:4px;padding:3px 9px;border-radius:7px;border:1px solid #cbd5e1;background:#f8fafc;color:#1d4ed8;font-size:11.5px;font-weight:700;cursor:pointer;user-select:none;">
                                <svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg>
                                Editar
                            </span>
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
                <section class="panel-card ficha-plazo" aria-labelledby="tituloPlazoAsunto">
                    <h2 id="tituloPlazoAsunto">Vencimiento pendiente</h2>
                    <strong id="fichaPlazoFecha"></strong>
                    <span id="fichaPlazoDetalle"></span>
                    <a id="fichaPlazoAgenda" href="Calendario.aspx">Ver en calendario</a>
                </section>
                <section class="panel-card ficha-plazo" id="fichaSeguimientoInternacional" hidden>
                    <h2>Seguimiento internacional</h2>
                    <strong id="fichaSeguimientoPais"></strong>
                    <span id="fichaSeguimientoAvance"></span>
                    <a href="Cumplimiento.aspx">Consultar trámites y corresponsales</a>
                </section>
                <button type="button" class="btn-secondary-action ficha-pendientes-link"
                    onclick="document.querySelector('#fichaTabs [data-tab=tab-documentos]').click(); document.getElementById('containerPapelesPendientes').scrollIntoView({block:'center'});">
                    Ver documentos pendientes de terceros
                </button>
                <!-- CONTRAPARTES Y CONTACTOS -->
                <div class="panel-card">
                    <div class="panel-card-header">
                        <h2><svg width="16" height="16" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-3px;margin-right:6px;"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>Contrapartes y contactos</h2>
                        <button type="button" class="btn-card-action" onclick="abrirModalAgregarContraparte()">＋ Agregar</button>
                    </div>
                    <div class="panel-card-body" id="containerContactos">
                        <!-- Llenado dinámico -->
                    </div>
                </div>

                <!-- ASUNTOS RELACIONADOS -->
                <div class="panel-card">
                    <div class="panel-card-header">
                        <h2><svg width="16" height="16" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-3px;margin-right:6px;"><circle cx="8" cy="12" r="4"/><circle cx="16" cy="12" r="4"/></svg>Asuntos relacionados</h2>
                        <button type="button" class="btn-card-action" onclick="abrirModalVincular()">＋ Vincular</button>
                    </div>
                    <div class="panel-card-body" style="padding: 6px 14px 14px;" id="containerRelacionados">
                        <!-- Llenado dinámico -->
                    </div>
                </div>

                <!-- ÚLTIMA ACTIVIDAD Y VENCIMIENTO -->
                <div class="panel-card">
                    <div class="panel-card-header">
                        <h2><svg width="16" height="16" viewBox="0 0 24 24" fill="#DBEAFE" stroke="#0A54A9" stroke-width="2" style="vertical-align:-3px;margin-right:6px;"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>Última actividad y vencimiento</h2>
                        <span role="button" tabindex="0" class="link-bitacora-go" onclick="irAPestanaBitacora()">Ir a Bitácora →</span>
                    </div>
                    <div class="panel-card-body" id="containerUltimaActividad">
                        <!-- Llenado dinámico -->
                    </div>
                </div>
            </div>

        </div>
    </div>

    <!-- ================= PESTAÑA 2: DOCUMENTOS ================= -->
    <div id="tab-documentos" class="tab-pane">
        <div class="panel-card" style="margin-bottom:16px;">
            <div class="panel-card-header">
                <h2>Papeles Pendientes de Terceros <span id="badgePapelesPend" style="margin-left:6px;background:#FEF3C7;color:#B45309;border-radius:9999px;padding:2px 9px;font-size:11px;font-weight:800;display:none;">0</span></h2>
                <button type="button" class="btn-client-summary" onclick="abrirModalPapelPendiente()">＋ Solicitar papel a tercero</button>
            </div>
            <div class="panel-card-body" style="padding:0;overflow-x:auto;">
                <table class="docs-table w-full table-auto" style="width:100%;table-layout:auto;">
                    <thead>
                        <tr>
                            <th class="px-3 py-2.5" style="padding:10px 10px;">Documento requerido</th>
                            <th class="px-3 py-2.5" style="padding:10px 10px;">Tercero</th>
                            <th class="px-3 py-2.5" style="padding:10px 10px;">Insistir</th>
                            <th class="px-3 py-2.5" style="padding:10px 10px;">Responsable</th>
                            <th class="px-3 py-2.5" style="padding:10px 10px;">Estado</th>
                            <th class="px-3 py-2.5 text-right" style="padding:10px 10px;text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="containerPapelesPendientes">
                        <tr><td colspan="6" style="text-align:center;color:#94a3b8;padding:18px;">Cargando...</td></tr>
                    </tbody>
                </table>
            </div>
        </div>

        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Expediente documental y archivos del asunto</h2>
                <div style="display:flex; gap:8px; flex-wrap:wrap;">
                    <a href="Contratos.aspx" class="btn-card-action">Ir al flujo de contratos</a>
                    <button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta compartida</button>
                    <button type="button" class="btn-client-summary" onclick="abrirModalSubirDoc()">＋ Subir documento</button>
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

        <div class="panel-card" id="panelCarpetaVinculada" style="margin-top:16px;">
            <div class="panel-card-header" style="flex-wrap:wrap; gap:10px;">
                <div style="display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                    <h2>Carpeta compartida vinculada</h2>
                    <span id="ccAsuntoBadge" style="display:none; padding:3px 10px; border-radius:9999px; font-size:12px; font-weight:700; background:#ecfdf5; color:#047857; border:1px solid #a7f3d0;">Sincronizado · \\servidor\servidor</span>
                </div>
                <div id="ccAsuntoAcciones" style="display:flex; gap:8px; flex-wrap:wrap; align-items:center;">
                    <button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta</button>
                </div>
            </div>
            <div class="panel-card-body" id="ccAsuntoBody" style="padding:14px 18px;">
                <div style="font-size:13px; color:#64748b;">Cargando vínculo de carpeta compartida...</div>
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

        <div class="panel-card" id="panelCarpetaVinculada" style="margin-top:16px;">
            <div class="panel-card-header" style="flex-wrap:wrap; gap:10px;">
                <div style="display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                    <h2>Carpeta compartida vinculada</h2>
                    <span id="ccAsuntoBadge" style="display:none; padding:3px 10px; border-radius:9999px; font-size:12px; font-weight:700; background:#ecfdf5; color:#047857; border:1px solid #a7f3d0;">Sincronizado · \\servidor\servidor</span>
                </div>
                <div id="ccAsuntoAcciones" style="display:flex; gap:8px; flex-wrap:wrap; align-items:center;">
                    <button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta</button>
                </div>
            </div>
            <div class="panel-card-body" id="ccAsuntoBody" style="padding:14px 18px;">
                <div style="font-size:13px; color:#64748b;">Cargando vínculo de carpeta compartida...</div>
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA BIBLIOTECA JURÍDICA ================= -->
    <div id="tab-biblioteca" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <div>
                    <h2>Normativa y Jurisprudencia Vinculada</h2>
                    <p style="font-size:0.78rem;color:#64748b;margin:3px 0 0;">Normas, sentencias, tratados o matrices de la Biblioteca Jurídica asociadas a este asunto</p>
                </div>
                <a href="BibliotecaJuridica.aspx" style="display:inline-flex;align-items:center;gap:6px;padding:8px 14px;border-radius:9999px;background:var(--legal-accent,#0f4c81);color:var(--legal-on,#fff);font-size:12px;font-weight:700;text-decoration:none;">Ir a Biblioteca Jurídica →</a>
            </div>
            <div class="panel-card-body" id="contenedorBibliotecaAsunto">
                <div style="color:#64748b;font-size:13px;">Cargando normativa vinculada...</div>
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
                    📄 Ver Resumen para Cliente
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
                        <input type="hidden" id="chkNotaInterna" value="0" />
                        <span role="checkbox" aria-checked="false" tabindex="0" class="privacy-toggle-label" id="lblNotaInterna" onclick="toggleNotaInternaVisual()" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();toggleNotaInternaVisual();}">
                            <span class="privacy-box" aria-hidden="true"><svg viewBox="0 0 24 24"><polyline points="20 6 9 17 4 12"></polyline></svg></span>
                            <span>🔒 Marcar como Nota Interna (oculta en el informe del cliente)</span>
                        </span>
                        <div style="display:flex; gap:10px; align-items:center; flex-wrap:wrap;">
                            <input type="hidden" id="selTipoActuacion" value="" />
                            <div class="tipo-act-group" id="tipoActChips" role="group" aria-label="Tipo de actuación">
                                <span role="button" tabindex="0" class="tipo-act-chip" data-tipo="llamada" onclick="seleccionarTipoActuacion(this, 'llamada')" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();seleccionarTipoActuacion(this,'llamada');}">📞 Llamada</span>
                                <span role="button" tabindex="0" class="tipo-act-chip" data-tipo="reunion" onclick="seleccionarTipoActuacion(this, 'reunion')" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();seleccionarTipoActuacion(this,'reunion');}">🤝 Reunión</span>
                                <span role="button" tabindex="0" class="tipo-act-chip" data-tipo="gestion" onclick="seleccionarTipoActuacion(this, 'gestion')" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();seleccionarTipoActuacion(this,'gestion');}">📄 Gestión / Asunto</span>
                                <span role="button" tabindex="0" class="tipo-act-chip" data-tipo="correo" onclick="seleccionarTipoActuacion(this, 'correo')" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();seleccionarTipoActuacion(this,'correo');}">✉️ Correo</span>
                            </div>
                            <span role="button" tabindex="0" id="btnGuardarBitacora" class="btn-bitacora-save is-disabled" aria-disabled="true" onclick="if(!this.classList.contains('is-disabled')) agregarEntradaBitacora();" onkeydown="if((event.key==='Enter'||event.key===' ')&&!this.classList.contains('is-disabled')){event.preventDefault();agregarEntradaBitacora();}">
                                💾 Guardar en Bitácora
                            </span>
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

        <div class="panel-card" id="panelCarpetaVinculada" style="margin-top:16px;">
            <div class="panel-card-header" style="flex-wrap:wrap; gap:10px;">
                <div style="display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                    <h2>Carpeta compartida vinculada</h2>
                    <span id="ccAsuntoBadge" style="display:none; padding:3px 10px; border-radius:9999px; font-size:12px; font-weight:700; background:#ecfdf5; color:#047857; border:1px solid #a7f3d0;">Sincronizado · \\servidor\servidor</span>
                </div>
                <div id="ccAsuntoAcciones" style="display:flex; gap:8px; flex-wrap:wrap; align-items:center;">
                    <button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta</button>
                </div>
            </div>
            <div class="panel-card-body" id="ccAsuntoBody" style="padding:14px 18px;">
                <div style="font-size:13px; color:#64748b;">Cargando vínculo de carpeta compartida...</div>
            </div>
        </div>
    </div>

    <!-- ================= PESTAÑA 6: REUNIONES ================= -->
    <div id="tab-reuniones" class="tab-pane">
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>Reuniones y audiencias agendadas</h2>
                <button type="button" class="btn-card-action" onclick="var k=window.CURRENT_ASUNTO_ID||'';var a=ASUNTOS_DB[k];window.location.href='Calendario.aspx?asunto='+encodeURIComponent(a?a.codigo:'')+'&abrir=MEETING';"><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" style="vertical-align:-2px;margin-right:4px;"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/><line x1="12" y1="14" x2="12" y2="18"/><line x1="10" y1="16" x2="14" y2="16"/></svg>Agendar reunión</button>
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
            <h3>
                <span style="display:inline-flex;align-items:center;justify-content:center;width:30px;height:30px;border-radius:8px;background:#eff6ff;color:#1d4ed8;">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line></svg>
                </span>
                Informe de Estado para el Cliente
            </h3>
            <button type="button" class="legal-modal-close" onclick="cerrarModalResumenCliente()" title="Cerrar">&times;</button>
        </div>
        <div class="legal-modal-body" id="areaImpresionCliente">

            <div class="client-notice-badge">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#059669" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" style="flex-shrink:0;"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"></path><polyline points="9 12 11 14 15 10"></polyline></svg>
                <span>Filtro de confidencialidad activo: las notas internas y análisis reservados del equipo han sido excluidos automáticamente de este reporte.</span>
            </div>

            <div class="client-report-sheet">
                <div class="client-report-head">
                    <div>
                        <div class="client-report-brand">Numeros-Asesoría Legal y Tributaria</div>
                        <h2 class="client-report-title" id="rptTituloAsunto">Estado del Asunto</h2>
                        <p class="client-report-sub" id="rptSubtitulo">Operación Legal</p>
                    </div>
                    <div class="client-report-date-box">
                        <div style="font-size:0.68rem; font-weight:700; text-transform:uppercase; letter-spacing:0.04em; color:#64748b;">Fecha de emisión</div>
                        <div style="font-weight:700; font-size:0.84rem; color:#0f172a; margin-top:2px;" id="rptFechaEmision">-</div>
                    </div>
                </div>

                <div class="client-report-section-title">Datos del caso</div>
                <div class="client-datos-grid">
                    <div class="client-dato-item">
                        <span class="client-dato-label">Cliente</span>
                        <span class="client-dato-val" id="rptCliente">-</span>
                    </div>
                    <div class="client-dato-item">
                        <span class="client-dato-label">Contraparte</span>
                        <span class="client-dato-val" id="rptContraparte">-</span>
                    </div>
                    <div class="client-dato-item">
                        <span class="client-dato-label">País / Ámbito</span>
                        <span class="client-dato-val" id="rptPais">-</span>
                    </div>
                    <div class="client-dato-item">
                        <span class="client-dato-label">Abogada a cargo</span>
                        <span class="client-dato-val" id="rptResponsable">-</span>
                    </div>
                    <div class="client-dato-item">
                        <span class="client-dato-label">Estado actual</span>
                        <span class="client-dato-val"><span id="rptEstado" style="display:inline-block;padding:2px 10px;border-radius:999px;background:#eff6ff;color:#1d4ed8;font-size:0.78rem;font-weight:700;">-</span></span>
                    </div>
                    <div class="client-dato-item">
                        <span class="client-dato-label">Próximo hito</span>
                        <span class="client-dato-val" id="rptProximoHito">-</span>
                    </div>
                </div>

                <div class="client-report-section-title">Resumen de actuaciones recientes (Públicas)</div>
                <div style="display:flex; flex-direction:column; gap:10px; margin-top:8px;" id="rptBitacoraPublica">
                    <!-- Llenado dinámico -->
                </div>

                <div style="margin-top:22px; padding-top:14px; border-top:1px solid #e2e8f0; font-size:0.74rem; color:#64748b; text-align:center;">
                    Documento generado por Numeros-Asesoría Legal y Tributaria para uso informativo exclusivo del cliente.
                </div>
            </div>

        </div>
        <div class="legal-modal-footer">
            <button type="button" class="btn-secondary-action" onclick="copiarResumenCliente()">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="9" y="9" width="13" height="13" rx="2" ry="2"></rect><path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"></path></svg>
                Copiar para correo
            </button>
            <button type="button" class="btn-client-summary" onclick="imprimirResumenClientePDF()">
                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 6 2 18 2 18 9"></polyline><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"></path><rect x="6" y="14" width="12" height="8"></rect></svg>
                Imprimir / Guardar PDF
            </button>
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
                    Tipo de vinculación:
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
                <select id="selAsuntoDestino" class="select-filter" style="width:100% !important;"></select>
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

<script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
<script>
    // ===== BASE DE DATOS DE ASUNTOS (DATOS ESPECÍFICOS PARA CADA ASUNTO) =====
    var ASUNTOS_DB = {};

    // Función principal para cargar datos del asunto
    function cargarAsunto(id) {
        var normId = (id && /^\d+$/.test(String(id).trim())) ? ('EXP-' + String(id).trim()) : id;
        var firstKey = Object.keys(ASUNTOS_DB)[0]; var asunto = ASUNTOS_DB[normId] || ASUNTOS_DB[id] || (firstKey ? ASUNTOS_DB[firstKey] : null); if (!asunto) return;
        window.CURRENT_ASUNTO_ID = asunto.id;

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
        var plazo = asunto.plazoPendiente;
        document.getElementById('fichaPlazoFecha').textContent = plazo ? plazo.fecha : asunto.limite;
        document.getElementById('fichaPlazoDetalle').textContent = plazo
            ? [plazo.titulo, plazo.confirmado ? 'Confirmado por abogada' : 'Pendiente de confirmación',
                'Titular: ' + (plazo.titular || 'Sin asignar'), 'Suplente: ' + (plazo.suplente || 'Sin asignar')].join(' · ')
            : 'Fecha de la ficha. No hay un plazo pendiente vinculado en el calendario.';
        document.getElementById('tituloPlazoAsunto').textContent = plazo ? 'Plazo pendiente en calendario' : 'Fecha límite del asunto';
        var enlacePlazo = document.getElementById('fichaPlazoAgenda');
        enlacePlazo.textContent = plazo ? 'Abrir plazo agendado' : 'Agendar plazo';
        enlacePlazo.href = plazo ? 'Calendario.aspx?evento=' + encodeURIComponent(plazo.id)
            : 'Calendario.aspx?asunto=' + encodeURIComponent(asunto.codigo || '') + '&abrir=PLAZO';
        document.getElementById('fichaSeguimientoInternacional').hidden = asunto.ambito !== 'Internacional';
        document.getElementById('fichaSeguimientoPais').textContent = asunto.pais;
        var avanceInternacional = asunto.bitacora && asunto.bitacora[0];
        document.getElementById('fichaSeguimientoAvance').textContent = avanceInternacional
            ? 'Última actuación registrada: ' + avanceInternacional.fecha + ' · ' + avanceInternacional.desc
            : 'Sin actuaciones registradas en la bitácora.';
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
        if (contC) {
        contC.innerHTML = '';
        for (var i = 0; i < asunto.contactos.length; i++) {
            var c = asunto.contactos[i];
            var esCliente = (c.rol && c.rol.indexOf('Cliente') === 0);
            var avatarHtml = '<div class="contact-icon-box is-avatar' + (esCliente ? ' is-client' : '') + '">' + obtenerInicialesContraparte(c.nombre) + '</div>';
            var btnEditCp = !esCliente ? '<button type="button" class="btn-card-action" style="margin-left:auto;padding:4px 10px;font-size:11.5px;flex-shrink:0;" onclick="abrirModalAgregarContraparte(true)">Editar</button>' : '';
            contC.innerHTML +=
                '<div class="contact-card-item">' +
                '  ' + avatarHtml +
                '  <div class="contact-info">' +
                '    <div class="contact-name">' + c.nombre + '</div>' +
                '    <div class="contact-role">' + c.rol + '</div>' +
                '    <div class="contact-email">' + c.email + '</div>' +
                '  </div>' +
                '  ' + btnEditCp +
                '</div>';
        }
        }

        // Relacionados
        var relC = document.getElementById('containerRelacionados');
        if (relC) {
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
        }

        // Documentos
        var docC = document.getElementById('containerDocumentos');
        if (docC) {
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
        }

        // Tareas
        var tarC = document.getElementById('containerTareas');
        if (tarC) {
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
        }

        // Bitácora
        renderBitacoraTimeline(asunto.bitacora);

        // Correos
        var corC = document.getElementById('containerCorreos');
        if (corC) {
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
        }

        // Reuniones
        var reuC = document.getElementById('containerReuniones');
        if (reuC) {
        reuC.innerHTML = '';
        if (asunto.reuniones.length === 0) {
            reuC.innerHTML = '<p style="color:#94a3b8;text-align:center;padding:14px;">No hay audiencias o reuniones agendadas.</p>';
        } else {
            for (var x = 0; x < asunto.reuniones.length; x++) {
                var re = asunto.reuniones[x];
                var btnJoin = (re.enlace && String(re.enlace).indexOf('http') === 0)
                    ? '<a href="' + re.enlace + '" target="_blank" style="margin-right:8px;padding:4px 10px;border-radius:7px;background:#0f4c81;color:#fff;font-size:11px;font-weight:700;text-decoration:none;">Unirse ↗</a>'
                    : (re.enlace ? '<span style="font-size:11px;color:#475569;margin-right:8px;">📍 ' + re.enlace + '</span>' : '');
                reuC.innerHTML +=
                    '<div class="contact-card-item">' +
                    '  <div class="contact-icon-box">🤝</div>' +
                    '  <div class="contact-info">' +
                    '    <div class="contact-name">' + re.tit + '</div>' +
                    '    <div class="contact-role">' + re.partes + '</div>' +
                    '    <div class="contact-email">' + re.fecha + '</div>' +
                    '  </div>' +
                    '  <div style="display:flex;align-items:center;gap:4px;">' + btnJoin +
                    '  <span class="badge-estado ' + re.estadoClass + '">' + re.estado + '</span></div>' +
                    '</div>';
            }
        }
        }

        // Relacionados en pestaña tab-relacionados también
        var relCTab = document.getElementById('containerRelacionadosTab');
        if (relCTab && relC) relCTab.innerHTML = relC.innerHTML;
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
                '      <div style="display:flex; gap:8px; align-items:center; flex-wrap:wrap;">' +
                '        <span class="timeline-badge ' + b.badge + '">' + b.badgeText + '</span> ' +
                '        <span style="font-size:0.75rem; color:#94a3b8; font-weight:600;">' + b.fecha + '</span>' +
                '        <span class="timeline-actions">' +
                '          <span role="button" tabindex="0" class="timeline-action-btn" onclick="editarBitacora(' + i + ')" title="Editar"><svg viewBox="0 0 24 24"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg></span>' +
                '          <span role="button" tabindex="0" class="timeline-action-btn is-delete" onclick="eliminarBitacora(' + i + ')" title="Eliminar"><svg viewBox="0 0 24 24"><polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/><path d="M10 11v6"/><path d="M14 11v6"/><path d="M9 6V4a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v2"/></svg></span>' +
                '        </span>' +
                '      </div>' +
                '    </div>' +
                '    <p class="timeline-desc"' + (isInternal ? ' style="color:#7f1d1d;font-weight:500;"' : '') + '>' + b.desc + '</p>' +
                '  </div>' +
                '</div>';
        }
    }

    function obtenerMetaTipoBitacora(tipo, esInterna) {
        var t = (tipo || 'gestion').toLowerCase();
        var node = esInterna ? '🔒' : (t === 'llamada' ? '📞' : (t === 'reunion' ? '🤝' : (t === 'correo' ? '✉️' : '📄')));
        var badge = esInterna ? 'tb-internal' : (t === 'llamada' ? 'tb-call' : (t === 'reunion' ? 'tb-meeting' : 'tb-public'));
        var badgeText = esInterna ? '🔒 Nota interna' : (t === 'llamada' ? '📞 Llamada' : (t === 'reunion' ? '🤝 Reunión' : (t === 'correo' ? '✉️ Correo enviado' : '📄 Gestión / Asunto')));
        return { node: node, badge: badge, badgeText: badgeText, tipoActuacion: t };
    }

    function editarBitacora(idx) {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var asunto = ASUNTOS_DB[currentExpKey];
        if (!asunto || !asunto.bitacora || !asunto.bitacora[idx]) return;
        var item = asunto.bitacora[idx];
        var tipoActual = item.tipoActuacion || (item.badge === 'tb-call' ? 'llamada' : (item.badge === 'tb-meeting' ? 'reunion' : (/correo/i.test(item.badgeText || '') ? 'correo' : 'gestion')));
        var esIntActual = !item.visible;

        if (!window.Swal) return;
        Swal.fire({
            title: 'Editar registro de bitácora',
            html:
                '<div style="text-align:left;display:flex;flex-direction:column;gap:10px;margin-top:6px;">' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Tipo de actuación</label>' +
                '    <select id="swalEditTipo" class="swal2-input" style="width:100%;margin:0;height:38px;font-size:0.85rem;padding:4px 10px;">' +
                '      <option value="llamada"' + (tipoActual === 'llamada' ? ' selected' : '') + '>📞 Llamada</option>' +
                '      <option value="reunion"' + (tipoActual === 'reunion' ? ' selected' : '') + '>🤝 Reunión</option>' +
                '      <option value="gestion"' + (tipoActual === 'gestion' ? ' selected' : '') + '>📄 Gestión / Asunto</option>' +
                '      <option value="correo"' + (tipoActual === 'correo' ? ' selected' : '') + '>✉️ Correo</option>' +
                '    </select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Detalle</label>' +
                '    <textarea id="swalEditDesc" class="swal2-textarea" style="width:100%;margin:0;min-height:90px;font-size:0.85rem;box-sizing:border-box;">' + (item.desc || '').replace(/</g, '&lt;') + '</textarea></div>' +
                '  <label style="display:inline-flex;align-items:center;gap:8px;font-size:0.82rem;font-weight:600;color:#b91c1c;cursor:pointer;">' +
                '    <input type="checkbox" id="swalEditInterna"' + (esIntActual ? ' checked' : '') + ' /> 🔒 Marcar como Nota Interna' +
                '  </label>' +
                '</div>',
            showCancelButton: true,
            confirmButtonText: 'Guardar cambios',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2563eb',
            preConfirm: function () {
                var nuevaDesc = document.getElementById('swalEditDesc').value.trim();
                if (!nuevaDesc) {
                    Swal.showValidationMessage('Ingrese el detalle de la actuación.');
                    return false;
                }
                return {
                    tipo: document.getElementById('swalEditTipo').value,
                    desc: nuevaDesc,
                    esInterna: document.getElementById('swalEditInterna').checked
                };
            }
        }).then(function (res) {
            if (!res.isConfirmed || !res.value) return;
            var meta = obtenerMetaTipoBitacora(res.value.tipo, res.value.esInterna);
            item.tipoActuacion = meta.tipoActuacion;
            item.node = meta.node;
            item.badge = meta.badge;
            item.badgeText = meta.badgeText;
            item.visible = !res.value.esInterna;
            item.desc = res.value.desc;
            renderBitacoraTimeline(asunto.bitacora);

            if (item.bitacoraId) {
                fetch('GuardarBitacora.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({
                        accion: 'editar',
                        bitacoraId: item.bitacoraId,
                        tipoActuacion: res.value.tipo,
                        descripcion: res.value.desc,
                        esNotaInterna: res.value.esInterna
                    })
                }).then(function (r) { return r.json(); }).then(function (d) {
                    if (!d || !d.success) {
                        Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo actualizar el registro.' });
                        return;
                    }
                    Swal.fire({ icon: 'success', title: 'Actualizado', timer: 1600, showConfirmButton: false });
                }).catch(function () {
                    Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
                });
            } else {
                Swal.fire({ icon: 'success', title: 'Actualizado', timer: 1600, showConfirmButton: false });
            }
        });
    }

    function eliminarBitacora(idx) {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var asunto = ASUNTOS_DB[currentExpKey];
        if (!asunto || !asunto.bitacora || !asunto.bitacora[idx]) return;
        var item = asunto.bitacora[idx];

        if (!window.Swal) return;
        Swal.fire({
            icon: 'warning',
            title: '¿Eliminar registro?',
            text: 'Esta acción eliminará la actuación de la bitácora.',
            showCancelButton: true,
            confirmButtonText: 'Sí, eliminar',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#dc2626'
        }).then(function (res) {
            if (!res.isConfirmed) return;
            var bitId = item.bitacoraId;
            asunto.bitacora.splice(idx, 1);
            renderBitacoraTimeline(asunto.bitacora);
            var bdgBit = document.getElementById('badgeBitacora');
            if (bdgBit) bdgBit.textContent = asunto.bitacora.length;

            if (bitId) {
                fetch('GuardarBitacora.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ accion: 'eliminar', bitacoraId: bitId })
                }).then(function (r) { return r.json(); }).then(function (d) {
                    if (!d || !d.success) {
                        Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo eliminar el registro.' });
                        return;
                    }
                    Swal.fire({ icon: 'success', title: 'Registro eliminado correctamente', timer: 1600, showConfirmButton: false });
                }).catch(function () {
                    Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo completar la acción, inténtalo nuevamente.' });
                });
            } else {
                Swal.fire({ icon: 'success', title: 'Registro eliminado correctamente', timer: 1600, showConfirmButton: false });
            }
        });
    }

    function escH(str) {
        return String(str == null ? '' : str)
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    // Modal de Resumen Cliente (Sin notas internas)
    function abrirModalResumenCliente() {
        var id = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'A-001';
        var a = ASUNTOS_DB[id] || ASUNTOS_DB["A-001"];

        var hoy = new Date();
        var mesesLargos = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];
        var fechaHoy = ('0' + hoy.getDate()).slice(-2) + ' ' + mesesLargos[hoy.getMonth()] + ' ' + hoy.getFullYear();

        document.getElementById('rptTituloAsunto').textContent = "Estado del Asunto " + (a.codigo || a.id);
        document.getElementById('rptSubtitulo').textContent = a.titulo + " · Operación " + a.pais;
        document.getElementById('rptFechaEmision').textContent = fechaHoy;
        document.getElementById('rptCliente').textContent = a.cliente;
        document.getElementById('rptContraparte').textContent = a.contraparte;
        document.getElementById('rptPais').textContent = a.pais + " (" + a.ambito + ")";
        document.getElementById('rptResponsable').textContent = a.responsable;
        document.getElementById('rptEstado').textContent = a.estado;
        document.getElementById('rptProximoHito').textContent = a.limite;

        // Bitácora pública depurada (Oculta estrictamente las notas internas)
        var bitC = document.getElementById('rptBitacoraPublica');
        bitC.innerHTML = '';
        var countPublicas = 0;
        for (var i = 0; i < a.bitacora.length; i++) {
            var b = a.bitacora[i];
            if (b.visible !== true) continue; // Solo actuaciones autorizadas para el cliente.
            countPublicas++;

            var etiquetaLimpia = (b.badgeText || 'Actuación').replace(/[\u{1F300}-\u{1FAFF}\u2600-\u27BF]/gu, '').trim();
            if (!etiquetaLimpia) etiquetaLimpia = 'Gestión / Asunto';

            var pillCls = 'client-act-pill';
            var iconSvg = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/></svg>';
            if (b.badge === 'tb-call' || /llamada/i.test(etiquetaLimpia)) {
                pillCls += ' client-act-pill--llamada';
                iconSvg = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72c.127.96.361 1.903.7 2.81a2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.907.339 1.85.573 2.81.7A2 2 0 0 1 22 16.92z"/></svg>';
            } else if (b.badge === 'tb-meeting' || /reuni[oó]n|audiencia/i.test(etiquetaLimpia)) {
                pillCls += ' client-act-pill--reunion';
                iconSvg = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>';
            } else if (/correo/i.test(etiquetaLimpia)) {
                pillCls += ' client-act-pill--correo';
                iconSvg = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z"/><polyline points="22,6 12,13 2,6"/></svg>';
            }

            var autorPublico = (b.autor && !/^(admin|sistema|system)$/i.test(String(b.autor).trim())) ? b.autor : '';
            bitC.innerHTML +=
                '<div class="client-act-card">' +
                '  <div class="client-act-head">' +
                '    <div class="client-act-meta">' +
                '      <span class="' + pillCls + '">' + iconSvg + '<span>' + etiquetaLimpia + '</span></span>' +
                (autorPublico ? '      <span>' + autorPublico + '</span>' : '') +
                '    </div>' +
                '    <span class="client-act-date">' + b.fecha + '</span>' +
                '  </div>' +
                '  <p class="client-act-desc">' + b.desc + '</p>' +
                '</div>';
        }

        if (countPublicas === 0) {
            bitC.innerHTML = '<div style="padding:16px;text-align:center;color:#64748b;background:#f8fafc;border:1px dashed #cbd5e1;border-radius:8px;font-size:0.82rem;">No hay actuaciones públicas registradas para mostrar al cliente.</div>';
        }

        document.getElementById('modalResumenCliente').classList.add('is-active');
    }

    function mapearBadgeClientePdf(raw) {
        var t = String(raw || '').replace(/[\u{1F300}-\u{1FAFF}\u2600-\u27BF]/gu, '').trim().toLowerCase();
        if (/notar/.test(t)) return 'Trámite Notarial';
        if (/doc|recep|escrit|poder/.test(t)) return 'Recepción Doc.';
        if (/correo|llamad|comunic/.test(t)) return 'Comunicación';
        if (/reuni|audienc|coordin/.test(t)) return 'Coordinación';
        return 'Gestión Entidad';
    }

    function imprimirResumenClientePDF() {
        var firstK = Object.keys(ASUNTOS_DB)[0];
        var id = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || firstK || 'A-001';
        var a = ASUNTOS_DB[id] || (firstK ? ASUNTOS_DB[firstK] : null);
        if (!a) return;
        var codAsunto = a.codigo || a.id;
        var hoy = new Date();
        var meses = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];
        var fechaStr = ('0' + hoy.getDate()).slice(-2) + " de " + meses[hoy.getMonth()] + " de " + hoy.getFullYear();
        var refCode = 'INF-' + hoy.getFullYear() + '-' + String(codAsunto).replace(/[^A-Z0-9-]/gi, '').slice(-8);

        var rowsHtml = '';
        var ultimaGestionPub = '';
        var rowIdx = 0;
        for (var i = 0; i < (a.bitacora || []).length; i++) {
            var b = a.bitacora[i];
            if (!b.visible) continue; // Filtro estricto: excluye Notas Internas
            if (!ultimaGestionPub && b.desc) ultimaGestionPub = b.desc;
            var tipoLimpio = mapearBadgeClientePdf(b.badgeText || b.tipo);
            var autorPub = (b.autor && !/^(admin|sistema|system)$/i.test(String(b.autor).trim())) ? b.autor : '';
            var bgRow = (rowIdx % 2 === 1) ? 'background:#F8FAFC;' : 'background:#FFFFFF;';
            rowIdx++;
            rowsHtml +=
                '<tr style="' + bgRow + 'page-break-inside:avoid;">' +
                '  <td style="padding:8px 10px;border-bottom:1px solid #E2E8F0;font-size:11px;color:#475569;white-space:nowrap;vertical-align:top;">' + escH(b.fecha) + '</td>' +
                '  <td style="padding:8px 10px;border-bottom:1px solid #E2E8F0;vertical-align:top;white-space:nowrap;">' +
                '    <span style="display:inline-block;padding:2px 8px;border-radius:9999px;background:#EFF6FF;border:1px solid #BFDBFE;color:#0F315F;font-size:10px;font-weight:700;">' + escH(tipoLimpio) + '</span>' +
                (autorPub ? '<div style="font-size:10px;color:#64748B;margin-top:3px;">' + escH(autorPub) + '</div>' : '') +
                '  </td>' +
                '  <td style="padding:8px 10px;border-bottom:1px solid #E2E8F0;font-size:11.5px;color:#0F172A;line-height:1.45;vertical-align:top;">' + escH(b.desc) + '</td>' +
                '</tr>';
        }
        if (!rowsHtml) {
            rowsHtml = '<tr><td colspan="3" style="padding:16px;text-align:center;color:#64748B;font-size:11.5px;font-style:italic;">No hay actuaciones públicas registradas para mostrar al cliente.</td></tr>';
        }

        var resumenSituacion = (a.descripcion || ('Asunto ' + codAsunto + ' en seguimiento continuo por el área legal.')) +
            (ultimaGestionPub ? (' Última gestión registrada: ' + ultimaGestionPub) : '');

        var printDocHtml = '<!DOCTYPE html>' +
            '<html><head><meta charset="utf-8" />' +
            '<title>Informe Ejecutivo ' + escH(codAsunto) + ' - ' + escH(a.cliente) + '</title>' +
            '<style>' +
            '  @page { size: A4; margin: 14mm 15mm; }' +
            '  * { box-sizing: border-box; }' +
            '  body { font-family: "Inter", "Segoe UI", Arial, sans-serif; color: #0F172A; margin: 0; padding: 0; background: #FFFFFF; -webkit-print-color-adjust: exact; print-color-adjust: exact; }' +
            '  @media print { .no-print { display: none !important; } }' +
            '  .doc-wrap { width: 100%; max-width: 760px; margin: 0 auto; }' +
            '  .header { display: flex; justify-content: space-between; align-items: flex-end; gap: 16px; border-bottom: 3px solid #0F315F; padding-bottom: 12px; margin-bottom: 18px; }' +
            '  .brand-row { display: flex; align-items: center; gap: 12px; margin-bottom: 6px; }' +
            '  .brand-logo { height: 42px; width: auto; object-fit: contain; display: block; }' +
            '  .brand-txt { font-size: 10.5px; font-weight: 800; color: #0A54A9; letter-spacing: .06em; text-transform: uppercase; }' +
            '  .main-title { font-size: 19px; font-weight: 800; color: #0F315F; margin: 0 0 3px 0; letter-spacing: -.02em; }' +
            '  .sub-title { font-size: 12px; color: #475569; margin: 0; font-weight: 500; }' +
            '  .ref-box { border: 1px solid #CBD5E1; background: #F8FAFC; border-radius: 8px; padding: 8px 12px; text-align: right; min-width: 175px; }' +
            '  .ref-lbl { font-size: 9px; font-weight: 800; color: #64748B; text-transform: uppercase; letter-spacing: .06em; }' +
            '  .ref-val { font-size: 11.5px; font-weight: 700; color: #0F172A; margin-top: 2px; }' +
            '  .sec-hd { display: flex; justify-content: space-between; align-items: center; margin: 16px 0 8px 0; border-bottom: 1px solid #CBD5E1; padding-bottom: 4px; }' +
            '  .sec-tit { font-size: 11px; font-weight: 800; color: #0F315F; text-transform: uppercase; letter-spacing: .06em; }' +
            '  .st-pill { display: inline-block; padding: 2px 10px; border-radius: 9999px; font-size: 10px; font-weight: 800; background: #DBEAFE; color: #0F315F; border: 1px solid #BFDBFE; }' +
            '  .id-table { width: 100%; border-collapse: collapse; border: 1px solid #CBD5E1; margin-bottom: 14px; }' +
            '  .id-table td { padding: 7px 10px; font-size: 11.5px; border: 1px solid #E2E8F0; vertical-align: top; }' +
            '  .id-lbl { width: 19%; background: #F8FAFC; color: #475569; font-weight: 700; }' +
            '  .id-val { width: 31%; color: #0F172A; font-weight: 600; }' +
            '  .sit-box { border-left: 4px solid #0A54A9; background: #F8FAFC; border-top: 1px solid #E2E8F0; border-right: 1px solid #E2E8F0; border-bottom: 1px solid #E2E8F0; border-radius: 0 8px 8px 0; padding: 11px 14px; font-size: 12px; line-height: 1.55; color: #1E293B; margin-bottom: 14px; }' +
            '  .cron-table { width: 100%; border-collapse: collapse; border: 1px solid #CBD5E1; }' +
            '  .cron-table th { background: #0F315F; color: #FFFFFF; text-align: left; padding: 8px 10px; font-size: 10.5px; font-weight: 700; text-transform: uppercase; letter-spacing: .04em; }' +
            '  .sign-foot { margin-top: 30px; padding-top: 14px; border-top: 1px solid #CBD5E1; display: flex; justify-content: space-between; align-items: flex-end; gap: 16px; page-break-inside: avoid; }' +
            '  .sign-line { width: 240px; border-top: 1.5px solid #0F315F; padding-top: 5px; font-size: 11.5px; font-weight: 700; color: #0F315F; }' +
            '  .sign-sub { font-size: 10px; color: #64748B; font-weight: 600; margin-top: 2px; }' +
            '  .conf-lbl { font-size: 9.5px; font-weight: 800; color: #64748B; letter-spacing: .08em; text-transform: uppercase; }' +
            '</style></head><body>' +
            '<div class="doc-wrap">' +
            '  <div class="header">' +
            '    <div>' +
            '      <div class="brand-row"><img src="<%= ResolveUrl("~/Legal/img/numeros-one-logo.jpg") %>" alt="N&uacute;meros - Asesor&iacute;a Legal y Tributaria" class="brand-logo" /><span class="brand-txt">N&Uacute;MEROS - ASESOR&Iacute;A LEGAL Y TRIBUTARIA</span></div>' +
            '      <h1 class="main-title">Informe Ejecutivo de Estado Procesal</h1>' +
            '      <p class="sub-title">' + escH(a.titulo) + ' &middot; <strong>' + escH(codAsunto) + '</strong></p>' +
            '    </div>' +
            '    <div class="ref-box">' +
            '      <div class="ref-lbl">Fecha de emisi&oacute;n</div>' +
            '      <div class="ref-val">' + escH(fechaStr) + '</div>' +
            '      <div class="ref-lbl" style="margin-top:5px;">Referencia</div>' +
            '      <div class="ref-val" style="font-family:monospace;color:#0A54A9;">' + escH(refCode) + '</div>' +
            '    </div>' +
            '  </div>' +
            '  <div class="sec-hd"><span class="sec-tit">Secci&oacute;n I &middot; Identificaci&oacute;n del Asunto</span><span class="st-pill">' + escH(a.estado) + '</span></div>' +
            '  <table class="id-table">' +
            '    <tr><td class="id-lbl">Cliente:</td><td class="id-val">' + escH(a.cliente) + '</td><td class="id-lbl">Contraparte:</td><td class="id-val">' + escH(a.contraparte) + '</td></tr>' +
            '    <tr><td class="id-lbl">Jurisdicci&oacute;n / Pa&iacute;s:</td><td class="id-val">' + escH(a.pais + ' (' + a.ambito + ')') + '</td><td class="id-lbl">Abogada Responsable:</td><td class="id-val">' + escH(a.responsable) + '</td></tr>' +
            '    <tr><td class="id-lbl">Entidad / Judicatura:</td><td class="id-val">' + escH(a.entidad) + '</td><td class="id-lbl">N&deg; Tr&aacute;mite / Proceso:</td><td class="id-val">' + escH(a.proceso) + '</td></tr>' +
            '    <tr><td class="id-lbl">Materia / Naturaleza:</td><td class="id-val">' + escH(a.materia + (a.tipo && a.tipo !== a.materia ? ' · ' + a.tipo : '')) + '</td><td class="id-lbl">Pr&oacute;ximo Hito / Vence:</td><td class="id-val" style="background:#FFFBEB;color:#92400E;font-weight:800;">' + escH(a.limite) + '</td></tr>' +
            '  </table>' +
            '  <div class="sec-hd"><span class="sec-tit">Secci&oacute;n II &middot; Situaci&oacute;n Actual y Pr&oacute;xima Gesti&oacute;n</span></div>' +
            '  <div class="sit-box">' + escH(resumenSituacion) + '<div style="margin-top:6px;font-size:11.5px;color:#0F315F;"><strong>Pr&oacute;ximo paso comprometido:</strong> Seguimiento programado al hito (' + escH(a.limite) + ').</div></div>' +
            '  <div class="sec-hd"><span class="sec-tit">Secci&oacute;n III &middot; Cronolog&iacute;a de Actuaciones y Gestiones Realizadas</span></div>' +
            '  <table class="cron-table">' +
            '    <thead><tr><th style="width:125px;">Fecha y Hora</th><th style="width:140px;">Tipo de Gesti&oacute;n</th><th>Detalle de la Actuaci&oacute;n</th></tr></thead>' +
            '    <tbody>' + rowsHtml + '</tbody>' +
            '  </table>' +
            '  <div class="sign-foot">' +
            '    <div><div class="sign-line">' + escH(a.responsable) + '</div><div class="sign-sub">N&uacute;meros - Asesor&iacute;a Legal y Tributaria</div></div>' +
            '    <div class="conf-lbl">CONFIDENCIAL &middot; USO EXCLUSIVO DEL CLIENTE</div>' +
            '  </div>' +
            '</div></body></html>';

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
    function exportarExpedienteZip() {
        var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search || '').get('id') || '';
        var expId = parseInt(String(cur).replace(/^EXP-/i, ''), 10) || 0;
        if (!expId) {
            if (window.Swal) Swal.fire('Aviso', 'No se pudo identificar el expediente actual.', 'warning');
            return;
        }
        window.location.href = 'TransversalOperacion.ashx?op=exportar_zip&expedienteId=' + encodeURIComponent(expId);
    }

    function abrirModalCambiarResponsable() {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var a = ASUNTOS_DB[currentExpKey];
        if (!a) return;

        fetch('GuardarResponsable.ashx?accion=listar&_=' + Date.now())
            .then(function (r) { return r.json(); })
            .then(function (d) {
                var lista = (d && d.success && Array.isArray(d.detalles) && d.detalles.length)
                    ? d.detalles
                    : (<%= ObtenerResponsablesJson() %>).map(function (n) { return { nombre: n, cargo: '' }; });
                mostrarModalCambiarResponsable(currentExpKey, a, lista);
            })
            .catch(function () {
                var fallback = (<%= ObtenerResponsablesJson() %>).map(function (n) { return { nombre: n, cargo: '' }; });
                mostrarModalCambiarResponsable(currentExpKey, a, fallback);
            });
    }

    function mostrarModalCambiarResponsable(currentExpKey, a, resps) {
        var existe = resps.some(function (x) { return x.nombre === a.responsable; });
        if (a.responsable && !existe) resps.unshift({ nombre: a.responsable, cargo: '' });
        var selObj = null;
        for (var s = 0; s < resps.length; s++) {
            if (resps[s].nombre === a.responsable) { selObj = resps[s]; break; }
        }
        if (!selObj && resps.length) selObj = resps[0];
        var selVal = selObj ? selObj.nombre : '';
        var selCargo = selObj ? (selObj.cargo || '') : '';

        function formatRespHtml(nom, car) {
            var h = String(nom || '').replace(/</g, '&lt;');
            if (car) h += ' <span style="color:#64748b;font-weight:400;font-size:12px;">(' + String(car).replace(/</g, '&lt;') + ')</span>';
            return h;
        }

        var optsHtml = '';
        for (var i = 0; i < resps.length; i++) {
            var r = resps[i];
            var active = (r.nombre === selVal);
            optsHtml += '<div class="swal-resp-opt" data-val="' + String(r.nombre).replace(/"/g, '&quot;') + '" data-cargo="' + String(r.cargo || '').replace(/"/g, '&quot;') + '" onclick="window._pickRespOpt(this, event)" ' +
                'style="padding:9px 12px;border-radius:7px;background:' + (active ? '#dbeafe' : 'transparent') + ';color:' + (active ? '#1d4ed8' : '#1e293b') + ';font-weight:' + (active ? '700' : '500') + ';font-size:13.5px;cursor:pointer;">' +
                formatRespHtml(r.nombre, r.cargo) + '</div>';
        }

        var dropHtml =
            '<div id="swalRespSelectWrap" style="position:relative;text-align:left;margin-top:8px;user-select:none;">' +
            '  <div role="button" tabindex="0" onclick="window._toggleRespDrop(event)" ' +
            '    style="display:flex;align-items:center;justify-content:space-between;padding:10px 12px;border:1px solid #cbd5e1;border-radius:9px;background:#fff;color:#0f172a;font-size:13.5px;font-weight:600;cursor:pointer;">' +
            '    <span id="swalRespSelText">' + formatRespHtml(selVal, selCargo) + '</span>' +
            '    <span style="color:#64748b;font-size:11px;">▾</span>' +
            '  </div>' +
            '  <div id="swalRespMenu" style="display:none;position:absolute;left:0;right:0;top:calc(100% + 4px);background:#fff;border:1px solid #cbd5e1;border-radius:10px;box-shadow:0 12px 28px rgba(15,23,42,.18);z-index:99999;max-height:200px;overflow-y:auto;padding:4px;">' +
            optsHtml +
            '  </div>' +
            '</div>';

        window._selectedQuickResp = selVal;
        window._toggleRespDrop = function (ev) {
            if (ev) ev.stopPropagation();
            var m = document.getElementById('swalRespMenu');
            if (m) m.style.display = (m.style.display === 'block') ? 'none' : 'block';
        };
        window._pickRespOpt = function (el, ev) {
            if (ev) ev.stopPropagation();
            window._selectedQuickResp = el.getAttribute('data-val');
            var cVal = el.getAttribute('data-cargo') || '';
            var lbl = document.getElementById('swalRespSelText');
            if (lbl) lbl.innerHTML = formatRespHtml(window._selectedQuickResp, cVal);
            var all = document.querySelectorAll('#swalRespMenu .swal-resp-opt');
            for (var k = 0; k < all.length; k++) {
                var isAct = (all[k] === el);
                all[k].style.background = isAct ? '#dbeafe' : 'transparent';
                all[k].style.color = isAct ? '#1d4ed8' : '#1e293b';
                all[k].style.fontWeight = isAct ? '700' : '500';
            }
            var m = document.getElementById('swalRespMenu');
            if (m) m.style.display = 'none';
        };

        var oldModal = document.getElementById('modalQuickRespBg');
        if (oldModal) oldModal.parentNode.removeChild(oldModal);

        var bg = document.createElement('div');
        bg.id = 'modalQuickRespBg';
        bg.style.cssText = 'position:fixed;top:0;left:0;right:0;bottom:0;background:linear-gradient(135deg,rgba(15,23,42,.58),rgba(11,51,82,.72));backdrop-filter:blur(4px);-webkit-backdrop-filter:blur(4px);z-index:99999;display:flex;align-items:center;justify-content:center;font-family:"Segoe UI",system-ui,sans-serif;';
        bg.innerHTML =
            '<div id="modalQuickRespCard" style="background:#fff;border-radius:16px;width:92%;max-width:410px;padding:24px 26px;box-shadow:0 24px 48px rgba(15,23,42,.3);border:1px solid #e2e8f0;position:relative;">' +
            '  <div style="font-size:17px;font-weight:800;color:#0b3352;margin-bottom:4px;">Cambiar responsable</div>' +
            '  <div style="font-size:12.5px;color:#64748b;margin-bottom:14px;">Selecciona la abogada o responsable asignada al expediente</div>' +
            '  <div style="position:relative;z-index:30;">' + dropHtml + '</div>' +
            '  <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:22px;position:relative;z-index:1;">' +
            '    <span role="button" tabindex="0" id="btnQuickRespCancel" style="display:inline-flex;align-items:center;justify-content:center;padding:9px 16px;border-radius:10px;background:#f1f5f9;color:#475569;border:1px solid #e2e8f0;font-size:13px;font-weight:600;cursor:pointer;user-select:none;">Cancelar</span>' +
            '    <span role="button" tabindex="0" id="btnQuickRespSave" style="display:inline-flex;align-items:center;justify-content:center;padding:9px 18px;border-radius:10px;background:linear-gradient(135deg,#1d4ed8,#2563eb);color:#fff;font-size:13px;font-weight:700;cursor:pointer;user-select:none;box-shadow:0 6px 16px rgba(37,99,235,.25);">Guardar</span>' +
            '  </div>' +
            '</div>';
        document.body.appendChild(bg);

        function cerrarQuickResp() {
            if (bg && bg.parentNode) bg.parentNode.removeChild(bg);
        }

        bg.addEventListener('click', function (e) {
            if (e.target === bg) { cerrarQuickResp(); return; }
            var wrap = document.getElementById('swalRespSelectWrap');
            var m = document.getElementById('swalRespMenu');
            if (m && wrap && !wrap.contains(e.target)) m.style.display = 'none';
        });
        document.getElementById('btnQuickRespCancel').addEventListener('click', cerrarQuickResp);
        document.getElementById('btnQuickRespSave').addEventListener('click', function () {
            if (!window._selectedQuickResp) return;
            var fechaIso = '';
            if (a.limite && /^\d{2}\/\d{2}\/\d{4}$/.test(a.limite)) {
                var fp = a.limite.split('/');
                fechaIso = fp[2] + '-' + fp[1] + '-' + fp[0];
            }
            fetch('GuardarAsunto.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    accion: 'editar',
                    expedienteKey: currentExpKey,
                    titulo: a.titulo || '',
                    clienteId: a.clienteId || 0,
                    paisId: a.paisId || 0,
                    ambito: a.ambito || 'LOCAL',
                    materia: a.materia || 'Contrato',
                    estado: a.estado || 'ACTIVO',
                    responsable: window._selectedQuickResp,
                    fechaCierre: fechaIso,
                    entidad: (a.entidad && a.entidad !== 'Por definir') ? a.entidad : '',
                    proceso: a.proceso || ''
                })
            }).then(function (r) { return r.json(); }).then(function (d) {
                if (!d || !d.success) {
                    if (window.Swal) Swal.fire({ icon: 'warning', title: 'No se pudo cambiar', text: (d && d.mensaje) || 'No se pudo cambiar el responsable.', showConfirmButton: false });
                    return;
                }
                a.responsable = d.responsable || window._selectedQuickResp;
                var elResp = document.getElementById('valResponsable');
                if (elResp) elResp.textContent = a.responsable;
                var elAv = document.getElementById('valAvatar');
                if (elAv) {
                    var pts = a.responsable.trim().split(/\s+/).filter(function (p) {
                        var l = p.replace(/\./g, '').toLowerCase();
                        return l && l !== 'dra' && l !== 'dr' && l !== 'abg' && l !== 'ab' && l !== 'lic';
                    });
                    elAv.textContent = pts.length >= 2 ? (pts[0][0] + pts[1][0]).toUpperCase() : a.responsable.substring(0, 2).toUpperCase();
                }
                cerrarQuickResp();
                if (window.Swal) Swal.fire({ icon: 'success', title: 'Responsable actualizado', text: a.responsable, showConfirmButton: false });
            }).catch(function () {
                if (window.Swal) Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo guardar el cambio de responsable.', showConfirmButton: false });
            });
        });
    }

    function abrirModalEditarAsunto() {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var a = ASUNTOS_DB[currentExpKey];
        if (!a || !window.Swal) return;

        var fechaIso = '';
        if (a.limite && /^\d{2}\/\d{2}\/\d{4}$/.test(a.limite)) {
            var fp = a.limite.split('/');
            fechaIso = fp[2] + '-' + fp[1] + '-' + fp[0];
        }

        var catEd = <%= ObtenerCatalogosEdicionJson() %>;
        var resps = catEd.responsables || [];
        var optsResp = '';
        for (var i = 0; i < resps.length; i++) {
            optsResp += '<option value="' + resps[i] + '"' + (resps[i] === a.responsable ? ' selected' : '') + '>' + resps[i] + '</option>';
        }

        var clientes = catEd.clientes || [];
        var optsCli = '';
        for (var cIdx = 0; cIdx < clientes.length; cIdx++) {
            var cl = clientes[cIdx];
            var selCl = (a.clienteId && cl.id === a.clienteId) || (!a.clienteId && cl.nombre === a.cliente);
            optsCli += '<option value="' + cl.id + '"' + (selCl ? ' selected' : '') + '>' + cl.nombre + '</option>';
        }

        var paises = catEd.paises || [];
        var optsPais = '';
        for (var pIdx = 0; pIdx < paises.length; pIdx++) {
            var ps = paises[pIdx];
            var selPs = (a.paisId && ps.id === a.paisId) || (!a.paisId && ps.nombre === a.pais);
            optsPais += '<option value="' + ps.id + '"' + (selPs ? ' selected' : '') + '>' + ps.nombre + '</option>';
        }

        var esIntl = ((a.ambito || '').toUpperCase().indexOf('INTER') >= 0);

        var estados = ['ACTIVO', 'En revisión', 'En proceso', 'Pendiente', 'Urgente'];
        if (a.estado && estados.indexOf(a.estado) < 0) estados.unshift(a.estado);
        var optsEst = '';
        for (var j = 0; j < estados.length; j++) {
            optsEst += '<option value="' + estados[j] + '"' + (estados[j].toUpperCase() === (a.estado || '').toUpperCase() ? ' selected' : '') + '>' + estados[j] + '</option>';
        }

        var materias = ['Contrato', 'Judicial', 'Notarial', 'Tributario', 'Societario', 'Laboral'];
        if (a.materia && materias.indexOf(a.materia) < 0) materias.unshift(a.materia);
        var optsMat = '';
        for (var k = 0; k < materias.length; k++) {
            optsMat += '<option value="' + materias[k] + '"' + (materias[k] === a.materia ? ' selected' : '') + '>' + materias[k] + '</option>';
        }

        Swal.fire({
            title: 'Editar asunto',
            width: 600,
            html:
                '<div style="text-align:left;display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:6px;">' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Título del asunto *</label>' +
                '    <input id="swalEdTitulo" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" value="' + (a.titulo || '').replace(/"/g, '&quot;') + '" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Cliente</label>' +
                '    <select id="swalEdCliente" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsCli + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">País</label>' +
                '    <select id="swalEdPais" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsPais + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Ámbito</label>' +
                '    <select id="swalEdAmbito" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' +
                '      <option value="LOCAL"' + (!esIntl ? ' selected' : '') + '>Local (Ecuador)</option><option value="INTERNACIONAL"' + (esIntl ? ' selected' : '') + '>Internacional</option>' +
                '    </select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Tipo / Materia</label>' +
                '    <input id="swalEdMateria" type="text" class="swal2-input" maxlength="80" autocomplete="off" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 12px;" value="' + (a.materia || '').replace(/"/g, '&quot;') + '" placeholder="Escribir tipo / materia..." /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Estado</label>' +
                '    <select id="swalEdEstado" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsEst + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Responsable</label>' +
                '    <select id="swalEdResp" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;padding:4px 8px;">' + optsResp + '</select></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Fecha límite</label>' +
                '    <input id="swalEdVence" type="date" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;" value="' + fechaIso + '" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Entidad / Judicatura</label>' +
                '    <input id="swalEdEntidad" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;" value="' + (a.entidad && a.entidad !== 'Por definir' ? a.entidad : '').replace(/"/g, '&quot;') + '" placeholder="Ej. Unidad Judicial Civil" /></div>' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">N° Trámite / Proceso</label>' +
                '    <input id="swalEdProceso" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.84rem;" value="' + (a.proceso || '').replace(/"/g, '&quot;') + '" /></div>' +
                '</div>',
            showCancelButton: true,
            confirmButtonText: 'Guardar cambios',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2563eb',
            didOpen: function () {
                var selPais = document.getElementById('swalEdPais');
                var selAmb = document.getElementById('swalEdAmbito');
                function syncAmbitoEd() {
                    if (!selPais || !selAmb || selPais.selectedIndex < 0) return;
                    var pTxt = (selPais.options[selPais.selectedIndex].text || '').trim().toLowerCase();
                    selAmb.value = (pTxt === 'ecuador') ? 'LOCAL' : 'INTERNACIONAL';
                }
                if (selPais && selAmb) {
                    selPais.addEventListener('change', syncAmbitoEd);
                    selAmb.addEventListener('change', function () {
                        if (selAmb.value === 'LOCAL') {
                            for (var p = 0; p < selPais.options.length; p++) {
                                if ((selPais.options[p].text || '').trim().toLowerCase() === 'ecuador') {
                                    selPais.selectedIndex = p;
                                    break;
                                }
                            }
                        }
                    });
                    syncAmbitoEd();
                }
            },
            preConfirm: function () {
                var titulo = document.getElementById('swalEdTitulo').value.trim();
                if (!titulo) {
                    Swal.showValidationMessage('El título del asunto es obligatorio.');
                    return false;
                }
                return {
                    accion: 'editar',
                    expedienteKey: currentExpKey,
                    titulo: titulo,
                    clienteId: parseInt(document.getElementById('swalEdCliente').value, 10) || 1,
                    paisId: parseInt(document.getElementById('swalEdPais').value, 10) || 1,
                    ambito: document.getElementById('swalEdAmbito').value,
                    materia: document.getElementById('swalEdMateria').value,
                    estado: document.getElementById('swalEdEstado').value,
                    responsable: document.getElementById('swalEdResp').value,
                    fechaCierre: document.getElementById('swalEdVence').value,
                    entidad: document.getElementById('swalEdEntidad').value.trim(),
                    proceso: document.getElementById('swalEdProceso').value.trim()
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
                    Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo actualizar.' });
                    return;
                }
                a.titulo = d.titulo;
                if (d.clienteId) a.clienteId = d.clienteId;
                if (d.cliente) a.cliente = d.cliente;
                if (d.paisId) a.paisId = d.paisId;
                if (d.pais) a.pais = d.pais;
                if (d.ambito) {
                    a.ambito = (d.ambito === 'INTERNACIONAL') ? 'Internacional' : 'Local';
                    a.avatarColor = a.ambito === 'Internacional' ? '#1e3a8a' : '#0f766e';
                }
                a.materia = d.materia;
                a.tipo = d.materia;
                a.estado = d.estado;
                var estUp = (d.estado || '').toUpperCase();
                a.estadoClass = estUp === 'ACTIVO' ? 'badge-activo' : (estUp.indexOf('URGEN') >= 0 ? 'badge-urgente' : (estUp.indexOf('PEND') >= 0 ? 'badge-pendiente' : (estUp.indexOf('REVIS') >= 0 ? 'badge-revision' : 'badge-proceso')));
                a.responsable = d.responsable;
                a.entidad = d.entidad;
                a.proceso = d.proceso || a.codigo;
                a.limite = d.vence;
                cargarAsunto(currentExpKey);
                Swal.fire({ icon: 'success', title: 'Actualizado', timer: 1600, showConfirmButton: false });
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
            });
        });
    }

    function obtenerInicialesContraparte(nombre) {
        var limpio = (nombre || '').replace(/^(dr\.?|dra\.?|abg\.?|sr\.?|sra\.?|ing\.?|lic\.?)\s+/i, '').trim();
        var partes = limpio.split(/\s+/);
        if (partes.length >= 2) {
            return (partes[0].charAt(0) + partes[1].charAt(0)).toUpperCase();
        }
        return (limpio.substring(0, 2) || 'CP').toUpperCase();
    }

    function abrirModalAgregarContraparte() {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        if (!window.Swal) return;
        Swal.fire({
            title: 'Agregar contraparte / contacto',
            width: 540,
            html:
                '<div style="text-align:left;display:grid;grid-template-columns:1fr 1fr;gap:10px;margin-top:6px;">' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Nombre / Razón Social *</label>' +
                '    <input id="swalCpNombre" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. Constructora del Pacífico S.A." /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Identificación (RUC / Cédula) *</label>' +
                '    <input id="swalCpIdent" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. 1790012345001" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Abogado patrocinador *</label>' +
                '    <input id="swalCpAbogado" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. Dr. Carlos Torres" /></div>' +
                '  <div style="grid-column:1 / -1;"><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Correo electrónico (opcional)</label>' +
                '    <input id="swalCpCorreo" type="email" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. ctorres@estudio.ec" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Teléfono celular *</label>' +
                '    <input id="swalCpCelular" type="tel" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. 0991234567" /></div>' +
                '  <div><label style="font-size:0.78rem;font-weight:700;color:#334155;display:block;margin-bottom:4px;">Teléfono convencional (opcional)</label>' +
                '    <input id="swalCpConvencional" type="tel" class="swal2-input" style="width:100%;box-sizing:border-box;margin:0;height:38px;font-size:0.85rem;" placeholder="Ej. 022345678" /></div>' +
                '</div>',
            showCancelButton: true,
            confirmButtonText: 'Guardar contraparte',
            cancelButtonText: 'Cancelar',
            confirmButtonColor: '#2563eb',
            didOpen: function () {
                var btnConfirm = Swal.getConfirmButton();
                var reqIds = ['swalCpNombre', 'swalCpIdent', 'swalCpAbogado', 'swalCpCelular'];
                function validarCp() {
                    var ok = true;
                    for (var i = 0; i < reqIds.length; i++) {
                        var el = document.getElementById(reqIds[i]);
                        if (!el || !el.value.trim()) { ok = false; break; }
                    }
                    if (btnConfirm) {
                        btnConfirm.disabled = !ok;
                        btnConfirm.style.opacity = ok ? '1' : '0.45';
                        btnConfirm.style.cursor = ok ? 'pointer' : 'not-allowed';
                    }
                }
                for (var j = 0; j < reqIds.length; j++) {
                    var inp = document.getElementById(reqIds[j]);
                    if (inp) inp.addEventListener('input', validarCp);
                }
                validarCp();
            },
            preConfirm: function () {
                var nombre = document.getElementById('swalCpNombre').value.trim();
                var ident = document.getElementById('swalCpIdent').value.trim();
                var abogado = document.getElementById('swalCpAbogado').value.trim();
                var correo = document.getElementById('swalCpCorreo').value.trim();
                var celular = document.getElementById('swalCpCelular').value.trim();
                var convencional = document.getElementById('swalCpConvencional').value.trim();
                if (!nombre || !ident || !abogado || !celular) {
                    Swal.showValidationMessage('Complete todos los campos obligatorios (*).');
                    return false;
                }
                var partes = [];
                if (correo) partes.push(correo);
                partes.push(celular);
                if (convencional) partes.push('Conv: ' + convencional);
                var contacto = partes.join(' · ');
                return {
                    accion: 'contraparte',
                    expedienteKey: currentExpKey,
                    nombre: nombre,
                    identificacion: ident,
                    abogado: abogado,
                    contacto: contacto
                };
            }
        }).then(function (res) {
            if (!res.isConfirmed || !res.value) return;
            fetch('GuardarFichaRelacion.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify(res.value)
            }).then(function (r) { return r.json(); }).then(function (d) {
                if (!d || !d.success) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo guardar la información.' });
                    return;
                }
                var a = ASUNTOS_DB[currentExpKey];
                if (a) {
                    a.contraparte = d.nombre;
                    a.contactos.push({
                        icon: '⚖️',
                        nombre: d.abogado || d.nombre,
                        rol: 'Contraparte (' + d.nombre + ')',
                        email: d.contacto || ''
                    });
                    cargarAsunto(currentExpKey);
                }
                Swal.fire({ icon: 'success', title: 'Guardado', text: 'Contraparte registrada y asociada al expediente.', timer: 1800, showConfirmButton: false });
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
            });
        });
    }

    function abrirModalVincular() {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var sel = document.getElementById('selAsuntoDestino');
        if (sel) {
            sel.innerHTML = '';
            for (var k in ASUNTOS_DB) {
                if (!Object.prototype.hasOwnProperty.call(ASUNTOS_DB, k)) continue;
                if (k.indexOf('EXP-') !== 0 || k === currentExpKey) continue;
                var item = ASUNTOS_DB[k];
                var opt = document.createElement('option');
                opt.value = k;
                opt.textContent = (item.codigo || k) + ' · ' + item.titulo + ' (' + item.pais + ')';
                sel.appendChild(opt);
            }
        }
        document.getElementById('modalVincular').classList.add('is-active');
    }
    function cerrarModalVincular() {
        document.getElementById('modalVincular').classList.remove('is-active');
    }

    function confirmarVinculacion() {
        var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
        var selAsunto = document.getElementById('selAsuntoDestino');
        var selTipo = document.getElementById('selTipoVinculo');
        var destinoKey = selAsunto ? selAsunto.value : '';
        if (!destinoKey) {
            cerrarModalVincular();
            return;
        }
        var tipoTxt = selTipo ? selTipo.options[selTipo.selectedIndex].text : 'Asunto vinculado';
        var nota = (document.getElementById('txtNotaVinculo') ? document.getElementById('txtNotaVinculo').value.trim() : '');

        fetch('GuardarFichaRelacion.ashx', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json; charset=utf-8' },
            body: JSON.stringify({
                accion: 'vincular',
                expedienteKey: currentExpKey,
                destinoKey: destinoKey,
                tipoVinculo: tipoTxt,
                nota: nota
            })
        }).then(function (r) { return r.json(); }).then(function (d) {
            cerrarModalVincular();
            if (!d || !d.success) {
                if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo vincular el asunto.' });
                return;
            }
            var a = ASUNTOS_DB[currentExpKey];
            var dest = ASUNTOS_DB[destinoKey];
            if (a && dest) {
                a.relacionados.push({
                    dot: '#2563eb',
                    id: dest.codigo || destinoKey,
                    titulo: dest.titulo,
                    tipo: tipoTxt,
                    estado: dest.estado,
                    estadoClass: dest.estadoClass
                });
                cargarAsunto(currentExpKey);
            }
            if (window.Swal) {
                Swal.fire({ icon: 'success', title: 'Vinculado', timer: 1600, showConfirmButton: false });
            }
        }).catch(function () {
            cerrarModalVincular();
            if (window.Swal) Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
        });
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
                if (window.Swal) Swal.fire({ icon: 'success', title: 'Copiado', text: 'Resumen para el cliente copiado al portapapeles.', timer: 1600, showConfirmButton: false });
            });
        } else {
            if (window.Swal) Swal.fire({ icon: 'info', title: 'Resumen listo', text: texto, confirmButtonColor: '#0f4c81' });
        }
    }

    function toggleNotaInternaVisual(forceState) {
        var hid = document.getElementById('chkNotaInterna');
        var lbl = document.getElementById('lblNotaInterna');
        if (!hid || !lbl) return;
        var next = (typeof forceState === 'boolean') ? forceState : (hid.value !== '1');
        hid.value = next ? '1' : '0';
        lbl.setAttribute('aria-checked', next ? 'true' : 'false');
        if (next) {
            lbl.classList.add('is-checked');
        } else {
            lbl.classList.remove('is-checked');
        }
    }

    function actualizarEstadoBotonBitacora() {
        var txt = document.getElementById('txtNuevaBitacora');
        var hid = document.getElementById('selTipoActuacion');
        var btn = document.getElementById('btnGuardarBitacora');
        if (!btn) return;
        var tieneTexto = txt && txt.value.trim().length > 0;
        var tieneTipo = hid && hid.value.trim().length > 0;
        var habilitar = tieneTexto && tieneTipo;
        btn.setAttribute('aria-disabled', habilitar ? 'false' : 'true');
        if (habilitar) {
            btn.classList.remove('is-disabled');
        } else {
            btn.classList.add('is-disabled');
        }
    }

    function seleccionarTipoActuacion(btn, valor) {
        var hid = document.getElementById('selTipoActuacion');
        var chips = document.querySelectorAll('#tipoActChips .tipo-act-chip');
        for (var i = 0; i < chips.length; i++) {
            chips[i].classList.remove('is-active');
        }
        if (hid) hid.value = valor || '';
        if (btn && valor) btn.classList.add('is-active');
        actualizarEstadoBotonBitacora();
    }

    (function () {
        var txtBit = document.getElementById('txtNuevaBitacora');
        if (txtBit) {
            txtBit.addEventListener('input', actualizarEstadoBotonBitacora);
        }
        actualizarEstadoBotonBitacora();
    })();

    function agregarEntradaBitacora() {
        var texto = document.getElementById('txtNuevaBitacora').value.trim();
        var tipo = document.getElementById('selTipoActuacion').value;
        if (!tipo || !texto) {
            actualizarEstadoBotonBitacora();
            return;
        }
        var esInterna = document.getElementById('chkNotaInterna').value === '1';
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
                    : (tipo === 'correo'
                        ? '<span class="timeline-badge tb-public">✉️ Correo enviado</span>'
                        : '<span class="timeline-badge tb-public">📄 Gestión / Asunto</span>')));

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
        toggleNotaInternaVisual(false);
        seleccionarTipoActuacion(null, '');

        // Actualizar modelo en memoria para que el Informe del Cliente refleje la nueva nota al instante
        var paramsUrl = new URLSearchParams(window.location.search);
        var currentExpKey = window.CURRENT_ASUNTO_ID || paramsUrl.get('id') || 'EXP-1';
        var badgeClass = esInterna ? 'tb-internal' : (tipo === 'llamada' ? 'tb-call' : (tipo === 'reunion' ? 'tb-meeting' : 'tb-public'));
        var badgeTexto = esInterna ? '🔒 Nota interna' : (tipo === 'llamada' ? 'Llamada' : (tipo === 'reunion' ? 'Reunión' : (tipo === 'correo' ? 'Correo enviado' : 'Gestión / Asunto')));
        var nuevoItem = null;

        if (ASUNTOS_DB[currentExpKey] && ASUNTOS_DB[currentExpKey].bitacora) {
            nuevoItem = {
                bitacoraId: null,
                tipoActuacion: tipo,
                node: icono,
                autor: 'Abogada Actuante',
                contra: '',
                badge: badgeClass,
                badgeText: badgeTexto,
                visible: !esInterna,
                fecha: fechaStr,
                desc: texto
            };
            ASUNTOS_DB[currentExpKey].bitacora.unshift(nuevoItem);
            renderBitacoraTimeline(ASUNTOS_DB[currentExpKey].bitacora);
            var bdgBit = document.getElementById('badgeBitacora');
            if (bdgBit) bdgBit.textContent = ASUNTOS_DB[currentExpKey].bitacora.length;
        }

        // Persistir en base de datos legal
        fetch('GuardarBitacora.ashx', {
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
            if (!resp.ok) {
                throw new Error('HTTP ' + resp.status);
            }
            return resp.json();
        }).then(function (data) {
            if (!data || !data.success) {
                console.warn('Error guardando bitácora en SQL Server:', data && (data.mensaje || data.error));
                if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: (data && (data.mensaje || data.error)) || 'Error al registrar en SQL Server.' });
                }
                return;
            }
            if (nuevoItem && data.bitacoraId) {
                nuevoItem.bitacoraId = data.bitacoraId;
            }
            console.log('Bitácora guardada en SQL Server:', data);
            if (window.Swal) {
                Swal.fire({
                    icon: 'success',
                    title: 'Registro guardado correctamente',
                    text: 'La actuación se registró correctamente en la bitácora.',
                    confirmButtonColor: '#2563eb',
                    timer: 2000,
                    showConfirmButton: false
                });
            }
        }).catch(function (err) {
            console.warn('Registro local creado. Error enviando a SQL:', err);
            if (window.Swal) {
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor para guardar.' });
            }
        });
    }

    // Inyectar expedientes reales desde la base de datos legal en ASUNTOS_DB
    var EXPEDIENTES_SQL = <%= ObtenerExpedientesSqlJson() %>;
    if (EXPEDIENTES_SQL) {
        var selCambiar = document.getElementById('selCambiarAsunto');
        var selDestino = document.getElementById('selAsuntoDestino');
        if (selCambiar) selCambiar.innerHTML = '';
        if (selDestino) selDestino.innerHTML = '';
        for (var k in EXPEDIENTES_SQL) {
            if (Object.prototype.hasOwnProperty.call(EXPEDIENTES_SQL, k)) {
                ASUNTOS_DB[k] = EXPEDIENTES_SQL[k];
                var labelOpt = (EXPEDIENTES_SQL[k].codigo || k) + ' · ' + EXPEDIENTES_SQL[k].titulo + ' (' + EXPEDIENTES_SQL[k].cliente + ' - ' + EXPEDIENTES_SQL[k].pais + ')';
                if (selCambiar) {
                    var opt = document.createElement('option');
                    opt.value = k;
                    opt.textContent = labelOpt;
                    selCambiar.appendChild(opt);
                }
                if (selDestino) {
                    var optD = document.createElement('option');
                    optD.value = k;
                    optD.textContent = labelOpt;
                    selDestino.appendChild(optD);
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
        if (!currentId) currentId = Object.keys(ASUNTOS_DB)[0] || '';
        if (currentId) cargarAsunto(currentId);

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
<script>
    function obtenerExpIdDoc() {
        var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search || '').get('id') || '';
        if (typeof ASUNTOS_DB === 'object' && ASUNTOS_DB) {
            if (cur && ASUNTOS_DB[cur]) return parseInt(String(cur).replace(/^EXP-/i, ''), 10) || 0;
            for (var k in ASUNTOS_DB) {
                if (Object.prototype.hasOwnProperty.call(ASUNTOS_DB, k) && ASUNTOS_DB[k] && ASUNTOS_DB[k].codigo === cur)
                    return parseInt(String(k).replace(/^EXP-/i, ''), 10) || 0;
            }
            var keys = Object.keys(ASUNTOS_DB);
            if (!cur && keys.length) return parseInt(String(keys[0]).replace(/^EXP-/i, ''), 10) || 0;
        }
        var m = String(cur).match(/^EXP-(\d+)$/i);
        if (m) return parseInt(m[1], 10) || 0;
        return parseInt(String(cur).replace(/\D+/g, ''), 10) || 0;
    }

    function asegurarModalSubirDoc() {
        if (document.getElementById('modalSubirDocBg')) return;
        var d = document.createElement('div');
        d.id = 'modalSubirDocBg';
        d.className = 'legal-modal-overlay';
        d.style.zIndex = '99999';
        d.innerHTML =
            '<div class="legal-modal-card" style="max-width:460px;">' +
            '<div class="legal-modal-header"><h3>Subir documento al expediente</h3>' +
            '<button type="button" class="legal-modal-close" onclick="cerrarModalSubirDoc()">&times;</button></div>' +
            '<div class="legal-modal-body">' +
            '<div style="margin-bottom:12px;"><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Archivo (máx. 15 MB) *</label>' +
            '<input type="file" id="inpDocArchivo" style="width:100%;font-size:13px;" /></div>' +
            '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
            '<div><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Tipo de documento</label>' +
            '<select id="selDocTipo" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:8px;font-size:13px;">' +
            '<option value="Escrito">Escrito</option><option value="Contrato">Contrato</option><option value="Poder">Poder</option><option value="Resolución">Resolución</option><option value="Anexo">Anexo</option></select></div>' +
            '<div><label style="display:block;font-size:12px;font-weight:700;color:#334155;margin-bottom:4px;">Versión</label>' +
            '<input type="text" id="txtDocVersion" value="v1.0" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:8px;font-size:13px;box-sizing:border-box;" /></div>' +
            '</div></div>' +
            '<div class="legal-modal-footer">' +
            '<button type="button" class="btn-secondary-action" onclick="cerrarModalSubirDoc()">Cancelar</button>' +
            '<button type="button" class="btn-client-summary" onclick="subirDocumentoExpediente()">Guardar documento</button>' +
            '</div></div>';
        d.addEventListener('click', function (e) { if (e.target === d) cerrarModalSubirDoc(); });
        document.body.appendChild(d);
    }

    function abrirModalSubirDoc() {
        asegurarModalSubirDoc();
        document.getElementById('inpDocArchivo').value = '';
        document.getElementById('txtDocVersion').value = 'v1.0';
        document.getElementById('modalSubirDocBg').style.display = 'flex';
    }

    function cerrarModalSubirDoc() {
        var d = document.getElementById('modalSubirDocBg');
        if (d) d.style.display = 'none';
    }

    function cargarDocumentosExpediente() {
        cargarPapelesPendientes();
        var expId = obtenerExpIdDoc();
        var tbody = document.getElementById('containerDocumentos');
        if (!expId || !tbody) return;
        fetch('DocumentoExpediente.ashx?accion=listar&expedienteId=' + expId)
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.success) return;
                var items = res.items || [];
                var badge = document.querySelector('[data-tab="documentos"] .tab-badge');
                if (badge) badge.textContent = items.length;
                if (!items.length) {
                    tbody.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:24px;">No hay documentos adjuntos en este expediente.</td></tr>';
                    return;
                }
                var h = '';
                for (var i = 0; i < items.length; i++) {
                    var d = items[i];
                    var nomEsc = String(d.nombre || '').replace(/</g, '&lt;');
                    h += '<tr>' +
                        '<td><strong>' + nomEsc + '</strong></td>' +
                        '<td>' + String(d.version || '') + ' · ' + String(d.tipo || '') + '</td>' +
                        '<td>' + String(d.subidoPor || '') + '</td>' +
                        '<td>' + String(d.fecha || '') + '</td>' +
                        '<td>' + String(d.tamano || '') + '</td>' +
                        '<td style="white-space:nowrap;">' +
                        '<a class="btn-card-action" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + d.id + '" target="_blank">Descargar</a> ' +
                        '<button type="button" class="btn-card-action" style="color:#dc2626;border-color:#fecaca;background:#fef2f2;" onclick="eliminarDocumentoExpediente(' + d.id + ')">Eliminar</button>' +
                        '</td></tr>';
                }
                tbody.innerHTML = h;
            });
    }

    function subirDocumentoExpediente() {
        var expId = obtenerExpIdDoc();
        var inp = document.getElementById('inpDocArchivo');
        var file = inp && inp.files && inp.files[0];
        if (!file) { if (window.Swal) Swal.fire({ icon: 'warning', title: 'Selecciona un archivo' }); return; }
        var fd = new FormData();
        fd.append('expedienteId', expId);
        fd.append('tipoDocumento', document.getElementById('selDocTipo').value);
        fd.append('version', (document.getElementById('txtDocVersion').value || 'v1.0').trim());
        fd.append('archivo', file);
        fetch('DocumentoExpediente.ashx', { method: 'POST', body: fd })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (res && res.success) {
                    cerrarModalSubirDoc();
                    cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: 'Documento subido', timer: 1300, showConfirmButton: false });
                } else if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo subir el documento.' });
                }
            });
    }

    function eliminarDocumentoExpediente(docId) {
        if (!window.Swal) return;
        Swal.fire({ icon: 'warning', title: '¿Eliminar documento?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626' })
            .then(function (r) {
                if (!r.isConfirmed) return;
                fetch('DocumentoExpediente.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ accion: 'eliminar', documentoId: docId })
                }).then(function (x) { return x.json(); }).then(function (res) {
                    if (res && res.success) cargarDocumentosExpediente();
                });
            });
    }

    (function () {
        if (window._fichaRedesignLoaded) return;
        window._fichaRedesignLoaded = true;

        var st = document.createElement('style');
        st.textContent =
            '.badge-materia-top{background:#fff;border:1px solid #cbd5e1;color:#334155;font-size:.75rem;font-weight:700;padding:3px 10px;border-radius:9999px;}' +
            '.swal2-container{z-index:200000 !important;}' +
            '.ficha-actions .btn-client-summary{background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%) !important;color:#fff !important;border:none !important;border-radius:9999px !important;padding:8px 16px !important;box-shadow:0 4px 12px rgba(10,84,169,.22);}' +
            '.ficha-actions .btn-client-summary svg{stroke:#fff !important;fill:rgba(255,255,255,.2) !important;}' +
            '.ficha-actions .btn-secondary-action{border-radius:9999px !important;padding:8px 16px !important;background:#fff !important;border:1px solid #cbd5e1 !important;color:#0f172a !important;font-weight:700 !important;}' +
            '.panel-card{border-radius:16px !important;border:1px solid #e2e8f0 !important;box-shadow:0 4px 16px rgba(15,23,42,.04) !important;}' +
            '.panel-card-header{position:relative;padding:16px 20px 14px !important;border-bottom:1px solid #f1f5f9 !important;}' +
            '.panel-card-header h2{position:relative;display:inline-block;}' +
            '.panel-card-header h2::after{content:"";position:absolute;left:0;bottom:-15px;width:88px;height:2.5px;background:#0A54A9;border-radius:2px;}' +
            '.panel-card-header .btn-card-action{border-radius:9999px !important;background:#fff !important;border:1px solid #cbd5e1 !important;color:#0F315F !important;padding:5px 12px !important;font-weight:700 !important;}' +
            '.info-grid{row-gap:0 !important;}' +
            '.info-grid > span{padding:10px 0;border-bottom:1px solid #f1f5f9;}' +
            '.link-bitacora-go{font-size:.78rem;font-weight:700;color:#0A54A9;cursor:pointer;user-select:none;}' +
            '.link-bitacora-go:hover{text-decoration:underline;}' +
            '.cp-card-v2{border:1px solid #e2e8f0;border-radius:12px;padding:12px 14px;margin-bottom:10px;background:#fff;}' +
            '.cp-card-v2.is-contra{border-color:#fecdd3;background:#fffafb;}' +
            '.cp-head-v2{display:flex;align-items:center;justify-content:space-between;gap:10px;}' +
            '.cp-left-v2{display:flex;align-items:center;gap:10px;min-width:0;}' +
            '.cp-av-v2{width:34px;height:34px;border-radius:9999px;color:#fff;font-size:.76rem;font-weight:800;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;}' +
            '.cp-pill-cli{background:#dcfce7;color:#15803d;font-size:.7rem;font-weight:800;padding:2px 9px;border-radius:9999px;}' +
            '.cp-pill-con{background:#ffe4e6;color:#be123c;font-size:.7rem;font-weight:800;padding:2px 9px;border-radius:9999px;}' +
            '.cp-abg-box{margin-top:8px;background:#fff1f2;border:1px solid #fecdd3;border-radius:8px;padding:8px 10px;font-size:.76rem;color:#334155;}' +
            '.rel-tag-pill{display:inline-block;margin-top:4px;background:#eff6ff;border:1px solid #bfdbfe;color:#0A54A9;font-size:.7rem;font-weight:700;padding:2px 8px;border-radius:6px;}' +
            '.fmodal-card{background:#fff;border-radius:16px;border-top:4px solid #0A54A9;box-shadow:0 24px 48px rgba(15,23,42,.28);width:92%;max-width:500px;overflow:hidden;font-family:"Segoe UI",system-ui,sans-serif;}' +
            '.fmodal-head{padding:18px 22px 14px;border-bottom:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;}' +
            '.fmodal-head h3{margin:0;font-size:1.05rem;font-weight:800;color:#0f172a;}' +
            '.fmodal-close{width:28px;height:28px;border-radius:9999px;border:1px solid #e2e8f0;background:#fff;color:#64748b;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;font-weight:700;}' +
            '.fmodal-body{padding:16px 22px;display:flex;flex-direction:column;gap:12px;}' +
            '.fmodal-lbl{display:block;font-size:.78rem;font-weight:700;color:#334155;margin-bottom:4px;}' +
            '.fmodal-inp{width:100%;box-sizing:border-box;padding:9px 12px;border:1px solid #cbd5e1;border-radius:9px;font-size:.84rem;color:#0f172a;background:#fff;outline:none;}' +
            '.fmodal-inp:focus{border-color:#0A54A9;}' +
            '.fmodal-foot{padding:12px 22px 16px;border-top:1px solid #f1f5f9;display:flex;justify-content:flex-end;gap:8px;}' +
            '.fmodal-btn-cancel{padding:8px 18px;border-radius:9999px;border:1px solid #cbd5e1;background:#fff;color:#334155;font-size:.82rem;font-weight:700;cursor:pointer;}' +
            '.fmodal-btn-save{padding:8px 20px;border-radius:9999px;border:none;background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%);color:#fff;font-size:.82rem;font-weight:700;cursor:pointer;box-shadow:0 4px 12px rgba(10,84,169,.25);}';
        document.head.appendChild(st);

        function escH(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        /* ===== MÓDULO 2.10: CORREOS DEL EXPEDIENTE (SMTP + ARCHIVAR EXTERNO) ===== */
        var CORREOS_STATE = { items: [], filtro: 'ALL', bus: '', selId: 0, smtpOk: false, remCorreo: '', remNombre: 'Numeros-Asesoría Legal y Tributaria', docsExp: [] };

        function estilosCorreos() {
            if (document.getElementById('corV2Style')) return;
            var s = document.createElement('style');
            s.id = 'corV2Style';
            s.textContent =
                '.cor-bar{background:#fff;border:1px solid #e2e8f0;border-radius:14px;padding:10px 14px;display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;margin-bottom:14px;}' +
                '.cor-pills{display:flex;gap:6px;flex-wrap:wrap;align-items:center;}' +
                '.cor-pill{padding:6px 13px;border-radius:9999px;font-size:12px;font-weight:700;cursor:pointer;border:1px solid #e2e8f0;background:#f8fafc;color:#475569;user-select:none;}' +
                '.cor-pill.active{background:#0F315F;border-color:#0F315F;color:#fff;}' +
                '.cor-search{border:1px solid #cbd5e1;border-radius:9999px;padding:6px 14px;font-size:12px;min-width:210px;outline:none;background:#f8fafc;}' +
                '.cor-grid{display:grid;grid-template-columns:1fr 1.3fr;gap:14px;align-items:start;}' +
                '@media(max-width:960px){.cor-grid{grid-template-columns:1fr;}}' +
                '.cor-list-card,.cor-view-card{background:#fff;border:1px solid #e2e8f0;border-radius:16px;overflow:hidden;box-shadow:0 4px 16px rgba(15,23,42,.04);}' +
                '.cor-list-head{padding:12px 16px;border-bottom:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;font-size:11px;font-weight:800;color:#64748B;letter-spacing:.05em;text-transform:uppercase;}' +
                '.cor-item{padding:12px 14px;border-bottom:1px solid #f1f5f9;cursor:pointer;transition:background .12s;border-left:4px solid transparent;display:flex;gap:11px;align-items:flex-start;}' +
                '.cor-item:hover{background:#f8fafc;}' +
                '.cor-item.active{background:#F0F7FF;border-left:4px solid #0A54A9;}' +
                '.cor-av{width:36px;height:36px;border-radius:9999px;display:inline-flex;align-items:center;justify-content:center;font-size:12px;font-weight:800;flex-shrink:0;position:relative;}' +
                '.cor-av--rec{background:#ECFDF5;color:#047857;border:1px solid #A7F3D0;}' +
                '.cor-av--env{background:#EFF6FF;color:#0A54A9;border:1px solid #BFDBFE;}' +
                '.cor-av--lg{width:42px;height:42px;font-size:14px;}' +
                '.cor-av-dir{position:absolute;right:-3px;bottom:-3px;width:16px;height:16px;border-radius:9999px;display:flex;align-items:center;justify-content:center;background:#fff;border:1px solid #E2E8F0;box-shadow:0 1px 3px rgba(15,23,42,.12);}' +
                '.cor-dot-bit{width:7px;height:7px;border-radius:9999px;display:inline-block;flex-shrink:0;}' +
                '.cor-b-env{background:#EFF6FF;color:#0A54A9;padding:2px 9px;border-radius:9999px;font-size:10.5px;font-weight:800;}' +
                '.cor-b-rec{background:#ECFDF5;color:#047857;padding:2px 9px;border-radius:9999px;font-size:10.5px;font-weight:800;}' +
                '.cor-att-card{background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;display:flex;flex-direction:column;gap:8px;}' +
                '.cor-att-row{display:flex;align-items:center;justify-content:space-between;gap:10px;flex-wrap:wrap;background:#fff;border:1px solid #E2E8F0;border-radius:10px;padding:8px 12px;}' +
                '.cor-att-chip{display:inline-flex;align-items:center;gap:6px;font-size:12px;font-weight:700;color:#0F172A;text-decoration:none;}' +
                '.cor-att-chip:hover{color:#0A54A9;}' +
                '.cor-quote-btn{display:inline-flex;align-items:center;gap:6px;margin-top:10px;padding:4px 10px;border-radius:9999px;border:1px solid #CBD5E1;background:#F8FAFC;color:#475569;font-size:11px;font-weight:700;cursor:pointer;user-select:none;}' +
                '.cor-quote-btn:hover{border-color:#0A54A9;color:#0A54A9;}' +
                '.cor-quote-box{display:none;margin-top:10px;padding:10px 14px;border-left:3px solid #CBD5E1;background:#F8FAFC;color:#475569;font-size:12px;border-radius:0 8px 8px 0;white-space:pre-wrap;}' +
                '.cor-drw-bg{position:fixed;inset:0;background:rgba(15,23,42,.52);-webkit-backdrop-filter:blur(2px);backdrop-filter:blur(2px);z-index:99999;opacity:0;pointer-events:none;transition:opacity .25s ease;}' +
                '.cor-drw-bg.open{opacity:1;pointer-events:auto;}' +
                '.cor-drw{position:absolute;top:0;right:0;height:100%;width:480px;max-width:100%;background:#fff;box-shadow:-12px 0 40px rgba(15,23,42,.28);transform:translateX(100%);transition:transform .28s ease;display:flex;flex-direction:column;font-family:"Segoe UI",system-ui,sans-serif;}' +
                '.cor-drw-bg.open .cor-drw{transform:translateX(0);}' +
                '.cor-drw-head{padding:18px 22px;border-bottom:1px solid #E2E8F0;display:flex;justify-content:space-between;align-items:center;gap:12px;}' +
                '.cor-drw-body{flex:1;overflow-y:auto;padding:18px 22px;display:flex;flex-direction:column;gap:12px;}' +
                '.cor-drw-foot{padding:14px 22px;border-top:1px solid #E2E8F0;display:flex;justify-content:space-between;align-items:center;background:#fff;}' +
                '.chip-box{display:flex;flex-wrap:wrap;align-items:center;gap:6px;border:1px solid #cbd5e1;border-radius:10px;padding:6px 10px;background:#fff;min-height:38px;cursor:text;}' +
                '.chip-box:focus-within{border-color:#0A54A9;}' +
                '.mail-chip{display:inline-flex;align-items:center;gap:6px;background:#EFF6FF;border:1px solid #BFDBFE;color:#0F315F;font-size:12px;font-weight:700;padding:3px 9px;border-radius:8px;}' +
                '.mail-chip-x{cursor:pointer;color:#64748B;font-weight:800;}' +
                '.mail-chip-x:hover{color:#DC2626;}' +
                '.chip-inp{border:none !important;border-radius:0 !important;outline:none !important;box-shadow:none !important;flex:1;min-width:140px;font-size:12.5px;padding:3px 2px !important;background:transparent !important;}';
            document.head.appendChild(s);
        }

        function cargarCorreosExpediente() {
            var tab = document.getElementById('tab-correos');
            if (!tab) return;
            estilosCorreos();
            var expId = obtenerExpIdDoc();
            if (!expId) return;
            fetch('CorreoExpediente.ashx?accion=listar&expedienteId=' + expId + '&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    CORREOS_STATE.items = res.items || [];
                    CORREOS_STATE.smtpOk = !!res.smtpOk;
                    CORREOS_STATE.remCorreo = res.remitenteCorreo || '';
                    CORREOS_STATE.remNombre = res.remitenteNombre || 'Numeros-Asesoría Legal y Tributaria';
                    if (!CORREOS_STATE.selId && CORREOS_STATE.items.length) CORREOS_STATE.selId = CORREOS_STATE.items[0].id;
                    var badge = document.getElementById('badgeCorreos');
                    if (badge) badge.textContent = CORREOS_STATE.items.length;
                    renderBandejaCorreos();
                });
        }

        function nombrePersonaCorreo(raw) {
            var s = String(raw || '').trim();
            var m = s.match(/^"?([^"<]+?)"?\s*<[^>]+>$/);
            if (m && m[1].trim()) return m[1].trim();
            return s || 'Sin remitente';
        }
        function inicialesCorreo(nom) {
            var p = String(nom || '').replace(/[@.<>]/g, ' ').trim().split(/\s+/).filter(Boolean);
            if (p.length >= 2) return (p[0][0] + p[1][0]).toUpperCase();
            return p.length ? p[0].substring(0, 2).toUpperCase() : 'CR';
        }
        function limpiarAsuntoCorreo(asu) {
            return String(asu || '').replace(/^(\s*RE:\s*)?\[EXP-[^\]]+\]\s*/i, '$1').trim() || String(asu || '');
        }
        function separarCitasCorreo(cuerpo) {
            var txt = String(cuerpo || '');
            var rx = /\n(?=(?:El\s+.{5,60}\s+escribi[oó]:|On\s+.{5,60}\s+wrote:|-----+\s*Original Message|De:\s*[^\n]+\nEnviado|>))/i;
            var idx = txt.search(rx);
            if (idx > 0) return { main: txt.substring(0, idx).trim(), quoted: txt.substring(idx).trim() };
            return { main: txt, quoted: '' };
        }
        function renderAvatarCorreo(nombre, esEnv, grande) {
            var svgDir = esEnv
                ? '<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="#0A54A9" stroke-width="3"><line x1="7" y1="17" x2="17" y2="7"/><polyline points="7 7 17 7 17 17"/></svg>'
                : '<svg width="9" height="9" viewBox="0 0 24 24" fill="none" stroke="#047857" stroke-width="3"><line x1="17" y1="7" x2="7" y2="17"/><polyline points="17 17 7 17 7 7"/></svg>';
            return '<span class="cor-av ' + (esEnv ? 'cor-av--env' : 'cor-av--rec') + (grande ? ' cor-av--lg' : '') + '">' +
                escH(inicialesCorreo(nombre)) + '<span class="cor-av-dir">' + svgDir + '</span></span>';
        }

        function renderBandejaCorreos() {
            var tab = document.getElementById('tab-correos');
            if (!tab) return;
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asunto = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asunto ? (asunto.codigo || asunto.id) : ('EXP-' + obtenerExpIdDoc());

            var tot = CORREOS_STATE.items.length, env = 0, rec = 0;
            for (var i = 0; i < tot; i++) {
                if (CORREOS_STATE.items[i].direccion === 'ENVIADO') env++; else rec++;
            }
            var q = (CORREOS_STATE.bus || '').toLowerCase();
            var filtrados = CORREOS_STATE.items.filter(function (c) {
                if (CORREOS_STATE.filtro !== 'ALL' && c.direccion !== CORREOS_STATE.filtro) return false;
                if (q && (c.asunto + ' ' + c.de + ' ' + c.para + ' ' + c.cuerpo).toLowerCase().indexOf(q) < 0) return false;
                return true;
            });

            var selItem = null;
            for (var j = 0; j < filtrados.length; j++) if (filtrados[j].id === CORREOS_STATE.selId) { selItem = filtrados[j]; break; }
            if (!selItem && filtrados.length) { selItem = filtrados[0]; CORREOS_STATE.selId = selItem.id; }

            var svgClip = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="#64748B" stroke-width="2.2"><path d="M21.44 11.05l-9.19 9.19a6 6 0 0 1-8.49-8.49l9.19-9.19a4 4 0 0 1 5.66 5.66l-9.2 9.19a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>';
            var listHtml = '';
            for (var k = 0; k < filtrados.length; k++) {
                var c = filtrados[k];
                var adjs = [];
                try { adjs = JSON.parse(c.adjuntosJson || '[]'); } catch (e) { }
                var esEnv = c.direccion === 'ENVIADO';
                var persona = nombrePersonaCorreo(esEnv ? c.para : c.de);
                var asuLimpio = limpiarAsuntoCorreo(c.asunto);
                var fCorta = String(c.fecha || '').replace(' · ', ' ');
                listHtml += '<div class="cor-item' + (selItem && selItem.id === c.id ? ' active' : '') + '" onclick="seleccionarCorreoExp(' + c.id + ')">' +
                    renderAvatarCorreo(persona, esEnv, false) +
                    '<div style="flex:1;min-width:0;">' +
                    '<div style="display:flex;justify-content:space-between;align-items:center;gap:8px;">' +
                    '<span style="font-size:12.5px;font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(persona) + '</span>' +
                    '<span style="font-size:10.5px;color:#64748B;white-space:nowrap;flex-shrink:0;">' + escH(fCorta) + '</span></div>' +
                    '<div style="display:flex;align-items:center;gap:6px;margin-top:3px;">' +
                    '<span style="font-size:12px;font-weight:600;color:#334155;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;flex:1;">' + escH(asuLimpio) + '</span>' +
                    (adjs.length ? '<span title="' + adjs.length + ' adjunto(s)" style="display:inline-flex;">' + svgClip + '</span>' : '') +
                    (c.enBitacora ? '<span class="cor-dot-bit" title="Registrado en Bitácora" style="background:' + (esEnv ? '#0A54A9' : '#059669') + ';"></span>' : '') +
                    '</div></div></div>';
            }

            var viewHtml = '<div style="padding:48px 24px;text-align:center;color:#64748B;font-size:13px;">Selecciona un correo de la lista o haz clic en <strong>Redactar correo</strong> para enviar el primero.</div>';
            if (selItem) {
                var esEnvS = selItem.direccion === 'ENVIADO';
                var personaS = nombrePersonaCorreo(esEnvS ? selItem.para : selItem.de);
                var partes = separarCitasCorreo(selItem.cuerpo);
                var adjsS = [];
                try { adjsS = JSON.parse(selItem.adjuntosJson || '[]'); } catch (e) { }
                var adjHtml = '';
                for (var a = 0; a < adjsS.length; a++) {
                    adjHtml += '<div class="cor-att-row">' +
                        '<a class="cor-att-chip" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + adjsS[a].id + '" target="_blank">' + svgClip + '<span>' + escH(adjsS[a].nombre) + '</span><span style="color:#64748B;font-weight:500;">(' + escH(adjsS[a].tamano || '') + ')</span></a>' +
                        '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:4px 10px;font-size:11px;" data-id="' + adjsS[a].id + '" data-nom="' + escH(adjsS[a].nombre) + '" onclick="guardarAdjuntoEnDocs(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Guardar adjunto en Documentos</span>' +
                        '</div>';
                }
                viewHtml =
                    '<div style="padding:18px 22px;border-bottom:1px solid #f1f5f9;">' +
                    '<div style="display:flex;align-items:flex-start;justify-content:space-between;gap:12px;">' +
                    '<div style="display:flex;align-items:center;gap:12px;min-width:0;">' +
                    renderAvatarCorreo(personaS, esEnvS, true) +
                    '<div style="min-width:0;">' +
                    '<h3 style="margin:0 0 3px;font-size:15.5px;font-weight:800;color:#0F172A;">' + escH(selItem.asunto) + '</h3>' +
                    '<div style="font-size:12px;color:#475569;"><strong>' + (esEnvS ? 'Para: ' : 'De: ') + '</strong>' + escH(esEnvS ? selItem.para : selItem.de) + '</div>' +
                    '</div></div>' +
                    '<div style="text-align:right;flex-shrink:0;">' +
                    '<div style="font-size:11px;color:#64748B;font-weight:600;margin-bottom:5px;">' + escH(selItem.fecha) + '</div>' +
                    (selItem.enBitacora ? '<span class="cor-b-rec">&#10003; En Bitácora</span>' : '') +
                    '</div></div></div>' +
                    '<div style="padding:18px 22px;font-size:13px;color:#1E293B;line-height:1.6;white-space:pre-wrap;">' + escH(partes.main) +
                    (partes.quoted ? '<div><span role="button" tabindex="0" class="cor-quote-btn" onclick="var q=this.nextElementSibling;q.style.display=q.style.display===\'block\'?\'none\':\'block\';">&bull;&bull;&bull; Ver mensaje anterior citado</span><div class="cor-quote-box">' + escH(partes.quoted) + '</div></div>' : '') +
                    '</div>' +
                    (adjHtml ? '<div style="padding:0 22px 16px;"><div class="cor-att-card"><div style="font-size:10.5px;font-weight:800;color:#64748B;text-transform:uppercase;">Adjuntos (' + adjsS.length + ')</div>' + adjHtml + '</div></div>' : '') +
                    '<div style="padding:12px 22px;border-top:1px solid #f1f5f9;display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;background:#F8FAFC;">' +
                    '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:6px 13px;font-size:12px;display:inline-flex;align-items:center;gap:5px;" onclick="abrirModalCorreoATarea(' + selItem.id + ')">&#10003; Convertir en tarea</span>' +
                    '<span role="button" tabindex="0" class="fmodal-btn-save" style="padding:6px 14px;font-size:12px;display:inline-flex;align-items:center;gap:5px;" onclick="responderHiloCorreo(' + selItem.id + ')">&#8617; Responder</span></div>';
            }

            tab.innerHTML =
                '<div class="cor-bar">' +
                '<div class="cor-pills">' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'ALL' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'ALL\')">Todos (' + tot + ')</span>' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'ENVIADO' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'ENVIADO\')">Enviados (' + env + ')</span>' +
                '<span role="button" tabindex="0" class="cor-pill' + (CORREOS_STATE.filtro === 'RECIBIDO' ? ' active' : '') + '" onclick="setFiltroCorreoExp(\'RECIBIDO\')">Recibidos (' + rec + ')</span>' +
                '<input type="text" class="cor-search" placeholder="Buscar por asunto, remitente..." value="' + escH(CORREOS_STATE.bus) + '" oninput="CORREOS_STATE.bus=this.value;renderBandejaCorreos();" />' +
                '</div>' +
                '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                '<span role="button" tabindex="0" id="btnSyncImap" class="fmodal-btn-cancel" style="padding:7px 14px;font-size:12px;" onclick="sincronizarCorreosImap()">Sincronizar bandeja</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-cancel" style="padding:7px 14px;font-size:12px;" onclick="abrirModalArchivarCorreo()">Archivar desde Outlook / Gmail</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-save" style="padding:7px 16px;font-size:12px;" onclick="abrirModalRedactarCorreo()">Redactar correo</span>' +
                '</div></div>' +
                '<div class="cor-grid">' +
                '<div class="cor-list-card"><div class="cor-list-head"><span>Correos vinculados a [' + escH(cod) + ']</span><span>' + filtrados.length + ' mensaje(s)</span></div>' +
                (listHtml || '<div style="padding:28px;text-align:center;color:#94A3B8;font-size:12.5px;">No hay correos registrados aún.</div>') +
                '</div>' +
                '<div class="cor-view-card">' + viewHtml + '</div></div>';
        }

        window.setFiltroCorreoExp = function (f) { CORREOS_STATE.filtro = f; renderBandejaCorreos(); };

        window.sincronizarCorreosImap = function () {
            var expId = obtenerExpIdDoc();
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asuntoObj = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asuntoObj ? (asuntoObj.codigo || asuntoObj.id) : ('EXP-' + expId);
            var btn = document.getElementById('btnSyncImap');
            if (btn) {
                btn.innerHTML = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" style="vertical-align:-2px;margin-right:5px;animation:spin 1s linear infinite;"><path d="M21 12a9 9 0 1 1-6.219-8.56"/></svg>Sincronizando...';
                btn.style.pointerEvents = 'none';
                btn.style.opacity = '0.7';
            }
            fetch('CorreoExpediente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'sincronizar', expedienteId: expId, codigo: cod })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (btn) { btn.textContent = 'Sincronizar bandeja'; btn.style.pointerEvents = 'auto'; btn.style.opacity = '1'; }
                if (res && res.success) {
                    cargarCorreosExpediente();
                    if (res.nuevos > 0 && typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: res.nuevos > 0 ? (res.nuevos + ' correo(s) nuevo(s)') : 'Bandeja actualizada', text: res.nuevos > 0 ? 'Se importaron respuestas del expediente.' : 'No hay respuestas nuevas en los últimos 30 días.', timer: 1800, showConfirmButton: false });
                } else if (window.Swal) {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo sincronizar.' });
                }
            }).catch(function () {
                if (btn) { btn.textContent = 'Sincronizar bandeja'; btn.style.pointerEvents = 'auto'; btn.style.opacity = '1'; }
                if (window.Swal) Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo completar la acción, inténtalo nuevamente.' });
            });
        };
        window.seleccionarCorreoExp = function (id) { CORREOS_STATE.selId = id; renderBandejaCorreos(); };

        window.responderHiloCorreo = function (id) {
            var it = null;
            for (var i = 0; i < CORREOS_STATE.items.length; i++) if (CORREOS_STATE.items[i].id === id) { it = CORREOS_STATE.items[i]; break; }
            if (!it) return;
            var rawDest = String(it.direccion === 'ENVIADO' ? it.para : it.de || '');
            var emails = rawDest.match(/[^\s<>"',;]+@[^\s<>"',;]+\.[^\s<>"',;]{2,}/g);
            var dest = emails ? emails.join(', ') : rawDest.trim();
            var asu = /^\s*re\s*:/i.test(it.asunto || '') ? it.asunto : ('Re: ' + it.asunto);
            abrirModalRedactarCorreo(dest, asu);
        };

        window.abrirModalRedactarCorreo = function (paraPrefill, asuntoPrefill) {
            var expId = obtenerExpIdDoc();
            var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
            var fk = Object.keys(ASUNTOS_DB)[0];
            var asuntoObj = ASUNTOS_DB[cur] || (fk ? ASUNTOS_DB[fk] : null);
            var cod = asuntoObj ? (asuntoObj.codigo || asuntoObj.id) : ('EXP-' + expId);
            var cliMail = '', contraMail = '';
            if (asuntoObj && asuntoObj.contactos) {
                for (var cx = 0; cx < asuntoObj.contactos.length; cx++) {
                    var cItem = asuntoObj.contactos[cx];
                    var m = String(cItem.email || '').match(/[^\s·]+@[^\s·]+/);
                    if (!m) continue;
                    if (cItem.rol && cItem.rol.indexOf('Cliente') === 0 && !cliMail) cliMail = m[0];
                    else if (!contraMail) contraMail = m[0];
                }
            }
            var paraDef = paraPrefill || cliMail;
            var asuDef = asuntoPrefill || ('[' + cod + '] ' + (asuntoObj ? asuntoObj.titulo : 'Comunicación del expediente'));

            fetch('DocumentoExpediente.ashx?accion=listar&expedienteId=' + expId)
                .then(function (r) { return r.json(); })
                .then(function (docRes) {
                    var docs = (docRes && docRes.success && docRes.items) ? docRes.items : [];
                    var old = document.getElementById('modalRedCorBg');
                    if (old && old.parentNode) old.parentNode.removeChild(old);

                    var docsHtml = '';
                    for (var i = 0; i < docs.length; i++) {
                        docsHtml += '<label style="display:flex;align-items:center;gap:8px;padding:7px 10px;border:1px solid #E2E8F0;border-radius:10px;background:#fff;cursor:pointer;font-size:12px;">' +
                            '<input type="checkbox" class="chk-doc-mail" value="' + docs[i].id + '" />' +
                            '<div style="min-width:0;flex:1;"><div style="font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(docs[i].nombre) + '</div>' +
                            '<div style="font-size:10.5px;color:#64748B;">' + escH(docs[i].tipo) + ' · ' + escH(docs[i].tamano) + '</div></div></label>';
                    }

                    var bg = document.createElement('div');
                    bg.id = 'modalRedCorBg';
                    bg.className = 'cor-drw-bg';
                    bg.innerHTML =
                        '<aside class="cor-drw">' +
                        '<div class="cor-drw-head">' +
                        '<div style="display:flex;align-items:center;gap:10px;">' +
                        '<span style="width:36px;height:36px;border-radius:10px;background:#0F315F;color:#fff;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="4" width="20" height="16" rx="2"/><polyline points="22 6 12 13 2 6"/></svg></span>' +
                        '<div><div style="display:flex;align-items:center;gap:8px;"><strong style="font-size:15.5px;color:#0F172A;">Redactar Correo</strong>' +
                        '<span style="font-family:monospace;font-size:11px;font-weight:700;background:#EFF6FF;color:#0A54A9;padding:2px 8px;border-radius:9999px;">' + escH(cod) + '</span></div>' +
                        '<div style="font-size:11.5px;color:#64748B;margin-top:2px;">Remitente: ' + escH(CORREOS_STATE.remCorreo || 'Sin configurar') + '</div></div></div>' +
                        '<span role="button" tabindex="0" class="fmodal-close" id="btnRedClose">&#10005;</span></div>' +
                        '<div class="cor-drw-body">' +
                        '<div><div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;"><label class="fmodal-lbl" style="margin:0;">PARA (DESTINATARIOS) *</label>' +
                        (contraMail ? '<span role="button" tabindex="0" id="btnAddContraChip" style="font-size:11.5px;font-weight:700;color:#0A54A9;cursor:pointer;">+ Contraparte</span>' : '') +
                        '</div><div id="paraChipsBox" class="chip-box" onclick="document.getElementById(\'mailParaInp\').focus()"><input id="mailParaInp" class="chip-inp" placeholder="Agregar correo y presionar Enter..." /></div><div id="errParaChip" style="display:none;color:#DC2626;font-size:11.5px;font-weight:600;margin-top:4px;"></div></div>' +
                        '<div><label class="fmodal-lbl">COPIA (CC)</label><input id="mailCc" class="fmodal-inp" placeholder="Copia (CC) opcional · ej. coordinacion@numerosasesores.com" /></div>' +
                        '<div><label class="fmodal-lbl">ASUNTO DEL CORREO *</label><input id="mailAsunto" class="fmodal-inp" value="' + escH(asuDef) + '" /></div>' +
                        '<div><label class="fmodal-lbl">MENSAJE *</label><textarea id="mailCuerpo" class="fmodal-inp" rows="7" style="width:100% !important;min-height:145px;resize:vertical;" placeholder="Estimado equipo..."></textarea></div>' +
                        '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px;">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;">' +
                        '<span style="font-size:11px;font-weight:800;color:#334155;">Documentos adjuntos (<span id="lblCntDocsMail">' + docs.length + '</span>)</span>' +
                        '<input type="file" id="inpAdjNuevoMail" style="display:none;" />' +
                        '<span role="button" tabindex="0" id="btnAdjNuevoMail" style="font-size:11.5px;font-weight:700;color:#0A54A9;cursor:pointer;">+ Agregar archivo</span></div>' +
                        '<div id="listaDocsMail" style="display:flex;flex-direction:column;gap:6px;max-height:130px;overflow-y:auto;">' + (docsHtml || '<div id="lblSinDocsMail" style="font-size:11.5px;color:#94A3B8;">Sin documentos en el expediente.</div>') + '</div></div>' +
                        '<label style="display:flex;align-items:center;gap:8px;font-size:12px;font-weight:600;color:#334155;cursor:pointer;">' +
                        '<input type="checkbox" id="mailEnBitacora" checked="checked" /> Guardar constancia automática en la Bitácora del expediente</label>' +
                        '</div>' +
                        '<div class="cor-drw-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnRedCancel">Cancelar</span>' +
                        '<span role="button" tabindex="0" class="fmodal-btn-save" id="btnRedEnviar">Enviar Correo</span></div></aside>';
                    document.body.appendChild(bg);
                    setTimeout(function () { bg.classList.add('open'); }, 10);

                    function cerrar() { bg.classList.remove('open'); setTimeout(function () { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }, 220); }
                    bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                    document.getElementById('btnRedClose').onclick = cerrar;
                    document.getElementById('btnRedCancel').onclick = cerrar;
                    document.getElementById('btnAdjNuevoMail').onclick = function () { document.getElementById('inpAdjNuevoMail').click(); };
                    document.getElementById('inpAdjNuevoMail').onchange = function () {
                        var file = this.files && this.files[0];
                        if (!file) return;
                        var fd = new FormData();
                        fd.append('expedienteId', expId);
                        fd.append('tipoDocumento', 'Adjunto Correo');
                        fd.append('version', 'v1.0');
                        fd.append('archivo', file);
                        var btnA = document.getElementById('btnAdjNuevoMail');
                        btnA.textContent = 'Subiendo...';
                        fetch('DocumentoExpediente.ashx', { method: 'POST', body: fd })
                            .then(function (r) { return r.json(); })
                            .then(function (res) {
                                btnA.textContent = '+ Agregar';
                                if (!res || !res.success) { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo subir.' }); return; }
                                var sin = document.getElementById('lblSinDocsMail');
                                if (sin && sin.parentNode) sin.parentNode.removeChild(sin);
                                var lista = document.getElementById('listaDocsMail');
                                var tam = file.size >= 1048576 ? (file.size / 1048576).toFixed(1) + ' MB' : Math.round(file.size / 1024) + ' KB';
                                var lbl = document.createElement('label');
                                lbl.style.cssText = 'display:flex;align-items:center;gap:8px;padding:7px 10px;border:1px solid #BFDBFE;border-radius:10px;background:#EFF6FF;cursor:pointer;font-size:12px;';
                                lbl.innerHTML = '<input type="checkbox" class="chk-doc-mail" value="' + res.documentoId + '" checked="checked" />' +
                                    '<div style="min-width:0;flex:1;"><div style="font-weight:700;color:#0F172A;overflow:hidden;text-overflow:ellipsis;white-space:nowrap;">' + escH(file.name) + '</div>' +
                                    '<div style="font-size:10.5px;color:#0A54A9;">Adjunto Correo · ' + tam + '</div></div>';
                                lista.insertBefore(lbl, lista.firstChild);
                                var cnt = document.getElementById('lblCntDocsMail');
                                if (cnt) cnt.textContent = parseInt(cnt.textContent || '0', 10) + 1;
                                cargarDocumentosExpediente();
                            });
                        this.value = '';
                    };
                    var paraChipsArr = [];
                    var rxMail = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;
                    function mostrarErrPara(msg) {
                        var err = document.getElementById('errParaChip');
                        var box = document.getElementById('paraChipsBox');
                        if (err) { err.textContent = msg || ''; err.style.display = msg ? 'block' : 'none'; }
                        if (box) box.style.borderColor = msg ? '#DC2626' : '#cbd5e1';
                    }
                    function agregarChipPara(email, etq) {
                        var em = String(email || '').trim();
                        if (!em) { mostrarErrPara(''); return true; }
                        if (!rxMail.test(em)) {
                            mostrarErrPara('"' + em + '" no es un correo válido (ej. nombre@dominio.com).');
                            return false;
                        }
                        for (var i = 0; i < paraChipsArr.length; i++) {
                            if (paraChipsArr[i].email.toLowerCase() === em.toLowerCase()) {
                                mostrarErrPara('El correo "' + em + '" ya fue agregado.');
                                return false;
                            }
                        }
                        mostrarErrPara('');
                        paraChipsArr.push({ email: em, etq: etq || '' });
                        renderParaChips();
                        return true;
                    }
                    function renderParaChips() {
                        var box = document.getElementById('paraChipsBox');
                        var inp = document.getElementById('mailParaInp');
                        if (!box || !inp) return;
                        var viejos = box.querySelectorAll('.mail-chip');
                        for (var i = 0; i < viejos.length; i++) box.removeChild(viejos[i]);
                        for (var j = 0; j < paraChipsArr.length; j++) {
                            (function (idx) {
                                var ch = document.createElement('span');
                                ch.className = 'mail-chip';
                                ch.style.cursor = 'pointer';
                                ch.title = 'Clic para editar';
                                ch.innerHTML = escH(paraChipsArr[idx].email + (paraChipsArr[idx].etq ? ' (' + paraChipsArr[idx].etq + ')' : '')) +
                                    ' <span class="mail-chip-x">&#10005;</span>';
                                ch.onclick = function (ev) {
                                    ev.stopPropagation();
                                    var item = paraChipsArr.splice(idx, 1)[0];
                                    renderParaChips();
                                    if (item) {
                                        inp.value = item.email;
                                        inp.focus();
                                        try { inp.setSelectionRange(item.email.length, item.email.length); } catch (ex) { }
                                    }
                                };
                                ch.querySelector('.mail-chip-x').onclick = function (ev) { ev.stopPropagation(); paraChipsArr.splice(idx, 1); renderParaChips(); };
                                box.insertBefore(ch, inp);
                            })(j);
                        }
                    }
                    if (paraDef) {
                        paraDef.split(/[,;]+/).forEach(function (p) { agregarChipPara(p, p.trim() === cliMail ? 'Cliente' : ''); });
                    }
                    var inpPara = document.getElementById('mailParaInp');
                    if (inpPara) {
                        inpPara.oninput = function () { mostrarErrPara(''); };
                        inpPara.onkeydown = function (e) {
                            if (e.key === 'Enter' || e.key === ',' || e.key === ';') {
                                e.preventDefault();
                                if (agregarChipPara(this.value.replace(/[,;]/g, ''), '')) this.value = '';
                            } else if (e.key === 'Backspace' && !this.value && paraChipsArr.length) {
                                paraChipsArr.pop();
                                renderParaChips();
                            }
                        };
                        inpPara.onblur = function () { if (this.value.trim() && agregarChipPara(this.value.replace(/[,;]/g, ''), '')) this.value = ''; };
                    }
                    var btnContra = document.getElementById('btnAddContraChip');
                    if (btnContra && contraMail) btnContra.onclick = function () { agregarChipPara(contraMail, 'Contraparte'); };

                    document.getElementById('btnRedEnviar').onclick = function () {
                        var inpP = document.getElementById('mailParaInp');
                        if (inpP && inpP.value.trim()) {
                            if (!agregarChipPara(inpP.value.replace(/[,;]/g, ''), '')) { inpP.focus(); return; }
                            inpP.value = '';
                        }
                        var para = paraChipsArr.map(function (c) { return c.email; }).join(', ');
                        var cc = document.getElementById('mailCc').value.trim();
                        var asu = document.getElementById('mailAsunto').value.trim();
                        var cue = document.getElementById('mailCuerpo').value.trim();
                        if (!para) { mostrarErrPara('Agrega al menos un destinatario válido.'); if (inpP) inpP.focus(); return; }
                        if (cc) {
                            var ccArr = cc.split(/[,;]+/);
                            for (var ci = 0; ci < ccArr.length; ci++) {
                                var cEm = ccArr[ci].trim();
                                if (cEm && !rxMail.test(cEm)) {
                                    Swal.fire({ icon: 'warning', title: 'Copia (CC) inválida', text: 'El correo "' + cEm + '" en CC no tiene formato válido.' });
                                    return;
                                }
                            }
                        }
                        if (!asu || !cue) {
                            Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa el Asunto y Contenido del mensaje.' });
                            return;
                        }
                        var cc = document.getElementById('mailCc').value.trim();
                        var asu = document.getElementById('mailAsunto').value.trim();
                        var cue = document.getElementById('mailCuerpo').value.trim();
                        if (!para || !asu || !cue) {
                            Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa Para, Asunto y Contenido.' });
                            return;
                        }
                        var docIds = [];
                        var chks = bg.querySelectorAll('.chk-doc-mail:checked');
                        for (var c = 0; c < chks.length; c++) docIds.push(parseInt(chks[c].value, 10));
                        var btnE = document.getElementById('btnRedEnviar');
                        btnE.textContent = 'Enviando...';
                        btnE.style.pointerEvents = 'none';
                        fetch('CorreoExpediente.ashx', {
                            method: 'POST',
                            headers: { 'Content-Type': 'application/json; charset=utf-8' },
                            body: JSON.stringify({ accion: 'enviar', expedienteId: expId, para: para, cc: cc, asunto: asu, cuerpo: cue, documentoIds: docIds, enBitacora: document.getElementById('mailEnBitacora').checked })
                        }).then(function (r) { return r.json(); }).then(function (res) {
                            btnE.textContent = 'Enviar Correo';
                            btnE.style.pointerEvents = 'auto';
                            if (res && res.success) {
                                cerrar();
                                CORREOS_STATE.selId = res.correoId;
                                cargarCorreosExpediente();
                                Swal.fire({ icon: 'success', title: 'Correo enviado con éxito', text: 'Correo enviado y registrado en el expediente.', timer: 1600, showConfirmButton: false });
                            } else {
                                Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo enviar.' });
                            }
                        }).catch(function () {
                            btnE.textContent = 'Enviar Correo';
                            btnE.style.pointerEvents = 'auto';
                            Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo conectar con el servidor.' });
                        });
                    };
                });
        };

        window.guardarAdjuntoEnDocs = function (docId, nombre) {
            var expId = obtenerExpIdDoc();
            fetch('CorreoExpediente.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({ accion: 'guardaradjuntodoc', expedienteId: expId, documentoId: docId })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    if (typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                    if (window.Swal) Swal.fire({ icon: 'success', title: 'Documento guardado en el expediente', text: '"' + nombre + '" ya está disponible en la pestaña Documentos.', timer: 1600, showConfirmButton: false });
                } else if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        };

        window.abrirModalCorreoATarea = function (correoId) {
            var it = null;
            for (var i = 0; i < CORREOS_STATE.items.length; i++) if (CORREOS_STATE.items[i].id === correoId) { it = CORREOS_STATE.items[i]; break; }
            if (!it || !window.Swal) return;
            var expId = obtenerExpIdDoc();
            var d = new Date(); d.setDate(d.getDate() + 3);
            var defFec = d.toISOString().slice(0, 10);
            fetch('GuardarResponsable.ashx?accion=listar').then(function (r) { return r.json(); }).then(function (rRes) {
                var resps = (rRes && rRes.responsables) ? rRes.responsables : [];
                var respOpts = resps.map(function (x) { return '<option value="' + escH(x) + '">' + escH(x) + '</option>'; }).join('');
                Swal.fire({
                    title: 'Convertir correo en tarea',
                    html: '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Título de la tarea *</label><input id="swCorTit" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + escH(limpiarAsuntoCorreo(it.asunto)) + '" /></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Instrucción / Descripción</label><textarea id="swCorDesc" class="fmodal-inp" rows="3" style="width:100%;box-sizing:border-box;margin-top:3px;">' + escH((it.cuerpo || '').substring(0, 600)) + '</textarea></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Responsable</label><select id="swCorResp" class="fmodal-inp" style="width:100%;margin-top:3px;">' + (respOpts || '<option value="">Sin asignar</option>') + '</select></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha límite</label><input type="date" id="swCorFec" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defFec + '" /></div></div></div>',
                    showCancelButton: true,
                    confirmButtonText: 'Crear tarea',
                    cancelButtonText: 'Cancelar',
                    confirmButtonColor: '#0A54A9',
                    preConfirm: function () {
                        var t = (document.getElementById('swCorTit').value || '').trim();
                        if (!t) { Swal.showValidationMessage('Ingresa el título de la tarea'); return false; }
                        return {
                            titulo: t,
                            descripcion: document.getElementById('swCorDesc').value || '',
                            responsable: document.getElementById('swCorResp').value || '',
                            fechaLimite: document.getElementById('swCorFec').value || ''
                        };
                    }
                }).then(function (r) {
                    if (!r.isConfirmed || !r.value) return;
                    fetch('CorreoExpediente.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'convertirtarea', expedienteId: expId, titulo: r.value.titulo, descripcion: r.value.descripcion, responsable: r.value.responsable, prioridad: 'ALTA', fechaLimite: r.value.fechaLimite })
                    }).then(function (x) { return x.json(); }).then(function (res) {
                        if (res && res.success) Swal.fire({ icon: 'success', title: 'Tarea creada y registrada en Bitácora', timer: 1600, showConfirmButton: false });
                        else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo crear la tarea.' });
                    });
                });
            });
        };

        window.abrirModalArchivarCorreo = function () {
            var expId = obtenerExpIdDoc();
            var old = document.getElementById('modalArcCorBg');
            if (old && old.parentNode) old.parentNode.removeChild(old);
            var bg = document.createElement('div');
            bg.id = 'modalArcCorBg';
            bg.className = 'legal-modal-overlay is-active';
            bg.style.zIndex = '99999';
            bg.innerHTML =
                '<div class="fmodal-card">' +
                '<div class="fmodal-head"><h3>Archivar Correo Externo (Outlook / Gmail)</h3><button type="button" class="fmodal-close" id="btnArcClose">&times;</button></div>' +
                '<div class="fmodal-body">' +
                '<div style="background:#EFF6FF;border:1px dashed #93C5FD;border-radius:10px;padding:10px 12px;">' +
                '<label class="fmodal-lbl" style="color:#0F315F;margin-bottom:4px;">Importar archivo .eml / .msg (opcional, extrae datos y adjuntos en 1 clic)</label>' +
                '<input type="file" id="arcEmlFile" accept=".eml,.msg" class="fmodal-inp" style="background:#fff;" /></div>' +
                '<div><label class="fmodal-lbl">Categoría</label><select id="arcCat" class="fmodal-inp">' +
                '<option value="Notificación Judicial">Notificación Judicial</option><option value="Notificación SRI">Notificación SRI</option><option value="Avance Corresponsal">Avance Corresponsal</option><option value="Comunicación Cliente">Comunicación Cliente</option></select></div>' +
                '<div><label class="fmodal-lbl">De (Remitente externo)</label><input id="arcDe" class="fmodal-inp" placeholder="Ej. notificaciones@funcionjudicial.gob.ec" /></div>' +
                '<div><label class="fmodal-lbl">Asunto</label><input id="arcAsu" class="fmodal-inp" placeholder="Asunto del correo recibido" /></div>' +
                '<div><label class="fmodal-lbl">Contenido / Resumen del correo</label><textarea id="arcCue" class="fmodal-inp" rows="4" placeholder="Pega aquí el contenido del correo o sube un .eml arriba..."></textarea></div>' +
                '<div><label class="fmodal-lbl">Adjuntos adicionales (opcional)</label><input type="file" id="arcAdjs" multiple class="fmodal-inp" /></div>' +
                '<label style="display:flex;align-items:center;gap:8px;font-size:12px;font-weight:600;cursor:pointer;"><input type="checkbox" id="arcBit" checked="checked" /> Registrar también en Bitácora</label>' +
                '</div>' +
                '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnArcCancel">Cancelar</span>' +
                '<span role="button" tabindex="0" class="fmodal-btn-save" id="btnArcSave">Archivar correo</span></div></div>';
            document.body.appendChild(bg);
            function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
            bg.addEventListener('click', function (e) { if (e.target === bg) cerrar(); });
            document.getElementById('btnArcClose').onclick = cerrar;
            document.getElementById('btnArcCancel').onclick = cerrar;
            document.getElementById('btnArcSave').onclick = function () {
                var eml = document.getElementById('arcEmlFile').files[0];
                var de = document.getElementById('arcDe').value.trim();
                var asu = document.getElementById('arcAsu').value.trim();
                var cue = document.getElementById('arcCue').value.trim();
                if (!eml && (!de || !asu || !cue)) { Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Sube un .eml o completa Remitente, Asunto y Contenido.' }); return; }
                var fd = new FormData();
                fd.append('accion', 'archivarexterno');
                fd.append('expedienteId', expId);
                fd.append('categoria', document.getElementById('arcCat').value);
                fd.append('de', de);
                fd.append('asunto', asu);
                fd.append('cuerpo', cue);
                fd.append('enBitacora', document.getElementById('arcBit').checked ? 'true' : 'false');
                if (eml) fd.append('archivoEml', eml);
                var adjs = document.getElementById('arcAdjs').files;
                for (var i = 0; i < adjs.length; i++) fd.append('adj_' + i, adjs[i]);
                fetch('CorreoExpediente.ashx', { method: 'POST', body: fd })
                    .then(function (r) { return r.json(); }).then(function (res) {
                        if (res && res.success) {
                            cerrar();
                            CORREOS_STATE.selId = res.correoId;
                            cargarCorreosExpediente();
                            if (typeof cargarDocumentosExpediente === 'function') cargarDocumentosExpediente();
                            Swal.fire({ icon: 'success', title: 'Correo archivado', timer: 1400, showConfirmButton: false });
                        } else { Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo archivar.' }); }
                    });
            };
        };

        setTimeout(cargarCorreosExpediente, 300);

        window.cargarPapelesPendientes = function () {
            var expId = obtenerExpIdDoc();
            var tb = document.getElementById('containerPapelesPendientes');
            var b = document.getElementById('badgePapelesPend');
            if (!tb) return;
            if (!expId) {
                if (b) { b.textContent = '0'; b.style.display = 'none'; }
                tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:20px;">Selecciona un expediente para ver sus papeles pendientes.</td></tr>';
                return;
            }
            if (b) { b.textContent = '0'; b.style.display = 'none'; }
            tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#94a3b8;padding:18px;">Cargando...</td></tr>';
            fetch('DocumentoPendiente.ashx?accion=listar&asuntoId=' + expId + '&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    var items = res.items || [];
                    var pendCount = items.filter(function (x) { return x.estado !== 'Recibido'; }).length;
                    if (b) { b.textContent = pendCount; b.style.display = pendCount > 0 ? 'inline-block' : 'none'; }
                    if (!items.length) {
                        tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:20px;">No hay papeles pendientes de terceros en este expediente.</td></tr>';
                        return;
                    }
                    var html = '';
                    for (var i = 0; i < items.length; i++) {
                        var p = items[i];
                        var badge = '<span style="background:#EFF6FF;color:#0A54A9;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Pendiente</span>';
                        if (p.semaforo === 'ROJO') badge = '<span style="background:#FEF2F2;color:#DC2626;border:1px solid #FECACA;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Insistir hoy / Vencido</span>';
                        else if (p.semaforo === 'AMBAR') badge = '<span style="background:#FEF3C7;color:#B45309;border:1px solid #FDE68A;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Próximo a insistir</span>';
                        else if (p.semaforo === 'VERDE') badge = '<span style="background:#ECFDF5;color:#047857;border:1px solid #A7F3D0;padding:3px 9px;border-radius:9999px;font-size:11px;font-weight:800;">Recibido</span>';

                        var acc = p.estado === 'Recibido'
                            ? ('<a class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap" style="display:inline-flex;align-items:center;padding:6px 11px;border-radius:10px;font-size:11.5px;font-weight:700;background:#F1F5F9;color:#0F315F;border:1px solid #CBD5E1;text-decoration:none;white-space:nowrap;" href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + p.documentoRecibidoId + '" target="_blank">Ver recibido</a>')
                            : ('<div class="flex justify-end gap-1.5 flex-wrap" style="display:inline-flex;justify-content:flex-end;gap:6px;flex-wrap:wrap;">' +
                               '<button type="button" class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap bg-amber-50 hover:bg-amber-100 text-amber-800 border border-amber-200" style="padding:6px 10px;border-radius:10px;font-size:11.5px;font-weight:700;background:#FFFBEB;color:#92400E;border:1px solid #FDE68A;cursor:pointer;box-shadow:none;white-space:nowrap;" data-id="' + p.id + '" data-nom="' + escH(p.documento) + '" onclick="registrarInsistenciaPapel(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Registrar insistencia</button>' +
                               '<button type="button" class="px-3 py-1.5 rounded-xl text-xs font-bold shadow-none whitespace-nowrap bg-[#0A54A9] hover:bg-[#0F315F] text-white border-0" style="padding:6px 10px;border-radius:10px;font-size:11.5px;font-weight:700;background:#0A54A9;color:#FFFFFF;border:none;cursor:pointer;box-shadow:none;white-space:nowrap;" data-id="' + p.id + '" data-nom="' + escH(p.documento) + '" onclick="recibirPapelTercero(this.getAttribute(\'data-id\'), this.getAttribute(\'data-nom\'))">Recibido y adjuntar</button>' +
                               '</div>');

                        html += '<tr>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;"><strong>' + escH(p.documento) + '</strong>' + (p.ultimaInsistencia ? '<div style="font-size:10.5px;color:#64748B;">Última gestión: ' + escH(p.ultimaInsistencia) + '</div>' : '') + '</td>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;"><span style="font-size:11px;color:#64748B;font-weight:700;">' + escH(p.terceroTipo) + '</span><br/><strong>' + escH(p.terceroNombre) + '</strong></td>' +
                            '<td class="px-3 py-2.5 whitespace-nowrap" style="padding:10px 10px;white-space:nowrap;">' + escH(p.fechaInsistirFmt) + '</td>' +
                            '<td class="px-3 py-2.5" style="padding:10px 10px;">' + escH(p.responsable) + '</td>' +
                            '<td class="px-3 py-2.5 whitespace-nowrap" style="padding:10px 10px;white-space:nowrap;">' + badge + '</td>' +
                            '<td class="px-3 py-2.5 text-right" style="padding:10px 10px;text-align:right;">' + acc + '</td></tr>';
                    }
                    tb.innerHTML = html;
                });
        };

        window.abrirModalPapelPendiente = function () {
            var expId = obtenerExpIdDoc();
            if (!expId || !window.Swal) return;
            var hoy = new Date().toISOString().slice(0, 10);
            var dIns = new Date(); dIns.setDate(dIns.getDate() + 3);
            var defIns = dIns.toISOString().slice(0, 10);
            fetch('GuardarResponsable.ashx?accion=listar').then(function (r) { return r.json(); }).then(function (rRes) {
                var resps = (rRes && rRes.responsables) ? rRes.responsables : [];
                var respOpts = resps.map(function (x) { return '<option value="' + escH(x) + '">' + escH(x) + '</option>'; }).join('');
                Swal.fire({
                    title: 'Solicitar papel a tercero',
                    html: '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Documento requerido *</label><input id="swPapDoc" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Poder apostillado / Partida certificada" /></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1.3fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Tipo de tercero *</label><select id="swPapTip" class="fmodal-inp" style="width:100%;margin-top:3px;"><option value="Cliente">Cliente</option><option value="Juzgado / Entidad">Juzgado / Entidad</option><option value="Notaría">Notaría</option><option value="Corresponsal País">Corresponsal País</option></select></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Nombre del tercero *</label><input id="swPapNom" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Notaría 14 / Corresponsal Perú" /></div></div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha solicitud</label><input type="date" id="swPapFSol" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + hoy + '" /></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Fecha para insistir *</label><input type="date" id="swPapFIns" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defIns + '" /></div></div>' +
                        '<div><label style="font-weight:700;color:#334155;">Responsable de seguimiento</label><select id="swPapResp" class="fmodal-inp" style="width:100%;margin-top:3px;">' + (respOpts || '<option value="">Sin asignar</option>') + '</select></div>' +
                        '<label style="display:flex;align-items:center;gap:8px;font-weight:600;color:#334155;margin-top:2px;"><input type="checkbox" id="swPapRec" checked="checked" /> Crear recordatorio automático en Calendario / Tareas</label></div>',
                    showCancelButton: true,
                    confirmButtonText: 'Registrar solicitud',
                    cancelButtonText: 'Cancelar',
                    confirmButtonColor: '#0A54A9',
                    preConfirm: function () {
                        var d = (document.getElementById('swPapDoc').value || '').trim();
                        var n = (document.getElementById('swPapNom').value || '').trim();
                        var fi = (document.getElementById('swPapFIns').value || '').trim();
                        if (!d || !n || !fi) { Swal.showValidationMessage('Completa documento, tercero y fecha para insistir.'); return false; }
                        return { documentoRequerido: d, terceroTipo: document.getElementById('swPapTip').value, terceroNombre: n, fechaSolicitud: document.getElementById('swPapFSol').value, fechaInsistir: fi, responsable: document.getElementById('swPapResp').value, crearRecordatorio: document.getElementById('swPapRec').checked };
                    }
                }).then(function (r) {
                    if (!r.isConfirmed || !r.value) return;
                    var p = r.value; p.accion = 'crear'; p.asuntoId = expId;
                    fetch('DocumentoPendiente.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json; charset=utf-8' }, body: JSON.stringify(p) })
                        .then(function (x) { return x.json(); }).then(function (res) {
                            if (res && res.success) { cargarPapelesPendientes(); Swal.fire({ icon: 'success', title: 'Registro guardado correctamente', timer: 1400, showConfirmButton: false }); }
                            else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                        });
                });
            });
        };

        window.registrarInsistenciaPapel = function (pendId, docNombre) {
            var expId = obtenerExpIdDoc();
            var d = new Date(); d.setDate(d.getDate() + 3);
            var defFec = d.toISOString().slice(0, 10);
            Swal.fire({
                title: 'Registrar insistencia',
                html: '<p style="font-size:12.5px;color:#475569;margin:0 0 10px;"><strong>' + escH(docNombre) + '</strong></p>' +
                    '<div style="text-align:left;display:flex;flex-direction:column;gap:8px;font-size:12.5px;">' +
                    '<div><label style="font-weight:700;">Nueva fecha para volver a insistir *</label><input type="date" id="swInsFec" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" value="' + defFec + '" /></div>' +
                    '<div><label style="font-weight:700;">Detalle de la gestión (se guarda en Bitácora)</label><input id="swInsNota" class="fmodal-inp" style="width:100%;box-sizing:border-box;margin-top:3px;" placeholder="Ej. Se llamó a notaría, prometieron entrega el viernes" /></div></div>',
                showCancelButton: true,
                confirmButtonText: 'Guardar insistencia',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0A54A9',
                preConfirm: function () {
                    var nf = (document.getElementById('swInsFec').value || '').trim();
                    if (!nf) { Swal.showValidationMessage('Selecciona la nueva fecha para insistir'); return false; }
                    return { nuevaFechaInsistir: nf, nota: document.getElementById('swInsNota').value || '' };
                }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                fetch('DocumentoPendiente.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ accion: 'insistir', asuntoId: expId, pendienteId: pendId, nuevaFechaInsistir: r.value.nuevaFechaInsistir, nota: r.value.nota })
                }).then(function (x) { return x.json(); }).then(function (res) {
                    if (res && res.success) { cargarPapelesPendientes(); Swal.fire({ icon: 'success', title: 'Insistencia registrada en Bitácora', timer: 1500, showConfirmButton: false }); }
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                });
            });
        };

        window.recibirPapelTercero = function (pendId, docNombre) {
            var expId = obtenerExpIdDoc();
            Swal.fire({
                title: 'Recibir y adjuntar documento',
                html: '<p style="font-size:12.5px;color:#475569;margin:0 0 10px;">Sube el archivo recibido para <strong>' + escH(docNombre) + '</strong>. Se guardará en Documentos y se registrará en la Bitácora.</p>' +
                    '<input type="file" id="swRecFile" class="fmodal-inp" style="width:100%;box-sizing:border-box;" />',
                showCancelButton: true,
                confirmButtonText: 'Recibir y guardar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#047857',
                preConfirm: function () {
                    var f = document.getElementById('swRecFile').files[0];
                    if (!f) { Swal.showValidationMessage('Selecciona el archivo recibido'); return false; }
                    return f;
                }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                var fd = new FormData();
                fd.append('pendienteId', pendId);
                fd.append('asuntoId', expId);
                fd.append('archivo', r.value);
                fetch('DocumentoPendiente.ashx', { method: 'POST', body: fd })
                    .then(function (x) { return x.json(); }).then(function (res) {
                        if (res && res.success) { cargarDocumentosExpediente(); Swal.fire({ icon: 'success', title: 'Documento guardado en el expediente', timer: 1600, showConfirmButton: false }); }
                        else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo completar la acción.' });
                    });
            });
        };
        setTimeout(function () {
            if ((new URLSearchParams(window.location.search || '')).get('tab') === 'correos') {
                var bt = document.querySelector('.ficha-tab-btn[data-tab="tab-correos"]');
                if (bt) bt.click();
            }
        }, 150);

        window.irAPestanaBitacora = function () {
            var btn = document.querySelector('.ficha-tab-btn[data-tab="tab-bitacora"]');
            if (btn) btn.click();
        };

        function calcularTextoPlazo(limiteStr) {
            if (!limiteStr || !/^\d{2}\/\d{2}\/\d{4}$/.test(limiteStr)) return escH(limiteStr || 'Por definir');
            var p = limiteStr.split('/');
            var fLim = new Date(parseInt(p[2], 10), parseInt(p[1], 10) - 1, parseInt(p[0], 10));
            var hoy = new Date(); hoy.setHours(0, 0, 0, 0);
            var diff = Math.round((fLim - hoy) / 86400000);
            var extra = diff > 0 ? ' (En ' + diff + ' días)' : (diff === 0 ? ' (Vence hoy)' : ' (Hace ' + Math.abs(diff) + ' días)');
            return escH(limiteStr + extra);
        }

        function enriquecerVistaResumen(asunto) {
            if (!asunto) return;
            var matTop = document.getElementById('lblBadgeMateriaTop');
            if (matTop) matTop.textContent = 'Materia: ' + (asunto.materia || 'General');

            var valCp = document.getElementById('valContraparte');
            if (valCp) {
                var htmlCp = '<div>' + escH(asunto.contraparte || 'No aplica / Sin contraparte') + '</div>';
                if (asunto.abogadoContra) {
                    var partesAbg = String(asunto.abogadoContra).split('|');
                    htmlCp += '<div style="font-size:.76rem;color:#0A54A9;font-weight:700;margin-top:2px;">Abg. Patrocinador: ' + escH(partesAbg[0].trim()) + '</div>';
                }
                valCp.innerHTML = htmlCp;
            }

            var contC = document.getElementById('containerContactos');
            if (contC && Array.isArray(asunto.contactos)) {
                var hc = '';
                for (var i = 0; i < asunto.contactos.length; i++) {
                    var c = asunto.contactos[i];
                    var esCli = (c.rol && c.rol.indexOf('Cliente') === 0);
                    var ini = obtenerInicialesContraparte(c.nombre);
                    var abgRaw = c.abogado || (!esCli ? (asunto.abogadoContra || '') : '');
                    var abgNom = '', abgEst = '';
                    if (abgRaw) {
                        var sp = String(abgRaw).split('|');
                        abgNom = (sp[0] || '').trim();
                        abgEst = (sp[1] || '').trim();
                    }
                    hc += '<div class="cp-card-v2' + (esCli ? '' : ' is-contra') + '">' +
                        '<div class="cp-head-v2"><div class="cp-left-v2">' +
                        '<span class="cp-av-v2" style="background:' + (esCli ? '#0f766e' : '#e11d48') + ';">' + escH(ini) + '</span>' +
                        '<div style="min-width:0;"><div style="font-weight:800;font-size:.84rem;color:#0f172a;">' + escH(c.nombre) + '</div>' +
                        '<div style="font-size:.75rem;color:#0A54A9;">' + escH(c.email || 'Sin datos de contacto') + '</div></div></div>' +
                        '<div style="display:flex;align-items:center;gap:6px;flex-shrink:0;">' +
                        '<span class="' + (esCli ? 'cp-pill-cli' : 'cp-pill-con') + '">' + (esCli ? 'Cliente' : escH(c.rol || 'Contraparte')) + '</span>' +
                        (!esCli ? '<span role="button" tabindex="0" onclick="abrirModalAgregarContraparte(true)" style="background:#ffffff;color:#0f4c81;border:1px solid #cbd5e1;border-radius:9999px;padding:2px 9px;font-size:.7rem;font-weight:700;cursor:pointer;">Editar</span>' : '') +
                        '</div></div>' +
                        (!esCli && abgNom ? '<div class="cp-abg-box"><div style="font-size:.7rem;color:#64748b;">Abogado contraparte:</div><div style="font-weight:800;color:#0f172a;">' + escH(abgNom) + '</div>' + (abgEst ? '<div style="font-size:.72rem;color:#64748b;">' + escH(abgEst) + '</div>' : '') + '</div>' : '') +
                        '</div>';
                }
                contC.innerHTML = hc || '<div style="color:#94a3b8;font-size:.82rem;">Sin contactos registrados.</div>';
            }

            var relC = document.getElementById('containerRelacionados');
            if (relC && Array.isArray(asunto.relacionados)) {
                var hr = '';
                for (var j = 0; j < asunto.relacionados.length; j++) {
                    var r = asunto.relacionados[j];
                    hr += '<div class="related-item" style="padding:10px 6px;border-bottom:1px solid #f1f5f9;">' +
                        '<div class="related-left"><span class="related-dot" style="background:' + (r.dot || '#2563eb') + ';"></span>' +
                        '<div><div><strong style="font-size:.8rem;color:#0f172a;">' + escH(r.id) + '</strong> <span style="font-size:.8rem;color:#334155;">' + escH(r.titulo) + '</span></div>' +
                        '<span class="rel-tag-pill">' + escH(r.tipo || 'Asunto vinculado') + '</span></div></div>' +
                        '<span class="badge-estado ' + (r.estadoClass || 'badge-activo') + '">' + escH(r.estado || 'ACTIVO') + '</span></div>';
                }
                relC.innerHTML = hr || '<div style="color:#94a3b8;font-size:.82rem;padding:8px 4px;">No hay asuntos vinculados.</div>';
                var relTab = document.getElementById('containerRelacionadosTab');
                if (relTab) relTab.innerHTML = relC.innerHTML;
            }

            var ultC = document.getElementById('containerUltimaActividad');
            if (ultC) {
                var b0 = (asunto.bitacora && asunto.bitacora.length) ? asunto.bitacora[0] : null;
                var boxAct = b0
                    ? '<div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:12px 14px;margin-bottom:12px;">' +
                      '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:4px;">' +
                      '<span style="font-size:.72rem;font-weight:800;color:#0A54A9;">Actuación ' + escH(asunto.materia || 'Legal') + '</span>' +
                      '<span style="font-size:.72rem;color:#64748b;font-weight:600;">' + escH(b0.fecha || '') + '</span></div>' +
                      '<div style="font-size:.82rem;font-weight:800;color:#0f172a;margin-bottom:3px;">' + escH((b0.desc || '').substring(0, 72)) + '</div>' +
                      '<div style="font-size:.76rem;color:#475569;line-height:1.4;">' + escH(b0.desc || '') + '</div></div>'
                    : '<div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:12px 14px;margin-bottom:12px;font-size:.8rem;color:#64748b;">Sin actuaciones registradas en bitácora.</div>';
                ultC.innerHTML = boxAct +
                    '<div style="display:flex;justify-content:space-between;align-items:center;">' +
                    '<span style="font-size:.78rem;color:#64748b;font-weight:600;">Próximo plazo de entrega:</span>' +
                    '<span style="background:#fff1f2;border:1px solid #fecdd3;color:#be123c;font-size:.75rem;font-weight:800;padding:4px 10px;border-radius:8px;">' + calcularTextoPlazo(asunto.limite) + '</span></div>';
            }
        }

        window.addEventListener('DOMContentLoaded', function () {
            if (typeof window.cargarAsunto === 'function') {
                var _origCargar = window.cargarAsunto;
                window.cargarAsunto = function (id) {
                    window.CURRENT_ASUNTO_ID = id;
                    _origCargar(id);
                    var fk = Object.keys(ASUNTOS_DB)[0];
                    var a = ASUNTOS_DB[id] || (fk ? ASUNTOS_DB[fk] : null);
                    enriquecerVistaResumen(a);
                    CORREOS_STATE.selId = 0;
                    CORREOS_STATE.items = [];
                    cargarCorreosExpediente();
                    cargarDocumentosExpediente();
                    cargarPapelesPendientes();
                };
                var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id');
                var fk0 = Object.keys(ASUNTOS_DB)[0];
                enriquecerVistaResumen(ASUNTOS_DB[cur] || (fk0 ? ASUNTOS_DB[fk0] : null));
            }

            window.abrirModalAgregarContraparte = function (esEdicion) {
                var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
                var asuntoAct = ASUNTOS_DB[currentExpKey] || null;
                var old = document.getElementById('modalCpV2Bg');
                if (old && old.parentNode) old.parentNode.removeChild(old);
                var bg = document.createElement('div');
                bg.id = 'modalCpV2Bg';
                bg.className = 'legal-modal-overlay is-active';
                bg.style.zIndex = '99999';
                bg.innerHTML =
                    '<div class="fmodal-card">' +
                    '<div class="fmodal-head"><h3>' + (esEdicion ? 'Editar Contraparte / Contacto' : 'Agregar Contraparte / Contacto') + '</h3><button type="button" class="fmodal-close" id="btnCpV2Close">&times;</button></div>' +
                    '<div class="fmodal-body">' +
                    '<div><label class="fmodal-lbl">Tipo de participación</label>' +
                    '<input type="hidden" id="cpV2Tipo" value="Contraparte" />' +
                    '<div id="cpV2TipoWrap" style="position:relative;">' +
                    '  <div id="cpV2TipoBtn" class="fmodal-inp" role="button" tabindex="0" style="display:flex;align-items:center;justify-content:space-between;cursor:pointer;background:#fff;"><span id="cpV2TipoLbl">Contraparte</span><span style="font-size:10px;color:#64748b;">▼</span></div>' +
                    '  <div id="cpV2TipoMenu" style="display:none;position:absolute;left:0;right:0;top:42px;background:#fff;border:1px solid #cbd5e1;border-radius:10px;box-shadow:0 10px 25px rgba(15,23,42,.16);z-index:200;padding:6px;max-height:210px;overflow-y:auto;">' +
                    '    <input type="text" id="cpV2TipoBusca" class="fmodal-inp" style="height:30px;font-size:12px;margin-bottom:5px;" placeholder="Buscar participación..." />' +
                    '    <div id="cpV2TipoItems">' +
                    ['Contraparte', 'Tercero / Corresponsal', 'Otro (especificar...)'].map(function (op) {
                        return '<div class="cpv2-opt" data-val="' + op + '" style="padding:7px 10px;border-radius:7px;font-size:12.5px;font-weight:600;color:#0f172a;cursor:pointer;">' + op + '</div>';
                    }).join('') +
                    '    </div>' +
                    '  </div>' +
                    '</div>' +
                    '<input id="cpV2TipoOtro" class="fmodal-inp" style="margin-top:6px;display:none;" placeholder="Especificar tipo de participación..." /></div>' +
                    '<div><label class="fmodal-lbl">Nombre o Razón Social *</label><input id="cpV2Nombre" class="fmodal-inp" placeholder="Ej. Comercializadora Centroamericana S.A." /></div>' +
                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                    '<div><label class="fmodal-lbl">Correo electrónico</label><input id="cpV2Correo" type="email" class="fmodal-inp" placeholder="legal@contraparte.cr" /></div>' +
                    '<div><label class="fmodal-lbl">Teléfono *</label><input id="cpV2Tel" class="fmodal-inp" placeholder="+506 2200-1122" /></div></div>' +
                    '<div style="background:#fff1f2;border:1px solid #fecdd3;border-radius:12px;padding:12px 14px;display:flex;flex-direction:column;gap:8px;">' +
                    '<div style="font-size:.68rem;font-weight:800;color:#be123c;letter-spacing:.04em;">ABOGADO DE LA CONTRAPARTE (REQUERIDO EN LITIGIOS/NEGOCIACIÓN)</div>' +
                    '<input id="cpV2Abogado" class="fmodal-inp" placeholder="Nombre del abogado patrocinador (ej. Lic. Andrés Castro)" />' +
                    '<input id="cpV2Estudio" class="fmodal-inp" placeholder="Estudio jurídico / Matrícula profesional" /></div>' +
                    '</div>' +
                    '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnCpV2Cancel">Cancelar</span><span role="button" tabindex="0" class="fmodal-btn-save" id="btnCpV2Save">Guardar</span></div></div>';
                document.body.appendChild(bg);
                function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                document.getElementById('btnCpV2Close').onclick = cerrar;
                document.getElementById('btnCpV2Cancel').onclick = cerrar;
                var tipoBtn = document.getElementById('cpV2TipoBtn');
                var tipoMenu = document.getElementById('cpV2TipoMenu');
                var tipoBusca = document.getElementById('cpV2TipoBusca');
                var tipoOtro = document.getElementById('cpV2TipoOtro');
                tipoBtn.onclick = function (ev) {
                    ev.stopPropagation();
                    var open = tipoMenu.style.display === 'block';
                    tipoMenu.style.display = open ? 'none' : 'block';
                    if (!open) { tipoBusca.value = ''; tipoBusca.dispatchEvent(new Event('input')); tipoBusca.focus(); }
                };
                tipoMenu.onclick = function (ev) { ev.stopPropagation(); };
                tipoBusca.oninput = function () {
                    var q = (tipoBusca.value || '').trim().toLowerCase();
                    tipoMenu.querySelectorAll('.cpv2-opt').forEach(function (el) {
                        el.style.display = (!q || el.textContent.toLowerCase().indexOf(q) >= 0) ? 'block' : 'none';
                    });
                };
                tipoMenu.querySelectorAll('.cpv2-opt').forEach(function (el) {
                    el.onmouseenter = function () { el.style.background = '#f1f5f9'; };
                    el.onmouseleave = function () { el.style.background = ''; };
                    el.onclick = function () {
                        var v = el.getAttribute('data-val');
                        document.getElementById('cpV2Tipo').value = v;
                        document.getElementById('cpV2TipoLbl').textContent = v;
                        tipoOtro.style.display = (v.indexOf('Otro') === 0) ? '' : 'none';
                        if (v.indexOf('Otro') === 0) tipoOtro.focus();
                        tipoMenu.style.display = 'none';
                    };
                });
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                if (esEdicion && asuntoAct) {
                    var cpCard = (asuntoAct.contactos || []).find(function (x) { return !x.rol || x.rol.indexOf('Cliente') !== 0; });
                    document.getElementById('cpV2Nombre').value = (cpCard && cpCard.nombre) || asuntoAct.contraparte || '';
                    var rawEmailTel = (cpCard && cpCard.email) ? String(cpCard.email) : '';
                    var partesEt = rawEmailTel.split('·').map(function (p) { return p.trim(); }).filter(Boolean);
                    var corPre = '', telPre = '';
                    partesEt.forEach(function (p) { if (p.indexOf('@') >= 0 && !corPre) corPre = p; else if (!telPre) telPre = p; });
                    document.getElementById('cpV2Correo').value = corPre;
                    document.getElementById('cpV2Tel').value = telPre;
                    var rawAbg = (cpCard && cpCard.abogado) || asuntoAct.abogadoContra || '';
                    var partesAbg = String(rawAbg).split('|');
                    document.getElementById('cpV2Abogado').value = (partesAbg[0] || '').trim();
                    document.getElementById('cpV2Estudio').value = (partesAbg[1] || '').trim();
                    var rolPre = (cpCard && cpCard.rol) ? cpCard.rol : 'Contraparte';
                    if (rolPre === 'Contraparte' || rolPre === 'Tercero / Corresponsal') {
                        document.getElementById('cpV2Tipo').value = rolPre;
                        document.getElementById('cpV2TipoLbl').textContent = rolPre;
                    } else {
                        document.getElementById('cpV2Tipo').value = 'Otro (especificar...)';
                        document.getElementById('cpV2TipoLbl').textContent = 'Otro (especificar...)';
                        tipoOtro.style.display = '';
                        tipoOtro.value = rolPre;
                    }
                }
                document.getElementById('btnCpV2Save').onclick = function () {
                    var tipoSel = document.getElementById('cpV2Tipo').value;
                    var tipoFinal = (tipoSel.indexOf('Otro') === 0) ? tipoOtro.value.trim() : tipoSel;
                    var nom = document.getElementById('cpV2Nombre').value.trim();
                    var cor = document.getElementById('cpV2Correo').value.trim();
                    var tel = document.getElementById('cpV2Tel').value.trim();
                    var abg = document.getElementById('cpV2Abogado').value.trim();
                    var est = document.getElementById('cpV2Estudio').value.trim();
                    if (tipoSel.indexOf('Otro') === 0 && tipoFinal.length < 2) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Tipo requerido', text: 'Especifica el tipo de participación (mínimo 2 caracteres).' });
                        return;
                    }
                    if (nom.length < 3) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Nombre inválido', text: 'Ingresa el nombre o razón social (mínimo 3 caracteres).' });
                        return;
                    }
                    if (cor && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(cor)) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'Ingresa un correo electrónico válido (ej. nombre@dominio.com).' });
                        return;
                    }
                    if (!tel || !/^[+\d\s()#-]{7,20}$/.test(tel)) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Teléfono inválido', text: 'Ingresa un número de teléfono válido (7 a 20 dígitos/caracteres).' });
                        return;
                    }
                    if (abg.length < 3) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Abogado requerido', text: 'Ingresa el nombre del abogado patrocinador (mínimo 3 caracteres).' });
                        return;
                    }
                    var abgFull = abg + (est ? ' | ' + est : '');
                    var contacto = (cor ? cor + ' · ' : '') + tel;
                    fetch('GuardarFichaRelacion.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: esEdicion ? 'editar_contraparte' : 'contraparte', expedienteKey: currentExpKey, nombre: nom, identificacion: 'N/A', abogado: abgFull, contacto: contacto })
                    }).then(function (r) { return r.json(); }).then(function (d) {
                        if (!d || !d.success) {
                            if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo guardar.' });
                            return;
                        }
                        var a = ASUNTOS_DB[currentExpKey];
                        if (a) {
                            a.contraparte = nom;
                            a.abogadoContra = abgFull;
                            a.contactos = a.contactos.filter(function (x) { return x.rol && x.rol.indexOf('Cliente') === 0; });
                            a.contactos.push({ icon: '⚖️', nombre: nom, rol: tipoFinal, email: contacto, abogado: abgFull });
                            window.cargarAsunto(currentExpKey);
                        }
                        cerrar();
                        if (window.Swal) Swal.fire({ icon: 'success', title: 'Contraparte guardada', timer: 1400, showConfirmButton: false });
                    });
                };
            };

            window.abrirModalVincular = function () {
                var currentExpKey = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search).get('id') || 'EXP-1';
                var old = document.getElementById('modalVincV2Bg');
                if (old && old.parentNode) old.parentNode.removeChild(old);
                var opts = '';
                var firstItem = null;
                for (var k in ASUNTOS_DB) {
                    if (!Object.prototype.hasOwnProperty.call(ASUNTOS_DB, k) || k === currentExpKey) continue;
                    var it = ASUNTOS_DB[k];
                    if (!firstItem) firstItem = it;
                    opts += '<option value="' + escH(k) + '">' + escH((it.codigo || k) + ' · ' + it.titulo + ' (' + it.pais + ')') + '</option>';
                }
                var bg = document.createElement('div');
                bg.id = 'modalVincV2Bg';
                bg.className = 'legal-modal-overlay is-active';
                bg.style.zIndex = '99999';
                bg.innerHTML =
                    '<div class="fmodal-card">' +
                    '<div class="fmodal-head"><h3>Vincular Asunto Relacionado</h3><button type="button" class="fmodal-close" id="btnVincV2Close">&times;</button></div>' +
                    '<div class="fmodal-body">' +
                    '<div><label class="fmodal-lbl">Motivo del vínculo *</label><input type="text" id="vincV2Motivo" class="fmodal-inp" maxlength="150" autocomplete="off" placeholder="Ej. Juicio e incidente procesal, misma compañía, adenda..." /></div>' +
                    '<div><label class="fmodal-lbl">Seleccionar expediente existente</label><select id="vincV2Sel" class="fmodal-inp">' + opts + '</select></div>' +
                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                    '<div><label class="fmodal-lbl">Código Expediente</label><input id="vincV2Cod" class="fmodal-inp" readonly value="' + escH(firstItem ? (firstItem.codigo || firstItem.id) : '') + '" style="background:#f8fafc;" /></div>' +
                    '<div><label class="fmodal-lbl">País</label><input id="vincV2Pais" class="fmodal-inp" readonly value="' + escH(firstItem ? firstItem.pais : '') + '" style="background:#f8fafc;" /></div></div>' +
                    '<div><label class="fmodal-lbl">Título del Expediente *</label><input id="vincV2Tit" class="fmodal-inp" readonly value="' + escH(firstItem ? firstItem.titulo : '') + '" style="background:#f8fafc;" /></div>' +
                    '</div>' +
                    '<div class="fmodal-foot"><span role="button" tabindex="0" class="fmodal-btn-cancel" id="btnVincV2Cancel">Cancelar</span><span role="button" tabindex="0" class="fmodal-btn-save" id="btnVincV2Save">Vincular</span></div></div>';
                document.body.appendChild(bg);
                var selEl = document.getElementById('vincV2Sel');
                if (selEl) {
                    selEl.onchange = function () {
                        var d = ASUNTOS_DB[this.value];
                        if (!d) return;
                        document.getElementById('vincV2Cod').value = d.codigo || d.id;
                        document.getElementById('vincV2Pais').value = d.pais || '';
                        document.getElementById('vincV2Tit').value = d.titulo || '';
                    };
                }
                function cerrar() { if (bg && bg.parentNode) bg.parentNode.removeChild(bg); }
                bg.addEventListener('click', function () { tipoMenu.style.display = 'none'; });
                document.getElementById('btnVincV2Close').onclick = cerrar;
                document.getElementById('btnVincV2Cancel').onclick = cerrar;
                document.getElementById('btnVincV2Save').onclick = function () {
                    var destKey = selEl ? selEl.value : '';
                    if (!destKey) { cerrar(); return; }
                    var dest = ASUNTOS_DB[destKey];
                    var motTxt = (document.getElementById('vincV2Motivo').value || '').trim();
                    if (!motTxt) {
                        if (window.Swal) Swal.fire({ icon: 'warning', title: 'Motivo requerido', text: 'Escribe el motivo del vínculo.' });
                        return;
                    }
                    var mot = motTxt + (dest && dest.pais ? ' · ' + dest.pais : '');
                    fetch('GuardarFichaRelacion.ashx', {
                        method: 'POST',
                        headers: { 'Content-Type': 'application/json; charset=utf-8' },
                        body: JSON.stringify({ accion: 'vincular', expedienteKey: currentExpKey, destinoKey: destKey, tipoVinculo: mot, nota: mot })
                    }).then(function (r) { return r.json(); }).then(function (d) {
                        cerrar();
                        if (!d || !d.success) {
                            if (window.Swal) Swal.fire({ icon: 'error', title: 'Error', text: (d && d.mensaje) || 'No se pudo vincular.' });
                            return;
                        }
                        var a = ASUNTOS_DB[currentExpKey];
                        if (a && dest) {
                            a.relacionados.push({ dot: '#2563eb', id: dest.codigo || destKey, titulo: dest.titulo, tipo: mot, estado: dest.estado, estadoClass: dest.estadoClass });
                            window.cargarAsunto(currentExpKey);
                        }
                        if (window.Swal) Swal.fire({ icon: 'success', title: 'Asunto vinculado', timer: 1400, showConfirmButton: false });
                    });
                };
            };
        });
    })();

    setTimeout(cargarDocumentosExpediente, 250);

    var CC_ASUNTO_STATE = { rutaBase: '', rutaActual: '' };

    function ccAsuntoEsc(s) {
        return String(s || '').replace(/[&<>"']/g, function (m) {
            return ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[m];
        });
    }

    function obtenerClienteAsuntoActual() {
        var expId = obtenerExpIdDoc();
        var key = 'EXP-' + expId;
        if (typeof ASUNTOS_DB === 'object' && ASUNTOS_DB && ASUNTOS_DB[key]) {
            return ASUNTOS_DB[key].cliente || ASUNTOS_DB[key].titulo || '';
        }
        return '';
    }

    function cargarCarpetaVinculadaAsunto(subRuta) {
        var expId = obtenerExpIdDoc();
        var body = document.getElementById('ccAsuntoBody');
        var badge = document.getElementById('ccAsuntoBadge');
        var acc = document.getElementById('ccAsuntoAcciones');
        if (!expId || !body) return;

        var url = subRuta
            ? ('CarpetasCompartidasOperacion.ashx?accion=listar&ruta=' + encodeURIComponent(subRuta))
            : ('CarpetasCompartidasOperacion.ashx?accion=listar_por_asunto&expedienteId=' + expId);

        fetch(url, { credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) return;
                if (!subRuta && !res.vinculada) {
                    CC_ASUNTO_STATE.rutaBase = '';
                    CC_ASUNTO_STATE.rutaActual = '';
                    if (badge) badge.style.display = 'none';
                    if (acc) acc.innerHTML = '<button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">🔗 Vincular carpeta compartida</button>';
                    body.innerHTML = '<div style="text-align:center; padding:12px; font-size:13px; color:#64748b;">Este asunto aún no tiene una carpeta compartida vinculada. Haz clic en <strong>🔗 Vincular carpeta compartida</strong> para asociar la carpeta del cliente.</div>';
                    return;
                }

                if (!subRuta) {
                    CC_ASUNTO_STATE.rutaBase = res.rutaVinculada || '';
                    CC_ASUNTO_STATE.rutaActual = res.rutaVinculada || '';
                } else {
                    CC_ASUNTO_STATE.rutaActual = res.rutaActual || subRuta;
                }

                if (badge) badge.style.display = 'inline-flex';
                if (acc) {
                    acc.innerHTML =
                        '<button type="button" class="btn-card-action" onclick="document.getElementById(\'ccAsuntoFileInp\').click()">＋ Subir aquí</button>' +
                        '<input id="ccAsuntoFileInp" type="file" multiple style="display:none" onchange="subirArchivoCarpetaVinculada(this.files); this.value=\'\';" />' +
                        '<button type="button" class="btn-card-action" onclick="abrirModalVincularCarpeta()">Cambiar carpeta</button>' +
                        '<button type="button" class="btn-card-action" style="color:#dc2626 !important; border-color:#fecaca !important;" onclick="desvincularCarpetaAsunto()">Desvincular</button>';
                }

                if (res.noEncontrada) {
                    body.innerHTML = '<div style="font-size:13px; color:#b45309;">La carpeta vinculada (<strong>' + ccAsuntoEsc(CC_ASUNTO_STATE.rutaBase) + '</strong>) aún no existe o no está sincronizada.</div>';
                    return;
                }

                var html = '<div style="display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:8px; margin-bottom:10px; font-size:12.5px;">' +
                    '<div>📁 <strong>' + ccAsuntoEsc(CC_ASUNTO_STATE.rutaActual) + '</strong></div>' +
                    (CC_ASUNTO_STATE.rutaActual !== CC_ASUNTO_STATE.rutaBase
                        ? '<button type="button" class="btn-card-action" onclick="cargarCarpetaVinculadaAsunto(\'\')">← Volver a carpeta vinculada</button>'
                        : '') +
                    '</div>';

                var carpetas = res.carpetas || [];
                var archivos = res.archivos || [];
                if (!carpetas.length && !archivos.length) {
                    html += '<div style="text-align:center; padding:18px; font-size:13px; color:#64748b; border:1px dashed #cbd5e1; border-radius:10px;">Esta carpeta está vacía.</div>';
                    body.innerHTML = html;
                    return;
                }

                html += '<table class="docs-table"><thead><tr><th>Nombre</th><th>Modificado</th><th>Tamaño</th><th>Acciones</th></tr></thead><tbody>';
                carpetas.forEach(function (c) {
                    var rEsc = ccAsuntoEsc(c.ruta).replace(/'/g, "\\'");
                    html += '<tr><td><a href="javascript:void(0)" style="font-weight:600; color:#0f172a; text-decoration:none;" onclick="cargarCarpetaVinculadaAsunto(\'' + rEsc + '\')">📁 ' + ccAsuntoEsc(c.nombre) + '</a></td>' +
                        '<td>' + ccAsuntoEsc(c.modificado) + '</td><td>—</td>' +
                        '<td><button type="button" class="btn-card-action" onclick="cargarCarpetaVinculadaAsunto(\'' + rEsc + '\')">Abrir</button></td></tr>';
                });
                archivos.forEach(function (a) {
                    var urlDesc = 'CarpetasCompartidasOperacion.ashx?accion=descargar&ruta=' + encodeURIComponent(a.ruta);
                    var urlVer = 'CarpetasCompartidasOperacion.ashx?accion=descargar&inline=1&ruta=' + encodeURIComponent(a.ruta);
                    var esPdfImg = (a.extension === '.pdf' || a.extension === '.png' || a.extension === '.jpg' || a.extension === '.jpeg');
                    html += '<tr><td>' + ccAsuntoEsc(a.nombre) + '</td><td>' + ccAsuntoEsc(a.modificado) + '</td><td>' + ccAsuntoEsc(a.tamanoTexto) + '</td>' +
                        '<td style="white-space:nowrap;">' +
                        (esPdfImg ? '<a class="btn-card-action" href="' + urlVer + '" target="_blank">Ver</a> ' : '') +
                        '<a class="btn-card-action" href="' + urlDesc + '">Descargar</a>' +
                        '</td></tr>';
                });
                html += '</tbody></table>';
                body.innerHTML = html;
            });
    }

    function abrirModalVincularCarpeta() {
        var old = document.getElementById('modalVincularCarpetaBg');
        if (old) old.remove();
        var cliente = obtenerClienteAsuntoActual();

        var modal = document.createElement('div');
        modal.id = 'modalVincularCarpetaBg';
        modal.style.cssText = 'position:fixed;inset:0;background:rgba(15,23,42,.55);display:flex;align-items:center;justify-content:center;padding:18px;z-index:10050;';
        modal.innerHTML =
            '<div style="background:#fff;border-radius:16px;width:100%;max-width:580px;padding:18px 20px;box-shadow:0 20px 50px rgba(15,23,42,.25);">' +
            '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;">' +
            '<div><h3 style="margin:0;font-size:16px;font-weight:800;color:#0F315F;">Vincular carpeta compartida</h3>' +
            '<div style="font-size:12px;color:#64748b;">Cliente actual: <strong>' + ccAsuntoEsc(cliente || 'Sin cliente') + '</strong></div></div>' +
            '<button type="button" class="btn-card-action" onclick="document.getElementById(\'modalVincularCarpetaBg\').remove()">Cerrar</button>' +
            '</div>' +
            '<input id="inpBuscarCarpetaAsunto" type="text" placeholder="Buscar carpeta en \\\\servidor\\\\servidor..." style="width:100%;box-sizing:border-box;padding:8px 12px;border:1px solid #cbd5e1;border-radius:10px;font-size:13px;margin-bottom:10px;" />' +
            '<div id="listaCarpetasVincular" style="max-height:320px;overflow-y:auto;border:1px solid #e2e8f0;border-radius:10px;">' +
            '<div style="padding:20px;text-align:center;font-size:13px;color:#64748b;">Buscando carpetas...</div></div></div>';
        modal.onclick = function (e) { if (e.target === modal) modal.remove(); };
        document.body.appendChild(modal);

        var timer = null;
        var cargarLista = function () {
            var q = (document.getElementById('inpBuscarCarpetaAsunto').value || '').trim();
            fetch('CarpetasCompartidasOperacion.ashx?accion=buscar_carpetas&q=' + encodeURIComponent(q) + '&cliente=' + encodeURIComponent(cliente), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    var box = document.getElementById('listaCarpetasVincular');
                    if (!box) return;
                    if (!res || !res.ok || !res.carpetas || !res.carpetas.length) {
                        box.innerHTML = '<div style="padding:20px;text-align:center;font-size:13px;color:#64748b;">No se encontraron carpetas coincidentes.</div>';
                        return;
                    }
                    box.innerHTML = res.carpetas.map(function (c) {
                        var rEsc = ccAsuntoEsc(c.ruta).replace(/'/g, "\\'");
                        return '<div style="display:flex;justify-content:space-between;align-items:center;gap:10px;padding:9px 12px;border-bottom:1px solid #f1f5f9;">' +
                            '<div style="min-width:0;">' +
                            (c.sugerida ? '<span style="display:inline-block;margin-bottom:2px;padding:1px 7px;border-radius:9999px;font-size:10.5px;font-weight:700;background:#fef3c7;color:#92400e;">Sugerida para este cliente</span><br/>' : '') +
                            '<span style="font-size:12.5px;font-weight:600;color:#0f172a;word-break:break-word;">📁 ' + ccAsuntoEsc(c.ruta) + '</span>' +
                            '</div>' +
                            '<button type="button" class="btn-card-action" style="flex-shrink:0;" onclick="vincularCarpetaAlAsunto(\'' + rEsc + '\')">Vincular</button>' +
                            '</div>';
                    }).join('');
                });
        };
        document.getElementById('inpBuscarCarpetaAsunto').oninput = function () {
            clearTimeout(timer);
            timer = setTimeout(cargarLista, 220);
        };
        cargarLista();
    }

    function vincularCarpetaAlAsunto(rutaRelativa) {
        var expId = obtenerExpIdDoc();
        fetch('CarpetasCompartidasOperacion.ashx', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json; charset=utf-8' },
            credentials: 'same-origin',
            body: JSON.stringify({ accion: 'vincular_asunto', expedienteId: expId, rutaRelativa: rutaRelativa })
        }).then(function (r) { return r.json(); }).then(function (res) {
            if (!res || !res.ok) {
                Swal.fire('Error', (res && res.mensaje) ? res.mensaje : 'No se pudo vincular.', 'error');
                return;
            }
            var m = document.getElementById('modalVincularCarpetaBg');
            if (m) m.remove();
            Swal.fire({ icon: 'success', title: 'Carpeta vinculada', timer: 1400, showConfirmButton: false });
            cargarCarpetaVinculadaAsunto('');
        });
    }

    function desvincularCarpetaAsunto() {
        Swal.fire({
            icon: 'warning',
            title: '¿Desvincular carpeta compartida?',
            text: 'Los archivos en \\\\servidor\\\\servidor no se eliminarán.',
            showCancelButton: true,
            confirmButtonText: 'Sí, desvincular',
            cancelButtonText: 'Cancelar'
        }).then(function (r) {
            if (!r.isConfirmed) return;
            fetch('CarpetasCompartidasOperacion.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'desvincular_asunto', expedienteId: obtenerExpIdDoc() })
            }).then(function (x) { return x.json(); }).then(function (res) {
                if (res && res.ok) cargarCarpetaVinculadaAsunto('');
            });
        });
    }

    function subirArchivoCarpetaVinculada(files) {
        if (!files || !files.length || !CC_ASUNTO_STATE.rutaActual) return;
        var fd = new FormData();
        fd.append('ruta', CC_ASUNTO_STATE.rutaActual);
        for (var i = 0; i < files.length; i++) fd.append('archivos', files[i]);
        Swal.fire({ title: 'Subiendo archivo(s)...', allowOutsideClick: false, didOpen: function () { Swal.showLoading(); } });
        fetch('CarpetasCompartidasOperacion.ashx?accion=subir', { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.ok) { Swal.fire('Error', (res && res.mensaje) || 'No se pudo subir.', 'error'); return; }
                Swal.fire({ icon: 'success', title: 'Archivo subido y listo para sincronizar', timer: 1400, showConfirmButton: false });
                cargarCarpetaVinculadaAsunto(CC_ASUNTO_STATE.rutaActual);
            });
    }

    setTimeout(function () { cargarCarpetaVinculadaAsunto(''); }, 350);
</script>
    <script>
        (function () {
            function resolverExpedienteIdBiblioteca() {
                var cur = window.CURRENT_ASUNTO_ID || new URLSearchParams(window.location.search || '').get('id') || '';
                if (window.ASUNTOS_DB && window.ASUNTOS_DB[cur] && window.ASUNTOS_DB[cur].expedienteId) {
                    return window.ASUNTOS_DB[cur].expedienteId;
                }
                var num = parseInt(cur, 10);
                return isNaN(num) ? 0 : num;
            }

            window.cargarBibliotecaAsunto = function () {
                var expId = resolverExpedienteIdBiblioteca();
                var cont = document.getElementById('contenedorBibliotecaAsunto');
                var badge = document.getElementById('badgeBiblioteca');
                if (!expId) {
                    if (cont) cont.innerHTML = '<div style="color:#64748b;font-size:13px;">No se pudo identificar el expediente.</div>';
                    return;
                }
                fetch('BibliotecaOperacion.ashx?accion=por_asunto&expedienteId=' + expId, { credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        var docs = (res && res.ok && res.documentos) ? res.documentos : [];
                        if (badge) badge.textContent = docs.length;
                        if (!cont) return;
                        if (!docs.length) {
                            cont.innerHTML = '<div style="padding:24px;text-align:center;color:#64748b;font-size:13px;">No hay normas o sentencias vinculadas a este asunto todavía. Puedes vincularlas desde <strong>Biblioteca Jurídica</strong>.</div>';
                            return;
                        }
                        cont.innerHTML = docs.map(function (d) {
                            var flag = (window.getLegalFlagHtml && d.pais) ? window.getLegalFlagHtml(d.pais) : '';
                            var stColor = d.estado === 'Vigente' ? '#047857;background:#ECFDF5;' : (d.estado === 'Derogada' ? '#B91C1C;background:#FEF2F2;' : '#1D4ED8;background:#EFF6FF;');
                            return '<div style="display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;padding:12px 14px;border:1px solid #e2e8f0;border-radius:12px;margin-bottom:10px;background:#fff;">' +
                                '<div>' +
                                '<div style="font-weight:700;color:#0f172a;font-size:13.5px;">' + d.titulo + '</div>' +
                                '<div style="font-size:12px;color:#64748b;margin-top:3px;">' + flag + (d.pais || '') + (d.fuente ? ' · ' + d.fuente : '') + (d.verificadoPor ? ' · Verificado por ' + d.verificadoPor : '') + '</div>' +
                                '</div>' +
                                '<div style="display:flex;align-items:center;gap:8px;">' +
                                (d.tieneAvisoReforma ? '<span style="font-size:11px;font-weight:700;padding:3px 9px;border-radius:9999px;background:#FEF3C7;color:#92400E;">Reforma reportada</span>' : '') +
                                '<span style="font-size:11px;font-weight:700;padding:3px 10px;border-radius:9999px;color:' + stColor + '">' + d.estado + '</span>' +
                                (d.archivoNombre ? '<a href="BibliotecaOperacion.ashx?accion=descargar&id=' + d.id + '" style="font-size:12px;font-weight:700;color:#0f4c81;text-decoration:none;">Descargar</a>' : '') +
                                (d.urlExterna ? '<a href="' + d.urlExterna + '" target="_blank" rel="noopener" style="font-size:12px;font-weight:700;color:#0f4c81;text-decoration:none;">Enlace ↗</a>' : '') +
                                '</div></div>';
                        }).join('');
                    })
                    .catch(function () {
                        if (cont) cont.innerHTML = '<div style="color:#b91c1c;font-size:13px;">No fue posible cargar la Biblioteca Jurídica.</div>';
                    });
            };

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', window.cargarBibliotecaAsunto);
            } else {
                setTimeout(window.cargarBibliotecaAsunto, 300);
            }
        })();
    </script>
</asp:Content>
