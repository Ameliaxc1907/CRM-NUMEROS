using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using System.Xml;

namespace AspxMvc.Legal
{
    public sealed class ContratoOperacion : IHttpHandler, IReadOnlySessionState
    {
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

        private static void AsegurarTablas(SqlConnection con)
        {
            using (SqlCommand cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalContratos', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalContratos (
                        ContratoId               INT IDENTITY(1,1) PRIMARY KEY,
                        CodigoContrato           NVARCHAR(30) NOT NULL,
                        Titulo                   NVARCHAR(250) NOT NULL,
                        ExpedienteId             INT NULL,
                        ClienteNombre            NVARCHAR(200) NULL,
                        Ambito                   NVARCHAR(30) NOT NULL DEFAULT 'LOCAL',
                        Pais                     NVARCHAR(80) NOT NULL DEFAULT 'Ecuador',
                        EtapaActual              NVARCHAR(40) NOT NULL DEFAULT 'ELABORACION',
                        QuienLoTiene             NVARCHAR(150) NOT NULL DEFAULT 'Área Legal',
                        DesdeCuando              DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE()),
                        AbogadaResponsable       NVARCHAR(120) NULL,
                        AprobadoPorPrincipal     NVARCHAR(120) NULL,
                        FechaAprobacionPrincipal DATETIME NULL,
                        AprobacionGerencia       NVARCHAR(200) NULL,
                        TipoFirma                NVARCHAR(30) NULL,
                        ValidacionFirma          NVARCHAR(250) NULL,
                        FechaFirma               DATETIME NULL,
                        FechaVencimiento         DATE NULL,
                        FechaRenovacion          DATE NULL,
                        ContratoPadreId          INT NULL,
                        GrupoContrata            NVARCHAR(150) NULL,
                        LeyAplicable             NVARCHAR(150) NULL,
                        JurisdiccionArbitraje    NVARCHAR(150) NULL,
                        IdiomaPrevalece          NVARCHAR(80) NULL,
                        Moneda                   NVARCHAR(40) NULL,
                        ImpuestosRetenciones     NVARCHAR(250) NULL,
                        RequisitosFirma          NVARCHAR(250) NULL,
                        FechaCreacion            DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                    );
                END
                IF OBJECT_ID('dbo.LegalContratoVersiones', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalContratoVersiones (
                        VersionId      INT IDENTITY(1,1) PRIMARY KEY,
                        ContratoId     INT NOT NULL,
                        NumeroVersion  NVARCHAR(20) NOT NULL,
                        NombreArchivo  NVARCHAR(260) NOT NULL,
                        ContentType    NVARCHAR(120) NOT NULL,
                        TamanoBytes    BIGINT NOT NULL,
                        Contenido      VARBINARY(MAX) NULL,
                        TextoComparar  NVARCHAR(MAX) NULL,
                        Observaciones  NVARCHAR(1000) NULL,
                        RevisadoPor    NVARCHAR(150) NULL,
                        EnviadoA       NVARCHAR(250) NULL,
                        FechaEnvio     DATETIME NULL,
                        EsFinalFirmada BIT NOT NULL DEFAULT 0,
                        Bloqueada      BIT NOT NULL DEFAULT 0,
                        SubidoPor      NVARCHAR(120) NOT NULL,
                        FechaSubida    DATETIME NOT NULL DEFAULT DATEADD(hour, -5, GETUTCDATE())
                    );
                    CREATE INDEX IX_LegalContratoVersiones_ContratoId ON dbo.LegalContratoVersiones (ContratoId);
                END
                IF COL_LENGTH('dbo.LegalContratoVersiones','MetodoExtraccion') IS NULL
                    ALTER TABLE dbo.LegalContratoVersiones ADD MetodoExtraccion NVARCHAR(40) NULL;
                IF COL_LENGTH('dbo.LegalContratos','Vigencia') IS NULL
                    ALTER TABLE dbo.LegalContratos ADD Vigencia NVARCHAR(120) NULL;
                IF COL_LENGTH('dbo.LegalContratos','Obligaciones') IS NULL
                    ALTER TABLE dbo.LegalContratos ADD Obligaciones NVARCHAR(1000) NULL;
                IF COL_LENGTH('dbo.LegalContratos','ResponsableSeguimiento') IS NULL
                    ALTER TABLE dbo.LegalContratos ADD ResponsableSeguimiento NVARCHAR(150) NULL;
                IF COL_LENGTH('dbo.LegalContratos','RespaldoFirmaArchivo') IS NULL
                    ALTER TABLE dbo.LegalContratos ADD RespaldoFirmaArchivo NVARCHAR(260) NULL;
                IF COL_LENGTH('dbo.LegalContratos','RespaldoFirmaRuta') IS NULL
                    ALTER TABLE dbo.LegalContratos ADD RespaldoFirmaRuta NVARCHAR(500) NULL;", con))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usr, string acc, int regId, string det)
        {
            try
            {
                string ip = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"] ?? ctx.Request.UserHostAddress ?? "";
                using (SqlCommand cmd = new SqlCommand(
                    "INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES (@U, @A, 'LegalContratos', @R, @D, @I, DATEADD(hour, -5, GETUTCDATE()))", con))
                {
                    cmd.Parameters.AddWithValue("@U", usr);
                    cmd.Parameters.AddWithValue("@A", acc);
                    cmd.Parameters.AddWithValue("@R", regId);
                    cmd.Parameters.AddWithValue("@D", det ?? "");
                    cmd.Parameters.AddWithValue("@I", ip);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        private static string ExtraerTextoDocx(byte[] bytes, string nombreArchivo)
        {
            if (bytes == null || bytes.Length == 0) return "";
            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();
            if (ext == ".txt" || ext == ".csv" || ext == ".md")
                return Encoding.UTF8.GetString(bytes);
            if (ext != ".docx") return "";
            try
            {
                using (var ms = new MemoryStream(bytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry == null) return "";
                    using (var s = entry.Open())
                    {
                        var doc = new XmlDocument();
                        doc.Load(s);
                        var nsmgr = new XmlNamespaceManager(doc.NameTable);
                        nsmgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main");
                        var sb = new StringBuilder();
                        var paras = doc.SelectNodes("//w:p", nsmgr);
                        if (paras != null)
                        {
                            foreach (XmlNode p in paras)
                            {
                                var line = new StringBuilder();
                                var ts = p.SelectNodes(".//w:t", nsmgr);
                                if (ts != null) foreach (XmlNode t in ts) line.Append(t.InnerText);
                                if (line.Length > 0) sb.AppendLine(line.ToString());
                            }
                        }
                        return sb.ToString();
                    }
                }
            }
            catch { return ""; }
        }

        private static string Str(Dictionary<string, object> d, string k, string def = "")
        {
            return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]).Trim() : def;
        }

        public void ProcessRequest(HttpContext context)
        {
            var js = new JavaScriptSerializer();
            js.MaxJsonLength = 10485760;

            bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                               (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
            if (!autenticado)
            {
                context.Response.StatusCode = 401;
                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
                return;
            }

            string qAcc = (context.Request.QueryString["accion"] ?? "").Trim().ToLowerInvariant();
            if (qAcc == "descargar")
            {
                int vid = 0;
                int.TryParse(context.Request.QueryString["versionId"], out vid);
                if (vid <= 0) { context.Response.StatusCode = 400; return; }
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT NombreArchivo, ContentType, Contenido FROM dbo.LegalContratoVersiones WHERE VersionId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", vid);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (!r.Read() || r["Contenido"] == DBNull.Value) { context.Response.StatusCode = 404; return; }
                            string nom = Convert.ToString(r["NombreArchivo"]);
                            string ct = Convert.ToString(r["ContentType"]);
                            byte[] bytes = (byte[])r["Contenido"];
                            context.Response.Clear();
                            context.Response.ContentType = string.IsNullOrEmpty(ct) ? "application/octet-stream" : ct;
                            context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nom.Replace("\"", "") + "\"");
                            context.Response.BinaryWrite(bytes);
                            return;
                        }
                    }
                }
            }

