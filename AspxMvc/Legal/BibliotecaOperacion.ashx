<%@ WebHandler Language="C#" Class="BibliotecaOperacion" %>

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class BibliotecaOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";
    private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

    private static class LegalConexion
    {
        public static SqlConnection ObtenerConexion()
        {
            return new SqlConnection(CadenaConexionLegal);
        }

        public static DataTable EjecutarConsulta(string sql, SqlParameter[] parametros = null)
        {
            DataTable dt = new DataTable();
            using (SqlConnection con = ObtenerConexion())
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                if (parametros != null && parametros.Length > 0)
                    cmd.Parameters.AddRange(parametros);
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
            }
            return dt;
        }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        string accion = (context.Request["accion"] ?? string.Empty).Trim().ToLowerInvariant();
        try
        {
            if (accion == "descargar")
            {
                DescargarArchivo(context);
                return;
            }

            if (context.Request.HttpMethod == "GET" && accion == "avisos_resumen")
            {
                DataTable dtAv = LegalConexion.EjecutarConsulta(@"
                    SELECT
                        (SELECT COUNT(*) FROM dbo.LegalBibliotecaDocumentos WHERE TieneAvisoReforma = 1) AS Total,
                        (SELECT COUNT(DISTINCT d.DocumentoId) FROM dbo.LegalBibliotecaDocumentos d INNER JOIN dbo.LegalBibliotecaAsuntos a ON a.DocumentoId = d.DocumentoId WHERE d.TieneAvisoReforma = 1) AS EnUso");
                int total = dtAv.Rows.Count > 0 && dtAv.Rows[0]["Total"] != DBNull.Value ? Convert.ToInt32(dtAv.Rows[0]["Total"]) : 0;
                int enUso = dtAv.Rows.Count > 0 && dtAv.Rows[0]["EnUso"] != DBNull.Value ? Convert.ToInt32(dtAv.Rows[0]["EnUso"]) : 0;
                EscribirJson(context, new { ok = true, total = total, enUso = enUso });
                return;
            }

            if (context.Request.HttpMethod == "GET" && accion == "por_asunto")
            {
                int expId = 0;
                int.TryParse(context.Request["expedienteId"], out expId);
                EscribirJson(context, new { ok = true, documentos = ListarDocumentosPorAsunto(expId) });
                return;
            }

            if (context.Request.HttpMethod == "GET" && (string.IsNullOrEmpty(accion) || accion == "listar"))
            {
                EscribirJson(context, new
                {
                    ok = true,
                    usuarioActual = UsuarioActual(context),
                    documentos = ListarDocumentos(),
                    consultas = ListarConsultas(),
                    basesComerciales = ListarBases(),
                    asuntos = ObtenerAsuntos(),
                    paises = ObtenerPaises(),
                    corresponsales = ObtenerCorresponsales(),
                    responsables = ObtenerResponsables()
                });
                return;
            }

            if (context.Request.HttpMethod == "POST")
            {
                Dictionary<string, object> payload = LeerPayload(context, ref accion);
                string usuario = UsuarioActual(context);

                if (accion == "guardar_documento")
                {
                    int docId = GuardarDocumento(context, payload, usuario);
                    EscribirJson(context, new { ok = true, id = docId.ToString() });
                    return;
                }
                if (accion == "reportar_reforma")
                {
                    ReportarReforma(payload, usuario);
                    EscribirJson(context, new { ok = true });
                    return;
                }
                if (accion == "verificar_reforma")
                {
                    VerificarReforma(payload, usuario);
                    EscribirJson(context, new { ok = true });
                    return;
                }
                if (accion == "eliminar_documento")
                {
                    EliminarDocumento(IntVal(payload, "id"));
                    EscribirJson(context, new { ok = true });
                    return;
                }
                if (accion == "guardar_base")
                {
                    int baseId = GuardarBaseComercial(payload);
                    EscribirJson(context, new { ok = true, id = baseId.ToString() });
                    return;
                }
                if (accion == "eliminar_base")
                {
                    EliminarBaseComercial(IntVal(payload, "id"));
                    EscribirJson(context, new { ok = true });
                    return;
                }
                if (accion == "guardar_consulta")
                {
                    int consultaId = GuardarConsulta(payload, usuario);
                    EscribirJson(context, new { ok = true, id = consultaId.ToString() });
                    return;
                }
                if (accion == "marcar_consulta_revisada")
                {
                    MarcarConsultaRevisada(IntVal(payload, "id"));
                    EscribirJson(context, new { ok = true });
                    return;
                }
                if (accion == "eliminar_consulta")
                {
                    EliminarConsulta(IntVal(payload, "id"));
                    EscribirJson(context, new { ok = true });
                    return;
                }
            }

            EscribirJson(context, new { ok = false, mensaje = "Acción no reconocida." });
        }
        catch (Exception ex)
        {
            EscribirJson(context, new { ok = false, mensaje = ex.Message });
        }
    }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["userName"])))
                return Convert.ToString(c.Session["userName"]).Trim();
            if (c.Session["usuario"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["usuario"])))
                return Convert.ToString(c.Session["usuario"]).Trim();
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated)
            return c.User.Identity.Name;
        return "Equipo Legal";
    }

    private static Dictionary<string, object> LeerPayload(HttpContext context, ref string accion)
    {
        if (context.Request.ContentType != null && context.Request.ContentType.IndexOf("multipart/form-data", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (string.IsNullOrEmpty(accion))
                accion = (context.Request.Form["accion"] ?? string.Empty).Trim().ToLowerInvariant();
            string jsonRaw = context.Request.Form["payload"] ?? "{}";
            return Json.Deserialize<Dictionary<string, object>>(jsonRaw) ?? new Dictionary<string, object>();
        }

        using (var reader = new StreamReader(context.Request.InputStream))
        {
            string body = reader.ReadToEnd();
            if (string.IsNullOrWhiteSpace(body)) return new Dictionary<string, object>();
            var dict = Json.Deserialize<Dictionary<string, object>>(body) ?? new Dictionary<string, object>();
            if (string.IsNullOrEmpty(accion))
                accion = Str(dict, "accion").ToLowerInvariant();
            return dict;
        }
    }

    private static string RutaArchivos(HttpContext context)
    {
        string dir = context.Server.MapPath("~/App_Data/LegalBiblioteca/Archivos");
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    private static List<DocumentoJuridico> ListarDocumentos()
    {
        var docs = new List<DocumentoJuridico>();
        var mapa = new Dictionary<int, DocumentoJuridico>();

        DataTable dt = LegalConexion.EjecutarConsulta(@"
            SELECT DocumentoId, Pais, Categoria, Titulo, Resumen, Estado, FuenteTipo, FuenteDetalle, ProfesionalLocal,
                   RegistroOficialNumero, RegistroOficialFecha, EntidadEmisora, FechaPublicacion,
                   FechaVerificacion, VerificadoPor, VigenciaDesde, VigenciaHasta, PaisesInvolucrados,
                   VigenciaTratado, VersionInterna, FechaVersionInterna, UrlExterna, ArchivoNombre,
                   ArchivoGuardado, TieneAvisoReforma, DetalleAvisoReforma, FechaAvisoReforma,
                   ReportadoPor, FechaCreacion
            FROM dbo.LegalBibliotecaDocumentos
            ORDER BY DocumentoId DESC");

        foreach (DataRow r in dt.Rows)
        {
            int docId = Convert.ToInt32(r["DocumentoId"]);
            var d = new DocumentoJuridico
            {
                Id = docId.ToString(),
                Pais = ColStr(r, "Pais"),
                Categoria = ColStr(r, "Categoria"),
                Titulo = ColStr(r, "Titulo"),
                Resumen = ColStr(r, "Resumen"),
                Estado = ColStr(r, "Estado"),
                FuenteTipo = ColStr(r, "FuenteTipo"),
                FuenteDetalle = ColStr(r, "FuenteDetalle"),
                ProfesionalLocal = ColStr(r, "ProfesionalLocal"),
                RegistroOficialNumero = ColStr(r, "RegistroOficialNumero"),
                RegistroOficialFecha = ColDate(r, "RegistroOficialFecha"),
                EntidadEmisora = ColStr(r, "EntidadEmisora"),
                FechaPublicacion = ColDate(r, "FechaPublicacion"),
                FechaVerificacion = ColDate(r, "FechaVerificacion"),
                VerificadoPor = ColStr(r, "VerificadoPor"),
                VigenciaDesde = ColDate(r, "VigenciaDesde"),
                VigenciaHasta = ColDate(r, "VigenciaHasta"),
                PaisesInvolucrados = ColStr(r, "PaisesInvolucrados"),
                VigenciaTratado = ColStr(r, "VigenciaTratado"),
                VersionInterna = ColStr(r, "VersionInterna"),
                FechaVersionInterna = ColDate(r, "FechaVersionInterna"),
                UrlExterna = ColStr(r, "UrlExterna"),
                ArchivoNombre = ColStr(r, "ArchivoNombre"),
                ArchivoGuardado = ColStr(r, "ArchivoGuardado"),
                TieneAvisoReforma = r["TieneAvisoReforma"] != DBNull.Value && Convert.ToBoolean(r["TieneAvisoReforma"]),
                DetalleAvisoReforma = ColStr(r, "DetalleAvisoReforma"),
                FechaAvisoReforma = ColDateTime(r, "FechaAvisoReforma"),
                ReportadoPor = ColStr(r, "ReportadoPor"),
                FechaCreacion = ColDateTime(r, "FechaCreacion")
            };
            docs.Add(d);
            mapa[docId] = d;
        }

        if (docs.Count > 0)
        {
            DataTable dtAs = LegalConexion.EjecutarConsulta("SELECT DocumentoId, ExpedienteId, CodigoExpediente, TituloExpediente FROM dbo.LegalBibliotecaAsuntos");
            foreach (DataRow r in dtAs.Rows)
            {
                int docId = Convert.ToInt32(r["DocumentoId"]);
                DocumentoJuridico d;
                if (mapa.TryGetValue(docId, out d))
                {
                    d.AsuntosVinculados.Add(new AsuntoVinculado
                    {
                        Id = Convert.ToInt32(r["ExpedienteId"]),
                        Codigo = ColStr(r, "CodigoExpediente"),
                        Titulo = ColStr(r, "TituloExpediente")
                    });
                }
            }

            DataTable dtVer = LegalConexion.EjecutarConsulta("SELECT DocumentoId, Fecha, Usuario, EstadoAnterior, EstadoNuevo, Nota FROM dbo.LegalBibliotecaVerificaciones ORDER BY VerificacionId DESC");
            foreach (DataRow r in dtVer.Rows)
            {
                int docId = Convert.ToInt32(r["DocumentoId"]);
                DocumentoJuridico d;
                if (mapa.TryGetValue(docId, out d))
                {
                    d.HistorialVerificaciones.Add(new VerificacionItem
                    {
                        Fecha = ColDateTime(r, "Fecha"),
                        Usuario = ColStr(r, "Usuario"),
                        EstadoAnterior = ColStr(r, "EstadoAnterior"),
                        EstadoNuevo = ColStr(r, "EstadoNuevo"),
                        Nota = ColStr(r, "Nota")
                    });
                }
            }
        }

        return docs;
    }

    private static List<ConsultaCriterio> ListarConsultas()
    {
        var list = new List<ConsultaCriterio>();
        var mapa = new Dictionary<int, ConsultaCriterio>();
        DataTable dt = LegalConexion.EjecutarConsulta(@"
            SELECT ConsultaId, ConsultaFormulada, Pais, Jurisdiccion, Materia, ProblemaJuridico,
                   NormativaAdicional, Analisis, Conclusion, FechaElaboracion, FechaUltimaRevision,
                   AbogadaResponsable, FechaCreacion
            FROM dbo.LegalConsultasCriterios
            ORDER BY ConsultaId DESC");

        foreach (DataRow r in dt.Rows)
        {
            int id = Convert.ToInt32(r["ConsultaId"]);
            var c = new ConsultaCriterio
            {
                Id = id.ToString(),
                ConsultaFormulada = ColStr(r, "ConsultaFormulada"),
                Pais = ColStr(r, "Pais"),
                Jurisdiccion = ColStr(r, "Jurisdiccion"),
                Materia = ColStr(r, "Materia"),
                ProblemaJuridico = ColStr(r, "ProblemaJuridico"),
                NormativaAdicional = ColStr(r, "NormativaAdicional"),
                Analisis = ColStr(r, "Analisis"),
                Conclusion = ColStr(r, "Conclusion"),
                FechaElaboracion = ColDate(r, "FechaElaboracion"),
                FechaUltimaRevision = ColDate(r, "FechaUltimaRevision"),
                AbogadaResponsable = ColStr(r, "AbogadaResponsable"),
                FechaCreacion = ColDateTime(r, "FechaCreacion")
            };
            list.Add(c);
            mapa[id] = c;
        }

        if (list.Count > 0)
        {
            DataTable dtDocs = LegalConexion.EjecutarConsulta(@"
                SELECT cb.ConsultaId, d.DocumentoId, d.Titulo, d.Pais, d.Estado
                FROM dbo.LegalConsultasBiblioteca cb
                INNER JOIN dbo.LegalBibliotecaDocumentos d ON d.DocumentoId = cb.DocumentoId");
            foreach (DataRow r in dtDocs.Rows)
            {
                int cid = Convert.ToInt32(r["ConsultaId"]);
                ConsultaCriterio c;
                if (mapa.TryGetValue(cid, out c))
                {
                    c.DocumentosVinculados.Add(new DocRefConsulta
                    {
                        Id = Convert.ToInt32(r["DocumentoId"]),
                        Titulo = ColStr(r, "Titulo"),
                        Pais = ColStr(r, "Pais"),
                        Estado = ColStr(r, "Estado")
                    });
                }
            }
        }
        return list;
    }

    private static int GuardarConsulta(Dictionary<string, object> p, string usuario)
    {
        int id = IntVal(p, "id");
        string consulta = Str(p, "consultaFormulada");
        string pais = Str(p, "pais");
        string jurisdiccion = Str(p, "jurisdiccion");
        string materia = Str(p, "materia");
        string problema = Str(p, "problemaJuridico");
        string normativaAd = Str(p, "normativaAdicional");
        string analisis = Str(p, "analisis");
        string conclusion = Str(p, "conclusion");
        string abogada = Str(p, "abogadaResponsable", usuario);
        DateTime hoy = DateTime.Today;
        DateTime? fechaElab = DateVal(p, "fechaElaboracion");
        DateTime? fechaRev = DateVal(p, "fechaUltimaRevision");

        if (string.IsNullOrWhiteSpace(consulta) || consulta.Length < 10 || !TieneLetras(consulta))
            throw new Exception("La consulta formulada debe tener al menos 10 caracteres y contener letras.");
        if (!EsNombrePersonaValido(pais))
            throw new Exception("Ingresa un país válido (solo letras, sin números).");
        if (!string.IsNullOrWhiteSpace(jurisdiccion) && (jurisdiccion.Length < 3 || !TieneLetras(jurisdiccion)))
            throw new Exception("La jurisdicción debe ser un nombre válido (mínimo 3 caracteres y con letras).");
        if (string.IsNullOrWhiteSpace(materia) || materia.Length < 3 || !TieneLetras(materia))
            throw new Exception("La materia es obligatoria y debe contener letras (mínimo 3 caracteres).");
        if (string.IsNullOrWhiteSpace(problema) || problema.Length < 10 || !TieneLetras(problema))
            throw new Exception("El problema jurídico debe tener al menos 10 caracteres y contener letras.");
        if (string.IsNullOrWhiteSpace(analisis) || analisis.Length < 15 || !TieneLetras(analisis))
            throw new Exception("El análisis realizado debe tener al menos 15 caracteres y contener letras.");
        if (string.IsNullOrWhiteSpace(conclusion) || conclusion.Length < 10 || !TieneLetras(conclusion))
            throw new Exception("La conclusión debe tener al menos 10 caracteres y contener letras.");
        if (!fechaElab.HasValue)
            throw new Exception("La fecha de elaboración es obligatoria.");
        if (fechaElab.Value < new DateTime(1950, 1, 1))
            throw new Exception("La fecha de elaboración no es válida.");
        if (fechaElab.Value > hoy)
            throw new Exception("La fecha de elaboración no puede ser futura.");
        if (fechaRev.HasValue && fechaRev.Value > hoy)
            throw new Exception("La fecha de última revisión no puede ser futura.");
        if (fechaRev.HasValue && fechaRev.Value < fechaElab.Value)
            throw new Exception("La fecha de última revisión no puede ser anterior a la fecha de elaboración.");
        if (!EsNombrePersonaValido(abogada))
            throw new Exception("La abogada responsable debe ser un nombre válido (solo letras, sin números).");

        var docIds = new List<int>();
        if (p.ContainsKey("documentoIds") && p["documentoIds"] is System.Collections.IEnumerable)
        {
            foreach (var item in (System.Collections.IEnumerable)p["documentoIds"])
            {
                int did;
                if (item != null && int.TryParse(Convert.ToString(item), out did) && did > 0 && !docIds.Contains(did))
                    docIds.Add(did);
            }
        }
        if (docIds.Count == 0 && (string.IsNullOrWhiteSpace(normativaAd) || !TieneLetras(normativaAd)))
            throw new Exception("Debes vincular al menos una norma de la Biblioteca o indicar normativa/jurisprudencia adicional.");

        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalConsultasCriterios WHERE LOWER(LTRIM(RTRIM(ConsultaFormulada))) = LOWER(@Con) AND LOWER(LTRIM(RTRIM(Pais))) = LOWER(@Pais) AND ConsultaId <> @Id", con))
            {
                cmdDup.Parameters.AddWithValue("@Con", consulta);
                cmdDup.Parameters.AddWithValue("@Pais", pais);
                cmdDup.Parameters.AddWithValue("@Id", id);
                if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                    throw new Exception("Ya existe una consulta registrada con el mismo enunciado para ese país.");
            }
            using (SqlTransaction tx = con.BeginTransaction())
            {
                if (id <= 0)
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.LegalConsultasCriterios
                        (ConsultaFormulada, Pais, Jurisdiccion, Materia, ProblemaJuridico, NormativaAdicional, Analisis, Conclusion, FechaElaboracion, FechaUltimaRevision, AbogadaResponsable)
                        VALUES
                        (@Con, @Pais, @Jur, @Mat, @Prob, @NormAd, @Ana, @Conc, @FElab, @FRev, @Abg);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@Con", consulta);
                        cmd.Parameters.AddWithValue("@Pais", pais);
                        cmd.Parameters.AddWithValue("@Jur", DbStr(jurisdiccion));
                        cmd.Parameters.AddWithValue("@Mat", materia);
                        cmd.Parameters.AddWithValue("@Prob", problema);
                        cmd.Parameters.AddWithValue("@NormAd", DbStr(normativaAd));
                        cmd.Parameters.AddWithValue("@Ana", analisis);
                        cmd.Parameters.AddWithValue("@Conc", conclusion);
                        cmd.Parameters.AddWithValue("@FElab", fechaElab.Value);
                        cmd.Parameters.AddWithValue("@FRev", DbDate(fechaRev));
                        cmd.Parameters.AddWithValue("@Abg", abogada);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE dbo.LegalConsultasCriterios SET
                            ConsultaFormulada = @Con, Pais = @Pais, Jurisdiccion = @Jur, Materia = @Mat,
                            ProblemaJuridico = @Prob, NormativaAdicional = @NormAd, Analisis = @Ana,
                            Conclusion = @Conc, FechaElaboracion = @FElab, FechaUltimaRevision = @FRev,
                            AbogadaResponsable = @Abg
                        WHERE ConsultaId = @Id", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.Parameters.AddWithValue("@Con", consulta);
                        cmd.Parameters.AddWithValue("@Pais", pais);
                        cmd.Parameters.AddWithValue("@Jur", DbStr(jurisdiccion));
                        cmd.Parameters.AddWithValue("@Mat", materia);
                        cmd.Parameters.AddWithValue("@Prob", problema);
                        cmd.Parameters.AddWithValue("@NormAd", DbStr(normativaAd));
                        cmd.Parameters.AddWithValue("@Ana", analisis);
                        cmd.Parameters.AddWithValue("@Conc", conclusion);
                        cmd.Parameters.AddWithValue("@FElab", fechaElab.Value);
                        cmd.Parameters.AddWithValue("@FRev", DbDate(fechaRev));
                        cmd.Parameters.AddWithValue("@Abg", abogada);
                        cmd.ExecuteNonQuery();
                    }
                }

                using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.LegalConsultasBiblioteca WHERE ConsultaId = @Id", con, tx))
                {
                    cmdDel.Parameters.AddWithValue("@Id", id);
                    cmdDel.ExecuteNonQuery();
                }

                foreach (int did in docIds)
                {
                    using (SqlCommand cmdIns = new SqlCommand("INSERT INTO dbo.LegalConsultasBiblioteca (ConsultaId, DocumentoId) VALUES (@Cid, @Did)", con, tx))
                    {
                        cmdIns.Parameters.AddWithValue("@Cid", id);
                        cmdIns.Parameters.AddWithValue("@Did", did);
                        cmdIns.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }
        }
        return id;
    }

    private static void MarcarConsultaRevisada(int id)
    {
        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalConsultasCriterios SET FechaUltimaRevision = CAST(GETDATE() AS DATE) WHERE ConsultaId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void EliminarConsulta(int id)
    {
        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalConsultasCriterios WHERE ConsultaId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static List<BaseComercial> ListarBases()
    {
        var list = new List<BaseComercial>();
        DataTable dt = LegalConexion.EjecutarConsulta("SELECT BaseId, Nombre, Proveedor, PaisCobertura, Url, NotaLicencia FROM dbo.LegalBibliotecaBases ORDER BY BaseId ASC");
        foreach (DataRow r in dt.Rows)
        {
            list.Add(new BaseComercial
            {
                Id = Convert.ToInt32(r["BaseId"]).ToString(),
                Nombre = ColStr(r, "Nombre"),
                Proveedor = ColStr(r, "Proveedor"),
                PaisCobertura = ColStr(r, "PaisCobertura"),
                Url = ColStr(r, "Url"),
                NotaLicencia = ColStr(r, "NotaLicencia")
            });
        }
        return list;
    }

    private static bool TieneLetras(string s)
    {
        return !string.IsNullOrWhiteSpace(s) && System.Text.RegularExpressions.Regex.IsMatch(s, @"[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ]");
    }

    private static bool EsNombrePersonaValido(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        return System.Text.RegularExpressions.Regex.IsMatch(s.Trim(), @"^[a-zA-ZáéíóúÁÉÍÓÚñÑüÜ.\s'-]{3,}$");
    }

    private static int GuardarDocumento(HttpContext context, Dictionary<string, object> p, string usuario)
    {
        int docId = IntVal(p, "id");
        bool esNuevo = docId <= 0;
        string pais = Str(p, "pais", "Ecuador");
        string categoria = Str(p, "categoria", "NORMATIVA_VIGENTE");
        string titulo = Str(p, "titulo");
        string entidad = Str(p, "entidadEmisora");
        string fuenteTipo = Str(p, "fuenteTipo");
        string fuenteDetalle = Str(p, "fuenteDetalle");
        string profLocal = Str(p, "profesionalLocal");
        string roNum = Str(p, "registroOficialNumero");
        string urlExt = Str(p, "urlExterna");

        if (!EsNombrePersonaValido(pais))
            throw new Exception("El país debe ser un nombre válido (solo letras).");
        if (string.IsNullOrWhiteSpace(titulo) || titulo.Length < 4 || !TieneLetras(titulo))
            throw new Exception("El título debe tener al menos 4 caracteres y contener letras.");
        if (!string.IsNullOrWhiteSpace(entidad) && !TieneLetras(entidad))
            throw new Exception("La entidad emisora debe ser un nombre válido (no solo números).");

        bool esEcuador = string.Equals(pais, "Ecuador", StringComparison.OrdinalIgnoreCase);
        if (!esEcuador && !string.IsNullOrWhiteSpace(profLocal) && !EsNombrePersonaValido(profLocal))
            throw new Exception("El profesional local debe ser un nombre válido (solo letras, sin números).");

        DateTime hoy = DateTime.Today;
        DateTime? fechaPub = DateVal(p, "fechaPublicacion");
        DateTime? roFecha = DateVal(p, "registroOficialFecha");
        DateTime? fechaVerif = DateVal(p, "fechaVerificacion") ?? hoy;
        DateTime? vigDesde = DateVal(p, "vigenciaDesde");
        DateTime? vigHasta = DateVal(p, "vigenciaHasta");
        DateTime? fechaVerInt = DateVal(p, "fechaVersionInterna");

        if (fechaPub.HasValue && fechaPub.Value > hoy)
            throw new Exception("La fecha de publicación no puede ser futura.");
        if (roFecha.HasValue && roFecha.Value > hoy)
            throw new Exception("La fecha de Registro Oficial no puede ser futura.");
        if (fechaVerif.HasValue && fechaVerif.Value > hoy)
            throw new Exception("La fecha de verificación no puede ser futura.");
        if (fechaPub.HasValue && fechaVerif.HasValue && fechaVerif.Value < fechaPub.Value)
            throw new Exception("La fecha de verificación no puede ser anterior a la fecha de publicación.");
        if (fechaVerInt.HasValue && fechaVerInt.Value > hoy)
            throw new Exception("La fecha de versión interna no puede ser futura.");

        if (categoria == "NORMATIVA_HISTORICA")
        {
            if (!vigDesde.HasValue || !vigHasta.HasValue)
                throw new Exception("En Normativa histórica debes indicar el rango Desde y Hasta.");
            if (vigDesde.Value > hoy)
                throw new Exception("La fecha 'Desde' de vigencia histórica no puede ser futura.");
            if (vigDesde.Value > vigHasta.Value)
                throw new Exception("La fecha 'Desde' no puede ser mayor que la fecha 'Hasta'.");
        }
        if (categoria == "TRATADOS_CONVENIOS" && string.IsNullOrWhiteSpace(Str(p, "paisesInvolucrados")))
            throw new Exception("En Tratados y convenios debes indicar los países involucrados.");
        if (categoria == "MATERIAL_INTERNO" && string.IsNullOrWhiteSpace(Str(p, "versionInterna")))
            throw new Exception("En Material interno debes indicar la versión de la matriz o modelo.");

        if (!string.IsNullOrWhiteSpace(urlExt))
        {
            Uri uri;
            if (!Uri.TryCreate(urlExt, UriKind.Absolute, out uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new Exception("El enlace oficial debe ser una URL válida (http:// o https://).");
        }

        string estado = Str(p, "estado", "Vigente");
        string verificadoPor = Str(p, "verificadoPor", usuario);
        if (!string.IsNullOrWhiteSpace(verificadoPor) && !EsNombrePersonaValido(verificadoPor))
            throw new Exception("El campo 'Verificado por' debe contener un nombre válido (sin números).");

        string archivoNombre = null;
        string archivoGuardado = null;
        if (context.Request.Files != null && context.Request.Files.Count > 0)
        {
            HttpPostedFile file = context.Request.Files[0];
            if (file != null && file.ContentLength > 0)
            {
                string ext = (Path.GetExtension(file.FileName) ?? "").ToLowerInvariant();
                if (ext != ".pdf" && ext != ".doc" && ext != ".docx" && ext != ".xls" && ext != ".xlsx")
                    throw new Exception("Formato de archivo no permitido. Solo se aceptan PDF, Word (.doc/.docx) o Excel (.xls/.xlsx).");
                archivoNombre = Path.GetFileName(file.FileName);
                archivoGuardado = Guid.NewGuid().ToString("N").Substring(0, 10) + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + ext;
                file.SaveAs(Path.Combine(RutaArchivos(context), archivoGuardado));
            }
        }

        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlTransaction tx = con.BeginTransaction())
            {
                if (esNuevo)
                {
                    string sqlIns = @"
                        INSERT INTO dbo.LegalBibliotecaDocumentos
                        (Pais, Categoria, Titulo, Resumen, Estado, FuenteTipo, FuenteDetalle, ProfesionalLocal, RegistroOficialNumero, RegistroOficialFecha,
                         EntidadEmisora, FechaPublicacion, FechaVerificacion, VerificadoPor, VigenciaDesde, VigenciaHasta, PaisesInvolucrados,
                         VigenciaTratado, VersionInterna, FechaVersionInterna, UrlExterna, ArchivoNombre, ArchivoGuardado)
                        VALUES
                        (@Pais, @Categoria, @Titulo, @Resumen, @Estado, @FuenteTipo, @FuenteDetalle, @ProfLocal, @RoNum, @RoFecha,
                         @Entidad, @FechaPub, @FechaVerif, @VerifPor, @VigDesde, @VigHasta, @PaisesInv,
                         @VigTratado, @VersionInt, @FechaVerInt, @UrlExt, @ArchNom, @ArchGuard);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    using (SqlCommand cmd = new SqlCommand(sqlIns, con, tx))
                    {
                        AgregarParametrosDoc(cmd, p, titulo, estado, fechaVerif, verificadoPor, archivoNombre, archivoGuardado);
                        docId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    InsertarVerificacion(con, tx, docId, usuario, "-", estado, "Registro inicial en biblioteca");
                }
                else
                {
                    string estadoActual = estado;
                    bool tieneAviso = false;
                    using (SqlCommand cmdCheck = new SqlCommand("SELECT Estado, TieneAvisoReforma FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId = @Id", con, tx))
                    {
                        cmdCheck.Parameters.AddWithValue("@Id", docId);
                        using (SqlDataReader rd = cmdCheck.ExecuteReader())
                        {
                            if (!rd.Read()) throw new Exception("Documento no encontrado.");
                            estadoActual = Convert.ToString(rd["Estado"]);
                            tieneAviso = rd["TieneAvisoReforma"] != DBNull.Value && Convert.ToBoolean(rd["TieneAvisoReforma"]);
                        }
                    }

                    // Si tiene aviso de reforma pendiente, no se cambia el estado desde edición general
                    string estadoGuardar = tieneAviso ? estadoActual : estado;
                    if (!tieneAviso && !string.Equals(estadoActual, estadoGuardar, StringComparison.OrdinalIgnoreCase))
                    {
                        InsertarVerificacion(con, tx, docId, usuario, estadoActual, estadoGuardar, "Actualización verificada manualmente");
                        fechaVerif = DateTime.Today;
                        verificadoPor = usuario;
                    }

                    string sqlUpd = @"
                        UPDATE dbo.LegalBibliotecaDocumentos SET
                            Pais = @Pais, Categoria = @Categoria, Titulo = @Titulo, Resumen = @Resumen, Estado = @Estado,
                            FuenteTipo = @FuenteTipo, FuenteDetalle = @FuenteDetalle, ProfesionalLocal = @ProfLocal, RegistroOficialNumero = @RoNum,
                            RegistroOficialFecha = @RoFecha, EntidadEmisora = @Entidad, FechaPublicacion = @FechaPub,
                            FechaVerificacion = @FechaVerif, VerificadoPor = @VerifPor, VigenciaDesde = @VigDesde,
                            VigenciaHasta = @VigHasta, PaisesInvolucrados = @PaisesInv, VigenciaTratado = @VigTratado,
                            VersionInterna = @VersionInt, FechaVersionInterna = @FechaVerInt, UrlExterna = @UrlExt" +
                            (archivoGuardado != null ? ", ArchivoNombre = @ArchNom, ArchivoGuardado = @ArchGuard" : "") +
                        " WHERE DocumentoId = @Id";

                    using (SqlCommand cmd = new SqlCommand(sqlUpd, con, tx))
                    {
                        cmd.Parameters.AddWithValue("@Id", docId);
                        AgregarParametrosDoc(cmd, p, titulo, estadoGuardar, fechaVerif, verificadoPor, archivoNombre, archivoGuardado);
                        cmd.ExecuteNonQuery();
                    }
                }

                // Sincronizar asuntos vinculados
                using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.LegalBibliotecaAsuntos WHERE DocumentoId = @Id", con, tx))
                {
                    cmdDel.Parameters.AddWithValue("@Id", docId);
                    cmdDel.ExecuteNonQuery();
                }

                foreach (var a in LeerAsuntosPayload(p))
                {
                    using (SqlCommand cmdAs = new SqlCommand("INSERT INTO dbo.LegalBibliotecaAsuntos (DocumentoId, ExpedienteId, CodigoExpediente, TituloExpediente) VALUES (@DocId, @ExpId, @Cod, @Tit)", con, tx))
                    {
                        cmdAs.Parameters.AddWithValue("@DocId", docId);
                        cmdAs.Parameters.AddWithValue("@ExpId", a.Id);
                        cmdAs.Parameters.AddWithValue("@Cod", (object)a.Codigo ?? DBNull.Value);
                        cmdAs.Parameters.AddWithValue("@Tit", (object)a.Titulo ?? DBNull.Value);
                        cmdAs.ExecuteNonQuery();
                    }
                }

                tx.Commit();
            }
        }
        return docId;
    }

    private static void AgregarParametrosDoc(SqlCommand cmd, Dictionary<string, object> p, string titulo, string estado, DateTime? fechaVerif, string verificadoPor, string archNom, string archGuard)
    {
        cmd.Parameters.AddWithValue("@Pais", Str(p, "pais", "Ecuador"));
        cmd.Parameters.AddWithValue("@Categoria", Str(p, "categoria", "NORMATIVA_VIGENTE"));
        cmd.Parameters.AddWithValue("@Titulo", titulo);
        cmd.Parameters.AddWithValue("@Resumen", DbStr(Str(p, "resumen")));
        cmd.Parameters.AddWithValue("@Estado", estado);
        cmd.Parameters.AddWithValue("@FuenteTipo", DbStr(Str(p, "fuenteTipo")));
        cmd.Parameters.AddWithValue("@FuenteDetalle", DbStr(Str(p, "fuenteDetalle")));
        cmd.Parameters.AddWithValue("@ProfLocal", DbStr(Str(p, "profesionalLocal")));
        cmd.Parameters.AddWithValue("@RoNum", DbStr(Str(p, "registroOficialNumero")));
        cmd.Parameters.AddWithValue("@RoFecha", DbDate(DateVal(p, "registroOficialFecha")));
        cmd.Parameters.AddWithValue("@Entidad", DbStr(Str(p, "entidadEmisora")));
        cmd.Parameters.AddWithValue("@FechaPub", DbDate(DateVal(p, "fechaPublicacion")));
        cmd.Parameters.AddWithValue("@FechaVerif", DbDate(fechaVerif));
        cmd.Parameters.AddWithValue("@VerifPor", DbStr(verificadoPor));
        cmd.Parameters.AddWithValue("@VigDesde", DbDate(DateVal(p, "vigenciaDesde")));
        cmd.Parameters.AddWithValue("@VigHasta", DbDate(DateVal(p, "vigenciaHasta")));
        cmd.Parameters.AddWithValue("@PaisesInv", DbStr(Str(p, "paisesInvolucrados")));
        cmd.Parameters.AddWithValue("@VigTratado", DbStr(Str(p, "vigenciaTratado")));
        cmd.Parameters.AddWithValue("@VersionInt", DbStr(Str(p, "versionInterna")));
        cmd.Parameters.AddWithValue("@FechaVerInt", DbDate(DateVal(p, "fechaVersionInterna")));
        cmd.Parameters.AddWithValue("@UrlExt", DbStr(Str(p, "urlExterna")));
        cmd.Parameters.AddWithValue("@ArchNom", DbStr(archNom));
        cmd.Parameters.AddWithValue("@ArchGuard", DbStr(archGuard));
    }

    private static void ReportarReforma(Dictionary<string, object> p, string usuario)
    {
        int docId = IntVal(p, "id");
        string detalle = Str(p, "detalleAviso", "Se reportó una posible reforma pendiente de verificación.");
        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            // Regla de negocio: Estado NO cambia hasta verificación humana
            using (SqlCommand cmd = new SqlCommand(@"
                UPDATE dbo.LegalBibliotecaDocumentos
                SET TieneAvisoReforma = 1, DetalleAvisoReforma = @Det, FechaAvisoReforma = GETDATE(), ReportadoPor = @Rep
                WHERE DocumentoId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", docId);
                cmd.Parameters.AddWithValue("@Det", detalle);
                cmd.Parameters.AddWithValue("@Rep", usuario);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void VerificarReforma(Dictionary<string, object> p, string usuario)
    {
        int docId = IntVal(p, "id");
        string nuevoEstado = Str(p, "nuevoEstado", "Reformada");
        string verificadoPor = Str(p, "verificadoPor", usuario);
        string nota = Str(p, "nota", "Reforma verificada por " + verificadoPor);

        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlTransaction tx = con.BeginTransaction())
            {
                string estadoAnterior = "";
                using (SqlCommand cmdGet = new SqlCommand("SELECT Estado FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId = @Id", con, tx))
                {
                    cmdGet.Parameters.AddWithValue("@Id", docId);
                    object val = cmdGet.ExecuteScalar();
                    if (val == null) throw new Exception("Documento no encontrado.");
                    estadoAnterior = Convert.ToString(val);
                }

                using (SqlCommand cmdUpd = new SqlCommand(@"
                    UPDATE dbo.LegalBibliotecaDocumentos
                    SET Estado = @Est, TieneAvisoReforma = 0, FechaVerificacion = CAST(GETDATE() AS DATE), VerificadoPor = @Usu
                    WHERE DocumentoId = @Id", con, tx))
                {
                    cmdUpd.Parameters.AddWithValue("@Id", docId);
                    cmdUpd.Parameters.AddWithValue("@Est", nuevoEstado);
                    cmdUpd.Parameters.AddWithValue("@Usu", verificadoPor);
                    cmdUpd.ExecuteNonQuery();
                }

                InsertarVerificacion(con, tx, docId, verificadoPor, estadoAnterior, nuevoEstado, nota);
                tx.Commit();
            }
        }
    }

    private static void InsertarVerificacion(SqlConnection con, SqlTransaction tx, int docId, string usuario, string estAnt, string estNuevo, string nota)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            INSERT INTO dbo.LegalBibliotecaVerificaciones (DocumentoId, Usuario, EstadoAnterior, EstadoNuevo, Nota)
            VALUES (@DocId, @Usu, @Ant, @Nuevo, @Nota)", con, tx))
        {
            cmd.Parameters.AddWithValue("@DocId", docId);
            cmd.Parameters.AddWithValue("@Usu", usuario);
            cmd.Parameters.AddWithValue("@Ant", (object)estAnt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Nuevo", estNuevo);
            cmd.Parameters.AddWithValue("@Nota", (object)nota ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }
    }

    private static void EliminarDocumento(int docId)
    {
        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", docId);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static int GuardarBaseComercial(Dictionary<string, object> p)
    {
        int baseId = IntVal(p, "id");
        string nombre = Str(p, "nombre");
        string paisCob = Str(p, "paisCobertura", "Ecuador / Internacional");
        string url = Str(p, "url");
        if (string.IsNullOrWhiteSpace(nombre) || nombre.Length < 2 || !TieneLetras(nombre))
            throw new Exception("El nombre de la plataforma es obligatorio y debe contener letras.");
        if (!string.IsNullOrWhiteSpace(paisCob) && !TieneLetras(paisCob))
            throw new Exception("La cobertura de países debe ser un texto válido.");
        if (!string.IsNullOrWhiteSpace(url))
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps))
                throw new Exception("La URL de acceso debe iniciar con http:// o https://.");
        }

        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            if (baseId <= 0)
            {
                using (SqlCommand cmd = new SqlCommand(@"
                    INSERT INTO dbo.LegalBibliotecaBases (Nombre, Proveedor, PaisCobertura, Url, NotaLicencia)
                    VALUES (@Nom, @Prov, @Pais, @Url, @Lic);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmd.Parameters.AddWithValue("@Nom", nombre);
                    cmd.Parameters.AddWithValue("@Prov", DbStr(Str(p, "proveedor")));
                    cmd.Parameters.AddWithValue("@Pais", DbStr(Str(p, "paisCobertura", "Ecuador / Internacional")));
                    cmd.Parameters.AddWithValue("@Url", DbStr(Str(p, "url")));
                    cmd.Parameters.AddWithValue("@Lic", DbStr(Str(p, "notaLicencia")));
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            else
            {
                using (SqlCommand cmd = new SqlCommand(@"
                    UPDATE dbo.LegalBibliotecaBases
                    SET Nombre = @Nom, Proveedor = @Prov, PaisCobertura = @Pais, Url = @Url, NotaLicencia = @Lic
                    WHERE BaseId = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Id", baseId);
                    cmd.Parameters.AddWithValue("@Nom", nombre);
                    cmd.Parameters.AddWithValue("@Prov", DbStr(Str(p, "proveedor")));
                    cmd.Parameters.AddWithValue("@Pais", DbStr(Str(p, "paisCobertura")));
                    cmd.Parameters.AddWithValue("@Url", DbStr(Str(p, "url")));
                    cmd.Parameters.AddWithValue("@Lic", DbStr(Str(p, "notaLicencia")));
                    cmd.ExecuteNonQuery();
                    return baseId;
                }
            }
        }
    }

    private static void EliminarBaseComercial(int baseId)
    {
        using (SqlConnection con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalBibliotecaBases WHERE BaseId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", baseId);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void DescargarArchivo(HttpContext context)
    {
        int docId = 0;
        int.TryParse(context.Request["id"], out docId);
        if (docId <= 0) { context.Response.StatusCode = 404; return; }

        DataTable dt = LegalConexion.EjecutarConsulta(
            "SELECT ArchivoNombre, ArchivoGuardado FROM dbo.LegalBibliotecaDocumentos WHERE DocumentoId = @Id",
            new[] { new SqlParameter("@Id", docId) });

        if (dt.Rows.Count == 0 || dt.Rows[0]["ArchivoGuardado"] == DBNull.Value)
        {
            context.Response.StatusCode = 404;
            context.Response.Write("Archivo no encontrado.");
            return;
        }

        string archGuardado = Convert.ToString(dt.Rows[0]["ArchivoGuardado"]);
        string archNombre = Convert.ToString(dt.Rows[0]["ArchivoNombre"]);
        string fullPath = Path.Combine(RutaArchivos(context), Path.GetFileName(archGuardado));
        if (!File.Exists(fullPath))
        {
            context.Response.StatusCode = 404;
            context.Response.Write("El archivo físico no existe.");
            return;
        }

        context.Response.Clear();
        context.Response.ContentType = "application/octet-stream";
        context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (string.IsNullOrEmpty(archNombre) ? "documento" : archNombre) + "\"");
        context.Response.TransmitFile(fullPath);
        context.Response.End();
    }

    private static List<AsuntoRef> ObtenerAsuntos()
    {
        var lista = new List<AsuntoRef>();
        try
        {
            DataTable dt = LegalConexion.EjecutarConsulta(
                "SELECT TOP 150 ExpedienteId AS Id, ISNULL(CodigoIdentificador,'') AS Codigo, ISNULL(Titulo,'') AS Titulo, ISNULL(Materia,'') AS Materia, ISNULL(Estado,'') AS Estado FROM dbo.LegalExpedientes ORDER BY ExpedienteId DESC");
            foreach (DataRow row in dt.Rows)
            {
                lista.Add(new AsuntoRef
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Codigo = Convert.ToString(row["Codigo"]),
                    Titulo = Convert.ToString(row["Titulo"]),
                    Materia = Convert.ToString(row["Materia"]),
                    Estado = Convert.ToString(row["Estado"])
                });
            }
        }
        catch { }
        return lista;
    }

    private static List<object> ListarDocumentosPorAsunto(int expId)
    {
        var list = new List<object>();
        if (expId <= 0) return list;
        DataTable dt = LegalConexion.EjecutarConsulta(@"
            SELECT d.DocumentoId, d.Pais, d.Categoria, d.Titulo, d.Estado, d.FuenteTipo, d.FuenteDetalle,
                   d.RegistroOficialNumero, d.VerificadoPor, d.FechaVerificacion, d.UrlExterna, d.ArchivoNombre, d.TieneAvisoReforma
            FROM dbo.LegalBibliotecaAsuntos a
            INNER JOIN dbo.LegalBibliotecaDocumentos d ON d.DocumentoId = a.DocumentoId
            WHERE a.ExpedienteId = @ExpId
            ORDER BY d.DocumentoId DESC", new[] { new SqlParameter("@ExpId", expId) });
        foreach (DataRow r in dt.Rows)
        {
            list.Add(new
            {
                id = Convert.ToInt32(r["DocumentoId"]),
                pais = ColStr(r, "Pais"),
                categoria = ColStr(r, "Categoria"),
                titulo = ColStr(r, "Titulo"),
                estado = ColStr(r, "Estado"),
                fuente = string.Equals(ColStr(r, "Pais"), "Ecuador", StringComparison.OrdinalIgnoreCase)
                    ? (ColStr(r, "FuenteTipo") + (string.IsNullOrEmpty(ColStr(r, "RegistroOficialNumero")) ? "" : " · " + ColStr(r, "RegistroOficialNumero")))
                    : ColStr(r, "FuenteDetalle"),
                verificadoPor = ColStr(r, "VerificadoPor"),
                fechaVerificacion = ColDate(r, "FechaVerificacion"),
                urlExterna = ColStr(r, "UrlExterna"),
                archivoNombre = ColStr(r, "ArchivoNombre"),
                tieneAvisoReforma = r["TieneAvisoReforma"] != DBNull.Value && Convert.ToBoolean(r["TieneAvisoReforma"])
            });
        }
        return list;
    }

    private static List<object> ObtenerCorresponsales()
    {
        var list = new List<object>();
        try
        {
            DataTable dt = LegalConexion.EjecutarConsulta(
                "SELECT CorresponsalId, LTRIM(RTRIM(Pais)) AS Pais, LTRIM(RTRIM(NombreProfesional)) AS Nombre, ISNULL(FirmaEstudio,'') AS Firma FROM dbo.LegalCorresponsalesPais WHERE ISNULL(Activo, 1) = 1 ORDER BY Pais, NombreProfesional");
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new
                {
                    id = Convert.ToInt32(r["CorresponsalId"]),
                    pais = ColStr(r, "Pais"),
                    nombre = ColStr(r, "Nombre"),
                    firma = ColStr(r, "Firma")
                });
            }
        }
        catch { }
        return list;
    }

    private static List<object> ObtenerResponsables()
    {
        var list = new List<object>();
        try
        {
            DataTable dt = LegalConexion.EjecutarConsulta(
                "SELECT ResponsableId, LTRIM(RTRIM(Nombre)) AS Nombre, ISNULL(Cargo,'') AS Cargo FROM dbo.LegalResponsables WHERE ISNULL(Activo, 1) = 1 ORDER BY Nombre");
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new
                {
                    id = Convert.ToInt32(r["ResponsableId"]),
                    nombre = ColStr(r, "Nombre"),
                    cargo = ColStr(r, "Cargo")
                });
            }
        }
        catch { }
        return list;
    }

    private static List<string> ObtenerPaises()
    {
        var paises = new List<string>();
        DataTable dt = LegalConexion.EjecutarConsulta(
            "SELECT DISTINCT LTRIM(RTRIM(Nombre)) AS Nombre, ISNULL(EsLocal, 0) AS EsLocal FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 AND ISNULL(Nombre,'') <> '' ORDER BY EsLocal DESC, Nombre ASC");
        foreach (DataRow row in dt.Rows)
        {
            string n = Convert.ToString(row["Nombre"]).Trim();
            if (!string.IsNullOrEmpty(n) && !paises.Any(p => string.Equals(p, n, StringComparison.OrdinalIgnoreCase)))
                paises.Add(n);
        }
        return paises;
    }

    private static List<AsuntoVinculado> LeerAsuntosPayload(Dictionary<string, object> p)
    {
        var list = new List<AsuntoVinculado>();
        if (p == null || !p.ContainsKey("asuntosVinculados") || p["asuntosVinculados"] == null) return list;
        var arr = p["asuntosVinculados"] as System.Collections.IEnumerable;
        if (arr == null) return list;
        foreach (var item in arr)
        {
            var d = item as Dictionary<string, object>;
            if (d == null) continue;
            int expId = IntVal(d, "id");
            if (expId > 0)
            {
                list.Add(new AsuntoVinculado
                {
                    Id = expId,
                    Codigo = Str(d, "codigo"),
                    Titulo = Str(d, "titulo")
                });
            }
        }
        return list;
    }

    private static void EscribirJson(HttpContext c, object obj)
    {
        c.Response.ContentType = "application/json; charset=utf-8";
        c.Response.Write(Json.Serialize(obj));
    }

    private static string Str(Dictionary<string, object> d, string k, string def = "")
    {
        return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]).Trim() : def;
    }

    private static int IntVal(Dictionary<string, object> d, string k)
    {
        int v = 0;
        if (d != null && d.ContainsKey(k) && d[k] != null) int.TryParse(Convert.ToString(d[k]), out v);
        return v;
    }

    private static DateTime? DateVal(Dictionary<string, object> d, string k)
    {
        string s = Str(d, k);
        if (string.IsNullOrEmpty(s)) return null;
        DateTime dt;
        if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return dt;
        if (DateTime.TryParse(s, out dt)) return dt;
        return null;
    }

    private static object DbStr(string s) { return string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s; }
    private static object DbDate(DateTime? d) { return d.HasValue ? (object)d.Value : DBNull.Value; }

    private static string ColStr(DataRow r, string col) { return r[col] == DBNull.Value ? "" : Convert.ToString(r[col]); }
    private static string ColDate(DataRow r, string col) { return r[col] == DBNull.Value ? "" : Convert.ToDateTime(r[col]).ToString("yyyy-MM-dd"); }
    private static string ColDateTime(DataRow r, string col) { return r[col] == DBNull.Value ? "" : Convert.ToDateTime(r[col]).ToString("yyyy-MM-dd HH:mm"); }

    public class DocumentoJuridico
    {
        public string Id { get; set; }
        public string Pais { get; set; }
        public string Categoria { get; set; }
        public string Titulo { get; set; }
        public string Resumen { get; set; }
        public string Estado { get; set; }
        public string FuenteTipo { get; set; }
        public string FuenteDetalle { get; set; }
        public string ProfesionalLocal { get; set; }
        public string RegistroOficialNumero { get; set; }
        public string RegistroOficialFecha { get; set; }
        public string EntidadEmisora { get; set; }
        public string FechaPublicacion { get; set; }
        public string FechaVerificacion { get; set; }
        public string VerificadoPor { get; set; }
        public string VigenciaDesde { get; set; }
        public string VigenciaHasta { get; set; }
        public string PaisesInvolucrados { get; set; }
        public string VigenciaTratado { get; set; }
        public string VersionInterna { get; set; }
        public string FechaVersionInterna { get; set; }
        public string UrlExterna { get; set; }
        public string ArchivoNombre { get; set; }
        public string ArchivoGuardado { get; set; }
        public bool TieneAvisoReforma { get; set; }
        public string DetalleAvisoReforma { get; set; }
        public string FechaAvisoReforma { get; set; }
        public string ReportadoPor { get; set; }
        public string FechaCreacion { get; set; }
        public List<AsuntoVinculado> AsuntosVinculados { get; set; }
        public List<VerificacionItem> HistorialVerificaciones { get; set; }

        public DocumentoJuridico()
        {
            AsuntosVinculados = new List<AsuntoVinculado>();
            HistorialVerificaciones = new List<VerificacionItem>();
        }
    }

    public class AsuntoVinculado
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Titulo { get; set; }
    }

    public class VerificacionItem
    {
        public string Fecha { get; set; }
        public string Usuario { get; set; }
        public string EstadoAnterior { get; set; }
        public string EstadoNuevo { get; set; }
        public string Nota { get; set; }
    }

    public class ConsultaCriterio
    {
        public string Id { get; set; }
        public string ConsultaFormulada { get; set; }
        public string Pais { get; set; }
        public string Jurisdiccion { get; set; }
        public string Materia { get; set; }
        public string ProblemaJuridico { get; set; }
        public string NormativaAdicional { get; set; }
        public string Analisis { get; set; }
        public string Conclusion { get; set; }
        public string FechaElaboracion { get; set; }
        public string FechaUltimaRevision { get; set; }
        public string AbogadaResponsable { get; set; }
        public string FechaCreacion { get; set; }
        public List<DocRefConsulta> DocumentosVinculados { get; set; }

        public ConsultaCriterio()
        {
            DocumentosVinculados = new List<DocRefConsulta>();
        }
    }

    public class DocRefConsulta
    {
        public int Id { get; set; }
        public string Titulo { get; set; }
        public string Pais { get; set; }
        public string Estado { get; set; }
    }

    public class BaseComercial
    {
        public string Id { get; set; }
        public string Nombre { get; set; }
        public string Proveedor { get; set; }
        public string PaisCobertura { get; set; }
        public string Url { get; set; }
        public string NotaLicencia { get; set; }
    }

    public class AsuntoRef
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Titulo { get; set; }
        public string Materia { get; set; }
        public string Estado { get; set; }
    }
}
