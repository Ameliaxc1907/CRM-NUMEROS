<%@ WebHandler Language="C#" Class="ReportesOperacion" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="EPPlus" %>
<%@ Assembly Name="System.Drawing, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using OfficeOpenXml;
using OfficeOpenXml.Style;

public class ReportesOperacion : IHttpHandler, IReadOnlySessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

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
        string op = (context.Request["op"] ?? "resumen").Trim().ToLowerInvariant();
        string ambito = (context.Request["ambito"] ?? "ALL").Trim().ToUpperInvariant();
        string periodo = (context.Request["periodo"] ?? "ALL").Trim().ToUpperInvariant();
        string q = (context.Request["q"] ?? "").Trim();

        try
        {
            using (var con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (op == "resumen")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var data = ConstruirResumen(con, ambito, periodo, q);
                    data["success"] = true;
                    data["usuario"] = usuario;
                    context.Response.Write(js.Serialize(data));
                    return;
                }

                if (op == "resumen_cliente")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    int expId = 0;
                    int.TryParse(context.Request["expedienteId"], out expId);
                    var data = ConstruirResumenCliente(con, expId);
                    data["success"] = true;
                    context.Response.Write(js.Serialize(data));
                    return;
                }

                if (op == "exportar_excel")
                {
                    string tipo = (context.Request["tipo"] ?? "GERENCIAL").Trim().ToUpperInvariant();
                    int expId = 0;
                    int.TryParse(context.Request["expedienteId"], out expId);
                    ExportarExcel(con, context, usuario, tipo, ambito, periodo, q, expId);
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

    private static DateTime HoraEcuador()
    {
        return DateTime.UtcNow.AddHours(-5);
    }

    private static Dictionary<string, object> ConstruirResumen(SqlConnection con, string ambito, string periodo, string q)
    {
        DateTime hoy = HoraEcuador().Date;
        DateTime? desde = null;
        if (periodo == "30D") desde = hoy.AddDays(-30);
        else if (periodo == "ANIO") desde = new DateTime(hoy.Year, 1, 1);

        string filtroExp = " WHERE 1=1 ";
        if (ambito == "LOCAL") filtroExp += " AND UPPER(ISNULL(e.Ambito,'LOCAL')) = 'LOCAL' ";
        else if (ambito == "INTERNACIONAL") filtroExp += " AND UPPER(ISNULL(e.Ambito,'')) = 'INTERNACIONAL' ";
        if (desde.HasValue) filtroExp += " AND e.FechaApertura >= @Desde ";

        int asuntosActivos = 0, asuntosLocal = 0, asuntosIntl = 0;
        using (var cmd = new SqlCommand(@"
            SELECT
                SUM(CASE WHEN UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO') THEN 1 ELSE 0 END),
                SUM(CASE WHEN UPPER(ISNULL(e.Ambito,'LOCAL')) = 'LOCAL' THEN 1 ELSE 0 END),
                SUM(CASE WHEN UPPER(ISNULL(e.Ambito,'')) = 'INTERNACIONAL' THEN 1 ELSE 0 END)
            FROM dbo.LegalExpedientes e " + filtroExp, con))
        {
            if (desde.HasValue) cmd.Parameters.AddWithValue("@Desde", desde.Value);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    asuntosActivos = r[0] != DBNull.Value ? Convert.ToInt32(r[0]) : 0;
                    asuntosLocal = r[1] != DBNull.Value ? Convert.ToInt32(r[1]) : 0;
                    asuntosIntl = r[2] != DBNull.Value ? Convert.ToInt32(r[2]) : 0;
                }
            }
        }

        int tareasTotal = 0, tareasPend = 0, tareasVenc = 0, tareasComp = 0;
        using (var cmd = new SqlCommand(@"
            SELECT
                COUNT(*),
                SUM(CASE WHEN UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA') THEN 1 ELSE 0 END),
                SUM(CASE WHEN UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA') AND t.FechaLimite IS NOT NULL AND CAST(t.FechaLimite AS DATE) < @Hoy THEN 1 ELSE 0 END),
                SUM(CASE WHEN UPPER(ISNULL(t.Estado,'')) IN ('COMPLETADA','CERRADA') THEN 1 ELSE 0 END)
            FROM dbo.LegalTareas t
            LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = t.ExpedienteId
            WHERE 1=1 " +
            (ambito == "LOCAL" ? " AND UPPER(ISNULL(e.Ambito,'LOCAL')) = 'LOCAL' " : (ambito == "INTERNACIONAL" ? " AND UPPER(ISNULL(e.Ambito,'')) = 'INTERNACIONAL' " : "")) +
            (desde.HasValue ? " AND t.FechaCreacion >= @Desde " : ""), con))
        {
            cmd.Parameters.AddWithValue("@Hoy", hoy);
            if (desde.HasValue) cmd.Parameters.AddWithValue("@Desde", desde.Value);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    tareasTotal = r[0] != DBNull.Value ? Convert.ToInt32(r[0]) : 0;
                    tareasPend = r[1] != DBNull.Value ? Convert.ToInt32(r[1]) : 0;
                    tareasVenc = r[2] != DBNull.Value ? Convert.ToInt32(r[2]) : 0;
                    tareasComp = r[3] != DBNull.Value ? Convert.ToInt32(r[3]) : 0;
                }
            }
        }

        int contratosAct = 0, obligPend = 0, abogadasAct = 0;
        using (var cmd = new SqlCommand(@"
            SELECT
                (SELECT COUNT(*) FROM dbo.LegalContratos c WHERE UPPER(ISNULL(c.EtapaActual,'')) <> 'ARCHIVO' " +
                (ambito == "LOCAL" ? " AND UPPER(ISNULL(c.Ambito,'LOCAL')) = 'LOCAL' " : (ambito == "INTERNACIONAL" ? " AND UPPER(ISNULL(c.Ambito,'')) = 'INTERNACIONAL' " : "")) + @"),
                (SELECT COUNT(*) FROM dbo.LegalMatrizObligaciones o WHERE UPPER(ISNULL(o.Estado,'')) NOT IN ('CUMPLIDA','CERRADA')),
                (SELECT COUNT(*) FROM dbo.LegalResponsables WHERE ISNULL(Activo,1) = 1)", con))
        using (var r = cmd.ExecuteReader())
        {
            if (r.Read())
            {
                contratosAct = Convert.ToInt32(r[0]);
                obligPend = Convert.ToInt32(r[1]);
                abogadasAct = Convert.ToInt32(r[2]);
            }
        }

        // Tendencia mensual del año actual (Ene-Dic)
        var mesAsuntos = new int[12];
        var mesTareas = new int[12];
        using (var cmd = new SqlCommand(@"
            SELECT MONTH(FechaApertura), COUNT(*)
            FROM dbo.LegalExpedientes
            WHERE YEAR(FechaApertura) = @Anio
            GROUP BY MONTH(FechaApertura)", con))
        {
            cmd.Parameters.AddWithValue("@Anio", hoy.Year);
            using (var r = cmd.ExecuteReader())
                while (r.Read()) { int m = Convert.ToInt32(r[0]); if (m >= 1 && m <= 12) mesAsuntos[m - 1] = Convert.ToInt32(r[1]); }
        }
        using (var cmd = new SqlCommand(@"
            SELECT MONTH(FechaCreacion), COUNT(*)
            FROM dbo.LegalTareas
            WHERE YEAR(FechaCreacion) = @Anio
            GROUP BY MONTH(FechaCreacion)", con))
        {
            cmd.Parameters.AddWithValue("@Anio", hoy.Year);
            using (var r = cmd.ExecuteReader())
                while (r.Read()) { int m = Convert.ToInt32(r[0]); if (m >= 1 && m <= 12) mesTareas[m - 1] = Convert.ToInt32(r[1]); }
        }

        // Distribución por país (para dona SVG)
        var distPais = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 6 ISNULL(p.Nombre, 'Sin país') AS Pais, COUNT(*) AS Total
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId " + filtroExp + @"
            GROUP BY ISNULL(p.Nombre, 'Sin país')
            ORDER BY Total DESC", con))
        {
            if (desde.HasValue) cmd.Parameters.AddWithValue("@Desde", desde.Value);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    distPais.Add(new Dictionary<string, object>
                    {
                        ["pais"] = r.GetString(0),
                        ["total"] = Convert.ToInt32(r[1])
                    });
                }
            }
        }

        // Honorarios resumen y tabla
        decimal honCot = 0, honApr = 0, honPag = 0;
        var honorarios = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT Pais, ISNULL(Sociedad,''), ISNULL(AsuntoTitulo,''), ISNULL(ProfesionalNombre,''), ISNULL(Moneda,'USD'),
                   ISNULL(HonorarioCotizado,0), ISNULL(HonorarioAprobado,0), ISNULL(AnticiposRealizados,0), ISNULL(FacturasRecibidas,0)
            FROM dbo.LegalHonorarios
            ORDER BY HonorarioId DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                decimal cot = Convert.ToDecimal(r[5]);
                decimal apr = Convert.ToDecimal(r[6]);
                decimal ant = Convert.ToDecimal(r[7]);
                decimal fac = Convert.ToDecimal(r[8]);
                decimal pagado = ant + fac;
                decimal pend = Math.Max(0, apr - pagado);
                honCot += cot; honApr += apr; honPag += pagado;

                string pNom = r.GetString(0);
                string soc = r.GetString(1);
                string asu = r.GetString(2);
                string prof = r.GetString(3);
                if (!string.IsNullOrEmpty(q) &&
                    pNom.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    soc.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    asu.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    prof.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                honorarios.Add(new Dictionary<string, object>
                {
                    ["pais"] = pNom,
                    ["sociedad"] = soc,
                    ["asunto"] = asu,
                    ["profesional"] = prof,
                    ["moneda"] = r.GetString(4),
                    ["cotizado"] = cot,
                    ["aprobado"] = apr,
                    ["pagado"] = pagado,
                    ["pendiente"] = pend
                });
            }
        }

        // Carga por abogada (desde vista)
        var cargaAbogadas = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand("SELECT Abogada, Cargo, AsuntosActivos, TareasPendientes, TareasVencidas, TareasEnRevision, ContratosEnCurso FROM dbo.vw_LegalReporteCargaAbogada ORDER BY TareasPendientes DESC, AsuntosActivos DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                string abg = r.GetString(0);
                if (!string.IsNullOrEmpty(q) && abg.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0) continue;
                cargaAbogadas.Add(new Dictionary<string, object>
                {
                    ["abogada"] = abg,
                    ["cargo"] = r.GetString(1),
                    ["asuntosActivos"] = Convert.ToInt32(r[2]),
                    ["tareasPendientes"] = Convert.ToInt32(r[3]),
                    ["tareasVencidas"] = Convert.ToInt32(r[4]),
                    ["tareasEnRevision"] = Convert.ToInt32(r[5]),
                    ["contratosEnCurso"] = Convert.ToInt32(r[6])
                });
            }
        }

        // Situación por país (Seguimiento)
        var segPaises = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT Pais, ISNULL(AsuntoTitulo,''), ISNULL(ProfesionalACargo,''), ISNULL(QueEstaHaciendo,''),
                   ISNULL(UltimoAvance,''), FechaUltimoAvance, FechaComprometida, ISNULL(SiguientePaso,''), ISNULL(Estado,'')
            FROM dbo.LegalSeguimientoPais
            ORDER BY Pais, FechaUltimoAvance DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                string pNom = r.GetString(0);
                string asu = r.GetString(1);
                string prof = r.GetString(2);
                if (!string.IsNullOrEmpty(q) &&
                    pNom.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    asu.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    prof.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                int diasSin = r[5] != DBNull.Value ? Math.Max(0, (int)(hoy - Convert.ToDateTime(r[5]).Date).TotalDays) : 0;
                segPaises.Add(new Dictionary<string, object>
                {
                    ["pais"] = pNom,
                    ["asunto"] = asu,
                    ["profesional"] = prof,
                    ["queHace"] = r.GetString(3),
                    ["ultimoAvance"] = r.GetString(4),
                    ["fechaAvance"] = r[5] != DBNull.Value ? Convert.ToDateTime(r[5]).ToString("dd/MM/yyyy") : "—",
                    ["fechaCompromiso"] = r[6] != DBNull.Value ? Convert.ToDateTime(r[6]).ToString("dd/MM/yyyy") : "—",
                    ["siguientePaso"] = r.GetString(7),
                    ["estado"] = r.GetString(8),
                    ["diasSinNovedad"] = diasSin
                });
            }
        }

        // Vencimientos críticos próximos 90 días o ya vencidos (desde vista)
        var vencimientos = new List<Dictionary<string, object>>();
        int vencProximos30 = 0, vencYaVencidos = 0;
        using (var cmd = new SqlCommand(@"
            SELECT Tipo, Codigo, Descripcion, Pais, Responsable, FechaVencimiento, DiasRestantes, Estado
            FROM dbo.vw_LegalReporteVencimientos
            WHERE DiasRestantes <= 90
            ORDER BY DiasRestantes ASC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                int dias = Convert.ToInt32(r[6]);
                if (dias < 0) vencYaVencidos++;
                else if (dias <= 30) vencProximos30++;

                string desc = r.GetString(2);
                string pNom = r.GetString(3);
                string resp = r.GetString(4);
                if (!string.IsNullOrEmpty(q) &&
                    desc.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    pNom.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0 &&
                    resp.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                vencimientos.Add(new Dictionary<string, object>
                {
                    ["tipo"] = r.GetString(0),
                    ["codigo"] = r.GetString(1),
                    ["descripcion"] = desc,
                    ["pais"] = pNom,
                    ["responsable"] = resp,
                    ["fecha"] = Convert.ToDateTime(r[5]).ToString("dd/MM/yyyy"),
                    ["diasRestantes"] = dias,
                    ["estado"] = r.GetString(7)
                });
            }
        }

        // Catálogo de expedientes para Resumen de Cliente
        var expedientes = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT e.ExpedienteId, ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(c.NombreRazonSocial,'')
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalClientes c ON c.ClienteId = e.ClienteId
            ORDER BY e.ExpedienteId DESC", con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                expedientes.Add(new Dictionary<string, object>
                {
                    ["id"] = r.GetInt32(0),
                    ["codigo"] = r.GetString(1),
                    ["titulo"] = r.GetString(2),
                    ["cliente"] = r.GetString(3)
                });
            }
        }

        int pctTareas = tareasTotal > 0 ? (int)Math.Round(tareasComp * 100.0 / tareasTotal) : 0;
        int pctHonorarios = honApr > 0 ? Math.Min(100, (int)Math.Round((double)(honPag * 100m / honApr))) : 0;

        return new Dictionary<string, object>
        {
            ["fechaActual"] = hoy.ToString("dddd, dd 'de' MMMM yyyy", CultureInfo.GetCultureInfo("es-EC")),
            ["kpis"] = new Dictionary<string, object>
            {
                ["asuntosActivos"] = asuntosActivos,
                ["asuntosLocales"] = asuntosLocal,
                ["asuntosIntl"] = asuntosIntl,
                ["tareasPendientes"] = tareasPend,
                ["tareasVencidas"] = tareasVenc,
                ["tareasCompletadas"] = tareasComp,
                ["tareasTotal"] = tareasTotal,
                ["pctTareas"] = pctTareas,
                ["contratosActivos"] = contratosAct,
                ["obligacionesPendientes"] = obligPend,
                ["abogadasActivas"] = abogadasAct,
                ["vencidos"] = vencYaVencidos,
                ["proximos30"] = vencProximos30
            },
            ["honorariosResumen"] = new Dictionary<string, object>
            {
                ["cotizado"] = honCot,
                ["aprobado"] = honApr,
                ["pagado"] = honPag,
                ["pctPagado"] = pctHonorarios
            },
            ["tendencia"] = new Dictionary<string, object>
            {
                ["asuntos"] = mesAsuntos,
                ["tareas"] = mesTareas
            },
            ["distPais"] = distPais,
            ["cargaAbogadas"] = cargaAbogadas,
            ["segPaises"] = segPaises,
            ["honorarios"] = honorarios,
            ["vencimientos"] = vencimientos,
            ["expedientes"] = expedientes
        };
    }

    private static Dictionary<string, object> ConstruirResumenCliente(SqlConnection con, int expId)
    {
        if (expId <= 0)
            return new Dictionary<string, object> { ["encontrado"] = false };

        var info = new Dictionary<string, object>();
        using (var cmd = new SqlCommand(@"
            SELECT e.ExpedienteId, ISNULL(e.CodigoIdentificador,''), ISNULL(e.Titulo,''), ISNULL(c.NombreRazonSocial,''),
                   ISNULL(p.Nombre,'Ecuador'), ISNULL(e.Materia,''), ISNULL(e.Estado,''), ISNULL(e.AbogadaResponsable,''),
                   ISNULL(e.EntidadJudicatura,''), ISNULL(e.NumeroProceso,''), e.FechaApertura, e.FechaCierre
            FROM dbo.LegalExpedientes e
            LEFT JOIN dbo.LegalClientes c ON c.ClienteId = e.ClienteId
            LEFT JOIN dbo.LegalPaises p ON p.PaisId = e.PaisId
            WHERE e.ExpedienteId = @Id", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                if (!r.Read())
                    return new Dictionary<string, object> { ["encontrado"] = false };

                info["encontrado"] = true;
                info["codigo"] = r.GetString(1);
                info["titulo"] = r.GetString(2);
                info["cliente"] = r.GetString(3);
                info["pais"] = r.GetString(4);
                info["materia"] = r.GetString(5);
                info["estado"] = r.GetString(6);
                info["responsable"] = r.GetString(7);
                info["entidad"] = r.GetString(8);
                info["proceso"] = r.GetString(9);
                info["apertura"] = r[10] != DBNull.Value ? Convert.ToDateTime(r[10]).ToString("dd/MM/yyyy") : "—";
                info["cierre"] = r[11] != DBNull.Value ? Convert.ToDateTime(r[11]).ToString("dd/MM/yyyy") : "—";
            }
        }

        // Bitácora PÚBLICA únicamente (excluye notas internas privadas)
        var bitacora = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 20 ISNULL(TipoActuacion,''), ISNULL(Descripcion,''), ISNULL(UsuarioResponsable,''), FechaActuacion
            FROM dbo.LegalBitacora
            WHERE ExpedienteId = @Id AND ISNULL(EsNotaInterna, 0) = 0
            ORDER BY FechaActuacion DESC, BitacoraId DESC", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    bitacora.Add(new Dictionary<string, object>
                    {
                        ["tipo"] = r.GetString(0),
                        ["descripcion"] = r.GetString(1),
                        ["responsable"] = r.GetString(2),
                        ["fecha"] = r[3] != DBNull.Value ? Convert.ToDateTime(r[3]).ToString("dd/MM/yyyy HH:mm") : "—"
                    });
                }
            }
        }

        var tareasPend = new List<Dictionary<string, object>>();
        using (var cmd = new SqlCommand(@"
            SELECT Titulo, ISNULL(Estado,''), ISNULL(SiguienteAccion,''), FechaLimite
            FROM dbo.LegalTareas
            WHERE ExpedienteId = @Id AND UPPER(ISNULL(Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')
            ORDER BY FechaLimite ASC", con))
        {
            cmd.Parameters.AddWithValue("@Id", expId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    tareasPend.Add(new Dictionary<string, object>
                    {
                        ["titulo"] = r.GetString(0),
                        ["estado"] = r.GetString(1),
                        ["siguiente"] = r.GetString(2),
                        ["fechaLimite"] = r[3] != DBNull.Value ? Convert.ToDateTime(r[3]).ToString("dd/MM/yyyy") : "—"
                    });
                }
            }
        }

        info["bitacora"] = bitacora;
        info["proximosPasos"] = tareasPend;
        return info;
    }

    private static void ExportarExcel(SqlConnection con, HttpContext context, string usuario, string tipo, string ambito, string periodo, string q, int expId)
    {
        using (var pkg = new ExcelPackage())
        {
            if (tipo == "CLIENTE" && expId > 0)
            {
                var cli = ConstruirResumenCliente(con, expId);
                var ws = pkg.Workbook.Worksheets.Add("Resumen Cliente");
                EscribirCabeceraExcel(ws, context, "INFORME DE ESTADO PARA CLIENTE", "Emitido el " + HoraEcuador().ToString("dd/MM/yyyy HH:mm") + " · Sin notas internas");
                ws.Cells["A5"].Value = "Expediente:"; ws.Cells["B5"].Value = Convert.ToString(cli.ContainsKey("codigo") ? cli["codigo"] : "") + " - " + Convert.ToString(cli.ContainsKey("titulo") ? cli["titulo"] : "");
                ws.Cells["A6"].Value = "Cliente:"; ws.Cells["B6"].Value = Convert.ToString(cli.ContainsKey("cliente") ? cli["cliente"] : "");
                ws.Cells["A7"].Value = "País / Materia:"; ws.Cells["B7"].Value = Convert.ToString(cli.ContainsKey("pais") ? cli["pais"] : "") + " · " + Convert.ToString(cli.ContainsKey("materia") ? cli["materia"] : "");
                ws.Cells["A8"].Value = "Estado / Responsable:"; ws.Cells["B8"].Value = Convert.ToString(cli.ContainsKey("estado") ? cli["estado"] : "") + " · " + Convert.ToString(cli.ContainsKey("responsable") ? cli["responsable"] : "");
                ws.Cells["A5:A8"].Style.Font.Bold = true;

                int rIdx = 10;
                EscribirTablaCabecera(ws, rIdx++, new[] { "Fecha", "Actuación", "Descripción / Avance", "Responsable" });
                var bits = cli.ContainsKey("bitacora") ? (List<Dictionary<string, object>>)cli["bitacora"] : new List<Dictionary<string, object>>();
                foreach (var b in bits)
                {
                    ws.Cells[rIdx, 1].Value = b["fecha"];
                    ws.Cells[rIdx, 2].Value = b["tipo"];
                    ws.Cells[rIdx, 3].Value = b["descripcion"];
                    ws.Cells[rIdx, 4].Value = b["responsable"];
                    ws.Cells[rIdx, 3].Style.WrapText = true;
                    EstilizarFilaExcel(ws, rIdx, 4);
                    rIdx++;
                }
                ws.Cells[10, 1, Math.Max(10, rIdx - 1), 4].AutoFilter = true;
                ws.View.FreezePanes(11, 1);
                ws.Column(1).Width = 19; ws.Column(2).Width = 22; ws.Column(3).Width = 56; ws.Column(4).Width = 24;
            }
            else
            {
                var res = ConstruirResumen(con, ambito, periodo, q);
                var ws1 = pkg.Workbook.Worksheets.Add("Carga por Abogada");
                EscribirCabeceraExcel(ws1, context, "INFORME CONSOLIDADO DE CARGA PROCESAL", "Generado el " + HoraEcuador().ToString("dd/MM/yyyy HH:mm") + " por " + usuario);
                int r1 = 5;
                EscribirTablaCabecera(ws1, r1++, new[] { "Abogada", "Cargo", "Asuntos Activos", "Tareas Pendientes", "Tareas Vencidas", "En Revisión", "Contratos en Curso" });
                foreach (var it in (List<Dictionary<string, object>>)res["cargaAbogadas"])
                {
                    ws1.Cells[r1, 1].Value = it["abogada"];
                    ws1.Cells[r1, 2].Value = it["cargo"];
                    ws1.Cells[r1, 3].Value = it["asuntosActivos"];
                    ws1.Cells[r1, 4].Value = it["tareasPendientes"];
                    ws1.Cells[r1, 5].Value = it["tareasVencidas"];
                    ws1.Cells[r1, 6].Value = it["tareasEnRevision"];
                    ws1.Cells[r1, 7].Value = it["contratosEnCurso"];
                    EstilizarFilaExcel(ws1, r1, 7);
                    r1++;
                }
                ws1.Cells[5, 1, Math.Max(5, r1 - 1), 7].AutoFilter = true;
                ws1.View.FreezePanes(6, 1);
                ws1.Cells[5, 1, Math.Max(5, r1 - 1), 7].AutoFitColumns(15, 42);

                var ws2 = pkg.Workbook.Worksheets.Add("Situación por País");
                EscribirCabeceraExcel(ws2, context, "SITUACIÓN CONSOLIDADA POR PAÍS", "Seguimiento internacional y local");
                int r2 = 5;
                EscribirTablaCabecera(ws2, r2++, new[] { "País", "Asunto", "Profesional", "Qué está haciendo", "Último avance", "Días sin novedad", "Siguiente paso", "Estado" });
                foreach (var it in (List<Dictionary<string, object>>)res["segPaises"])
                {
                    ws2.Cells[r2, 1].Value = it["pais"];
                    ws2.Cells[r2, 2].Value = it["asunto"];
                    ws2.Cells[r2, 3].Value = it["profesional"];
                    ws2.Cells[r2, 4].Value = it["queHace"];
                    ws2.Cells[r2, 5].Value = it["ultimoAvance"];
                    ws2.Cells[r2, 6].Value = it["diasSinNovedad"];
                    ws2.Cells[r2, 7].Value = it["siguientePaso"];
                    ws2.Cells[r2, 8].Value = it["estado"];
                    EstilizarFilaExcel(ws2, r2, 8);
                    r2++;
                }
                ws2.Cells[5, 1, Math.Max(5, r2 - 1), 8].AutoFilter = true;
                ws2.View.FreezePanes(6, 1);
                ws2.Cells[5, 1, Math.Max(5, r2 - 1), 8].AutoFitColumns(14, 42);

                var wsH = pkg.Workbook.Worksheets.Add("Honorarios");
                EscribirCabeceraExcel(wsH, context, "HONORARIOS Y PRESUPUESTOS EXTERNOS", "Control de cotizado, aprobado, pagado y pendiente");
                int rH = 5;
                EscribirTablaCabecera(wsH, rH++, new[] { "País", "Sociedad / Asunto", "Profesional", "Moneda", "Cotizado", "Aprobado", "Pagado", "Pendiente" });
                foreach (var it in (List<Dictionary<string, object>>)res["honorarios"])
                {
                    wsH.Cells[rH, 1].Value = it["pais"];
                    wsH.Cells[rH, 2].Value = string.IsNullOrEmpty(Convert.ToString(it["sociedad"])) ? it["asunto"] : it["sociedad"];
                    wsH.Cells[rH, 3].Value = it["profesional"];
                    wsH.Cells[rH, 4].Value = it["moneda"];
                    wsH.Cells[rH, 5].Value = it["cotizado"];
                    wsH.Cells[rH, 6].Value = it["aprobado"];
                    wsH.Cells[rH, 7].Value = it["pagado"];
                    wsH.Cells[rH, 8].Value = it["pendiente"];
                    wsH.Cells[rH, 5, rH, 8].Style.Numberformat.Format = "#,##0.00";
                    EstilizarFilaExcel(wsH, rH, 8);
                    rH++;
                }
                wsH.Cells[5, 1, Math.Max(5, rH - 1), 8].AutoFilter = true;
                wsH.View.FreezePanes(6, 1);
                wsH.Cells[5, 1, Math.Max(5, rH - 1), 8].AutoFitColumns(14, 40);

                var ws3 = pkg.Workbook.Worksheets.Add("Vencimientos Críticos");
                EscribirCabeceraExcel(ws3, context, "VENCIMIENTOS CRÍTICOS (≤ 90 DÍAS)", "Contratos, poderes, obligaciones y calendario");
                int r3 = 5;
                EscribirTablaCabecera(ws3, r3++, new[] { "Tipo", "Código", "Descripción", "País", "Responsable", "Fecha Venc.", "Días Restantes", "Estado" });
                foreach (var it in (List<Dictionary<string, object>>)res["vencimientos"])
                {
                    ws3.Cells[r3, 1].Value = it["tipo"];
                    ws3.Cells[r3, 2].Value = it["codigo"];
                    ws3.Cells[r3, 3].Value = it["descripcion"];
                    ws3.Cells[r3, 4].Value = it["pais"];
                    ws3.Cells[r3, 5].Value = it["responsable"];
                    ws3.Cells[r3, 6].Value = it["fecha"];
                    ws3.Cells[r3, 7].Value = it["diasRestantes"];
                    ws3.Cells[r3, 8].Value = it["estado"];
                    EstilizarFilaExcel(ws3, r3, 8);
                    r3++;
                }
                ws3.Cells[5, 1, Math.Max(5, r3 - 1), 8].AutoFilter = true;
                ws3.View.FreezePanes(6, 1);
                ws3.Cells[5, 1, Math.Max(5, r3 - 1), 8].AutoFitColumns(14, 42);
            }

            RegistrarReporteGenerado(con, context, usuario, tipo, ambito, periodo, expId);
            byte[] bytes = pkg.GetAsByteArray();
            context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            context.Response.AddHeader("Content-Disposition", "attachment; filename=Reporte_Legal_" + HoraEcuador().ToString("yyyyMMdd_HHmm") + ".xlsx");
            context.Response.BinaryWrite(bytes);
        }
    }

    private static void EscribirCabeceraExcel(ExcelWorksheet ws, HttpContext context, string titulo, string subtitulo)
    {
        ws.Row(1).Height = 26;
        ws.Row(2).Height = 18;
        string logoPath = context.Server.MapPath("~/Legal/img/numeros-one-logo.jpg");
        if (string.IsNullOrEmpty(logoPath) || !File.Exists(logoPath))
            logoPath = context.Server.MapPath("~/imagenes/numeros-logo.png");
        if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
        {
            try
            {
                using (var img = Image.FromFile(logoPath))
                {
                    var pic = ws.Drawings.AddPicture("Logo" + ws.Name.Replace(" ", ""), img);
                    pic.SetPosition(0, 3, 0, 4);
                    pic.SetSize(110, 42);
                }
            }
            catch { }
        }
        ws.Cells["B1:H1"].Merge = true;
        ws.Cells["B1"].Value = titulo;
        ws.Cells["B1"].Style.Font.Bold = true;
        ws.Cells["B1"].Style.Font.Size = 13;
        ws.Cells["B1"].Style.Font.Color.SetColor(Color.FromArgb(15, 23, 42));
        ws.Cells["B2:H2"].Merge = true;
        ws.Cells["B2"].Value = subtitulo;
        ws.Cells["B2"].Style.Font.Size = 10;
        ws.Cells["B2"].Style.Font.Color.SetColor(Color.FromArgb(100, 116, 139));
    }

    private static void EscribirTablaCabecera(ExcelWorksheet ws, int row, string[] cols)
    {
        ws.Row(row).Height = 22;
        for (int i = 0; i < cols.Length; i++)
        {
            var c = ws.Cells[row, i + 1];
            c.Value = cols[i];
            c.Style.Font.Bold = true;
            c.Style.Font.Color.SetColor(Color.White);
            c.Style.Fill.PatternType = ExcelFillStyle.Solid;
            c.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(8, 66, 152));
            c.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
        }
    }

    private static void EstilizarFilaExcel(ExcelWorksheet ws, int row, int totalCols)
    {
        ws.Row(row).Height = 20;
        Color bg = (row % 2 == 0) ? Color.White : Color.FromArgb(248, 250, 252);
        for (int i = 1; i <= totalCols; i++)
        {
            var c = ws.Cells[row, i];
            c.Style.Font.Size = 10;
            c.Style.Font.Color.SetColor(Color.FromArgb(30, 41, 59));
            c.Style.Fill.PatternType = ExcelFillStyle.Solid;
            c.Style.Fill.BackgroundColor.SetColor(bg);
            c.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            c.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;
            c.Style.Border.Bottom.Color.SetColor(Color.FromArgb(226, 232, 240));
            c.Style.Border.Right.Style = ExcelBorderStyle.Thin;
            c.Style.Border.Right.Color.SetColor(Color.FromArgb(226, 232, 240));
        }
    }

    private static void RegistrarReporteGenerado(SqlConnection con, HttpContext ctx, string usuario, string tipo, string ambito, string periodo, int expId)
    {
        try
        {
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.LegalReportesGenerados (TipoReporte, FiltroAmbito, FiltroPeriodo, ExpedienteId, UsuarioGenera)
                VALUES (@T, @A, @P, @E, @U);
                IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL
                    INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento)
                    VALUES (@U, 'LEGAL', 'EXPORTAR_REPORTE', 'LegalReportes', @E, @Det, @Ip, DATEADD(HOUR, -5, GETUTCDATE()));", con))
            {
                cmd.Parameters.AddWithValue("@T", tipo);
                cmd.Parameters.AddWithValue("@A", ambito);
                cmd.Parameters.AddWithValue("@P", periodo);
                cmd.Parameters.AddWithValue("@E", expId > 0 ? (object)expId : DBNull.Value);
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@Det", "Descarga de reporte " + tipo);
                cmd.Parameters.AddWithValue("@Ip", ctx.Request.UserHostAddress ?? "");
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }
}