            context.Response.ContentType = "application/json; charset=utf-8";
            try
            {
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    if (qAcc == "listar")
                    {
                        var versionesMap = new Dictionary<int, List<object>>();
                        var contratos = new List<object>();
                        DateTime ahoraEc = DateTime.UtcNow.AddHours(-5);
                        using (SqlCommand cmd = new SqlCommand(@"SET NOCOUNT ON;
                            SELECT VersionId, ContratoId, NumeroVersion, NombreArchivo, TamanoBytes, ISNULL(TextoComparar,'') AS TextoComparar, ISNULL(MetodoExtraccion,'') AS MetodoExtraccion, ISNULL(Observaciones,'') AS Observaciones, ISNULL(RevisadoPor,'') AS RevisadoPor, ISNULL(EnviadoA,'') AS EnviadoA, FechaEnvio, EsFinalFirmada, Bloqueada, SubidoPor, FechaSubida FROM dbo.LegalContratoVersiones ORDER BY VersionId DESC;
                            SELECT * FROM dbo.LegalContratos ORDER BY ContratoId DESC;", con))
                        {
                            cmd.CommandTimeout = 10;
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    int cid = Convert.ToInt32(reader["ContratoId"]);
                                    if (!versionesMap.ContainsKey(cid)) versionesMap[cid] = new List<object>();
                                    long b = Convert.ToInt64(reader["TamanoBytes"]);
                                    versionesMap[cid].Add(new
                                    {
                                        versionId = Convert.ToInt32(reader["VersionId"]),
                                        numero = Convert.ToString(reader["NumeroVersion"]),
                                        archivo = Convert.ToString(reader["NombreArchivo"]),
                                        tamano = b >= 1048576 ? (b / 1048576.0).ToString("0.0") + " MB" : (b / 1024.0).ToString("0") + " KB",
                                        textoComparar = Convert.ToString(reader["TextoComparar"]),
                                        metodoExtraccion = Convert.ToString(reader["MetodoExtraccion"]),
                                        observaciones = Convert.ToString(reader["Observaciones"]),
                                        revisadoPor = Convert.ToString(reader["RevisadoPor"]),
                                        enviadoA = Convert.ToString(reader["EnviadoA"]),
                                        fechaEnvio = reader["FechaEnvio"] != DBNull.Value ? Convert.ToDateTime(reader["FechaEnvio"]).ToString("dd/MM/yyyy HH:mm") : "",
                                        esFinalFirmada = Convert.ToBoolean(reader["EsFinalFirmada"]),
                                        bloqueada = Convert.ToBoolean(reader["Bloqueada"]),
                                        subidoPor = Convert.ToString(reader["SubidoPor"]),
                                        fechaSubida = Convert.ToDateTime(reader["FechaSubida"]).ToString("dd/MM/yyyy HH:mm")
                                    });
                                }
                                reader.NextResult();
                                while (reader.Read())
                                {
                                    int cid = Convert.ToInt32(reader["ContratoId"]);
                                    DateTime desde = Convert.ToDateTime(reader["DesdeCuando"]);
                                    int dias = Math.Max(0, (int)Math.Floor((ahoraEc - desde).TotalDays));
                                    contratos.Add(new
                                    {
                                        id = cid,
                                        codigo = Convert.ToString(reader["CodigoContrato"]),
                                        titulo = Convert.ToString(reader["Titulo"]),
                                        cliente = Convert.ToString(reader["ClienteNombre"] ?? ""),
                                        ambito = Convert.ToString(reader["Ambito"]),
                                        pais = Convert.ToString(reader["Pais"]),
                                        etapa = Convert.ToString(reader["EtapaActual"]),
                                        quienLoTiene = Convert.ToString(reader["QuienLoTiene"]),
                                        diasConActual = dias,
                                        responsable = Convert.ToString(reader["AbogadaResponsable"] ?? ""),
                                        aprobadoPor = Convert.ToString(reader["AprobadoPorPrincipal"] ?? ""),
                                        aprobacionGerencia = Convert.ToString(reader["AprobacionGerencia"] ?? ""),
                                        tipoFirma = Convert.ToString(reader["TipoFirma"] ?? ""),
                                        validacionFirma = Convert.ToString(reader["ValidacionFirma"] ?? ""),
                                        fechaVencimiento = reader["FechaVencimiento"] != DBNull.Value ? Convert.ToDateTime(reader["FechaVencimiento"]).ToString("yyyy-MM-dd") : "",
                                        fechaRenovacion = reader["FechaRenovacion"] != DBNull.Value ? Convert.ToDateTime(reader["FechaRenovacion"]).ToString("yyyy-MM-dd") : "",
                                        vigencia = Convert.ToString(reader["Vigencia"] ?? ""),
                                        obligaciones = Convert.ToString(reader["Obligaciones"] ?? ""),
                                        responsableSeguimiento = Convert.ToString(reader["ResponsableSeguimiento"] ?? ""),
                                        respaldoFirmaArchivo = Convert.ToString(reader["RespaldoFirmaArchivo"] ?? ""),
                                        respaldoFirmaRuta = Convert.ToString(reader["RespaldoFirmaRuta"] ?? ""),
                                        contratoPadreId = reader["ContratoPadreId"] != DBNull.Value ? Convert.ToInt32(reader["ContratoPadreId"]) : 0,
                                        grupoContrata = Convert.ToString(reader["GrupoContrata"] ?? ""),
                                        leyAplicable = Convert.ToString(reader["LeyAplicable"] ?? ""),
                                        jurisdiccion = Convert.ToString(reader["JurisdiccionArbitraje"] ?? ""),
                                        idioma = Convert.ToString(reader["IdiomaPrevalece"] ?? ""),
                                        moneda = Convert.ToString(reader["Moneda"] ?? ""),
                                        impuestos = Convert.ToString(reader["ImpuestosRetenciones"] ?? ""),
                                        requisitosFirma = Convert.ToString(reader["RequisitosFirma"] ?? ""),
                                        versiones = versionesMap.ContainsKey(cid) ? versionesMap[cid] : new List<object>()
                                    });
                                }
                            }
                        }
                        context.Response.Write(js.Serialize(new { success = true, items = contratos }));
                        return;
                    }

                    AsegurarTablas(con);

                    // Subida de archivo multipart (crear contrato o subir nueva versión)
                    if (context.Request.ContentType != null && context.Request.ContentType.IndexOf("multipart/form-data", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        string actF = (context.Request.Form["accion"] ?? "version").Trim().ToLowerInvariant();
                        int contratoId = 0;
                        int.TryParse(context.Request.Form["contratoId"], out contratoId);
                        string usr = UsuarioActual(context);

                        if (actF == "validarfirma")
                        {
                            int verIdVal = 0; int.TryParse(context.Request.Form["versionId"], out verIdVal);
                            byte[] pdfBytesVal = null;
                            string nombreVal = "documento.pdf";

                            HttpPostedFile fileVal = context.Request.Files["archivo"];
                            if (fileVal != null && fileVal.ContentLength > 0)
                            {
                                string extV = Path.GetExtension(fileVal.FileName ?? "").ToLowerInvariant();
                                if (extV != ".pdf") throw new InvalidOperationException("Solo se pueden validar archivos .pdf.");
                                nombreVal = Path.GetFileName(fileVal.FileName);
                                using (var ms = new MemoryStream()) { fileVal.InputStream.CopyTo(ms); pdfBytesVal = ms.ToArray(); }
                            }
                            else if (verIdVal > 0)
                            {
                                using (SqlCommand cmdB = new SqlCommand("SELECT NombreArchivo, Contenido FROM dbo.LegalContratoVersiones WHERE VersionId = @V", con))
                                {
                                    cmdB.Parameters.AddWithValue("@V", verIdVal);
                                    using (SqlDataReader rB = cmdB.ExecuteReader())
                                    {
                                        if (!rB.Read() || rB["Contenido"] == DBNull.Value)
                                            throw new InvalidOperationException("No se encontró el archivo de la versión seleccionada.");
                                        nombreVal = Convert.ToString(rB["NombreArchivo"]);
                                        pdfBytesVal = (byte[])rB["Contenido"];
                                    }
                                }
                                if (!nombreVal.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("La versión seleccionada no es un archivo .pdf.");
                            }
                            else
                            {
                                throw new InvalidOperationException("Selecciona una versión PDF o sube un archivo .pdf para validar.");
                            }

                            var vr = AspxMvc.GestionTributaria.PdfFirmaElectronicaValidator.Validar(
                                nombreVal, pdfBytesVal, null, null, context.Server.MapPath("~"));
                            context.Response.Write(js.Serialize(new
                            {
                                success = true,
                                archivo = nombreVal,
                                tieneFirmaDigital = vr.TieneFirmaDigital,
                                integridadValida = vr.IntegridadValida,
                                cadenaConfianzaValida = vr.CadenaConfianzaValida,
                                vigenciaEnFirmaValida = vr.VigenciaEnFirmaValida,
                                estadoRevocacion = vr.EstadoRevocacion,
                                estadoClasificacion = vr.EstadoClasificacion,
                                cantidadFirmas = vr.CantidadFirmas,
                                firmanteNombre = vr.FirmanteNombre,
                                firmanteIdentificacion = vr.FirmanteIdentificacion,
                                entidadCertificadora = vr.EntidadCertificadora,
                                fechaFirma = vr.FechaFirma.HasValue ? vr.FechaFirma.Value.ToString("dd/MM/yyyy HH:mm") : "",
                                resumenValidacion = vr.ResumenValidacion,
                                motivoInvalidez = vr.MotivoInvalidez,
                                hashSha256 = vr.HashSha256,
                                firmas = vr.Firmas.Select(x => new
                                {
                                    indice = x.Indice,
                                    firmanteNombre = x.FirmanteNombre,
                                    firmanteIdentificacion = x.FirmanteIdentificacion,
                                    entidadCertificadora = x.EntidadCertificadora,
                                    integridadValida = x.IntegridadValida,
                                    cadenaConfianzaValida = x.CadenaConfianzaValida,
                                    vigenciaEnFirmaValida = x.VigenciaEnFirmaValida,
                                    estadoRevocacion = x.EstadoRevocacion,
                                    fechaFirma = x.FechaFirma.HasValue ? x.FechaFirma.Value.ToString("dd/MM/yyyy HH:mm") : "",
                                    motivo = x.Motivo
                                }).ToList()
                            }));
                            return;
                        }

                        if (actF == "firmar")
                        {
                            if (contratoId <= 0) throw new InvalidOperationException("Contrato inválido.");
                            int verId = 0; int.TryParse(context.Request.Form["versionId"], out verId);
                            string tipoFirma = (context.Request.Form["tipoFirma"] ?? "ELECTRONICA").Trim().ToUpperInvariant();
                            string modoFirma = (context.Request.Form["modoFirma"] ?? "EXTERNO").Trim().ToUpperInvariant();
                            string validacion = (context.Request.Form["validacionFirma"] ?? "").Trim();
                            string fVenc = (context.Request.Form["fechaVencimiento"] ?? "").Trim();
                            string fRenov = (context.Request.Form["fechaRenovacion"] ?? "").Trim();
                            string vigencia = (context.Request.Form["vigencia"] ?? "").Trim();
                            string obligaciones = (context.Request.Form["obligaciones"] ?? "").Trim();
                            string respSeg = (context.Request.Form["responsableSeguimiento"] ?? "").Trim();
                            string respaldoNombre = "";
                            string respaldoRuta = "";

                            if (tipoFirma == "ELECTRONICA" && modoFirma == "P12")
                            {
                                HttpPostedFile fileP12 = context.Request.Files["certificadoP12"];
                                string p12Pin = context.Request.Form["p12Pin"] ?? "";
                                string razonFirma = (context.Request.Form["razonFirma"] ?? "").Trim();
                                string ubicacionFirma = (context.Request.Form["ubicacionFirma"] ?? "").Trim();
                                string zonasJson = context.Request.Form["zonasFirma"] ?? "[]";

                                if (fileP12 == null || fileP12.ContentLength == 0)
                                    throw new InvalidOperationException("Selecciona tu archivo de certificado electrónico (.p12 o .pfx).");
                                string extP12 = Path.GetExtension(fileP12.FileName ?? "").ToLowerInvariant();
                                if (extP12 != ".p12" && extP12 != ".pfx")
                                    throw new InvalidOperationException("El certificado debe tener extensión .p12 o .pfx.");

                                byte[] p12Bytes;
                                using (var msP = new MemoryStream()) { fileP12.InputStream.CopyTo(msP); p12Bytes = msP.ToArray(); }

                                byte[] pdfOrigenBytes = null;
                                string pdfOrigenNombre = "contrato_firmado.pdf";
                                HttpPostedFile filePdfOpt = context.Request.Files["archivo"];
                                if (filePdfOpt != null && filePdfOpt.ContentLength > 0)
                                {
                                    if (!Path.GetExtension(filePdfOpt.FileName ?? "").Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                                        throw new InvalidOperationException("El documento a firmar debe estar en formato .pdf.");
                                    pdfOrigenNombre = Path.GetFileName(filePdfOpt.FileName);
                                    using (var msPdf = new MemoryStream()) { filePdfOpt.InputStream.CopyTo(msPdf); pdfOrigenBytes = msPdf.ToArray(); }
                                }
                                else if (verId > 0)
                                {
                                    using (SqlCommand cmdB = new SqlCommand("SELECT NombreArchivo, Contenido FROM dbo.LegalContratoVersiones WHERE VersionId = @V AND ContratoId = @C", con))
                                    {
                                        cmdB.Parameters.AddWithValue("@V", verId);
                                        cmdB.Parameters.AddWithValue("@C", contratoId);
                                        using (SqlDataReader rB = cmdB.ExecuteReader())
                                        {
                                            if (!rB.Read() || rB["Contenido"] == DBNull.Value)
                                                throw new InvalidOperationException("No se encontró el archivo de la versión seleccionada.");
                                            pdfOrigenNombre = Convert.ToString(rB["NombreArchivo"]);
                                            pdfOrigenBytes = (byte[])rB["Contenido"];
                                        }
                                    }
                                    if (!pdfOrigenNombre.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                                        throw new InvalidOperationException("La versión seleccionada debe ser .pdf para firmar electrónicamente. Sube o convierte la versión a PDF.");
                                }
                                else
                                {
                                    throw new InvalidOperationException("Selecciona una versión PDF o sube un archivo .pdf para firmar.");
                                }

                                List<ZonaFirmaPdfDto> zonas = null;
                                try { zonas = js.Deserialize<List<ZonaFirmaPdfDto>>(zonasJson); } catch { zonas = new List<ZonaFirmaPdfDto>(); }

                                var firmado = PdfFirmaElectronicaSigner.FirmarPdf(pdfOrigenBytes, p12Bytes, p12Pin, razonFirma, ubicacionFirma, zonas);

                                // Validar el PDF resultante con el validador criptográfico del sistema
                                var valRes = AspxMvc.GestionTributaria.PdfFirmaElectronicaValidator.Validar(
                                    pdfOrigenNombre, firmado.PdfBytes, null, null, context.Server.MapPath("~"));
                                if (!valRes.TieneFirmaDigital || !valRes.IntegridadValida)
                                    throw new InvalidOperationException("La firma generada no superó la verificación de integridad.");

                                string dirRel = "~/Legal/RespaldosFirma";
                                string dirFis = context.Server.MapPath(dirRel);
                                if (!Directory.Exists(dirFis)) Directory.CreateDirectory(dirFis);
                                string basePdf = Path.GetFileNameWithoutExtension(pdfOrigenNombre) + "_FIRMADO.pdf";
                                string diskName = "CTR-" + contratoId + "-" + DateTime.UtcNow.AddHours(-5).ToString("yyyyMMddHHmmss") + "_" + basePdf;
                                File.WriteAllBytes(Path.Combine(dirFis, diskName), firmado.PdfBytes);
                                respaldoNombre = basePdf;
                                respaldoRuta = "RespaldosFirma/" + diskName;

                                // Crear nueva versión final firmada y protegida en el historial
                                int cntVerF = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId = " + contratoId, con).ExecuteScalar());
                                string numVerF = "v" + (cntVerF + 1) + ".0";
                                using (SqlCommand cmdVf = new SqlCommand(@"
                                    INSERT INTO dbo.LegalContratoVersiones (ContratoId, NumeroVersion, NombreArchivo, ContentType, TamanoBytes, Contenido, Observaciones, SubidoPor)
                                    OUTPUT INSERTED.VersionId
                                    VALUES (@C, @Num, @Nom, 'application/pdf', @Tam, @Bin, @Obs, @Usr)", con))
                                {
                                    cmdVf.Parameters.AddWithValue("@C", contratoId);
                                    cmdVf.Parameters.AddWithValue("@Num", numVerF);
                                    cmdVf.Parameters.AddWithValue("@Nom", basePdf);
                                    cmdVf.Parameters.AddWithValue("@Tam", firmado.PdfBytes.LongLength);
                                    cmdVf.Parameters.AddWithValue("@Bin", firmado.PdfBytes);
                                    cmdVf.Parameters.AddWithValue("@Obs", "Firmado electrónicamente (PAdES) por " + firmado.FirmanteNombre);
                                    cmdVf.Parameters.AddWithValue("@Usr", usr);
                                    verId = Convert.ToInt32(cmdVf.ExecuteScalar());
                                }

                                validacion = "FirmaEC/PAdES válida · Firmante: " + firmado.FirmanteNombre +
                                    (string.IsNullOrWhiteSpace(firmado.FirmanteIdentificacion) ? "" : " (" + firmado.FirmanteIdentificacion + ")") +
                                    (string.IsNullOrWhiteSpace(firmado.EntidadCertificadora) ? "" : " · CA: " + firmado.EntidadCertificadora) +
                                    " · " + firmado.FechaFirma.ToString("dd/MM/yyyy HH:mm");
                            }
                            else
                            {
                                HttpPostedFile fileFirma = context.Request.Files["archivo"];
                                if (fileFirma != null && fileFirma.ContentLength > 0)
                                {
                                    string ext = Path.GetExtension(fileFirma.FileName ?? "").ToLowerInvariant();
                                    if (ext != ".pdf") throw new InvalidOperationException("El respaldo de firma debe estar en formato .pdf.");
                                    string dirRel = "~/Legal/RespaldosFirma";
                                    string dirFis = context.Server.MapPath(dirRel);
                                    if (!Directory.Exists(dirFis)) Directory.CreateDirectory(dirFis);
                                    string safeName = Path.GetFileName(fileFirma.FileName);
                                    string diskName = "CTR-" + contratoId + "-" + DateTime.UtcNow.AddHours(-5).ToString("yyyyMMddHHmmss") + "_" + safeName;
                                    string fullPath = Path.Combine(dirFis, diskName);
                                    byte[] bytes;
                                    using (var ms = new MemoryStream()) { fileFirma.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                                    if (tipoFirma == "ELECTRONICA")
                                    {
                                        var valRes = AspxMvc.GestionTributaria.PdfFirmaElectronicaValidator.Validar(
                                            safeName, bytes, null, null, context.Server.MapPath("~"));
                                        if (!valRes.TieneFirmaDigital || !valRes.IntegridadValida ||
                                            valRes.EstadoClasificacion == AspxMvc.GestionTributaria.PdfFirmaElectronicaValidator.EstadoFirmaElectronicaInvalida)
                                        {
                                            string detErr = !string.IsNullOrWhiteSpace(valRes.MotivoInvalidez) ? valRes.MotivoInvalidez : valRes.ResumenValidacion;
                                            throw new InvalidOperationException("El PDF no supera la validación criptográfica de firma electrónica (FirmaEC): " + detErr);
                                        }
                                        string infoCripto = "FirmaEC válida · Firmante: " + (valRes.FirmanteNombre ?? "N/D") +
                                            (string.IsNullOrWhiteSpace(valRes.EntidadCertificadora) ? "" : " · CA: " + valRes.EntidadCertificadora) +
                                            (valRes.FechaFirma.HasValue ? " · " + valRes.FechaFirma.Value.ToString("dd/MM/yyyy HH:mm") : "");
                                        validacion = string.IsNullOrWhiteSpace(validacion) ? infoCripto : (validacion + " | " + infoCripto);
                                    }

                                    File.WriteAllBytes(fullPath, bytes);
                                    respaldoNombre = safeName;
                                    respaldoRuta = "RespaldosFirma/" + diskName;

                                    try
                                    {
                                        object expObj = new SqlCommand("SELECT ExpedienteId FROM dbo.LegalContratos WHERE ContratoId = " + contratoId, con).ExecuteScalar();
                                        int expId = (expObj != null && expObj != DBNull.Value) ? Convert.ToInt32(expObj) : 0;
                                        if (expId > 0)
                                        {
                                            using (SqlCommand cmdDoc = new SqlCommand(@"
                                                IF OBJECT_ID('dbo.LegalDocumentos','U') IS NOT NULL
                                                INSERT INTO dbo.LegalDocumentos (ExpedienteId, NombreArchivo, ContentType, TamanoBytes, Contenido, SubidoPor, FechaSubida)
                                                VALUES (@E, @N, 'application/pdf', @T, @C, @U, DATEADD(hour, -5, GETUTCDATE()))", con))
                                            {
                                                cmdDoc.Parameters.AddWithValue("@E", expId);
                                                cmdDoc.Parameters.AddWithValue("@N", safeName);
                                                cmdDoc.Parameters.AddWithValue("@T", bytes.LongLength);
                                                cmdDoc.Parameters.AddWithValue("@C", bytes);
                                                cmdDoc.Parameters.AddWithValue("@U", usr);
                                                cmdDoc.ExecuteNonQuery();
                                            }
                                        }
                                    }
                                    catch { }
                                }
                            }

                            FirmarContrato(con, context, usr, contratoId, verId, tipoFirma, validacion, fVenc, fRenov, vigencia, obligaciones, respSeg, respaldoNombre, respaldoRuta);
                            context.Response.Write(js.Serialize(new { success = true, contratoId = contratoId, respaldoFirmaRuta = respaldoRuta, validacion = validacion }));
                            return;
                        }

                        if (actF == "crear")
                        {
                            string titulo = (context.Request.Form["titulo"] ?? "").Trim();
                            if (string.IsNullOrWhiteSpace(titulo)) throw new InvalidOperationException("El título del contrato es obligatorio.");
                            string ambito = (context.Request.Form["ambito"] ?? "LOCAL").Trim().ToUpperInvariant();
                            string pais = (context.Request.Form["pais"] ?? "Ecuador").Trim();
                            string cliente = (context.Request.Form["cliente"] ?? "").Trim();
                            string resp = (context.Request.Form["responsable"] ?? usr).Trim();
                            int padreId = 0; int.TryParse(context.Request.Form["contratoPadreId"], out padreId);

                            int nextSeq = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(ContratoId), 0) + 1 FROM dbo.LegalContratos", con).ExecuteScalar());
                            string cod = (padreId > 0 ? "ADD-" : "CTR-") + DateTime.UtcNow.AddHours(-5).Year + "-" + nextSeq.ToString("D3");

                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.LegalContratos
                                    (CodigoContrato, Titulo, ClienteNombre, Ambito, Pais, EtapaActual, QuienLoTiene, AbogadaResponsable, ContratoPadreId,
                                     GrupoContrata, LeyAplicable, JurisdiccionArbitraje, IdiomaPrevalece, Moneda, ImpuestosRetenciones, RequisitosFirma)
                                OUTPUT INSERTED.ContratoId
                                VALUES (@Cod, @Tit, @Cli, @Amb, @Pais, 'ELABORACION', @Quien, @Resp, @Pad, @Grp, @Ley, @Jur, @Idi, @Mon, @Imp, @Req)", con))
                            {
                                cmd.Parameters.AddWithValue("@Cod", cod);
                                cmd.Parameters.AddWithValue("@Tit", titulo);
                                cmd.Parameters.AddWithValue("@Cli", cliente);
                                cmd.Parameters.AddWithValue("@Amb", ambito);
                                cmd.Parameters.AddWithValue("@Pais", pais);
                                cmd.Parameters.AddWithValue("@Quien", resp);
                                cmd.Parameters.AddWithValue("@Resp", resp);
                                cmd.Parameters.AddWithValue("@Pad", padreId > 0 ? (object)padreId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Grp", (context.Request.Form["grupoContrata"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Ley", (context.Request.Form["leyAplicable"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Jur", (context.Request.Form["jurisdiccion"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Idi", (context.Request.Form["idioma"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Mon", (context.Request.Form["moneda"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Imp", (context.Request.Form["impuestos"] ?? "").Trim());
                                cmd.Parameters.AddWithValue("@Req", (context.Request.Form["requisitosFirma"] ?? "").Trim());
                                contratoId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            RegistrarAuditoria(con, context, usr, "CREAR", contratoId, cod + " · " + titulo);
                        }

                        if (contratoId <= 0) throw new InvalidOperationException("Contrato inválido.");

                        bool tieneFinal = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId = " + contratoId + " AND EsFinalFirmada = 1", con).ExecuteScalar()) > 0;
                        if (tieneFinal) throw new InvalidOperationException("Este contrato ya tiene una versión final firmada y protegida contra cambios. Crea una Adenda.");

                        if (context.Request.Files != null && context.Request.Files.Count > 0 && context.Request.Files[0].ContentLength > 0)
                        {
                            HttpPostedFile f = context.Request.Files[0];
                            if (f.ContentLength > 15 * 1024 * 1024) throw new InvalidOperationException("El archivo supera 15 MB.");
                            byte[] bytes;
                            using (var ms = new MemoryStream()) { f.InputStream.CopyTo(ms); bytes = ms.ToArray(); }

                            int cntVer = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId = " + contratoId, con).ExecuteScalar());
                            string numVer = (context.Request.Form["numeroVersion"] ?? "").Trim();
                            if (string.IsNullOrWhiteSpace(numVer)) numVer = "v" + (cntVer + 1) + ".0";

                            using (SqlCommand cmdV = new SqlCommand(@"
                                INSERT INTO dbo.LegalContratoVersiones (ContratoId, NumeroVersion, NombreArchivo, ContentType, TamanoBytes, Contenido, TextoComparar, MetodoExtraccion, Observaciones, RevisadoPor, SubidoPor)
                                VALUES (@C, @Num, @Nom, @Ct, @Tam, @Bin, @Txt, @Met, @Obs, @Rev, @Usr)", con))
                            {
                                cmdV.Parameters.AddWithValue("@C", contratoId);
                                cmdV.Parameters.AddWithValue("@Num", numVer);
                                cmdV.Parameters.AddWithValue("@Nom", Path.GetFileName(f.FileName));
                                cmdV.Parameters.AddWithValue("@Ct", f.ContentType ?? "application/octet-stream");
                                cmdV.Parameters.AddWithValue("@Tam", bytes.Length);
                                cmdV.Parameters.AddWithValue("@Bin", bytes);
                                string txtComp = (context.Request.Form["textoComparar"] ?? "").Trim();
                                string metExt = (context.Request.Form["metodoExtraccion"] ?? "").Trim();
                                if (string.IsNullOrEmpty(txtComp))
                                {
                                    txtComp = ExtraerTextoDocx(bytes, f.FileName);
                                    if (!string.IsNullOrEmpty(txtComp) && string.IsNullOrEmpty(metExt))
                                        metExt = Path.GetExtension(f.FileName).Equals(".docx", StringComparison.OrdinalIgnoreCase) ? "DOCX" : "TXT";
                                }
                                cmdV.Parameters.AddWithValue("@Txt", txtComp);
                                cmdV.Parameters.AddWithValue("@Met", metExt);
                                cmdV.Parameters.AddWithValue("@Obs", (context.Request.Form["observaciones"] ?? "").Trim());
                                cmdV.Parameters.AddWithValue("@Rev", (context.Request.Form["revisadoPor"] ?? "").Trim());
                                cmdV.Parameters.AddWithValue("@Usr", usr);
                                cmdV.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(con, context, usr, "NUEVA_VERSION", contratoId, numVer + " · " + Path.GetFileName(f.FileName));
                        }
                        context.Response.Write(js.Serialize(new { success = true, contratoId = contratoId }));
                        return;
                    }

                    // Operaciones JSON: avanzarEtapa, firmar
                    string body;
                    using (var sr = new StreamReader(context.Request.InputStream)) body = sr.ReadToEnd();
                    var data = js.Deserialize<Dictionary<string, object>>(body);
                    string accion = Str(data, "accion").ToLowerInvariant();
                    int cidJson = 0; int.TryParse(Str(data, "contratoId"), out cidJson);
                    string usuario = UsuarioActual(context);
                    if (cidJson <= 0) throw new InvalidOperationException("Contrato inválido.");

                    if (accion == "editarficha")
                    {
                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE dbo.LegalContratos
                            SET GrupoContrata = @Grp, LeyAplicable = @Ley, JurisdiccionArbitraje = @Jur,
                                IdiomaPrevalece = @Idi, Moneda = @Mon, ImpuestosRetenciones = @Imp, RequisitosFirma = @Req
                            WHERE ContratoId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Grp", Str(data, "grupoContrata"));
                            cmd.Parameters.AddWithValue("@Ley", Str(data, "leyAplicable"));
                            cmd.Parameters.AddWithValue("@Jur", Str(data, "jurisdiccion"));
                            cmd.Parameters.AddWithValue("@Idi", Str(data, "idioma"));
                            cmd.Parameters.AddWithValue("@Mon", Str(data, "moneda"));
                            cmd.Parameters.AddWithValue("@Imp", Str(data, "impuestos"));
                            cmd.Parameters.AddWithValue("@Req", Str(data, "requisitosFirma"));
                            cmd.Parameters.AddWithValue("@Id", cidJson);
                            cmd.ExecuteNonQuery();
                        }
                        RegistrarAuditoria(con, context, usuario, "EDITAR_FICHA_INTL", cidJson, Str(data, "leyAplicable"));
                        context.Response.Write(js.Serialize(new { success = true }));
                        return;
                    }

                    if (accion == "recuperar")
                    {
                        int verId = 0; int.TryParse(Str(data, "versionId"), out verId);
                        if (verId <= 0) throw new InvalidOperationException("Versión inválida.");
                        bool tieneFinal = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId = " + cidJson + " AND EsFinalFirmada = 1", con).ExecuteScalar()) > 0;
                        if (tieneFinal) throw new InvalidOperationException("El contrato ya tiene una versión final firmada y protegida.");

                        int cntVer = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId = " + cidJson, con).ExecuteScalar());
                        string nuevaVer = "v" + (cntVer + 1) + ".0";
                        using (SqlCommand cmdRec = new SqlCommand(@"
                            INSERT INTO dbo.LegalContratoVersiones (ContratoId, NumeroVersion, NombreArchivo, ContentType, TamanoBytes, Contenido, TextoComparar, MetodoExtraccion, Observaciones, SubidoPor)
                            SELECT ContratoId, @Num, NombreArchivo, ContentType, TamanoBytes, Contenido, TextoComparar, MetodoExtraccion, N'Recuperada desde ' + NumeroVersion, @Usr
                            FROM dbo.LegalContratoVersiones WHERE VersionId = @V AND ContratoId = @C", con))
                        {
                            cmdRec.Parameters.AddWithValue("@Num", nuevaVer);
                            cmdRec.Parameters.AddWithValue("@Usr", usuario);
                            cmdRec.Parameters.AddWithValue("@V", verId);
                            cmdRec.Parameters.AddWithValue("@C", cidJson);
                            if (cmdRec.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la versión a recuperar.");
                        }
                        RegistrarAuditoria(con, context, usuario, "RECUPERAR_VERSION", cidJson, "Nueva " + nuevaVer + " desde versión #" + verId);
                        context.Response.Write(js.Serialize(new { success = true, numero = nuevaVer }));
                        return;
                    }

                    if (accion == "avanzaretapa")
                    {
                        string etapa = Str(data, "etapa", "REVISION_INTERNA").ToUpperInvariant();
                        string quien = Str(data, "quienLoTiene", usuario);
                        string enviadoA = Str(data, "enviadoA", "");
                        int verId = 0; int.TryParse(Str(data, "versionId"), out verId);

                        if (etapa == "ENVIADO")
                        {
                            bool aprob = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratos WHERE ContratoId = " + cidJson + " AND AprobadoPorPrincipal IS NOT NULL AND LTRIM(RTRIM(AprobadoPorPrincipal)) <> ''", con).ExecuteScalar()) > 0;
                            if (!aprob && Str(data, "aprobarPrincipal") != "1")
                                throw new InvalidOperationException("Requiere aprobación de la abogada principal antes de enviarlo fuera de la firma.");
                        }

                        string extraSql = "";
                        if (Str(data, "aprobarPrincipal") == "1")
                            extraSql += ", AprobadoPorPrincipal = @Usr, FechaAprobacionPrincipal = DATEADD(hour, -5, GETUTCDATE())";
                        if (!string.IsNullOrWhiteSpace(Str(data, "aprobacionGerencia")))
                            extraSql += ", AprobacionGerencia = @Ger";

                        using (SqlCommand cmd = new SqlCommand(
                            "UPDATE dbo.LegalContratos SET EtapaActual = @Et, QuienLoTiene = @Qu, DesdeCuando = DATEADD(hour, -5, GETUTCDATE())" + extraSql + " WHERE ContratoId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Et", etapa);
                            cmd.Parameters.AddWithValue("@Qu", quien);
                            cmd.Parameters.AddWithValue("@Usr", usuario);
                            cmd.Parameters.AddWithValue("@Ger", Str(data, "aprobacionGerencia"));
                            cmd.Parameters.AddWithValue("@Id", cidJson);
                            cmd.ExecuteNonQuery();
                        }
                        if (!string.IsNullOrWhiteSpace(enviadoA) && verId > 0)
                        {
                            using (SqlCommand cmdE = new SqlCommand("UPDATE dbo.LegalContratoVersiones SET EnviadoA = @Env, FechaEnvio = DATEADD(hour, -5, GETUTCDATE()) WHERE VersionId = @V", con))
                            {
                                cmdE.Parameters.AddWithValue("@Env", enviadoA);
                                cmdE.Parameters.AddWithValue("@V", verId);
                                cmdE.ExecuteNonQuery();
                            }
                        }
                        RegistrarAuditoria(con, context, usuario, "ETAPA_CONTRATO", cidJson, etapa + " · " + quien);
                        context.Response.Write(js.Serialize(new { success = true }));
                        return;
                    }

                    if (accion == "firmar")
                    {
                        int verId = 0; int.TryParse(Str(data, "versionId"), out verId);
                        FirmarContrato(con, context, usuario, cidJson, verId,
                            Str(data, "tipoFirma", "ELECTRONICA").ToUpperInvariant(),
                            Str(data, "validacionFirma", ""), Str(data, "fechaVencimiento", ""),
                            Str(data, "fechaRenovacion", ""), Str(data, "vigencia", ""),
                            Str(data, "obligaciones", ""), Str(data, "responsableSeguimiento", ""), "", "");
                        context.Response.Write(js.Serialize(new { success = true }));
                        return;
                    }

                    throw new InvalidOperationException("Acción no reconocida.");
                }
            }
            catch (InvalidOperationException ex)
            {
                context.Response.StatusCode = 400;
                context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Operacion de contratos interrumpida ({0}).", ex.GetType().Name);
                context.Response.StatusCode = 500;
                context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar el contrato." }));
            }
        }

        private static void FirmarContrato(SqlConnection con, HttpContext context, string usuario, int cidJson, int verId,
            string tipoFirma, string validacion, string fVenc, string fRenov, string vigencia, string obligaciones, string respSeg,
            string respaldoNombre, string respaldoRuta)
        {
            if (verId <= 0) throw new InvalidOperationException("Selecciona la versión final definitiva a firmar.");
            if (string.IsNullOrWhiteSpace(tipoFirma)) throw new InvalidOperationException("Selecciona el tipo de firma.");
            if (string.IsNullOrWhiteSpace(vigencia)) throw new InvalidOperationException("Ingresa la vigencia del contrato (ej. 12 meses o Indefinida).");
            if (string.IsNullOrWhiteSpace(respSeg)) throw new InvalidOperationException("Selecciona el responsable de seguimiento.");
            if (tipoFirma == "ELECTRONICA" && string.IsNullOrWhiteSpace(validacion) && string.IsNullOrWhiteSpace(respaldoRuta))
                throw new InvalidOperationException("Para firma electrónica adjunta el .pdf firmado/comprobante FirmaEC o ingresa la validación.");

            DateTime hoyEc = DateTime.UtcNow.AddHours(-5).Date;
            bool esIndefinida = vigencia.IndexOf("indefinida", StringComparison.OrdinalIgnoreCase) >= 0;
            DateTime dvParsed = default(DateTime);
            bool hasFv = DateTime.TryParse(fVenc, out dvParsed);
            if (!esIndefinida)
            {
                if (!hasFv || dvParsed.Date <= hoyEc)
                    throw new InvalidOperationException("Para contratos con vigencia definida, la fecha de vencimiento es obligatoria y debe ser posterior a hoy.");
            }
            DateTime drParsed = default(DateTime);
            bool hasFr = !string.IsNullOrWhiteSpace(fRenov) && DateTime.TryParse(fRenov, out drParsed);
            if (!string.IsNullOrWhiteSpace(fRenov) && !hasFr)
                throw new InvalidOperationException("La fecha de renovación / preaviso no es válida.");
            if (hasFr && hasFv && drParsed.Date > dvParsed.Date)
                throw new InvalidOperationException("La fecha de renovación / preaviso debe ser anterior o igual a la fecha de vencimiento.");

            using (SqlCommand cmdU1 = new SqlCommand("UPDATE dbo.LegalContratoVersiones SET EsFinalFirmada = 1, Bloqueada = 1 WHERE VersionId = @V AND ContratoId = @C", con))
            {
                cmdU1.Parameters.AddWithValue("@V", verId);
                cmdU1.Parameters.AddWithValue("@C", cidJson);
                cmdU1.ExecuteNonQuery();
            }
            using (SqlCommand cmdU2 = new SqlCommand(@"
                UPDATE dbo.LegalContratos
                SET EtapaActual = 'VIGENTE', QuienLoTiene = 'Archivo Firmado', DesdeCuando = DATEADD(hour, -5, GETUTCDATE()),
                    TipoFirma = @Tf, ValidacionFirma = @Val, FechaFirma = DATEADD(hour, -5, GETUTCDATE()),
                    FechaVencimiento = @Fv, FechaRenovacion = @Fr,
                    Vigencia = @Vig, Obligaciones = @Obl, ResponsableSeguimiento = @Rseg,
                    RespaldoFirmaArchivo = COALESCE(NULLIF(@Rfa,''), RespaldoFirmaArchivo),
                    RespaldoFirmaRuta = COALESCE(NULLIF(@Rfr,''), RespaldoFirmaRuta)
                WHERE ContratoId = @C", con))
            {
                cmdU2.Parameters.AddWithValue("@Tf", tipoFirma);
                cmdU2.Parameters.AddWithValue("@Val", validacion);
                DateTime dv; cmdU2.Parameters.AddWithValue("@Fv", DateTime.TryParse(fVenc, out dv) ? (object)dv : DBNull.Value);
                DateTime dr; cmdU2.Parameters.AddWithValue("@Fr", DateTime.TryParse(fRenov, out dr) ? (object)dr : DBNull.Value);
                cmdU2.Parameters.AddWithValue("@Vig", string.IsNullOrEmpty(vigencia) ? (object)DBNull.Value : vigencia);
                cmdU2.Parameters.AddWithValue("@Obl", string.IsNullOrEmpty(obligaciones) ? (object)DBNull.Value : obligaciones);
                cmdU2.Parameters.AddWithValue("@Rseg", string.IsNullOrEmpty(respSeg) ? (object)DBNull.Value : respSeg);
                cmdU2.Parameters.AddWithValue("@Rfa", respaldoNombre ?? "");
                cmdU2.Parameters.AddWithValue("@Rfr", respaldoRuta ?? "");
                cmdU2.Parameters.AddWithValue("@C", cidJson);
                cmdU2.ExecuteNonQuery();
            }
            RegistrarAuditoria(con, context, usuario, "FIRMAR_CONTRATO", cidJson, tipoFirma + (string.IsNullOrEmpty(validacion) ? "" : " · " + validacion));
            DateTime dvCal;
            bool hasFecha = DateTime.TryParse(fVenc, out dvCal);
            if (!hasFecha) DateTime.TryParse(fRenov, out dvCal);
            if (hasFecha || !string.IsNullOrWhiteSpace(obligaciones) || !string.IsNullOrWhiteSpace(respSeg))
            {
                try
                {
                    DateTime fechaTarea = (dvCal != default(DateTime)) ? dvCal : DateTime.UtcNow.AddHours(-5).Date.AddDays(30);
                    string descTarea = string.IsNullOrWhiteSpace(obligaciones) ? "" : ("Obligaciones: " + obligaciones);
                    using (SqlCommand cmdT = new SqlCommand(@"
                        IF OBJECT_ID('dbo.LegalTareas','U') IS NOT NULL
                        INSERT INTO dbo.LegalTareas (Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, SiguienteAccion, UsuarioRegistro)
                        SELECT N'Seguimiento contrato: ' + CodigoContrato, LTRIM(RTRIM(Titulo + CASE WHEN @Desc <> '' THEN CHAR(10) + @Desc ELSE '' END)),
                               COALESCE(NULLIF(@Rseg,''), NULLIF(AbogadaResponsable,''), @U), 'ALTA', 'PENDIENTE', 0, @F,
                               N'Verificar vigencia, renovación y obligaciones del contrato', @U
                        FROM dbo.LegalContratos WHERE ContratoId = @C", con))
                    {
                        cmdT.Parameters.AddWithValue("@U", usuario);
                        cmdT.Parameters.AddWithValue("@Rseg", respSeg ?? "");
                        cmdT.Parameters.AddWithValue("@Desc", descTarea);
                        cmdT.Parameters.AddWithValue("@F", fechaTarea);
                        cmdT.Parameters.AddWithValue("@C", cidJson);
                        cmdT.ExecuteNonQuery();
                    }

                    using (SqlCommand cmdObl = new SqlCommand(@"
                        IF OBJECT_ID('dbo.LegalMatrizObligaciones','U') IS NOT NULL
                        INSERT INTO dbo.LegalMatrizObligaciones
                            (Pais, Materia, TituloObligacion, FundamentoNormativo, Autoridad, Periodicidad, FechaVencimiento,
                             ProfesionalLocal, Estado, Validada, Observaciones, UsuarioRegistro)
                        SELECT
                            COALESCE(NULLIF(Pais,''), N'Ecuador'),
                            N'Contractual',
                            LEFT(N'Obligaciones contrato ' + CodigoContrato + N': ' + Titulo, 250),
                            LEFT(N'Contrato ' + CodigoContrato + N' (' + ISNULL(LeyAplicable, N'Régimen contractual') + N')', 500),
                            LEFT(COALESCE(NULLIF(Contraparte,''), N'Partes contratantes'), 180),
                            CASE WHEN FechaRenovacion IS NOT NULL THEN N'ANUAL' ELSE N'UNICA' END,
                            COALESCE(FechaRenovacion, FechaVencimiento),
                            LEFT(COALESCE(NULLIF(ProfesionalPais,''), NULLIF(@Rseg,''), NULLIF(AbogadaResponsable,''), @U), 180),
                            N'PENDIENTE_VALIDACION',
                            0,
                            LEFT(NULLIF(@ObsObl,''), 1000),
                            @U
                        FROM dbo.LegalContratos c
                        WHERE c.ContratoId = @C
                          AND NOT EXISTS (
                              SELECT 1 FROM dbo.LegalMatrizObligaciones m
                              WHERE m.FundamentoNormativo LIKE N'Contrato ' + c.CodigoContrato + N' (%'
                          )", con))
                    {
                        cmdObl.Parameters.AddWithValue("@U", usuario);
                        cmdObl.Parameters.AddWithValue("@Rseg", respSeg ?? "");
                        cmdObl.Parameters.AddWithValue("@ObsObl", obligaciones ?? "");
                        cmdObl.Parameters.AddWithValue("@C", cidJson);
                        cmdObl.ExecuteNonQuery();
                    }
                }
                catch { }
            }
        }
    }
}
