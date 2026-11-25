<%@ WebHandler Language="C#" Class="CumplimientoOperacion" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class CumplimientoOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public bool IsReusable { get { return false; } }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null) return Convert.ToString(c.Session["userName"]);
            if (c.Session["usuario"] != null) return Convert.ToString(c.Session["usuario"]);
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated) return c.User.Identity.Name;
        return "Sistema";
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
        if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out dt)) return dt;
        if (DateTime.TryParse(s, out dt)) return dt;
        return null;
    }

    private static string ValidarTextoEmpresarial(string valor, string campo, int minLen, int minPalabras, bool soloLetras, bool permitirPunto)
    {
        string v = (valor ?? "").Trim();
        if (v.Length < minLen)
            return campo + " debe tener al menos " + minLen + " caracteres.";
        if (minPalabras > 1 && Regex.Matches(v, @"[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ0-9]{2,}").Count < minPalabras)
            return campo + " debe contener al menos " + minPalabras + " palabras.";
        if (!Regex.IsMatch(v, @"[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]"))
            return campo + " debe contener texto legible (con vocales).";
        if (Regex.IsMatch(v, @"(.)\1{3,}") || Regex.IsMatch(v, @"(asdf|qwer|zxcv|1234|abcd)", RegexOptions.IgnoreCase))
            return campo + " contiene repeticiones o secuencias no válidas.";
        if (soloLetras)
        {
            string pat = permitirPunto ? @"^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s.]+$" : @"^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]+$";
            if (!Regex.IsMatch(v, pat))
                return campo + " no debe contener números ni símbolos.";
        }
        return null;
    }

    private static string ValidarFundamentoNormativo(string valor)
    {
        string v = (valor ?? "").Trim();
        if (!Regex.IsMatch(v, @"\b(art|artículo|articulo|ley|resolución|resolucion|reglamento|decreto|código|codigo|norma|acuerdo|instructivo|circular|ordenanza|disposición|disposicion|constitución|constitucion|nro|num)\b|\d+", RegexOptions.IgnoreCase))
            return "Fundamento Normativo debe incluir una referencia normativa válida (ej. Art., Ley, Resolución, Reglamento, Decreto, Código, Norma o numeración).";
        return null;
    }

    private static void WriteJson(HttpContext c, object data, int statusCode = 200)
    {
        c.Response.StatusCode = statusCode;
        c.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        c.Response.Write(js.Serialize(data));
    }

    private static Dictionary<string, object> ReadJsonBody(HttpContext c)
    {
        c.Request.InputStream.Position = 0;
        using (var sr = new StreamReader(c.Request.InputStream))
        {
            string raw = sr.ReadToEnd();
            if (string.IsNullOrWhiteSpace(raw)) return new Dictionary<string, object>();
            return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(raw) ?? new Dictionary<string, object>();
        }
    }

    private static string CarpetaAdjuntos(HttpContext c, string sub)
    {
        string dir = c.Server.MapPath("~/App_Data/LegalCumplimiento/" + sub);
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        return dir;
    }

    public void ProcessRequest(HttpContext c)
    {
        string accion = (c.Request["accion"] ?? "").Trim();
        try
        {
            switch (accion)
            {
                case "listarObligaciones":
                    ListarObligaciones(c);
                    break;
                case "guardarObligacion":
                    GuardarObligacion(c);
                    break;
                case "validarObligacion":
                    ValidarObligacion(c);
                    break;
                case "subirEvidencia":
                    SubirEvidencia(c);
                    break;
                case "descargarEvidencia":
                    DescargarEvidencia(c);
                    break;
                case "listarAvisos":
                    ListarAvisos(c);
                    break;
                case "atenderAviso":
                    AtenderAviso(c);
                    break;
                case "listarTramites":
                    ListarTramites(c);
                    break;
                case "guardarTramite":
                    GuardarTramite(c);
                    break;
                case "registrarActuacion":
                    RegistrarActuacion(c);
                    break;
                case "listarActuaciones":
                    ListarActuaciones(c);
                    break;
                case "descargarDocumentoActuacion":
                    DescargarDocumentoActuacion(c);
                    break;
                default:
                    WriteJson(c, new { ok = false, mensaje = "Acción no reconocida." }, 400);
                    break;
            }
        }
        catch (Exception ex)
        {
            WriteJson(c, new { ok = false, mensaje = ex.Message }, 500);
        }
    }

    private static void ListarObligaciones(HttpContext c)
    {
        string pais = (c.Request["pais"] ?? "").Trim();
        string materia = (c.Request["materia"] ?? "").Trim();
        string estado = (c.Request["estado"] ?? "").Trim();
        string soloValidadas = (c.Request["soloValidadas"] ?? "").Trim();
        string q = (c.Request["q"] ?? "").Trim();

        var obligaciones = new List<Dictionary<string, object>>();
        var paises = new List<string>();
        var corresponsales = new List<Dictionary<string, object>>();
        var responsables = new List<string>();
        var materias = new List<string> { "SOCIETARIA", "TRIBUTARIA", "LABORAL", "REGULATORIA" };

        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();

            using (var cmdR = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
            using (var rR = cmdR.ExecuteReader())
            {
                while (rR.Read()) responsables.Add(Convert.ToString(rR["Nombre"]));
            }

            using (var cmdM = new SqlCommand("SELECT DISTINCT UPPER(LTRIM(RTRIM(Materia))) AS Materia FROM dbo.LegalMatrizObligaciones WHERE LTRIM(RTRIM(Materia)) <> '' ORDER BY Materia", con))
            using (var rM = cmdM.ExecuteReader())
            {
                while (rM.Read())
                {
                    string m = Convert.ToString(rM["Materia"]);
                    if (!materias.Contains(m)) materias.Add(m);
                }
            }

            using (var cmdP = new SqlCommand("SELECT Nombre FROM dbo.LegalPaises ORDER BY Nombre", con))
            using (var rP = cmdP.ExecuteReader())
            {
                while (rP.Read()) paises.Add(Convert.ToString(rP["Nombre"]));
            }

            using (var cmdC = new SqlCommand("SELECT CorresponsalId, Pais, NombreProfesional, FirmaEstudio FROM dbo.LegalCorresponsalesPais WHERE Activo = 1 ORDER BY Pais, NombreProfesional", con))
            using (var rC = cmdC.ExecuteReader())
            {
                while (rC.Read())
                {
                    corresponsales.Add(new Dictionary<string, object> {
                        { "corresponsalId", Convert.ToInt32(rC["CorresponsalId"]) },
                        { "pais", Convert.ToString(rC["Pais"]) },
                        { "nombre", Convert.ToString(rC["NombreProfesional"]) },
                        { "firma", rC["FirmaEstudio"] == DBNull.Value ? "" : Convert.ToString(rC["FirmaEstudio"]) }
                    });
                }
            }

            string sql = @"
                SELECT o.ObligacionId, o.Pais, o.Materia, o.TituloObligacion, o.FundamentoNormativo,
                       o.Autoridad, o.Periodicidad, o.FechaVencimiento, o.CorresponsalId, o.ProfesionalLocal,
                       o.Estado, o.Validada, o.ValidadoPor, o.FechaValidacion, o.ObservacionValidacion,
                       o.EvidenciaNombre, o.FechaCumplimiento, o.Observaciones, o.UsuarioRegistro, o.FechaRegistro,
                       DATEDIFF(DAY, CONVERT(DATE, DATEADD(hour, -5, GETUTCDATE())), o.FechaVencimiento) AS DiasParaVencer,
                       (SELECT COUNT(1) FROM dbo.LegalObligacionAvisos a WHERE a.ObligacionId = o.ObligacionId AND a.EstadoAviso IN ('PENDIENTE','ENVIADO')) AS AvisosPendientes
                FROM dbo.LegalMatrizObligaciones o
                WHERE (@pais = '' OR o.Pais = @pais)
                  AND (@materia = '' OR UPPER(o.Materia) = UPPER(@materia))
                  AND (@estado = '' OR o.Estado = @estado)
                  AND (@soloVal = '' OR (@soloVal = '1' AND o.Validada = 1) OR (@soloVal = '0' AND o.Validada = 0))
                  AND (@q = '' OR o.TituloObligacion LIKE '%' + @q + '%' OR o.FundamentoNormativo LIKE '%' + @q + '%' OR o.Autoridad LIKE '%' + @q + '%' OR o.ProfesionalLocal LIKE '%' + @q + '%')
                ORDER BY o.Validada ASC, CASE WHEN o.FechaVencimiento IS NULL THEN 1 ELSE 0 END, o.FechaVencimiento ASC, o.ObligacionId DESC";

            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@pais", pais);
                cmd.Parameters.AddWithValue("@materia", materia);
                cmd.Parameters.AddWithValue("@estado", estado);
                cmd.Parameters.AddWithValue("@soloVal", soloValidadas);
                cmd.Parameters.AddWithValue("@q", q);

                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        obligaciones.Add(new Dictionary<string, object> {
                            { "obligacionId", Convert.ToInt32(r["ObligacionId"]) },
                            { "pais", Convert.ToString(r["Pais"]) },
                            { "materia", Convert.ToString(r["Materia"]) },
                            { "tituloObligacion", Convert.ToString(r["TituloObligacion"]) },
                            { "fundamentoNormativo", Convert.ToString(r["FundamentoNormativo"]) },
                            { "autoridad", Convert.ToString(r["Autoridad"]) },
                            { "periodicidad", Convert.ToString(r["Periodicidad"]) },
                            { "fechaVencimiento", r["FechaVencimiento"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaVencimiento"]).ToString("yyyy-MM-dd") },
                            { "corresponsalId", r["CorresponsalId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["CorresponsalId"]) },
                            { "profesionalLocal", Convert.ToString(r["ProfesionalLocal"]) },
                            { "estado", Convert.ToString(r["Estado"]) },
                            { "validada", Convert.ToBoolean(r["Validada"]) },
                            { "validadoPor", r["ValidadoPor"] == DBNull.Value ? "" : Convert.ToString(r["ValidadoPor"]) },
                            { "fechaValidacion", r["FechaValidacion"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaValidacion"]).ToString("yyyy-MM-dd HH:mm") },
                            { "observacionValidacion", r["ObservacionValidacion"] == DBNull.Value ? "" : Convert.ToString(r["ObservacionValidacion"]) },
                            { "evidenciaNombre", r["EvidenciaNombre"] == DBNull.Value ? "" : Convert.ToString(r["EvidenciaNombre"]) },
                            { "fechaCumplimiento", r["FechaCumplimiento"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaCumplimiento"]).ToString("yyyy-MM-dd HH:mm") },
                            { "observaciones", r["Observaciones"] == DBNull.Value ? "" : Convert.ToString(r["Observaciones"]) },
                            { "diasParaVencer", r["DiasParaVencer"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["DiasParaVencer"]) },
                            { "avisosPendientes", Convert.ToInt32(r["AvisosPendientes"]) }
                        });
                    }
                }
            }
        }

        WriteJson(c, new { ok = true, obligaciones = obligaciones, paises = paises, corresponsales = corresponsales, materias = materias, responsables = responsables });
    }

    private static void GuardarObligacion(HttpContext c)
    {
        var d = ReadJsonBody(c);
        int id = IntVal(d, "obligacionId");
        string pais = Str(d, "pais");
        string materia = Str(d, "materia").ToUpperInvariant();
        string titulo = Str(d, "tituloObligacion");
        string fundamento = Str(d, "fundamentoNormativo");
        string autoridad = Str(d, "autoridad");
        string periodicidad = Str(d, "periodicidad").ToUpperInvariant();
        DateTime? fechaVenc = DateVal(d, "fechaVencimiento");
        int corresponsalId = IntVal(d, "corresponsalId");
        string profesional = Str(d, "profesionalLocal");
        string observaciones = Str(d, "observaciones");
        string estadoReq = Str(d, "estado").ToUpperInvariant();
        string usuario = UsuarioActual(c);

        if (string.IsNullOrEmpty(pais) || string.IsNullOrEmpty(materia) || string.IsNullOrEmpty(titulo) ||
            string.IsNullOrEmpty(fundamento) || string.IsNullOrEmpty(autoridad) || string.IsNullOrEmpty(periodicidad) ||
            string.IsNullOrEmpty(profesional))
        {
            WriteJson(c, new { ok = false, mensaje = "Completa país, materia, obligación, fundamento normativo, autoridad, periodicidad y profesional local." }, 400);
            return;
        }

        string errVal = null;
        if (materia != "SOCIETARIA" && materia != "TRIBUTARIA" && materia != "LABORAL" && materia != "REGULATORIA")
            errVal = ValidarTextoEmpresarial(materia, "Materia personalizada", 4, 1, true, false);
        errVal = errVal
            ?? ValidarTextoEmpresarial(titulo, "Obligación", 10, 2, false, false)
            ?? ValidarTextoEmpresarial(fundamento, "Fundamento Normativo", 10, 2, false, false)
            ?? ValidarFundamentoNormativo(fundamento)
            ?? ValidarTextoEmpresarial(autoridad, "Autoridad", 4, 1, false, false)
            ?? ValidarTextoEmpresarial(profesional, "Profesional Local", 4, 1, true, true);
        if (errVal != null)
        {
            WriteJson(c, new { ok = false, mensaje = errVal }, 400);
            return;
        }

        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmdDup = new SqlCommand(@"
                SELECT COUNT(1)
                FROM dbo.LegalMatrizObligaciones
                WHERE ObligacionId <> @Id
                  AND UPPER(LTRIM(RTRIM(Pais))) = UPPER(@Pais)
                  AND UPPER(LTRIM(RTRIM(TituloObligacion))) = UPPER(@Titulo)
                  AND ISNULL(CONVERT(VARCHAR(10), FechaVencimiento, 23), '') = ISNULL(CONVERT(VARCHAR(10), @FechaVenc, 23), '')", con))
            {
                cmdDup.Parameters.AddWithValue("@Id", id);
                cmdDup.Parameters.AddWithValue("@Pais", pais);
                cmdDup.Parameters.AddWithValue("@Titulo", titulo);
                cmdDup.Parameters.AddWithValue("@FechaVenc", (object)fechaVenc ?? DBNull.Value);
                if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                {
                    WriteJson(c, new { ok = false, mensaje = "Ya existe una obligación registrada con el mismo país, título y fecha de vencimiento." }, 400);
                    return;
                }
            }
            if (id <= 0)
            {
                // Regla 2.7: toda obligación nueva nace sin validar y no se da por existente
                string sqlIns = @"
                    INSERT INTO dbo.LegalMatrizObligaciones
                    (Pais, Materia, TituloObligacion, FundamentoNormativo, Autoridad, Periodicidad, FechaVencimiento,
                     CorresponsalId, ProfesionalLocal, Estado, Validada, Observaciones, UsuarioRegistro)
                    VALUES
                    (@Pais, @Materia, @Titulo, @Fundamento, @Autoridad, @Periodicidad, @FechaVenc,
                     @CorrId, @Prof, 'PENDIENTE_VALIDACION', 0, @Obs, @Usuario);
                    SELECT SCOPE_IDENTITY();";
                using (var cmd = new SqlCommand(sqlIns, con))
                {
                    cmd.Parameters.AddWithValue("@Pais", pais);
                    cmd.Parameters.AddWithValue("@Materia", materia);
                    cmd.Parameters.AddWithValue("@Titulo", titulo);
                    cmd.Parameters.AddWithValue("@Fundamento", fundamento);
                    cmd.Parameters.AddWithValue("@Autoridad", autoridad);
                    cmd.Parameters.AddWithValue("@Periodicidad", periodicidad);
                    cmd.Parameters.AddWithValue("@FechaVenc", (object)fechaVenc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CorrId", corresponsalId > 0 ? (object)corresponsalId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Prof", profesional);
                    cmd.Parameters.AddWithValue("@Obs", string.IsNullOrEmpty(observaciones) ? (object)DBNull.Value : observaciones);
                    cmd.Parameters.AddWithValue("@Usuario", usuario);
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            else
            {
                bool yaValidada = false;
                using (var cmdChk = new SqlCommand("SELECT Validada FROM dbo.LegalMatrizObligaciones WHERE ObligacionId = @Id", con))
                {
                    cmdChk.Parameters.AddWithValue("@Id", id);
                    object valObj = cmdChk.ExecuteScalar();
                    if (valObj == null)
                    {
                        WriteJson(c, new { ok = false, mensaje = "Obligación no encontrada." }, 404);
                        return;
                    }
                    yaValidada = Convert.ToBoolean(valObj);
                }

                string nuevoEstado = string.IsNullOrEmpty(estadoReq) ? (yaValidada ? "VIGENTE" : "PENDIENTE_VALIDACION") : estadoReq;
                if (!yaValidada && nuevoEstado != "BORRADOR" && nuevoEstado != "PENDIENTE_VALIDACION" && nuevoEstado != "INACTIVA")
                {
                    WriteJson(c, new { ok = false, mensaje = "No se puede activar ni dar por existente una obligación sin validación previa del profesional local." }, 400);
                    return;
                }

                string sqlUpd = @"
                    UPDATE dbo.LegalMatrizObligaciones
                    SET Pais = @Pais, Materia = @Materia, TituloObligacion = @Titulo, FundamentoNormativo = @Fundamento,
                        Autoridad = @Autoridad, Periodicidad = @Periodicidad, FechaVencimiento = @FechaVenc,
                        CorresponsalId = @CorrId, ProfesionalLocal = @Prof, Estado = @Estado, Observaciones = @Obs,
                        UsuarioActualizacion = @Usuario, FechaActualizacion = DATEADD(hour, -5, GETUTCDATE())
                    WHERE ObligacionId = @Id";
                using (var cmd = new SqlCommand(sqlUpd, con))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.Parameters.AddWithValue("@Pais", pais);
                    cmd.Parameters.AddWithValue("@Materia", materia);
                    cmd.Parameters.AddWithValue("@Titulo", titulo);
                    cmd.Parameters.AddWithValue("@Fundamento", fundamento);
                    cmd.Parameters.AddWithValue("@Autoridad", autoridad);
                    cmd.Parameters.AddWithValue("@Periodicidad", periodicidad);
                    cmd.Parameters.AddWithValue("@FechaVenc", (object)fechaVenc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@CorrId", corresponsalId > 0 ? (object)corresponsalId : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Prof", profesional);
                    cmd.Parameters.AddWithValue("@Estado", nuevoEstado);
                    cmd.Parameters.AddWithValue("@Obs", string.IsNullOrEmpty(observaciones) ? (object)DBNull.Value : observaciones);
                    cmd.Parameters.AddWithValue("@Usuario", usuario);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        WriteJson(c, new { ok = true, obligacionId = id });
    }

    private static void ValidarObligacion(HttpContext c)
    {
        var d = ReadJsonBody(c);
        int id = IntVal(d, "obligacionId");
        string validadoPor = Str(d, "validadoPor");
        string obsVal = Str(d, "observacionValidacion");
        string destinatario = Str(d, "destinatarioAvisos", UsuarioActual(c));
        string diasTexto = Str(d, "diasAvisos", "30,15,7,1");
        DateTime? fechaVal = DateVal(d, "fechaValidacion");

        if (id <= 0 || string.IsNullOrEmpty(validadoPor))
        {
            WriteJson(c, new { ok = false, mensaje = "Debes indicar el profesional local que valida la obligación." }, 400);
            return;
        }

        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            DateTime? fechaVenc = null;
            using (var cmdGet = new SqlCommand("SELECT FechaVencimiento FROM dbo.LegalMatrizObligaciones WHERE ObligacionId = @Id", con))
            {
                cmdGet.Parameters.AddWithValue("@Id", id);
                object fv = cmdGet.ExecuteScalar();
                if (fv == null)
                {
                    WriteJson(c, new { ok = false, mensaje = "Obligación no encontrada." }, 404);
                    return;
                }
                if (fv != DBNull.Value) fechaVenc = Convert.ToDateTime(fv);
            }

            string estado = "VIGENTE";
            if (fechaVenc.HasValue)
            {
                int diff = (fechaVenc.Value.Date - DateTime.UtcNow.AddHours(-5).Date).Days;
                if (diff < 0) estado = "VENCIDA";
                else if (diff <= 15) estado = "POR_VENCER";
            }

            string sqlVal = @"
                UPDATE dbo.LegalMatrizObligaciones
                SET Validada = 1,
                    ValidadoPor = @ValidadoPor,
                    FechaValidacion = ISNULL(@FechaVal, DATEADD(hour, -5, GETUTCDATE())),
                    ObservacionValidacion = @ObsVal,
                    Estado = @Estado,
                    UsuarioActualizacion = @Usuario,
                    FechaActualizacion = DATEADD(hour, -5, GETUTCDATE())
                WHERE ObligacionId = @Id";
            using (var cmd = new SqlCommand(sqlVal, con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@ValidadoPor", validadoPor);
                cmd.Parameters.AddWithValue("@FechaVal", (object)fechaVal ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ObsVal", string.IsNullOrEmpty(obsVal) ? (object)DBNull.Value : obsVal);
                cmd.Parameters.AddWithValue("@Estado", estado);
                cmd.Parameters.AddWithValue("@Usuario", UsuarioActual(c));
                cmd.ExecuteNonQuery();
            }

            if (fechaVenc.HasValue)
            {
                using (var cmdDel = new SqlCommand("DELETE FROM dbo.LegalObligacionAvisos WHERE ObligacionId = @Id AND EstadoAviso = 'PENDIENTE'", con))
                {
                    cmdDel.Parameters.AddWithValue("@Id", id);
                    cmdDel.ExecuteNonQuery();
                }

                foreach (string part in diasTexto.Split(','))
                {
                    int dias;
                    if (int.TryParse(part.Trim(), out dias) && dias >= 0)
                    {
                        DateTime fechaProg = fechaVenc.Value.Date.AddDays(-dias);
                        using (var cmdAv = new SqlCommand(@"
                            INSERT INTO dbo.LegalObligacionAvisos (ObligacionId, DiasAnticipacion, FechaProgramada, Destinatario, EstadoAviso)
                            VALUES (@Id, @Dias, @FechaProg, @Dest, 'PENDIENTE')", con))
                        {
                            cmdAv.Parameters.AddWithValue("@Id", id);
                            cmdAv.Parameters.AddWithValue("@Dias", dias);
                            cmdAv.Parameters.AddWithValue("@FechaProg", fechaProg);
                            cmdAv.Parameters.AddWithValue("@Dest", destinatario);
                            cmdAv.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        WriteJson(c, new { ok = true });
    }

    private static void SubirEvidencia(HttpContext c)
    {
        int id = 0;
        int.TryParse(c.Request.Form["obligacionId"], out id);
        if (id <= 0 || c.Request.Files.Count == 0)
        {
            WriteJson(c, new { ok = false, mensaje = "Falta la obligación o el archivo de evidencia." }, 400);
            return;
        }

        HttpPostedFile file = c.Request.Files[0];
        if (file == null || file.ContentLength <= 0)
        {
            WriteJson(c, new { ok = false, mensaje = "Archivo vacío." }, 400);
            return;
        }

        string ext = (Path.GetExtension(file.FileName) ?? "").ToLowerInvariant();
        var extsPermitidas = new HashSet<string> { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".png" };
        if (!extsPermitidas.Contains(ext))
        {
            WriteJson(c, new { ok = false, mensaje = "Formato no permitido. Solo se aceptan archivos .pdf, .doc, .docx, .xls, .xlsx, .jpg o .png." }, 400);
            return;
        }
        if (file.ContentLength > 10 * 1024 * 1024)
        {
            WriteJson(c, new { ok = false, mensaje = "El archivo supera el tamaño máximo permitido de 10 MB." }, 400);
            return;
        }

        string dir = CarpetaAdjuntos(c, "Evidencias");
        string safeName = Path.GetFileName(file.FileName);
        string storedName = "obl_" + id + "_" + DateTime.UtcNow.Ticks + "_" + safeName;
        string fullPath = Path.Combine(dir, storedName);
        file.SaveAs(fullPath);

        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmdChk = new SqlCommand("SELECT Validada FROM dbo.LegalMatrizObligaciones WHERE ObligacionId = @Id", con))
            {
                cmdChk.Parameters.AddWithValue("@Id", id);
                object v = cmdChk.ExecuteScalar();
                if (v == null || !Convert.ToBoolean(v))
                {
                    WriteJson(c, new { ok = false, mensaje = "La obligación debe estar validada por el profesional local antes de registrar cumplimiento." }, 400);
                    return;
                }
            }

            using (var cmd = new SqlCommand(@"
                UPDATE dbo.LegalMatrizObligaciones
                SET EvidenciaNombre = @Nombre,
                    EvidenciaRuta = @Ruta,
                    EvidenciaContentType = @CT,
                    EvidenciaTamanoBytes = @Tam,
                    FechaCumplimiento = DATEADD(hour, -5, GETUTCDATE()),
                    Estado = 'CUMPLIDA',
                    UsuarioActualizacion = @Usuario,
                    FechaActualizacion = DATEADD(hour, -5, GETUTCDATE())
                WHERE ObligacionId = @Id;
                UPDATE dbo.LegalObligacionAvisos
                SET EstadoAviso = 'ATENDIDO', FechaAtencion = DATEADD(hour, -5, GETUTCDATE()), AtendidoPor = @Usuario
                WHERE ObligacionId = @Id AND EstadoAviso IN ('PENDIENTE','ENVIADO');", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                cmd.Parameters.AddWithValue("@Nombre", safeName);
                cmd.Parameters.AddWithValue("@Ruta", fullPath);
                cmd.Parameters.AddWithValue("@CT", file.ContentType ?? "application/octet-stream");
                cmd.Parameters.AddWithValue("@Tam", file.ContentLength);
                cmd.Parameters.AddWithValue("@Usuario", UsuarioActual(c));
                cmd.ExecuteNonQuery();
            }
        }

        WriteJson(c, new { ok = true, nombre = safeName });
    }

    private static void DescargarEvidencia(HttpContext c)
    {
        int id = 0;
        int.TryParse(c.Request["obligacionId"], out id);
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmd = new SqlCommand("SELECT EvidenciaNombre, EvidenciaRuta, EvidenciaContentType FROM dbo.LegalMatrizObligaciones WHERE ObligacionId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read() || r["EvidenciaRuta"] == DBNull.Value)
                    {
                        c.Response.StatusCode = 404;
                        return;
                    }
                    string ruta = Convert.ToString(r["EvidenciaRuta"]);
                    string nombre = Convert.ToString(r["EvidenciaNombre"]);
                    string ct = Convert.ToString(r["EvidenciaContentType"]);
                    if (!File.Exists(ruta))
                    {
                        c.Response.StatusCode = 404;
                        return;
                    }
                    c.Response.ContentType = string.IsNullOrEmpty(ct) ? "application/octet-stream" : ct;
                    c.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre.Replace("\"", "") + "\"");
                    c.Response.TransmitFile(ruta);
                }
            }
        }
    }

    private static void ListarAvisos(HttpContext c)
    {
        var lista = new List<Dictionary<string, object>>();
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            string sql = @"
                SELECT a.AvisoId, a.ObligacionId, a.DiasAnticipacion, a.FechaProgramada, a.Destinatario, a.EstadoAviso,
                       o.Pais, o.Materia, o.TituloObligacion, o.FechaVencimiento, o.ProfesionalLocal
                FROM dbo.LegalObligacionAvisos a
                INNER JOIN dbo.LegalMatrizObligaciones o ON o.ObligacionId = a.ObligacionId
                WHERE o.Validada = 1
                ORDER BY CASE WHEN a.EstadoAviso IN ('PENDIENTE','ENVIADO') THEN 0 ELSE 1 END, a.FechaProgramada ASC";
            using (var cmd = new SqlCommand(sql, con))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    lista.Add(new Dictionary<string, object> {
                        { "avisoId", Convert.ToInt32(r["AvisoId"]) },
                        { "obligacionId", Convert.ToInt32(r["ObligacionId"]) },
                        { "diasAnticipacion", Convert.ToInt32(r["DiasAnticipacion"]) },
                        { "fechaProgramada", Convert.ToDateTime(r["FechaProgramada"]).ToString("yyyy-MM-dd") },
                        { "destinatario", Convert.ToString(r["Destinatario"]) },
                        { "estadoAviso", Convert.ToString(r["EstadoAviso"]) },
                        { "pais", Convert.ToString(r["Pais"]) },
                        { "materia", Convert.ToString(r["Materia"]) },
                        { "tituloObligacion", Convert.ToString(r["TituloObligacion"]) },
                        { "fechaVencimiento", r["FechaVencimiento"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaVencimiento"]).ToString("yyyy-MM-dd") },
                        { "profesionalLocal", Convert.ToString(r["ProfesionalLocal"]) }
                    });
                }
            }
        }
        WriteJson(c, new { ok = true, avisos = lista });
    }

    private static void AtenderAviso(HttpContext c)
    {
        var d = ReadJsonBody(c);
        int avisoId = IntVal(d, "avisoId");
        string estado = Str(d, "estadoAviso", "ATENDIDO").ToUpperInvariant();
        string obs = Str(d, "observacion");
        if (avisoId <= 0)
        {
            WriteJson(c, new { ok = false, mensaje = "Aviso inválido." }, 400);
            return;
        }
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmd = new SqlCommand(@"
                UPDATE dbo.LegalObligacionAvisos
                SET EstadoAviso = @Estado,
                    FechaEnvio = CASE WHEN @Estado = 'ENVIADO' THEN ISNULL(FechaEnvio, DATEADD(hour, -5, GETUTCDATE())) ELSE FechaEnvio END,
                    FechaAtencion = CASE WHEN @Estado = 'ATENDIDO' THEN DATEADD(hour, -5, GETUTCDATE()) ELSE FechaAtencion END,
                    AtendidoPor = @Usuario,
                    Observacion = @Obs
                WHERE AvisoId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", avisoId);
                cmd.Parameters.AddWithValue("@Estado", estado);
                cmd.Parameters.AddWithValue("@Usuario", UsuarioActual(c));
                cmd.Parameters.AddWithValue("@Obs", string.IsNullOrEmpty(obs) ? (object)DBNull.Value : obs);
                cmd.ExecuteNonQuery();
            }
        }
        WriteJson(c, new { ok = true });
    }

    private static void ListarTramites(HttpContext c)
    {
        string entidad = (c.Request["entidad"] ?? "").Trim();
        string estado = (c.Request["estado"] ?? "").Trim();
        string pais = (c.Request["pais"] ?? "").Trim();
        string q = (c.Request["q"] ?? "").Trim();

        var tramites = new List<Dictionary<string, object>>();
        string siguienteCodigo = "";
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            int anio = DateTime.UtcNow.AddHours(-5).Year;
            string prefijo = "TRM-" + anio + "-";
            using (var cmdSig = new SqlCommand("SELECT ISNULL(MAX(TRY_CAST(RIGHT(CodigoInterno, 4) AS INT)), 0) + 1 FROM dbo.LegalTramitesPublicos WHERE CodigoInterno LIKE @Prefijo + '%'", con))
            {
                cmdSig.Parameters.AddWithValue("@Prefijo", prefijo);
                siguienteCodigo = prefijo + Convert.ToInt32(cmdSig.ExecuteScalar()).ToString("0000");
            }
            string sql = @"
                SELECT TramiteId, CodigoInterno, NumeroIngreso, FechaPresentacion, Entidad, EntidadDetalle, Pais,
                       SociedadCliente, AsuntoTramite, Estado, UltimaActuacion, FechaUltimaActuacion,
                       DocumentosPresentados, SiguienteGestion, FechaSiguienteGestion, ResponsableInterno,
                       DiasSinActuacion
                FROM dbo.LegalTramitesPublicos
                WHERE (@entidad = '' OR Entidad = @entidad)
                  AND (@estado = '' OR Estado = @estado)
                  AND (@pais = '' OR Pais = @pais)
                  AND (@q = '' OR CodigoInterno LIKE '%' + @q + '%' OR NumeroIngreso LIKE '%' + @q + '%' OR AsuntoTramite LIKE '%' + @q + '%' OR SociedadCliente LIKE '%' + @q + '%' OR UltimaActuacion LIKE '%' + @q + '%')
                ORDER BY CASE WHEN Estado IN ('RESUELTO','ARCHIVADO') THEN 1 ELSE 0 END, DiasSinActuacion DESC, TramiteId DESC";

            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@entidad", entidad);
                cmd.Parameters.AddWithValue("@estado", estado);
                cmd.Parameters.AddWithValue("@pais", pais);
                cmd.Parameters.AddWithValue("@q", q);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        tramites.Add(new Dictionary<string, object> {
                            { "tramiteId", Convert.ToInt32(r["TramiteId"]) },
                            { "codigoInterno", r["CodigoInterno"] == DBNull.Value ? "" : Convert.ToString(r["CodigoInterno"]) },
                            { "numeroIngreso", r["NumeroIngreso"] == DBNull.Value ? "" : Convert.ToString(r["NumeroIngreso"]) },
                            { "fechaPresentacion", Convert.ToDateTime(r["FechaPresentacion"]).ToString("yyyy-MM-dd") },
                            { "entidad", Convert.ToString(r["Entidad"]) },
                            { "entidadDetalle", r["EntidadDetalle"] == DBNull.Value ? "" : Convert.ToString(r["EntidadDetalle"]) },
                            { "pais", Convert.ToString(r["Pais"]) },
                            { "sociedadCliente", r["SociedadCliente"] == DBNull.Value ? "" : Convert.ToString(r["SociedadCliente"]) },
                            { "asuntoTramite", Convert.ToString(r["AsuntoTramite"]) },
                            { "estado", Convert.ToString(r["Estado"]) },
                            { "ultimaActuacion", Convert.ToString(r["UltimaActuacion"]) },
                            { "fechaUltimaActuacion", Convert.ToDateTime(r["FechaUltimaActuacion"]).ToString("yyyy-MM-dd") },
                            { "documentosPresentados", r["DocumentosPresentados"] == DBNull.Value ? "" : Convert.ToString(r["DocumentosPresentados"]) },
                            { "siguienteGestion", Convert.ToString(r["SiguienteGestion"]) },
                            { "fechaSiguienteGestion", r["FechaSiguienteGestion"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaSiguienteGestion"]).ToString("yyyy-MM-dd") },
                            { "responsableInterno", r["ResponsableInterno"] == DBNull.Value ? "" : Convert.ToString(r["ResponsableInterno"]) },
                            { "diasSinActuacion", Convert.ToInt32(r["DiasSinActuacion"]) }
                        });
                    }
                }
            }
        }
        WriteJson(c, new { ok = true, tramites = tramites, siguienteCodigo = siguienteCodigo });
    }

    private static void GuardarTramite(HttpContext c)
    {
        var d = ReadJsonBody(c);
        int id = IntVal(d, "tramiteId");
        string numIngreso = Str(d, "numeroIngreso");
        DateTime? fechaPres = DateVal(d, "fechaPresentacion");
        string entidad = Str(d, "entidad").ToUpperInvariant();
        string entDet = Str(d, "entidadDetalle");
        string pais = Str(d, "pais", "Ecuador");
        string soc = Str(d, "sociedadCliente");
        string asunto = Str(d, "asuntoTramite");
        string estado = Str(d, "estado", "INGRESADO").ToUpperInvariant();
        string ultAct = Str(d, "ultimaActuacion");
        DateTime? fechaUlt = DateVal(d, "fechaUltimaActuacion");
        string docs = Str(d, "documentosPresentados");
        string sigGest = Str(d, "siguienteGestion");
        DateTime? fechaSig = DateVal(d, "fechaSiguienteGestion");
        string resp = Str(d, "responsableInterno");
        string usuario = UsuarioActual(c);

        if (!fechaPres.HasValue || string.IsNullOrEmpty(entidad) ||
            string.IsNullOrEmpty(asunto) || string.IsNullOrEmpty(ultAct) || !fechaUlt.HasValue || string.IsNullOrEmpty(sigGest))
        {
            WriteJson(c, new { ok = false, mensaje = "Completa fecha de presentación, entidad, asunto, última actuación (y su fecha) y siguiente gestión." }, 400);
            return;
        }

        DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
        if (fechaUlt.Value.Date < fechaPres.Value.Date)
        {
            WriteJson(c, new { ok = false, mensaje = "La Fecha de Última Actuación no puede ser menor a la Fecha de Presentación." }, 400);
            return;
        }
        if (fechaUlt.Value.Date > hoyEc)
        {
            WriteJson(c, new { ok = false, mensaje = "La Fecha de Última Actuación no puede ser futura respecto a hoy." }, 400);
            return;
        }
        if (fechaSig.HasValue && fechaSig.Value.Date < fechaUlt.Value.Date)
        {
            WriteJson(c, new { ok = false, mensaje = "La Fecha de Siguiente Gestión debe ser mayor o igual a la Fecha de Última Actuación." }, 400);
            return;
        }

        string errTr = ValidarTextoEmpresarial(asunto, "Asunto", 10, 2, false, false)
            ?? ValidarTextoEmpresarial(ultAct, "Última Actuación", 10, 2, false, false)
            ?? ValidarTextoEmpresarial(sigGest, "Siguiente Gestión", 10, 2, false, false);
        if (errTr != null)
        {
            WriteJson(c, new { ok = false, mensaje = errTr }, 400);
            return;
        }

        string codigoInterno = "";
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            if (id <= 0)
            {
                using (var tx = con.BeginTransaction())
                {
                    int anio = DateTime.UtcNow.AddHours(-5).Year;
                    string prefijo = "TRM-" + anio + "-";
                    int siguiente = 1;
                    using (var cmdSeq = new SqlCommand(@"
                        SELECT ISNULL(MAX(TRY_CAST(RIGHT(CodigoInterno, 4) AS INT)), 0) + 1
                        FROM dbo.LegalTramitesPublicos WITH (UPDLOCK, HOLDLOCK)
                        WHERE CodigoInterno LIKE @Prefijo + '%'", con, tx))
                    {
                        cmdSeq.Parameters.AddWithValue("@Prefijo", prefijo);
                        siguiente = Convert.ToInt32(cmdSeq.ExecuteScalar());
                    }
                    codigoInterno = prefijo + siguiente.ToString("0000");

                    string sql = @"
                        INSERT INTO dbo.LegalTramitesPublicos
                        (CodigoInterno, NumeroIngreso, FechaPresentacion, Entidad, EntidadDetalle, Pais, SociedadCliente, AsuntoTramite,
                         Estado, UltimaActuacion, FechaUltimaActuacion, DocumentosPresentados, SiguienteGestion,
                         FechaSiguienteGestion, ResponsableInterno, UsuarioRegistro)
                        VALUES
                        (@Cod, @Num, @FPres, @Ent, @EntDet, @Pais, @Soc, @Asunto, @Estado, @Ult, @FUlt, @Docs, @Sig, @FSig, @Resp, @Usuario);
                        SELECT SCOPE_IDENTITY();";
                    using (var cmd = new SqlCommand(sql, con, tx))
                    {
                        cmd.Parameters.AddWithValue("@Cod", codigoInterno);
                        cmd.Parameters.AddWithValue("@Num", string.IsNullOrEmpty(numIngreso) ? (object)DBNull.Value : numIngreso);
                        cmd.Parameters.AddWithValue("@FPres", fechaPres.Value);
                        cmd.Parameters.AddWithValue("@Ent", entidad);
                        cmd.Parameters.AddWithValue("@EntDet", string.IsNullOrEmpty(entDet) ? (object)DBNull.Value : entDet);
                        cmd.Parameters.AddWithValue("@Pais", pais);
                        cmd.Parameters.AddWithValue("@Soc", string.IsNullOrEmpty(soc) ? (object)DBNull.Value : soc);
                        cmd.Parameters.AddWithValue("@Asunto", asunto);
                        cmd.Parameters.AddWithValue("@Estado", estado);
                        cmd.Parameters.AddWithValue("@Ult", ultAct);
                        cmd.Parameters.AddWithValue("@FUlt", fechaUlt.Value);
                        cmd.Parameters.AddWithValue("@Docs", string.IsNullOrEmpty(docs) ? (object)DBNull.Value : docs);
                        cmd.Parameters.AddWithValue("@Sig", sigGest);
                        cmd.Parameters.AddWithValue("@FSig", (object)fechaSig ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Resp", string.IsNullOrEmpty(resp) ? (object)DBNull.Value : resp);
                        cmd.Parameters.AddWithValue("@Usuario", usuario);
                        id = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var cmdAct = new SqlCommand(@"
                        INSERT INTO dbo.LegalTramiteActuaciones
                        (TramiteId, FechaActuacion, EstadoEnActuacion, DescripcionActuacion, DocumentosPresentados, SiguienteGestion, UsuarioRegistro)
                        VALUES (@Id, @FUlt, @Estado, @Ult, @Docs, @Sig, @Usuario)", con, tx))
                    {
                        cmdAct.Parameters.AddWithValue("@Id", id);
                        cmdAct.Parameters.AddWithValue("@FUlt", fechaUlt.Value);
                        cmdAct.Parameters.AddWithValue("@Estado", estado);
                        cmdAct.Parameters.AddWithValue("@Ult", ultAct);
                        cmdAct.Parameters.AddWithValue("@Docs", string.IsNullOrEmpty(docs) ? (object)DBNull.Value : docs);
                        cmdAct.Parameters.AddWithValue("@Sig", sigGest);
                        cmdAct.Parameters.AddWithValue("@Usuario", usuario);
                        cmdAct.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }
            else
            {
                string sql = @"
                    UPDATE dbo.LegalTramitesPublicos
                    SET NumeroIngreso = @Num, FechaPresentacion = @FPres, Entidad = @Ent, EntidadDetalle = @EntDet,
                        Pais = @Pais, SociedadCliente = @Soc, AsuntoTramite = @Asunto, Estado = @Estado,
                        UltimaActuacion = @Ult, FechaUltimaActuacion = @FUlt, DocumentosPresentados = @Docs,
                        SiguienteGestion = @Sig, FechaSiguienteGestion = @FSig, ResponsableInterno = @Resp,
                        UsuarioActualizacion = @Usuario, FechaActualizacion = DATEADD(hour, -5, GETUTCDATE())
                    WHERE TramiteId = @Id";
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.Parameters.AddWithValue("@Num", string.IsNullOrEmpty(numIngreso) ? (object)DBNull.Value : numIngreso);
                    cmd.Parameters.AddWithValue("@FPres", fechaPres.Value);
                    cmd.Parameters.AddWithValue("@Ent", entidad);
                    cmd.Parameters.AddWithValue("@EntDet", string.IsNullOrEmpty(entDet) ? (object)DBNull.Value : entDet);
                    cmd.Parameters.AddWithValue("@Pais", pais);
                    cmd.Parameters.AddWithValue("@Soc", string.IsNullOrEmpty(soc) ? (object)DBNull.Value : soc);
                    cmd.Parameters.AddWithValue("@Asunto", asunto);
                    cmd.Parameters.AddWithValue("@Estado", estado);
                    cmd.Parameters.AddWithValue("@Ult", ultAct);
                    cmd.Parameters.AddWithValue("@FUlt", fechaUlt.Value);
                    cmd.Parameters.AddWithValue("@Docs", string.IsNullOrEmpty(docs) ? (object)DBNull.Value : docs);
                    cmd.Parameters.AddWithValue("@Sig", sigGest);
                    cmd.Parameters.AddWithValue("@FSig", (object)fechaSig ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Resp", string.IsNullOrEmpty(resp) ? (object)DBNull.Value : resp);
                    cmd.Parameters.AddWithValue("@Usuario", usuario);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        WriteJson(c, new { ok = true, tramiteId = id });
    }

    private static void RegistrarActuacion(HttpContext c)
    {
        int tramiteId = 0;
        int.TryParse(c.Request.Form["tramiteId"], out tramiteId);
        string fechaStr = (c.Request.Form["fechaActuacion"] ?? "").Trim();
        string estado = (c.Request.Form["estado"] ?? "EN_TRAMITE").Trim().ToUpperInvariant();
        string desc = (c.Request.Form["descripcionActuacion"] ?? "").Trim();
        string docs = (c.Request.Form["documentosPresentados"] ?? "").Trim();
        string sig = (c.Request.Form["siguienteGestion"] ?? "").Trim();
        string fechaSigStr = (c.Request.Form["fechaSiguienteGestion"] ?? "").Trim();
        string usuario = UsuarioActual(c);

        DateTime fechaAct;
        if (tramiteId <= 0 || string.IsNullOrEmpty(desc) || !DateTime.TryParse(fechaStr, out fechaAct))
        {
            WriteJson(c, new { ok = false, mensaje = "Indica el trámite, la fecha y la descripción de la actuación." }, 400);
            return;
        }

        DateTime fechaSig;
        DateTime? fechaSigVal = DateTime.TryParse(fechaSigStr, out fechaSig) ? (DateTime?)fechaSig : null;

        string archNombre = null;
        string archRuta = null;
        if (c.Request.Files.Count > 0 && c.Request.Files[0] != null && c.Request.Files[0].ContentLength > 0)
        {
            HttpPostedFile f = c.Request.Files[0];
            string dir = CarpetaAdjuntos(c, "Tramites");
            archNombre = Path.GetFileName(f.FileName);
            archRuta = Path.Combine(dir, "tr_" + tramiteId + "_" + DateTime.UtcNow.Ticks + "_" + archNombre);
            f.SaveAs(archRuta);
        }

        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.LegalTramiteActuaciones
                (TramiteId, FechaActuacion, EstadoEnActuacion, DescripcionActuacion, DocumentosPresentados, SiguienteGestion, ArchivoNombre, ArchivoRuta, UsuarioRegistro)
                VALUES (@Id, @Fecha, @Estado, @Desc, @Docs, @Sig, @ANom, @ARut, @Usuario);

                UPDATE dbo.LegalTramitesPublicos
                SET Estado = @Estado,
                    UltimaActuacion = @Desc,
                    FechaUltimaActuacion = @Fecha,
                    DocumentosPresentados = CASE WHEN @Docs IS NOT NULL AND @Docs <> '' THEN @Docs ELSE DocumentosPresentados END,
                    SiguienteGestion = CASE WHEN @Sig IS NOT NULL AND @Sig <> '' THEN @Sig ELSE SiguienteGestion END,
                    FechaSiguienteGestion = ISNULL(@FSig, FechaSiguienteGestion),
                    UsuarioActualizacion = @Usuario,
                    FechaActualizacion = DATEADD(hour, -5, GETUTCDATE())
                WHERE TramiteId = @Id;", con))
            {
                cmd.Parameters.AddWithValue("@Id", tramiteId);
                cmd.Parameters.AddWithValue("@Fecha", fechaAct);
                cmd.Parameters.AddWithValue("@Estado", estado);
                cmd.Parameters.AddWithValue("@Desc", desc);
                cmd.Parameters.AddWithValue("@Docs", string.IsNullOrEmpty(docs) ? (object)DBNull.Value : docs);
                cmd.Parameters.AddWithValue("@Sig", string.IsNullOrEmpty(sig) ? (object)DBNull.Value : sig);
                cmd.Parameters.AddWithValue("@FSig", (object)fechaSigVal ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ANom", (object)archNombre ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ARut", (object)archRuta ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@Usuario", usuario);
                cmd.ExecuteNonQuery();
            }
        }

        WriteJson(c, new { ok = true });
    }

    private static void ListarActuaciones(HttpContext c)
    {
        int tramiteId = 0;
        int.TryParse(c.Request["tramiteId"], out tramiteId);
        var lista = new List<Dictionary<string, object>>();
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmd = new SqlCommand(@"
                SELECT ActuacionId, FechaActuacion, EstadoEnActuacion, DescripcionActuacion, DocumentosPresentados, SiguienteGestion, ArchivoNombre, UsuarioRegistro
                FROM dbo.LegalTramiteActuaciones
                WHERE TramiteId = @Id
                ORDER BY FechaActuacion DESC, ActuacionId DESC", con))
            {
                cmd.Parameters.AddWithValue("@Id", tramiteId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        lista.Add(new Dictionary<string, object> {
                            { "actuacionId", Convert.ToInt32(r["ActuacionId"]) },
                            { "fechaActuacion", Convert.ToDateTime(r["FechaActuacion"]).ToString("yyyy-MM-dd") },
                            { "estado", r["EstadoEnActuacion"] == DBNull.Value ? "" : Convert.ToString(r["EstadoEnActuacion"]) },
                            { "descripcion", Convert.ToString(r["DescripcionActuacion"]) },
                            { "documentos", r["DocumentosPresentados"] == DBNull.Value ? "" : Convert.ToString(r["DocumentosPresentados"]) },
                            { "siguienteGestion", r["SiguienteGestion"] == DBNull.Value ? "" : Convert.ToString(r["SiguienteGestion"]) },
                            { "archivoNombre", r["ArchivoNombre"] == DBNull.Value ? "" : Convert.ToString(r["ArchivoNombre"]) },
                            { "usuarioRegistro", Convert.ToString(r["UsuarioRegistro"]) }
                        });
                    }
                }
            }
        }
        WriteJson(c, new { ok = true, actuaciones = lista });
    }

    private static void DescargarDocumentoActuacion(HttpContext c)
    {
        int actId = 0;
        int.TryParse(c.Request["actuacionId"], out actId);
        using (var con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            using (var cmd = new SqlCommand("SELECT ArchivoNombre, ArchivoRuta FROM dbo.LegalTramiteActuaciones WHERE ActuacionId = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", actId);
                using (var r = cmd.ExecuteReader())
                {
                    if (!r.Read() || r["ArchivoRuta"] == DBNull.Value) { c.Response.StatusCode = 404; return; }
                    string ruta = Convert.ToString(r["ArchivoRuta"]);
                    string nombre = Convert.ToString(r["ArchivoNombre"]);
                    if (!File.Exists(ruta)) { c.Response.StatusCode = 404; return; }
                    c.Response.ContentType = "application/octet-stream";
                    c.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre.Replace("\"", "") + "\"");
                    c.Response.TransmitFile(ruta);
                }
            }
        }
    }
}
