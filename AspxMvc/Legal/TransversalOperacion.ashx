<%@ WebHandler Language="C#" Class="TransversalOperacion" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="EPPlus" %>
<%@ Assembly Name="System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>
<%@ Assembly Name="System.IO.Compression, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using OfficeOpenXml;
using OfficeOpenXml.Style;

public class TransversalOperacion : IHttpHandler, IReadOnlySessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        object sesUsu = context.Session != null
            ? (context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"])
            : null;

        if (sesUsu == null || string.IsNullOrWhiteSpace(Convert.ToString(sesUsu)))
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada." }));
            return;
        }

        string usuario = Convert.ToString(sesUsu).Trim();
        string op = (context.Request["op"] ?? "buscar").Trim().ToLowerInvariant();

        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();

                if (op == "buscar")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    string q = (context.Request["q"] ?? "").Trim();
                    if (q.Length < 2)
                    {
                        context.Response.Write(js.Serialize(new { success = true, resultados = new List<object>() }));
                        return;
                    }
                    var res = BuscarGlobal(con, q);
                    context.Response.Write(js.Serialize(new { success = true, total = res.Count, resultados = res }));
                    return;
                }

                if (op == "auditoria")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var rows = ConsultarAuditoria(con,
                        context.Request["q"],
                        context.Request["accion"],
                        context.Request["entidad"],
                        context.Request["desde"],
                        context.Request["hasta"],
                        200);
                    context.Response.Write(js.Serialize(new { success = true, total = rows.Count, registros = rows }));
                    return;
                }

                if (op == "auditoria_csv" || op == "auditoria_excel")
                {
                    var rows = ConsultarAuditoria(con,
                        context.Request["q"],
                        context.Request["accion"],
                        context.Request["entidad"],
                        context.Request["desde"],
                        context.Request["hasta"],
                        1000);
                    RegistrarAuditoria(con, context, usuario, "EXPORTAR_AUDITORIA", "LegalAuditoria", 0, "Descarga Excel auditoría (" + rows.Count + " filas)");
                    ExportarAuditoriaExcel(context, usuario, rows);
                    return;
                }

                if (op == "exportar_zip")
                {
                    int expId = 0;
                    int.TryParse(context.Request["expedienteId"], out expId);
                    if (expId <= 0) throw new InvalidOperationException("Expediente inválido.");

                    ExportarExpedienteZip(con, context, usuario, expId);
                    return;
                }

                if (op == "respaldo_legal")
                {
                    ExportarRespaldoLegalZip(con, context, usuario);
                    return;
                }

                throw new InvalidOperationException("Operación no reconocida.");
            }
        }
        catch (Exception ex)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private static List<Dictionary<string, object>> BuscarGlobal(SqlConnection con, string q)
    {
        string like = "%" + q + "%";
        var lista = new List<Dictionary<string, object>>();

        // 1. Expedientes
        using (var cmd = new SqlCommand(@"
            SELECT TOP 15 e.ExpedienteId, ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(e.Materia,''),
                   ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''), ISNULL(c.NombreRazonSocial,'')
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalClientes c ON c.ClienteId = e.ClienteId
            WHERE e.CodigoIdentificador LIKE @Q OR e.Titulo LIKE @Q OR e.Materia LIKE @Q
               OR e.NumeroProceso LIKE @Q OR e.AbogadaResponsable LIKE @Q OR c.NombreRazonSocial LIKE @Q
            ORDER BY e.ExpedienteId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Q", like);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int id = r.GetInt32(0);
                    lista.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = "Expediente",
                        ["titulo"] = (r.GetString(1) + " · " + r.GetString(2)).Trim(' ', '·'),
                        ["subtitulo"] = r.GetString(6) + " | " + r.GetString(3) + " | Estado: " + r.GetString(4) + " | Resp: " + r.GetString(5),
                        ["url"] = "FichaAsunto.aspx?id=" + id
                    });
                }
            }
        }

        // 2. Documentos
        using (var cmd = new SqlCommand(@"
            SELECT TOP 15 d.DocumentoId, d.ExpedienteId, ISNULL(d.NombreArchivo,''), ISNULL(d.TipoDocumento,''),
                   ISNULL(d.Version,'1.0'), ISNULL(d.SubidoPor,''), ISNULL(e.CodigoIdentificador,'')
            FROM dbo.LegalDocumentos d
            LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = d.ExpedienteId
            WHERE d.NombreArchivo LIKE @Q OR d.TipoDocumento LIKE @Q OR d.SubidoPor LIKE @Q
            ORDER BY d.DocumentoId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Q", like);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int docId = r.GetInt32(0);
                    int expId = r.GetInt32(1);
                    lista.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = "Documento",
                        ["titulo"] = r.GetString(2) + " (v" + r.GetString(4) + ")",
                        ["subtitulo"] = "Asunto: " + r.GetString(6) + " | Tipo: " + r.GetString(3) + " | Subido por: " + r.GetString(5),
                        ["url"] = expId > 0 ? ("FichaAsunto.aspx?id=" + expId) : ("DocumentoExpediente.ashx?accion=descargar&documentoId=" + docId)
                    });
                }
            }
        }

        // 3. Correos
        using (var cmd = new SqlCommand(@"
            SELECT TOP 15 c.CorreoId, c.ExpedienteId, ISNULL(c.Asunto,''), ISNULL(c.De,''), ISNULL(c.Para,''),
                   ISNULL(e.CodigoIdentificador,''), c.FechaEvento
            FROM dbo.LegalCorreos c
            LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = c.ExpedienteId
            WHERE c.Asunto LIKE @Q OR c.Cuerpo LIKE @Q OR c.De LIKE @Q OR c.Para LIKE @Q
            ORDER BY c.CorreoId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Q", like);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int expId = r.GetInt32(1);
                    string fec = r[6] != DBNull.Value ? Convert.ToDateTime(r[6]).ToString("dd/MM/yyyy HH:mm") : "";
                    lista.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = "Correo",
                        ["titulo"] = r.GetString(2),
                        ["subtitulo"] = "Asunto: " + r.GetString(5) + " | De: " + r.GetString(3) + " → " + r.GetString(4) + " (" + fec + ")",
                        ["url"] = "FichaAsunto.aspx?id=" + expId
                    });
                }
            }
        }

        // 4. Tareas
        using (var cmd = new SqlCommand(@"
            SELECT TOP 15 t.TareaId, ISNULL(t.ExpedienteId,0), ISNULL(t.Titulo,''), ISNULL(t.Responsable,''),
                   ISNULL(t.Estado,''), ISNULL(t.Prioridad,''), t.FechaLimite
            FROM dbo.LegalTareas t
            WHERE t.Titulo LIKE @Q OR t.Descripcion LIKE @Q OR t.Responsable LIKE @Q OR t.SiguienteAccion LIKE @Q
            ORDER BY t.TareaId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Q", like);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int expId = r.GetInt32(1);
                    string lim = r[6] != DBNull.Value ? Convert.ToDateTime(r[6]).ToString("dd/MM/yyyy") : "Sin fecha";
                    lista.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = "Tarea",
                        ["titulo"] = r.GetString(2),
                        ["subtitulo"] = "Resp: " + r.GetString(3) + " | " + r.GetString(4) + " | Prioridad: " + r.GetString(5) + " | Límite: " + lim,
                        ["url"] = expId > 0 ? ("FichaAsunto.aspx?id=" + expId) : "Tareas.aspx"
                    });
                }
            }
        }

        // 5. Contratos
        using (var cmd = new SqlCommand(@"
            SELECT TOP 10 ContratoId, ISNULL(CodigoContrato,''), ISNULL(Titulo,''), ISNULL(ClienteNombre,''),
                   ISNULL(EtapaActual,''), ISNULL(Pais,'')
            FROM dbo.LegalContratos
            WHERE CodigoContrato LIKE @Q OR Titulo LIKE @Q OR ClienteNombre LIKE @Q OR Pais LIKE @Q
            ORDER BY ContratoId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Q", like);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lista.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = "Contrato",
                        ["titulo"] = (r.GetString(1) + " · " + r.GetString(2)).Trim(' ', '·'),
                        ["subtitulo"] = r.GetString(3) + " | País: " + r.GetString(5) + " | Etapa: " + r.GetString(4),
                        ["url"] = "Contratos.aspx"
                    });
                }
            }
        }

        return lista;
    }

    private static List<Dictionary<string, object>> ConsultarAuditoria(
        SqlConnection con, string q, string accion, string entidad, string desde, string hasta, int top)
    {
        var sql = new StringBuilder();
        sql.Append("SELECT TOP " + top + " AuditoriaId, ISNULL(Usuario,''), ISNULL(Modulo,''), ISNULL(Accion,''), ISNULL(Entidad,''), ISNULL(RegistroId,0), ISNULL(Detalle,''), ISNULL(IpCliente,''), FechaEvento FROM dbo.LegalAuditoria WHERE 1=1 ");
        var pars = new List<SqlParameter>();

        q = (q ?? "").Trim();
        if (!string.IsNullOrEmpty(q))
        {
            sql.Append(" AND (Usuario LIKE @Q OR Detalle LIKE @Q OR Accion LIKE @Q OR Entidad LIKE @Q) ");
            pars.Add(new SqlParameter("@Q", "%" + q + "%"));
        }
        accion = (accion ?? "").Trim();
        if (!string.IsNullOrEmpty(accion))
        {
            sql.Append(" AND Accion LIKE @Acc ");
            pars.Add(new SqlParameter("@Acc", "%" + accion + "%"));
        }
        entidad = (entidad ?? "").Trim();
        if (!string.IsNullOrEmpty(entidad))
        {
            sql.Append(" AND Entidad LIKE @Ent ");
            pars.Add(new SqlParameter("@Ent", "%" + entidad + "%"));
        }
        DateTime dDesde;
        if (!string.IsNullOrWhiteSpace(desde) &&
            (DateTime.TryParseExact(desde.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dDesde) ||
             DateTime.TryParse(desde, CultureInfo.CurrentCulture, DateTimeStyles.None, out dDesde)))
        {
            sql.Append(" AND FechaEvento >= @Desde ");
            pars.Add(new SqlParameter("@Desde", dDesde.Date));
        }
        DateTime dHasta;
        if (!string.IsNullOrWhiteSpace(hasta) &&
            (DateTime.TryParseExact(hasta.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dHasta) ||
             DateTime.TryParse(hasta, CultureInfo.CurrentCulture, DateTimeStyles.None, out dHasta)))
        {
            sql.Append(" AND FechaEvento < @Hasta ");
            pars.Add(new SqlParameter("@Hasta", dHasta.Date.AddDays(1)));
        }

        sql.Append(" ORDER BY FechaEvento DESC, AuditoriaId DESC");
        var list = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(sql.ToString(), con))
        {
            foreach (var p in pars) cmd.Parameters.Add(p);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string rawAcc = r.GetString(3);
                    string rawEnt = r.GetString(4);
                    int regId = r.GetInt32(5);
                    string rawDet = r.GetString(6);
                    list.Add(new Dictionary<string, object>
                    {
                        ["id"] = r.GetInt32(0),
                        ["usuario"] = r.GetString(1),
                        ["modulo"] = r.GetString(2),
                        ["accion"] = FormatearAccionAuditoria(rawAcc),
                        ["entidad"] = FormatearEntidadAuditoria(rawEnt),
                        ["registroId"] = regId,
                        ["detalle"] = FormatearDetalleAuditoria(rawAcc, rawEnt, regId, rawDet),
                        ["ip"] = r.GetString(7),
                        ["fecha"] = r[8] != DBNull.Value ? Convert.ToDateTime(r[8]).ToString("dd/MM/yyyy HH:mm:ss") : ""
                    });
                }
            }
        }
        return list;
    }

    private static string ConstruirExcelHtml(string tituloReporte, string subtitulo, string[] headers, List<string[]> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:x='urn:schemas-microsoft-com:office:excel' xmlns='http://www.w3.org/TR/REC-html40'>");
        sb.AppendLine("<head><meta charset='utf-8' /><style>");
        sb.AppendLine("body{font-family:Calibri,Segoe UI,Arial,sans-serif;font-size:11pt;color:#1e293b;}");
        sb.AppendLine("table{border-collapse:collapse;width:100%;}");
        sb.AppendLine(".brand{background:#0d2744;color:#ffffff;font-size:14pt;font-weight:bold;padding:10px 14px;}");
        sb.AppendLine(".sub{background:#f1f5f9;color:#475569;font-size:10pt;padding:6px 14px;border-bottom:2px solid #0f7f8c;}");
        sb.AppendLine("th{background:#143a63;color:#ffffff;font-weight:bold;padding:8px 10px;border:1px solid #cbd5e1;text-align:left;}");
        sb.AppendLine("td{padding:7px 10px;border:1px solid #cbd5e1;vertical-align:top;}");
        sb.AppendLine(".alt td{background:#f8fafc;}");
        sb.AppendLine("</style></head><body><table>");
        sb.AppendLine("<tr><td class='brand' colspan='" + headers.Length + "'>N&Uacute;MEROS - ASESOR&Iacute;A LEGAL Y TRIBUTARIA &mdash; " + HttpUtility.HtmlEncode(tituloReporte) + "</td></tr>");
        sb.AppendLine("<tr><td class='sub' colspan='" + headers.Length + "'>" + HttpUtility.HtmlEncode(subtitulo) + "</td></tr>");
        sb.AppendLine("<tr>");
        foreach (string h in headers) sb.Append("<th>" + HttpUtility.HtmlEncode(h) + "</th>");
        sb.AppendLine("</tr>");
        if (rows.Count == 0)
        {
            sb.AppendLine("<tr><td colspan='" + headers.Length + "' style='text-align:center;color:#64748b;padding:12px;'>Sin registros asociados en este expediente.</td></tr>");
        }
        else
        {
            for (int i = 0; i < rows.Count; i++)
            {
                sb.AppendLine(i % 2 == 1 ? "<tr class='alt'>" : "<tr>");
                foreach (string c in rows[i]) sb.Append("<td>" + HttpUtility.HtmlEncode(c ?? "").Replace("\n", "<br/>") + "</td>");
                sb.AppendLine("</tr>");
            }
        }
        sb.AppendLine("</table></body></html>");
        return sb.ToString();
    }

    private static void ExportarExpedienteZip(SqlConnection con, HttpContext context, string usuario, int expId)
    {
        string codigo = "EXP-" + expId;
        string titulo = "", cliente = "", ambito = "", pais = "", materia = "", judicatura = "", proceso = "", estado = "", abogada = "", fechaAp = "";

        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(c.NombreRazonSocial,''),
                   ISNULL(e.Ambito,''), ISNULL(p.Nombre,'Ecuador'), ISNULL(e.Materia,''), ISNULL(e.EntidadJudicatura,''),
                   ISNULL(e.NumeroProceso,''), ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''), e.FechaApertura
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalClientes c ON c.ClienteId = e.ClienteId
            LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId
            WHERE e.ExpedienteId = @Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read()) throw new InvalidOperationException("No se encontró el expediente.");
                if (!string.IsNullOrWhiteSpace(r.GetString(0))) codigo = r.GetString(0).Trim();
                titulo = r.GetString(1);
                cliente = r.GetString(2);
                ambito = r.GetString(3);
                pais = r.GetString(4);
                materia = r.GetString(5);
                judicatura = r.GetString(6);
                proceso = r.GetString(7);
                estado = r.GetString(8);
                abogada = r.GetString(9);
                fechaAp = r[10] != DBNull.Value ? Convert.ToDateTime(r[10]).ToString("dd/MM/yyyy") : "";
            }
        }

        string subtitulo = "Expediente: " + codigo + " · " + titulo + " | Generado el " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " por " + usuario;

        // Bitácora (solo actuaciones visibles, sin notas internas)
        var bitRows = new List<string[]>();
        using (var cmd = new SqlCommand(@"
            SELECT FechaActuacion, ISNULL(TipoActuacion,''), ISNULL(UsuarioResponsable,''), ISNULL(Descripcion,'')
            FROM dbo.LegalBitacora WHERE ExpedienteId = @Id AND ISNULL(EsNotaInterna, 0) = 0 ORDER BY FechaActuacion DESC, BitacoraId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string f = r[0] != DBNull.Value ? Convert.ToDateTime(r[0]).ToString("dd/MM/yyyy HH:mm") : "";
                    bitRows.Add(new[] { f, r.GetString(1), r.GetString(2), r.GetString(3) });
                }
            }
        }

        // Tareas (numeradas 1, 2, 3... sin IDs técnicos)
        var tarRows = new List<string[]>();
        using (var cmd = new SqlCommand(@"
            SELECT ISNULL(Titulo,''), ISNULL(Responsable,''), ISNULL(Prioridad,''), ISNULL(Estado,''),
                   ISNULL(PorcentajeAvance,0), FechaLimite, ISNULL(SiguienteAccion,'')
            FROM dbo.LegalTareas WHERE ExpedienteId = @Id ORDER BY TareaId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                int num = 1;
                while (r.Read())
                {
                    string fl = r[5] != DBNull.Value ? Convert.ToDateTime(r[5]).ToString("dd/MM/yyyy") : "Por definir";
                    tarRows.Add(new[] { num++.ToString(), r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetInt32(4) + "%", fl, r.GetString(6) });
                }
            }
        }

        // Correos
        var corRows = new List<string[]>();
        using (var cmd = new SqlCommand(@"
            SELECT FechaEvento, ISNULL(Direccion,''), ISNULL(De,''), ISNULL(Para,''), ISNULL(Asunto,''), ISNULL(Cuerpo,'')
            FROM dbo.LegalCorreos WHERE ExpedienteId = @Id ORDER BY CorreoId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string fc = r[0] != DBNull.Value ? Convert.ToDateTime(r[0]).ToString("dd/MM/yyyy HH:mm") : "";
                    corRows.Add(new[] { fc, r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5) });
                }
            }
        }

        string safeCod = LimpiarNombreArchivo(codigo);
        string bitXls = ConstruirExcelHtml("Bitácora Cronológica", subtitulo, new[] { "Fecha y hora", "Tipo de actuación", "Responsable", "Descripción" }, bitRows);
        string tarXls = ConstruirExcelHtml("Tareas del Expediente", subtitulo, new[] { "N°", "Tarea", "Responsable", "Prioridad", "Estado", "Avance", "Fecha límite", "Próxima acción" }, tarRows);
        string corXls = ConstruirExcelHtml("Historial de Correos", subtitulo, new[] { "Fecha y hora", "Tipo", "De", "Para", "Asunto", "Mensaje" }, corRows);

        string logoDataUri = "";
        try
        {
            string logoPath = context.Server.MapPath("~/Legal/img/numeros-one-logo.jpg");
            if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                logoDataUri = "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(logoPath));
        }
        catch { }

        var fichaHtml = new StringBuilder();
        fichaHtml.AppendLine("<!DOCTYPE html><html><head><meta charset='utf-8' /><title>Expediente " + HttpUtility.HtmlEncode(codigo) + " - Números - Asesoría Legal y Tributaria</title>");
        fichaHtml.AppendLine("<style>body{font-family:'Segoe UI',Calibri,Arial,sans-serif;background:#f4f7fb;color:#16222f;margin:0;padding:28px;}");
        fichaHtml.AppendLine(".wrap{max-width:960px;margin:0 auto;background:#fff;border:1px solid #dde3ea;border-radius:14px;overflow:hidden;box-shadow:0 6px 20px rgba(13,39,68,.06);}");
        fichaHtml.AppendLine(".brandbar{background:#fff;padding:16px 28px;border-bottom:3px solid #0d2744;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:12px;}");
        fichaHtml.AppendLine(".brandbar img{height:58px;width:auto;object-fit:contain;}");
        fichaHtml.AppendLine(".hd{background:linear-gradient(135deg,#0d2744,#143a63);color:#fff;padding:18px 28px;display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:12px;}");
        fichaHtml.AppendLine(".hd h1{margin:0;font-size:20px;}.hd small{opacity:.9;font-size:12.5px;}");
        fichaHtml.AppendLine(".bd{padding:24px 28px;}.grid{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;margin-bottom:22px;}");
        fichaHtml.AppendLine(".kv{background:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:10px 14px;}.kv span{display:block;font-size:11.5px;color:#64748b;font-weight:700;text-transform:uppercase;}.kv strong{font-size:14px;color:#0d2744;}");
        fichaHtml.AppendLine("h2{font-size:15px;color:#0d2744;border-bottom:2px solid #0f7f8c;padding-bottom:5px;margin:22px 0 10px;}");
        fichaHtml.AppendLine("table{width:100%;border-collapse:collapse;font-size:13px;margin-bottom:14px;}th{background:#0d2744;color:#fff;padding:8px 10px;text-align:left;}td{border:1px solid #e2e8f0;padding:7px 10px;vertical-align:top;}tr:nth-child(even) td{background:#f8fafc;}");
        fichaHtml.AppendLine("@media print{body{background:#fff;padding:0;}.wrap{box-shadow:none;border:none;}}</style></head><body><div class='wrap'>");
        fichaHtml.AppendLine("<div class='brandbar'>" + (string.IsNullOrEmpty(logoDataUri) ? "<strong style='font-size:16px;color:#0d2744;'>N&Uacute;MEROS - ASESOR&Iacute;A LEGAL Y TRIBUTARIA</strong>" : "<img src='" + logoDataUri + "' alt='Números - Asesoría Legal y Tributaria' />") + "<div style='text-align:right;font-size:12px;color:#475569;'><strong>INFORME EJECUTIVO DE EXPEDIENTE</strong><br/>Generado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " &middot; " + HttpUtility.HtmlEncode(usuario) + "</div></div>");
        fichaHtml.AppendLine("<div class='hd'><div><small>N&Uacute;MEROS - ASESOR&Iacute;A LEGAL Y TRIBUTARIA</small><h1>" + HttpUtility.HtmlEncode(codigo + " — " + titulo) + "</h1></div><small>Estado: " + HttpUtility.HtmlEncode(estado) + "</small></div>");
        fichaHtml.AppendLine("<div class='bd'><div class='grid'>" +
            "<div class='kv'><span>Cliente</span><strong>" + HttpUtility.HtmlEncode(cliente) + "</strong></div>" +
            "<div class='kv'><span>Estado</span><strong>" + HttpUtility.HtmlEncode(estado) + "</strong></div>" +
            "<div class='kv'><span>&Aacute;mbito / Pa&iacute;s</span><strong>" + HttpUtility.HtmlEncode(ambito + " · " + pais) + "</strong></div>" +
            "<div class='kv'><span>Materia</span><strong>" + HttpUtility.HtmlEncode(materia) + "</strong></div>" +
            "<div class='kv'><span>Entidad / Judicatura</span><strong>" + HttpUtility.HtmlEncode(judicatura) + "</strong></div>" +
            "<div class='kv'><span>N&deg; Proceso / Tr&aacute;mite</span><strong>" + HttpUtility.HtmlEncode(proceso) + "</strong></div>" +
            "<div class='kv'><span>Abogada Responsable</span><strong>" + HttpUtility.HtmlEncode(abogada) + "</strong></div>" +
            "<div class='kv'><span>Fecha de Apertura</span><strong>" + HttpUtility.HtmlEncode(fechaAp) + "</strong></div></div>");

        Action<string, string[], List<string[]>> appendTbl = (secTitle, hdrs, rws) =>
        {
            fichaHtml.AppendLine("<h2>" + HttpUtility.HtmlEncode(secTitle) + " (" + rws.Count + ")</h2><table><thead><tr>");
            foreach (var h in hdrs) fichaHtml.Append("<th>" + HttpUtility.HtmlEncode(h) + "</th>");
            fichaHtml.AppendLine("</tr></thead><tbody>");
            if (rws.Count == 0) fichaHtml.AppendLine("<tr><td colspan='" + hdrs.Length + "' style='text-align:center;color:#64748b;'>Sin registros.</td></tr>");
            else foreach (var rw in rws) { fichaHtml.Append("<tr>"); foreach (var c in rw) fichaHtml.Append("<td>" + HttpUtility.HtmlEncode(c ?? "").Replace("\n", "<br/>") + "</td>"); fichaHtml.AppendLine("</tr>"); }
            fichaHtml.AppendLine("</tbody></table>");
        };
        appendTbl("Bitácora Cronológica", new[] { "Fecha y hora", "Actuación", "Responsable", "Descripción" }, bitRows);
        appendTbl("Tareas", new[] { "N°", "Tarea", "Responsable", "Prioridad", "Estado", "Avance", "Límite", "Próxima acción" }, tarRows);
        appendTbl("Correos", new[] { "Fecha y hora", "Tipo", "De", "Para", "Asunto", "Mensaje" }, corRows);
        fichaHtml.AppendLine("</div></div></body></html>");

        using (var ms = new MemoryStream())
        {
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            {
                AgregarTextoZip(zip, "00_Ficha_Ejecutiva_" + safeCod + ".html", fichaHtml.ToString());
                AgregarTextoZip(zip, "01_Bitacora_Cronologica.xls", bitXls);
                AgregarTextoZip(zip, "02_Tareas.xls", tarXls);
                AgregarTextoZip(zip, "03_Correos.xls", corXls);

                var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cmd = new SqlCommand(@"
                    SELECT DocumentoId, ISNULL(NombreArchivo,'archivo.bin'), ISNULL(Version,'1.0'), Contenido
                    FROM dbo.LegalDocumentos WHERE ExpedienteId = @Id ORDER BY DocumentoId ASC", con))
                {
                    cmd.Parameters.AddWithValue("@Id", expId);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            if (r[3] == DBNull.Value) continue;
                            byte[] bin = (byte[])r[3];
                            if (bin.Length == 0) continue;
                            string nom = LimpiarNombreArchivo(r.GetString(1));
                            string ver = LimpiarNombreArchivo(r.GetString(2));
                            string entryName = "Documentos/v" + ver + "_" + nom;
                            if (!usados.Add(entryName))
                                entryName = "Documentos/" + r.GetInt32(0) + "_v" + ver + "_" + nom;

                            var entry = zip.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
                            using (var es = entry.Open()) es.Write(bin, 0, bin.Length);
                        }
                    }
                }
            }

            RegistrarAuditoria(con, context, usuario, "EXPORTAR_ZIP", "LegalExpedientes", expId, "Descarga ZIP expediente " + codigo);
            byte[] zipBytes = ms.ToArray();
            context.Response.ContentType = "application/zip";
            context.Response.AddHeader("Content-Disposition", "attachment; filename=Expediente_" + safeCod + "_" + DateTime.Now.ToString("yyyyMMdd") + ".zip");
            context.Response.BinaryWrite(zipBytes);
        }
    }

    private static void ExportarRespaldoLegalZip(SqlConnection con, HttpContext context, string usuario)
    {
        var tablas = new[]
        {
            new {
                Tabla = "LegalExpedientes",
                Titulo = "Expedientes y Asuntos",
                Sql = @"SELECT e.CodigoIdentificador AS [Código], e.Titulo AS [Asunto], ISNULL(c.Nombre,'-') AS [Cliente],
                               ISNULL(cp.Nombre,'-') AS [Contraparte], ISNULL(p.Nombre,'Ecuador') AS [País],
                               e.Ambito AS [Ámbito], e.Materia AS [Materia], e.EntidadJudicatura AS [Entidad / Judicatura],
                               e.NumeroProceso AS [N° Proceso], e.Estado AS [Estado], e.AbogadaResponsable AS [Abogada Responsable],
                               e.FechaApertura AS [Fecha Apertura], e.FechaCierre AS [Fecha Cierre]
                        FROM dbo.LegalExpedientes e
                        LEFT JOIN dbo.LegalClientes c ON c.ClienteId = e.ClienteId
                        LEFT JOIN dbo.LegalContrapartes cp ON cp.ContraparteId = e.ContraparteId
                        LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId"
            },
            new {
                Tabla = "LegalContratos",
                Titulo = "Contratos",
                Sql = @"SELECT CodigoContrato AS [Código], Titulo AS [Contrato], ClienteNombre AS [Cliente],
                               Contraparte AS [Contraparte], Pais AS [País], Ambito AS [Ámbito],
                               EtapaActual AS [Etapa Actual], QuienLoTiene AS [Custodia Actual],
                               AbogadaResponsable AS [Abogada Responsable], TipoFirma AS [Tipo Firma],
                               Vigencia AS [Vigencia], FechaVencimiento AS [Vencimiento], FechaRenovacion AS [Renovación]
                        FROM dbo.LegalContratos"
            },
            new {
                Tabla = "LegalTareas",
                Titulo = "Tareas y Pendientes",
                Sql = @"SELECT ISNULL(e.CodigoIdentificador,'General') AS [Expediente], t.Titulo AS [Tarea],
                               t.Responsable AS [Responsable], t.Prioridad AS [Prioridad], t.Estado AS [Estado],
                               t.PorcentajeAvance AS [Avance %], t.FechaLimite AS [Fecha Límite], t.SiguienteAccion AS [Siguiente Acción]
                        FROM dbo.LegalTareas t
                        LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = t.ExpedienteId"
            },
            new {
                Tabla = "LegalBitacora",
                Titulo = "Bitácora de Asuntos",
                Sql = @"SELECT ISNULL(e.CodigoIdentificador,'-') AS [Expediente], b.TipoActuacion AS [Tipo Actuación],
                               b.Descripcion AS [Detalle], b.UsuarioRegistro AS [Registrado Por], b.FechaRegistro AS [Fecha]
                        FROM dbo.LegalBitacora b
                        LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = b.ExpedienteId"
            },
            new {
                Tabla = "LegalSociedades",
                Titulo = "Sociedades",
                Sql = @"SELECT RazonSocial AS [Razón Social], RucIdentificacion AS [RUC / ID], Pais AS [País],
                               RepresentanteLegal AS [Representante Legal], Estado AS [Estado], FechaConstitucion AS [Constitución]
                        FROM dbo.LegalSociedades"
            },
            new {
                Tabla = "LegalPoderes",
                Titulo = "Poderes y Nombramientos",
                Sql = @"SELECT ISNULL(s.RazonSocial,'-') AS [Sociedad], p.TipoDocumento AS [Tipo], p.Apoderado AS [Apoderado / Representante],
                               p.Facultades AS [Facultades], p.FechaEmision AS [Emisión], p.FechaVencimiento AS [Vencimiento], p.Estado AS [Estado]
                        FROM dbo.LegalPoderes p
                        LEFT JOIN dbo.LegalSociedades s ON s.SociedadId = p.SociedadId"
            },
            new {
                Tabla = "LegalMatrizObligaciones",
                Titulo = "Matriz de Obligaciones",
                Sql = @"SELECT Pais AS [País], Materia AS [Materia], TituloObligacion AS [Obligación],
                               Autoridad AS [Autoridad / Contraparte], Periodicidad AS [Periodicidad],
                               FechaVencimiento AS [Vencimiento], ProfesionalLocal AS [Responsable Local],
                               Estado AS [Estado], ValidadoPor AS [Validado Por]
                        FROM dbo.LegalMatrizObligaciones"
            },
            new {
                Tabla = "LegalTramitesPublicos",
                Titulo = "Trámites Públicos",
                Sql = @"SELECT CodigoInterno AS [Código], NumeroIngreso AS [N° Ingreso], Pais AS [País], Entidad AS [Entidad],
                               AsuntoTramite AS [Asunto], Estado AS [Estado], FechaPresentacion AS [Presentación], SiguienteGestion AS [Siguiente Gestión]
                        FROM dbo.LegalTramitesPublicos"
            },
            new {
                Tabla = "LegalBibliotecaDocumentos",
                Titulo = "Biblioteca Jurídica",
                Sql = @"SELECT Pais AS [País], Categoria AS [Categoría], Titulo AS [Título], EntidadEmisora AS [Entidad],
                               Estado AS [Estado], FechaPublicacion AS [Publicación], VerificadoPor AS [Verificado Por]
                        FROM dbo.LegalBibliotecaDocumentos"
            },
            new {
                Tabla = "LegalConsultasCriterios",
                Titulo = "Consultas y Criterios",
                Sql = @"SELECT Pais AS [País], Materia AS [Materia], ConsultaFormulada AS [Consulta],
                               Conclusion AS [Conclusión], AbogadaResponsable AS [Abogada], FechaElaboracion AS [Fecha]
                        FROM dbo.LegalConsultasCriterios"
            },
            new {
                Tabla = "Legal_CalendarioEventos",
                Titulo = "Calendario y Vencimientos",
                Sql = @"SELECT ISNULL(CodigoExpediente,'-') AS [Expediente], Titulo AS [Evento], TipoActuacion AS [Tipo],
                               CodigoPais AS [País], FechaEvento AS [Fecha], HoraInicioTexto AS [Hora],
                               Modalidad AS [Modalidad], EstadoEvento AS [Estado]
                        FROM dbo.Legal_CalendarioEventos"
            },
            new {
                Tabla = "LegalSeguimientoPais",
                Titulo = "Seguimiento por País",
                Sql = @"SELECT Pais AS [País], Asunto AS [Asunto], ProfesionalFirma AS [Profesional / Firma],
                               QueEstaHaciendo AS [Qué está haciendo], UltimoAvance AS [Último Avance],
                               SiguientePaso AS [Siguiente Paso], FechaComprometida AS [Compromiso], Estado AS [Estado]
                        FROM dbo.LegalSeguimientoPais"
            },
            new {
                Tabla = "LegalHonorarios",
                Titulo = "Honorarios Externos",
                Sql = @"SELECT Pais AS [País], Sociedad AS [Sociedad], Asunto AS [Asunto],
                               HonorarioCotizado AS [Cotizado], HonorarioAprobado AS [Aprobado],
                               AnticiposRealizados AS [Anticipos], FacturasRecibidas AS [Facturado], Moneda AS [Moneda]
                        FROM dbo.LegalHonorarios"
            }
        };

        string logoDataUri = "";
        try
        {
            string logoPath = context.Server.MapPath("~/Legal/img/numeros-one-logo.jpg");
            if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
                logoDataUri = "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(logoPath));
        }
        catch { }

        var docWord = new StringBuilder();
        docWord.AppendLine("<html xmlns:o='urn:schemas-microsoft-com:office:office' xmlns:w='urn:schemas-microsoft-com:office:word' xmlns='http://www.w3.org/TR/REC-html40'><head><meta charset='utf-8'><title>Respaldo Área Legal</title>");
        docWord.AppendLine("<style>body{font-family:Calibri,Arial,sans-serif;color:#0F172A;font-size:10.5pt;} h1{color:#0F315F;font-size:16pt;margin:4px 0;} h2{color:#0A54A9;font-size:12pt;margin:16px 0 6px;border-bottom:1.5px solid #CBD5E1;padding-bottom:3px;} table{width:100%;border-collapse:collapse;margin-bottom:12px;font-size:8.5pt;} th{background:#0F315F;color:#FFFFFF;padding:5px 6px;text-align:left;border:1px solid #0F315F;} td{padding:4px 6px;border:1px solid #CBD5E1;vertical-align:top;} tr:nth-child(even) td{background:#F8FAFC;}</style></head><body>");
        docWord.AppendLine("<div style='border-bottom:2.5px solid #0F315F;padding-bottom:8px;margin-bottom:12px;'>" +
            (string.IsNullOrEmpty(logoDataUri) ? "" : "<img src='" + logoDataUri + "' width='145' height='54' style='width:145px;height:54px;' /><br/>") +
            "<strong style='color:#0A54A9;font-size:9.5pt;'>NÚMEROS - ASESORÍA LEGAL Y TRIBUTARIA</strong>" +
            "<h1>Respaldo Integral del Área Legal</h1>" +
            "<div style='color:#475569;font-size:9.5pt;'>Generado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " · Usuario: " + HttpUtility.HtmlEncode(usuario) + "</div></div>");

        byte[] zipBytes;
        using (var ms = new MemoryStream())
        {
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
            using (var pkg = new ExcelPackage())
            {
                foreach (var t in tablas)
                {
                    var filas = new List<Dictionary<string, object>>();
                    var cols = new List<string>();
                    try
                    {
                        using (var cmd = new SqlCommand("IF OBJECT_ID('dbo." + t.Tabla + "', 'U') IS NOT NULL " + t.Sql, con))
                        using (var rd = cmd.ExecuteReader())
                        {
                            for (int i = 0; i < rd.FieldCount; i++) cols.Add(rd.GetName(i));
                            while (rd.Read())
                            {
                                var row = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                                for (int i = 0; i < rd.FieldCount; i++)
                                {
                                    object val = rd.IsDBNull(i) ? null : rd.GetValue(i);
                                    if (val is DateTime) val = ((DateTime)val).ToString("dd/MM/yyyy HH:mm");
                                    else if (val is byte[]) val = "[Archivo adjunto: " + (((byte[])val).Length / 1024) + " KB]";
                                    row[cols[i]] = val;
                                }
                                filas.Add(row);
                            }
                        }

                        // Hoja en Excel legible
                        string sheetName = t.Titulo.Length > 31 ? t.Titulo.Substring(0, 31) : t.Titulo;
                        var ws = pkg.Workbook.Worksheets.Add(sheetName);
                        ws.Cells[1, 1].Value = "NÚMEROS - ASESORÍA LEGAL Y TRIBUTARIA — " + t.Titulo.ToUpperInvariant();
                        ws.Cells[1, 1].Style.Font.Bold = true;
                        ws.Cells[1, 1].Style.Font.Size = 12;
                        ws.Cells[1, 1].Style.Font.Color.SetColor(Color.FromArgb(15, 49, 95));
                        if (cols.Count > 0)
                        {
                            for (int c = 0; c < cols.Count; c++)
                            {
                                ws.Cells[3, c + 1].Value = cols[c];
                                ws.Cells[3, c + 1].Style.Font.Bold = true;
                                ws.Cells[3, c + 1].Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                                ws.Cells[3, c + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(15, 49, 95));
                                ws.Cells[3, c + 1].Style.Font.Color.SetColor(Color.White);
                            }
                            for (int r = 0; r < filas.Count; r++)
                            {
                                for (int c = 0; c < cols.Count; c++)
                                    ws.Cells[4 + r, c + 1].Value = filas[r][cols[c]] == null ? "" : Convert.ToString(filas[r][cols[c]]);
                            }
                            ws.Cells[3, 1, Math.Max(3, 3 + filas.Count), cols.Count].AutoFitColumns(12, 45);
                        }

                        // Sección en Word legible
                        docWord.AppendLine("<h2>" + HttpUtility.HtmlEncode(t.Titulo) + " (" + filas.Count + ")</h2>");
                        if (filas.Count == 0 || cols.Count == 0)
                        {
                            docWord.AppendLine("<p style='color:#64748B;'>Sin registros.</p>");
                        }
                        else
                        {
                            int maxCols = Math.Min(cols.Count, 7);
                            docWord.AppendLine("<table><thead><tr>");
                            for (int c = 0; c < maxCols; c++) docWord.Append("<th>" + HttpUtility.HtmlEncode(cols[c]) + "</th>");
                            docWord.AppendLine("</tr></thead><tbody>");
                            foreach (var row in filas)
                            {
                                docWord.Append("<tr>");
                                for (int c = 0; c < maxCols; c++)
                                {
                                    string v = row[cols[c]] == null ? "" : Convert.ToString(row[cols[c]]);
                                    if (v.Length > 180) v = v.Substring(0, 180) + "...";
                                    docWord.Append("<td>" + HttpUtility.HtmlEncode(v) + "</td>");
                                }
                                docWord.AppendLine("</tr>");
                            }
                            docWord.AppendLine("</tbody></table>");
                        }
                    }
                    catch
                    {
                        docWord.AppendLine("<h2>" + HttpUtility.HtmlEncode(t.Titulo) + "</h2><p style='color:#64748B;'>Sin registros disponibles.</p>");
                    }
                }

                docWord.AppendLine("</body></html>");
                var eDoc = zip.CreateEntry("00_Informe_Respaldo_Area_Legal.doc", System.IO.Compression.CompressionLevel.Optimal);
                using (var swDoc = new StreamWriter(eDoc.Open(), Encoding.UTF8))
                    swDoc.Write(docWord.ToString());

                var eXls = zip.CreateEntry("01_Base_Consolidada_Area_Legal.xlsx", System.IO.Compression.CompressionLevel.Optimal);
                byte[] xlsBytes = pkg.GetAsByteArray();
                using (var sXls = eXls.Open())
                    sXls.Write(xlsBytes, 0, xlsBytes.Length);
            }
            zipBytes = ms.ToArray();
        }

        RegistrarAuditoria(con, context, usuario, "RESPALDO_LEGAL", "LegalAuditoria", 0, "Descarga de respaldo integral del Área Legal (.ZIP)");

        string nombreZip = "Respaldo_Area_Legal_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".zip";
        context.Response.Clear();
        context.Response.ContentType = "application/zip";
        context.Response.AddHeader("Content-Disposition", "attachment; filename=" + nombreZip);
        context.Response.BinaryWrite(zipBytes);
        context.Response.Flush();
    }

    private static void AgregarTextoZip(ZipArchive zip, string nombre, string contenido)
    {
        var entry = zip.CreateEntry(nombre, System.IO.Compression.CompressionLevel.Optimal);
        using (var s = entry.Open())
        {
            byte[] bom = Encoding.UTF8.GetPreamble();
            byte[] data = Encoding.UTF8.GetBytes(contenido ?? "");
            s.Write(bom, 0, bom.Length);
            s.Write(data, 0, data.Length);
        }
    }

    private static string LimpiarNombreArchivo(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return string.IsNullOrWhiteSpace(s) ? "archivo" : s.Trim();
    }

    private static string FormatearEntidadAuditoria(string entidad)
    {
        string e = (entidad ?? "").Trim();
        switch (e.ToUpperInvariant())
        {
            case "LEGALTAREAS": return "Tarea";
            case "LEGALEXPEDIENTES": return "Expediente";
            case "LEGALCONTRATOS": return "Contrato";
            case "LEGAL_IAANALISIS": return "Consulta Themis IA";
            case "LEGALAUDITORIA": return "Auditoría de seguridad";
            case "LEGALTOKENSAGENDAMOVIL": return "Agenda móvil";
            case "LEGALCUENTASOAUTH": return "Cuenta vinculada";
            case "LEGALRESPONSABLES": return "Responsable";
            case "LEGALSOLICITUDES": return "Solicitud";
            case "LEGALCLIENTES": return "Cliente";
            case "LEGALDOCUMENTOS":
            case "LEGALEXPEDIENTEDOCS": return "Documento";
            case "LEGALBITACORA": return "Bitácora";
            case "LEGALPERFILESUSUARIO": return "Perfil de usuario";
            case "LEGALNOTIFICACIONESLEIDAS": return "Notificaciones";
            case "LEGALSMTP":
            case "LEGALCONFIGVIDEO": return "Configuración de integraciones";
            case "LEGALSOCIEDADES": return "Sociedad";
            case "LEGALPODERES": return "Poder / Nombramiento";
            case "LEGALACTAS": return "Acta societaria";
            case "LEGALOBLIGACIONES": return "Obligación";
            case "LEGALTRAMITES": return "Trámite público";
            case "LEGALBIBLIOTECA": return "Biblioteca jurídica";
        }
        if (e.StartsWith("Legal_", StringComparison.OrdinalIgnoreCase)) e = e.Substring(6);
        else if (e.StartsWith("Legal", StringComparison.OrdinalIgnoreCase) && e.Length > 5) e = e.Substring(5);
        return System.Text.RegularExpressions.Regex.Replace(e.Replace("_", " "), "([a-z])([A-Z])", "$1 $2").Trim();
    }

    private static string FormatearAccionAuditoria(string accion)
    {
        string a = (accion ?? "").Trim().ToUpperInvariant();
        switch (a)
        {
            case "CREAR": return "Creación";
            case "ACTUALIZAR":
            case "EDITAR": return "Actualización";
            case "ELIMINAR": return "Eliminación";
            case "CAMBIAR_ESTADO": return "Cambio de estado";
            case "EXPORTAR_ZIP": return "Exportación de expediente (ZIP)";
            case "EXPORTAR_AUDITORIA": return "Exportación de auditoría";
            case "REGENERAR_TOKEN_ICS": return "Regeneración de enlace móvil";
            case "IA_CREAR_TAREA": return "Tarea creada con Themis IA";
            case "IA_ACTUALIZAR_CONTRATO": return "Contrato actualizado con Themis IA";
            case "IA_ELIMINAR_CHAT": return "Eliminación de chat Themis IA";
            case "IA_ANALISIS_REVISAR_CONTRATO": return "Revisión de contrato con IA";
            case "IA_ANALISIS_COMPARAR_VERSIONES": return "Comparación de versiones con IA";
            case "IA_ANALISIS_EXTRAER_FECHAS": return "Extracción de fechas con IA";
            case "IA_ANALISIS_RESUMIR": return "Resumen con IA";
            case "IA_ANALISIS_BORRADOR_BIBLIOTECA": return "Borrador legal con IA";
            case "REASIGNAR": return "Reasignación de carga";
            case "VINCULAR_OAUTH": return "Vinculación de cuenta";
            case "DESVINCULAR_OAUTH": return "Desvinculación de cuenta";
        }
        if (string.IsNullOrEmpty(a)) return "Operación";
        string txt = a.Replace("_", " ").ToLowerInvariant();
        return char.ToUpperInvariant(txt[0]) + txt.Substring(1);
    }

    private static string FormatearDetalleAuditoria(string accion, string entidad, int regId, string detalle)
    {
        string a = (accion ?? "").Trim().ToUpperInvariant();
        string d = (detalle ?? "").Trim();
        string entNom = FormatearEntidadAuditoria(entidad).ToLowerInvariant();

        if (a == "CAMBIAR_ESTADO" && !string.IsNullOrEmpty(d))
        {
            string limpio = d.Replace("EN_PROGRESO", "En progreso")
                             .Replace("BLOQUEADA", "Bloqueada")
                             .Replace("PENDIENTE", "Pendiente")
                             .Replace("COMPLETADA", "Completada")
                             .Replace("CANCELADA", "Cancelada")
                             .Replace("EN_REVISION", "En revisión");
            return "Estado actualizado a " + limpio;
        }
        if (a == "IA_ELIMINAR_CHAT" && !string.IsNullOrEmpty(d))
            return "Se eliminó la conversación de Themis IA (ref. " + (d.Length > 8 ? d.Substring(0, 8) : d) + ")";
        if (a == "IA_CREAR_TAREA" && !string.IsNullOrEmpty(d))
            return "Tarea creada desde Themis IA: \"" + d + "\"";
        if (a == "CREAR" && !string.IsNullOrEmpty(d))
            return "Nuevo registro en " + entNom + ": \"" + d + "\"";
        if (a == "ELIMINAR")
            return (regId > 0) ? ("Se eliminó " + entNom + " #" + regId) : (string.IsNullOrEmpty(d) ? "Registro eliminado" : d);
        if (a == "IA_ACTUALIZAR_CONTRATO" && !string.IsNullOrEmpty(d))
            return "Contrato actualizado desde Themis IA (" + d + ")";

        return string.IsNullOrEmpty(d) ? "Operación registrada" : d;
    }

    private static void ExportarAuditoriaExcel(HttpContext context, string usuario, List<Dictionary<string, object>> rows)
    {
        using (var pkg = new ExcelPackage())
        {
            var ws = pkg.Workbook.Worksheets.Add("Auditoría Legal");
            ws.View.ShowGridLines = true;

            ws.Row(1).Height = 28;
            ws.Row(2).Height = 20;
            ws.Row(3).Height = 14;
            ws.Row(4).Height = 8;
            ws.Row(5).Height = 24;

            string logoPath = context.Server.MapPath("~/Legal/img/numeros-one-logo.jpg");
            if (string.IsNullOrEmpty(logoPath) || !File.Exists(logoPath))
                logoPath = context.Server.MapPath("~/imagenes/numeros-logo.png");
            if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
            {
                try
                {
                    using (var img = Image.FromFile(logoPath))
                    {
                        var pic = ws.Drawings.AddPicture("LogoEmpresa", img);
                        pic.SetPosition(0, 4, 0, 6);
                        pic.SetSize(115, 44);
                    }
                }
                catch { }
            }

            ws.Cells["B1:H1"].Merge = true;
            ws.Cells["B1"].Value = "AUDITORÍA DE SEGURIDAD — ÁREA LEGAL";
            ws.Cells["B1"].Style.Font.Bold = true;
            ws.Cells["B1"].Style.Font.Size = 14;
            ws.Cells["B1"].Style.Font.Color.SetColor(Color.FromArgb(15, 23, 42));
            ws.Cells["B1"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

            ws.Cells["B2:H2"].Merge = true;
            ws.Cells["B2"].Value = "Generado el " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " por " + usuario + " · Registros: " + rows.Count;
            ws.Cells["B2"].Style.Font.Size = 10;
            ws.Cells["B2"].Style.Font.Color.SetColor(Color.FromArgb(100, 116, 139));
            ws.Cells["B2"].Style.VerticalAlignment = ExcelVerticalAlignment.Center;

            string[] headers = { "Fecha / Hora", "Usuario", "Módulo", "Acción", "Entidad", "Registro ID", "Detalle", "IP" };
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cells[5, c + 1];
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.Size = 10.5f;
                cell.Style.Font.Color.SetColor(Color.White);
                cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                cell.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(15, 23, 42));
                cell.Style.HorizontalAlignment = (c == 5 || c == 7) ? ExcelHorizontalAlignment.Center : ExcelHorizontalAlignment.Left;
                cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                cell.Style.Border.BorderAround(ExcelBorderStyle.Thin, Color.FromArgb(15, 23, 42));
            }

            int rIdx = 6;
            foreach (var r in rows)
            {
                ws.Row(rIdx).Height = 20;
                ws.Cells[rIdx, 1].Value = Convert.ToString(r["fecha"] ?? "");
                ws.Cells[rIdx, 2].Value = Convert.ToString(r["usuario"] ?? "");
                ws.Cells[rIdx, 3].Value = Convert.ToString(r["modulo"] ?? "");
                ws.Cells[rIdx, 4].Value = Convert.ToString(r["accion"] ?? "");
                ws.Cells[rIdx, 5].Value = Convert.ToString(r["entidad"] ?? "");
                ws.Cells[rIdx, 6].Value = r["registroId"];
                ws.Cells[rIdx, 7].Value = Convert.ToString(r["detalle"] ?? "");
                ws.Cells[rIdx, 8].Value = Convert.ToString(r["ip"] ?? "");

                Color bg = (rIdx % 2 == 0) ? Color.White : Color.FromArgb(248, 250, 252);
                for (int c = 1; c <= 8; c++)
                {
                    var cell = ws.Cells[rIdx, c];
                    cell.Style.Font.Size = 10;
                    cell.Style.Font.Color.SetColor(Color.FromArgb(30, 41, 59));
                    cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    cell.Style.Fill.BackgroundColor.SetColor(bg);
                    cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
                    cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Bottom.Color.SetColor(Color.FromArgb(226, 232, 240));
                    cell.Style.Border.Right.Style = ExcelBorderStyle.Thin;
                    cell.Style.Border.Right.Color.SetColor(Color.FromArgb(226, 232, 240));
                }
                ws.Cells[rIdx, 2].Style.Font.Bold = true;
                ws.Cells[rIdx, 4].Style.Font.Bold = true;
                ws.Cells[rIdx, 4].Style.Font.Color.SetColor(Color.FromArgb(29, 78, 216));
                ws.Cells[rIdx, 6].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[rIdx, 8].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                ws.Cells[rIdx, 7].Style.WrapText = true;
                rIdx++;
            }

            ws.Cells[5, 1, Math.Max(5, rIdx - 1), 8].AutoFilter = true;
            ws.View.FreezePanes(6, 1);

            ws.Column(1).Width = 19;
            ws.Column(2).Width = 16;
            ws.Column(3).Width = 11;
            ws.Column(4).Width = 28;
            ws.Column(5).Width = 22;
            ws.Column(6).Width = 12;
            ws.Column(7).Width = 44;
            ws.Column(8).Width = 15;

            byte[] xlsx = pkg.GetAsByteArray();
            context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            context.Response.AddHeader("Content-Disposition", "attachment; filename=Auditoria_Legal_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx");
            context.Response.BinaryWrite(xlsx);
        }
    }

    private static string Csv(object v)
    {
        string s = Convert.ToString(v ?? "").Replace("\r", " ").Replace("\n", " ");
        return "\"" + s.Replace("\"", "\"\"") + "\"";
    }

    private static byte[] Combine(byte[] a, byte[] b)
    {
        byte[] r = new byte[a.Length + b.Length];
        Buffer.BlockCopy(a, 0, r, 0, a.Length);
        Buffer.BlockCopy(b, 0, r, a.Length, b.Length);
        return r;
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, string entidad, int regId, string detalle)
    {
        try
        {
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento)
                VALUES (@U, 'LEGAL', @A, @E, @Id, @D, @Ip, DATEADD(HOUR, -5, GETUTCDATE()))", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@E", entidad);
                cmd.Parameters.AddWithValue("@Id", regId);
                cmd.Parameters.AddWithValue("@D", detalle ?? "");
                cmd.Parameters.AddWithValue("@Ip", ctx.Request.UserHostAddress ?? "");
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }
}
