using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.UI;

namespace AspxMvc.Legal
{
    public partial class Calendario : Page
    {
        private static bool _esquemaInicializado = false;

        protected string JsonInicial = "{}";

        protected override void OnPreInit(EventArgs e)
        {
            if (Session != null) Session["modulo"] = "LEGAL";
            base.OnPreInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            string op = (Request["op"] ?? "").Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(op))
            {
                ProcesarOperacion(op);
                return;
            }

            try
            {
                AspxMvc.Legal.Datos.NotionSyncService.ImportarDesdeNotionSiCorresponde(15, 4000);
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarEsquemaYSemilla(con);
                    JsonInicial = new JavaScriptSerializer().Serialize(ObtenerPayloadCompleto(con));
                }
            }
            catch (Exception ex)
            {
                JsonInicial = new JavaScriptSerializer().Serialize(new { success = false, error = ex.Message });
            }
        }

        private void ProcesarOperacion(string op)
        {
            var js = new JavaScriptSerializer();

            Response.TrySkipIisCustomErrors = true;
            Response.SuppressFormsAuthenticationRedirect = true;
            string tokenProgramado = ConfigurationManager.AppSettings["Legal:Calendario:TokenResumenDiario"];
            bool tokenCronValido = op == "enviar_resumen_diario" &&
                !string.IsNullOrWhiteSpace(tokenProgramado) &&
                string.Equals(Request.Headers["X-Legal-Job-Token"], tokenProgramado, StringComparison.Ordinal);
            bool autenticado = tokenCronValido ||
                               (Context.User != null && Context.User.Identity != null && Context.User.Identity.IsAuthenticated) ||
                               (Session != null && (Session["userName"] != null || Session["usuario"] != null));
            if (!autenticado)
            {
                Response.Clear();
                Response.ContentType = "application/json; charset=utf-8";
                Response.StatusCode = 401;
                Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
                Response.End();
                return;
            }

            try
            {
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarEsquemaYSemilla(con);

                    if (op == "descargar_ics")
                    {
                        DescargarIcsEvento(con);
                        return;
                    }

                    if (op == "descargar_evidencia")
                    {
                        DescargarEvidenciaEvento(con);
                        return;
                    }

                    Response.Clear();
                    Response.ContentType = "application/json; charset=utf-8";

                    if (op == "listar")
                    {
                        int anioReq = 0;
                        int.TryParse(Request["anio"], out anioReq);
                        if (anioReq < 2000 || anioReq > 2050) anioReq = DateTime.Today.Year;
                        AsegurarFeriadosAutomaticos(con, anioReq, js);
                        Response.Write(js.Serialize(ObtenerPayloadCompleto(con)));
                        Response.End();
                        return;
                    }

                    if (op == "asegurar_feriados")
                    {
                        int anioReq = 0;
                        int.TryParse(Request["anio"], out anioReq);
                        if (anioReq >= 2000 && anioReq <= 2050)
                            AsegurarFeriadosAutomaticos(con, anioReq, js);
                        Response.Write(js.Serialize(ObtenerPayloadCompleto(con)));
                        Response.End();
                        return;
                    }

                    if (op == "enviar_resumen_diario")
                    {
                        Response.Write(js.Serialize(EnviarResumenDiarioAlertas(con)));
                        Response.End();
                        return;
                    }

                    var data = LeerParametrosRequest(js);

                    if (op == "generar_enlace_reunion")
                    {
                        Response.Write(js.Serialize(GenerarEnlaceVideoCorporativo(con, data, js)));
                        Response.End();
                        return;
                    }

                    if (op == "guardar_correo_responsable")
                    {
                        int idResp = IntVal(data, "responsableId");
                        string correo = Str(data, "correo");
                        if (idResp <= 0) throw new InvalidOperationException("Responsable inválido.");
                        if (!string.IsNullOrEmpty(correo) && !Regex.IsMatch(correo, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
                            throw new InvalidOperationException("Ingresa un correo electrónico válido.");
                        using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalResponsables SET Correo = @Cor WHERE ResponsableId = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Cor", string.IsNullOrEmpty(correo) ? (object)DBNull.Value : correo);
                            cmd.Parameters.AddWithValue("@Id", idResp);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "guardar_evento")
                    {
                        int id = IntVal(data, "idEvento");
                        string codExp = Str(data, "codigoExpediente");
                        string titulo = Str(data, "titulo");
                        string tipoAct = Str(data, "tipoActuacion", "PLAZO").ToUpperInvariant();
                        string codPais = Str(data, "codigoPais", "EC").ToUpperInvariant();
                        string zona = Str(data, "zonaHoraria", "America/Guayaquil");
                        DateTime? fEv = ParseFecha(Str(data, "fechaEvento"));
                        int rawHIni = IntVal(data, "horaInicio");
                        int rawHFin = IntVal(data, "horaFin");
                        int horaIni, minIni, horaFin, minFin;
                        string horaIniTxt = ParseHoraTexto(Str(data, "horaInicioTexto"), (rawHIni >= 0 && rawHIni <= 23) ? rawHIni : 9, out horaIni, out minIni);
                        string horaFinTxt = ParseHoraTexto(Str(data, "horaFinTexto"), Math.Min(23, horaIni + 1), out horaFin, out minFin);
                        if (rawHFin > 0 && string.IsNullOrEmpty(Str(data, "horaFinTexto")))
                        {
                            horaFin = Math.Min(23, rawHFin);
                            minFin = minIni;
                            horaFinTxt = horaFin.ToString("00") + ":" + minFin.ToString("00");
                        }
                        if (horaFin * 60 + minFin <= horaIni * 60 + minIni)
                        {
                            horaFin = Math.Min(23, horaIni + 1);
                            minFin = minIni;
                            horaFinTxt = horaFin.ToString("00") + ":" + minFin.ToString("00");
                        }
                        string tipoComp = Str(data, "tipoComputo");
                        DateTime? fNotif = ParseFecha(Str(data, "fechaNotificacion"));
                        int? diasPlazo = NullableIntVal(data, "diasPlazo");
                        bool confirmado = BoolVal(data, "confirmadoPorAbogada", true);
                        int idTitular = IntVal(data, "idResponsableTitular");
                        int idSuplente = IntVal(data, "idResponsableSuplente");
                        string modalidad = Str(data, "modalidad", "NINGUNA").ToUpperInvariant();
                        string enlace = Str(data, "enlaceODireccion");
                        string meetingId = Str(data, "meetingId");
                        string meetingPasscode = Str(data, "meetingPasscode");
                        if (string.IsNullOrWhiteSpace(meetingId) && !string.IsNullOrWhiteSpace(enlace))
                        {
                            var mZoom = Regex.Match(enlace, @"zoom\.us/(?:j|wc/join)/(\d+)", RegexOptions.IgnoreCase);
                            if (mZoom.Success) meetingId = mZoom.Groups[1].Value;
                        }
                        if (string.IsNullOrWhiteSpace(meetingPasscode) && !string.IsNullOrWhiteSpace(enlace))
                        {
                            var mPwd = Regex.Match(enlace, @"[?&]pwd=([^&#]+)", RegexOptions.IgnoreCase);
                            if (mPwd.Success) meetingPasscode = HttpUtility.UrlDecode(mPwd.Groups[1].Value);
                        }
                        string correos = Str(data, "correosInvitados");
                        string resumenHoras = Str(data, "resumenHorasLocales");
                        if (meetingId.Length > 60) meetingId = meetingId.Substring(0, 60);
                        if (meetingPasscode.Length > 60) meetingPasscode = meetingPasscode.Substring(0, 60);

                        if (string.IsNullOrWhiteSpace(titulo))
                            throw new InvalidOperationException("El título o tema del evento es obligatorio.");
                        if (!fEv.HasValue)
                            throw new InvalidOperationException("La fecha del evento es obligatoria.");
                        if (idTitular <= 0 || idSuplente <= 0)
                            throw new InvalidOperationException("Debes seleccionar tanto a la Abogada Titular como al Suplente.");
                        if (idTitular == idSuplente)
                            throw new InvalidOperationException("La Abogada Titular y el Suplente deben ser personas distintas para garantizar respaldo.");
                        if (tipoAct != "REUNION" && !confirmado)
                            throw new InvalidOperationException("Debes marcar la casilla de confirmación de la abogada responsable para el plazo/vencimiento.");
                        if (tipoAct == "REUNION")
                        {
                            if ((modalidad == "ZOOM" || modalidad == "TEAMS") && !string.IsNullOrWhiteSpace(enlace))
                            {
                                Uri uriEnl;
                                if (!Uri.TryCreate(enlace.Trim(), UriKind.Absolute, out uriEnl) ||
                                    (uriEnl.Scheme != Uri.UriSchemeHttp && uriEnl.Scheme != Uri.UriSchemeHttps))
                                    throw new InvalidOperationException("El enlace de la reunión debe ser una URL válida (https://...).");
                            }
                            if (!string.IsNullOrWhiteSpace(correos))
                            {
                                string[] listaCor = correos.Split(new[] { ';', ',', ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                                foreach (string cItem in listaCor)
                                {
                                    string cTrim = cItem.Trim();
                                    if (!Regex.IsMatch(cTrim, @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$"))
                                        throw new InvalidOperationException("El correo de invitado \"" + cTrim + "\" no es válido.");
                                }
                                correos = string.Join(";", listaCor);
                            }
                        }

                        if (id > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE dbo.Legal_CalendarioEventos
                                SET CodigoExpediente = @CodExp, Titulo = @Tit, TipoActuacion = @Tip,
                                    CodigoPais = @Pais, ZonaHoraria = @Zona, FechaEvento = @Fec,
                                    HoraInicio = @HIni, HoraFin = @HFin,
                                    HoraInicioTexto = @HIniTxt, HoraFinTexto = @HFinTxt,
                                    TipoComputo = @TComp,
                                    FechaNotificacion = @FNot, DiasPlazo = @Dias, ConfirmadoPorAbogada = @Conf,
                                    IdResponsableTitular = @TitId, IdResponsableSuplente = @SupId,
                                    Modalidad = @Mod, EnlaceODireccion = @Enl, MeetingId = @MId, MeetingPasscode = @MPass,
                                    CorreosInvitados = @Cor, ResumenHorasLocales = @Res
                                WHERE IdEvento = @Id", con))
                            {
                                AsignarParametrosEvento(cmd, codExp, titulo, tipoAct, codPais, zona, fEv.Value, horaIni, horaFin, horaIniTxt, horaFinTxt,
                                    tipoComp, fNotif, diasPlazo, confirmado, idTitular, idSuplente, modalidad, enlace, meetingId, meetingPasscode, correos, resumenHoras);
                                cmd.Parameters.AddWithValue("@Id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.Legal_CalendarioEventos
                                    (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento,
                                     HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, TipoComputo, FechaNotificacion, DiasPlazo, ConfirmadoPorAbogada,
                                     IdResponsableTitular, IdResponsableSuplente, Modalidad, EnlaceODireccion, MeetingId, MeetingPasscode, CorreosInvitados, ResumenHorasLocales)
                                VALUES
                                    (@CodExp, @Tit, @Tip, @Pais, @Zona, @Fec,
                                     @HIni, @HFin, @HIniTxt, @HFinTxt, @TComp, @FNot, @Dias, @Conf,
                                     @TitId, @SupId, @Mod, @Enl, @MId, @MPass, @Cor, @Res);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                            {
                                AsignarParametrosEvento(cmd, codExp, titulo, tipoAct, codPais, zona, fEv.Value, horaIni, horaFin, horaIniTxt, horaFinTxt,
                                    tipoComp, fNotif, diasPlazo, confirmado, idTitular, idSuplente, modalidad, enlace, meetingId, meetingPasscode, correos, resumenHoras);
                                id = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                        }

                        RegenerarAlertasEvento(con, id, tipoAct, fEv.Value);
                        AspxMvc.Legal.Datos.NotionSyncService.SincronizarEventoAsync(id, tipoAct, codExp, titulo, "PENDIENTE", "", fEv.Value, horaIniTxt, enlace);

                        int correosEnviados = 0;
                        string avisoSmtp = "";
                        if (!string.IsNullOrWhiteSpace(correos))
                        {
                            try
                            {
                                correosEnviados = DespacharInvitacionCorreoAsync(con, id, titulo, codExp, tipoAct, fEv.Value, horaIniTxt, horaFinTxt, modalidad, enlace, meetingId, meetingPasscode, resumenHoras, correos);
                            }
                            catch (Exception exSmtp)
                            {
                                avisoSmtp = exSmtp.Message;
                            }
                        }

                        Response.Write(js.Serialize(new
                        {
                            success = true,
                            idEvento = id,
                            correosEnviados = correosEnviados,
                            avisoSmtp = avisoSmtp,
                            payload = ObtenerPayloadCompleto(con)
                        }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_evento")
                    {
                        int id = IntVal(data, "idEvento");
                        if (id <= 0) throw new InvalidOperationException("Evento inválido.");
                        using (SqlCommand cmd = new SqlCommand(@"
                            DELETE FROM dbo.Legal_EventoAlertas WHERE IdEvento = @Id;
                            DELETE FROM dbo.Legal_ReunionAcuerdos WHERE IdEvento = @Id;
                            DELETE FROM dbo.Legal_CalendarioEvidencias WHERE IdEvento = @Id;
                            DELETE FROM dbo.Legal_CalendarioEventos WHERE IdEvento = @Id;", con))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "cambiar_estado_evento")
                    {
                        int id = IntVal(data, "idEvento");
                        string estado = Str(data, "estado", "CUMPLIDO").ToUpperInvariant();
                        string obsCierre = Str(data, "observacion");
                        bool sinArchivo = Str(data, "sinArchivo") == "1" || string.Equals(Str(data, "sinArchivo"), "true", StringComparison.OrdinalIgnoreCase);

                        if (id <= 0) throw new InvalidOperationException("Evento inválido.");
                        if (estado != "CUMPLIDO" && estado != "PENDIENTE")
                            throw new InvalidOperationException("Estado inválido.");

                        if (obsCierre.Length > 500) obsCierre = obsCierre.Substring(0, 500);

                        bool tieneArchivo = Request.Files != null && Request.Files.Count > 0 && Request.Files["archivo"] != null && Request.Files["archivo"].ContentLength > 0;
                        if (estado == "CUMPLIDO" && tieneArchivo)
                        {
                            HttpPostedFile file = Request.Files["archivo"];
                            if (file.ContentLength > 25 * 1024 * 1024)
                                throw new InvalidOperationException("El archivo supera el límite permitido de 25 MB.");

                            string nombreOrig = Path.GetFileName(file.FileName ?? "evidencia");
                            if (string.IsNullOrWhiteSpace(nombreOrig)) nombreOrig = "evidencia";
                            string ext = (Path.GetExtension(nombreOrig) ?? "").ToLowerInvariant();
                            var extBloqueadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".bat", ".cmd", ".ps1", ".vbs", ".msi", ".scr", ".com", ".hta" };
                            if (extBloqueadas.Contains(ext))
                                throw new InvalidOperationException("Por seguridad no se permiten archivos ejecutables (" + ext + ").");

                            byte[] bytesArchivo;
                            using (var br = new BinaryReader(file.InputStream))
                            {
                                bytesArchivo = br.ReadBytes(file.ContentLength);
                            }

                            string cType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
                            string usrSubida = (Session != null && Session["userName"] != null) ? Convert.ToString(Session["userName"]) :
                                               ((Context.User != null && Context.User.Identity != null && Context.User.Identity.IsAuthenticated) ? Context.User.Identity.Name : "Sistema");

                            using (SqlCommand cmdEvd = new SqlCommand(@"
                                DELETE FROM dbo.Legal_CalendarioEvidencias WHERE IdEvento = @IdEv;
                                INSERT INTO dbo.Legal_CalendarioEvidencias (IdEvento, NombreArchivo, ContentType, TamanoBytes, Contenido, SubidoPor)
                                VALUES (@IdEv, @Nom, @CType, @Tam, @Cont, @Usr);", con))
                            {
                                cmdEvd.Parameters.AddWithValue("@IdEv", id);
                                cmdEvd.Parameters.AddWithValue("@Nom", nombreOrig.Length > 260 ? nombreOrig.Substring(0, 260) : nombreOrig);
                                cmdEvd.Parameters.AddWithValue("@CType", cType.Length > 120 ? cType.Substring(0, 120) : cType);
                                cmdEvd.Parameters.AddWithValue("@Tam", (long)bytesArchivo.Length);
                                cmdEvd.Parameters.Add("@Cont", SqlDbType.VarBinary, -1).Value = bytesArchivo;
                                cmdEvd.Parameters.AddWithValue("@Usr", usrSubida ?? "Sistema");
                                cmdEvd.ExecuteNonQuery();
                            }
                            sinArchivo = false;
                        }

                        using (SqlCommand cmd = new SqlCommand(@"
                            UPDATE dbo.Legal_CalendarioEventos
                            SET EstadoEvento = @Est,
                                FechaCumplimiento = CASE WHEN @Est = 'CUMPLIDO' THEN GETDATE() ELSE NULL END,
                                ObservacionCierre = CASE WHEN @Est = 'CUMPLIDO' THEN @Obs ELSE NULL END,
                                CerradoSinArchivo = CASE WHEN @Est = 'CUMPLIDO' THEN @SinArch ELSE 0 END
                            WHERE IdEvento = @Id;", con))
                        {
                            cmd.Parameters.AddWithValue("@Est", estado);
                            cmd.Parameters.AddWithValue("@Obs", string.IsNullOrWhiteSpace(obsCierre) ? (object)DBNull.Value : obsCierre);
                            cmd.Parameters.AddWithValue("@SinArch", sinArchivo ? 1 : 0);
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        string evTipo = "EVENTO", evCod = "", evTit = "Evento #" + id, evHora = "", evEnl = "";
                        DateTime evFecha = DateTime.Today;
                        using (SqlCommand cmdEv = new SqlCommand(@"
                            SELECT ISNULL(TipoActuacion,'EVENTO'), ISNULL(CodigoExpediente,''), ISNULL(Titulo,''), FechaEvento, ISNULL(HoraInicioTexto,''), ISNULL(EnlaceODireccion,'')
                            FROM dbo.Legal_CalendarioEventos WHERE IdEvento = @Id;", con))
                        {
                            cmdEv.Parameters.AddWithValue("@Id", id);
                            using (SqlDataReader rEv = cmdEv.ExecuteReader())
                            {
                                if (rEv.Read())
                                {
                                    evTipo = rEv.GetString(0);
                                    evCod = rEv.GetString(1);
                                    evTit = rEv.GetString(2);
                                    evFecha = rEv.GetDateTime(3);
                                    evHora = rEv.GetString(4);
                                    evEnl = rEv.GetString(5);
                                }
                            }
                        }
                        AspxMvc.Legal.Datos.NotionSyncService.SincronizarEventoAsync(id, evTipo, evCod, evTit, estado, "", evFecha, evHora, evEnl);
                        Response.Write(js.Serialize(new { success = true, estado = estado, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "guardar_feriado")
                    {
                        string codPais = Str(data, "codigoPais", "EC").ToUpperInvariant();
                        string nomPais = Str(data, "nombrePais", "Ecuador");
                        DateTime? fFer = ParseFecha(Str(data, "fechaFeriado"));
                        string nomFer = Str(data, "nombreFeriado");
                        string ambito = Str(data, "ambito", "Nacional");

                        if (!fFer.HasValue) throw new InvalidOperationException("La fecha del feriado es obligatoria.");
                        if (string.IsNullOrWhiteSpace(nomFer)) throw new InvalidOperationException("El nombre del feriado es obligatorio.");

                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.Legal_FeriadosPais (CodigoPais, NombrePais, FechaFeriado, NombreFeriado, Ambito, Activo)
                            VALUES (@Cod, @NomP, @Fec, @NomF, @Amb, 1);", con))
                        {
                            cmd.Parameters.AddWithValue("@Cod", codPais);
                            cmd.Parameters.AddWithValue("@NomP", nomPais);
                            cmd.Parameters.AddWithValue("@Fec", fFer.Value);
                            cmd.Parameters.AddWithValue("@NomF", nomFer);
                            cmd.Parameters.AddWithValue("@Amb", ambito);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_feriado")
                    {
                        int id = IntVal(data, "idFeriado");
                        if (id <= 0) throw new InvalidOperationException("Feriado inválido.");
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Legal_FeriadosPais WHERE IdFeriado = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "importar_feriados_pais")
                    {
                        string codPais = Str(data, "codigoPais", "EC").ToUpperInvariant();
                        string nomPais = Str(data, "nombrePais", codPais);
                        int anio = IntVal(data, "anio");
                        if (anio < 2020 || anio > 2035) anio = DateTime.Today.Year;
                        if (!Regex.IsMatch(codPais, "^[A-Z]{2}$"))
                            throw new InvalidOperationException("Código de país inválido.");

                        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                        string url = "https://date.nager.at/api/v3/PublicHolidays/" + anio + "/" + codPais;
                        string jsonApi = HttpJsonRequest("GET", url, null, null);
                        var lista = js.Deserialize<List<Dictionary<string, object>>>(jsonApi);
                        if (lista == null || lista.Count == 0)
                            throw new InvalidOperationException("No se encontraron feriados oficiales para " + nomPais + " en " + anio + ".");

                        int insertados = 0, omitidos = 0;
                        foreach (var item in lista)
                        {
                            DateTime? fFer = ParseFecha(Str(item, "date"));
                            if (!fFer.HasValue) continue;
                            string nomFer = Str(item, "localName");
                            if (string.IsNullOrWhiteSpace(nomFer)) nomFer = Str(item, "name");
                            if (string.IsNullOrWhiteSpace(nomFer)) continue;
                            if (nomFer.Length > 140) nomFer = nomFer.Substring(0, 140);
                            bool esGlobal = !item.ContainsKey("global") || item["global"] == null || Convert.ToBoolean(item["global"]);
                            string ambito = esGlobal ? "Nacional" : "Local / Regional";

                            using (SqlCommand cmd = new SqlCommand(@"
                                IF NOT EXISTS (SELECT 1 FROM dbo.Legal_FeriadosPais WHERE CodigoPais = @Cod AND FechaFeriado = @Fec)
                                BEGIN
                                    INSERT INTO dbo.Legal_FeriadosPais (CodigoPais, NombrePais, FechaFeriado, NombreFeriado, Ambito, Activo)
                                    VALUES (@Cod, @NomP, @Fec, @NomF, @Amb, 1);
                                    SELECT 1;
                                END
                                ELSE SELECT 0;", con))
                            {
                                cmd.Parameters.AddWithValue("@Cod", codPais);
                                cmd.Parameters.AddWithValue("@NomP", nomPais);
                                cmd.Parameters.AddWithValue("@Fec", fFer.Value);
                                cmd.Parameters.AddWithValue("@NomF", nomFer);
                                cmd.Parameters.AddWithValue("@Amb", ambito);
                                if (Convert.ToInt32(cmd.ExecuteScalar()) == 1) insertados++;
                                else omitidos++;
                            }
                        }

                        Response.Write(js.Serialize(new
                        {
                            success = true,
                            insertados = insertados,
                            omitidos = omitidos,
                            totalApi = lista.Count,
                            payload = ObtenerPayloadCompleto(con)
                        }));
                        Response.End();
                        return;
                    }

                    if (op == "agregar_acuerdo")
                    {
                        int idEv = IntVal(data, "idEvento");
                        string desc = Str(data, "descripcionAcuerdo");
                        if (idEv <= 0) throw new InvalidOperationException("Evento inválido.");
                        if (string.IsNullOrWhiteSpace(desc)) throw new InvalidOperationException("Describe el acuerdo de la reunión.");

                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.Legal_ReunionAcuerdos (IdEvento, DescripcionAcuerdo, ConvertidoATarea)
                            VALUES (@Ev, @Desc, 0);", con))
                        {
                            cmd.Parameters.AddWithValue("@Ev", idEv);
                            cmd.Parameters.AddWithValue("@Desc", desc);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "convertir_acuerdo_tarea")
                    {
                        int idAcu = IntVal(data, "idAcuerdo");
                        if (idAcu <= 0) throw new InvalidOperationException("Acuerdo inválido.");

                        string descAcu = "", codExp = "", titEv = "", respNom = "Dra. Ana Luz";
                        int idEv = 0, idTit = 0;
                        bool yaConv = false;
                        DateTime fEv = DateTime.Today;

                        using (SqlCommand cmdG = new SqlCommand(@"
                            SELECT a.IdEvento, a.DescripcionAcuerdo, a.ConvertidoATarea,
                                   e.CodigoExpediente, e.Titulo, e.FechaEvento, e.IdResponsableTitular,
                                   ISNULL(r.Nombre, 'Dra. Ana Luz') AS RespNombre
                            FROM dbo.Legal_ReunionAcuerdos a
                            INNER JOIN dbo.Legal_CalendarioEventos e ON a.IdEvento = e.IdEvento
                            LEFT JOIN dbo.LegalResponsables r ON e.IdResponsableTitular = r.ResponsableId
                            WHERE a.IdAcuerdo = @Id", con))
                        {
                            cmdG.Parameters.AddWithValue("@Id", idAcu);
                            using (SqlDataReader r = cmdG.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró el acuerdo.");
                                idEv = Convert.ToInt32(r["IdEvento"]);
                                descAcu = Convert.ToString(r["DescripcionAcuerdo"]);
                                yaConv = Convert.ToBoolean(r["ConvertidoATarea"]);
                                codExp = Convert.ToString(r["CodigoExpediente"] ?? "");
                                titEv = Convert.ToString(r["Titulo"]);
                                fEv = Convert.ToDateTime(r["FechaEvento"]);
                                idTit = Convert.ToInt32(r["IdResponsableTitular"]);
                                respNom = Convert.ToString(r["RespNombre"]);
                            }
                        }

                        if (yaConv) throw new InvalidOperationException("Este acuerdo ya fue convertido a tarea.");

                        int? expId = null;
                        if (!string.IsNullOrWhiteSpace(codExp))
                        {
                            using (SqlCommand cmdE = new SqlCommand("SELECT TOP 1 ExpedienteId FROM dbo.LegalExpedientes WHERE CodigoIdentificador = @C", con))
                            {
                                cmdE.Parameters.AddWithValue("@C", codExp.Trim());
                                object oe = cmdE.ExecuteScalar();
                                if (oe != null && oe != DBNull.Value) expId = Convert.ToInt32(oe);
                            }
                        }

                        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        using (SqlCommand cmdCols = new SqlCommand("SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'LegalTareas'", con))
                        using (SqlDataReader rc = cmdCols.ExecuteReader())
                        {
                            while (rc.Read()) cols.Add(Convert.ToString(rc[0]));
                        }

                        var colNames = new List<string>();
                        var colParams = new List<string>();
                        int nuevaTareaId;
                        string usr = Convert.ToString(Session != null ? (Session["userName"] ?? Session["usuario"] ?? "LEGAL") : "LEGAL");
                        using (SqlCommand cmdIns = new SqlCommand())
                        {
                            cmdIns.Connection = con;
                            if (cols.Contains("ExpedienteId")) { colNames.Add("ExpedienteId"); colParams.Add("@Exp"); cmdIns.Parameters.AddWithValue("@Exp", expId.HasValue ? (object)expId.Value : DBNull.Value); }
                            if (cols.Contains("Titulo")) { colNames.Add("Titulo"); colParams.Add("@Tit"); cmdIns.Parameters.AddWithValue("@Tit", descAcu); }
                            if (cols.Contains("Descripcion")) { colNames.Add("Descripcion"); colParams.Add("@Desc"); cmdIns.Parameters.AddWithValue("@Desc", "Acuerdo generado desde reunión/evento: " + titEv + (string.IsNullOrEmpty(codExp) ? "" : " (" + codExp + ")")); }
                            if (cols.Contains("Responsable")) { colNames.Add("Responsable"); colParams.Add("@Resp"); cmdIns.Parameters.AddWithValue("@Resp", respNom); }
                            if (cols.Contains("Colaboradoras")) { colNames.Add("Colaboradoras"); colParams.Add("''"); }
                            if (cols.Contains("Prioridad")) { colNames.Add("Prioridad"); colParams.Add("'ALTA'"); }
                            if (cols.Contains("Estado")) { colNames.Add("Estado"); colParams.Add("'PENDIENTE'"); }
                            if (cols.Contains("PorcentajeAvance")) { colNames.Add("PorcentajeAvance"); colParams.Add("0"); }
                            if (cols.Contains("FechaLimite")) { colNames.Add("FechaLimite"); colParams.Add("@Lim"); cmdIns.Parameters.AddWithValue("@Lim", fEv.AddDays(5)); }
                            if (cols.Contains("SiguienteAccion")) { colNames.Add("SiguienteAccion"); colParams.Add("'Ejecutar acuerdo de minuta'"); }
                            if (cols.Contains("UsuarioRegistro")) { colNames.Add("UsuarioRegistro"); colParams.Add("@Usr"); cmdIns.Parameters.AddWithValue("@Usr", usr); }

                            cmdIns.CommandText = "INSERT INTO dbo.LegalTareas (" + string.Join(", ", colNames) + ") VALUES (" + string.Join(", ", colParams) + "); SELECT CAST(SCOPE_IDENTITY() AS INT);";
                            nuevaTareaId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        using (SqlCommand cmdUpd = new SqlCommand("UPDATE dbo.Legal_ReunionAcuerdos SET ConvertidoATarea = 1, IdTareaGenerada = @Tar WHERE IdAcuerdo = @Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@Tar", nuevaTareaId);
                            cmdUpd.Parameters.AddWithValue("@Id", idAcu);
                            cmdUpd.ExecuteNonQuery();
                        }

                        Response.Write(js.Serialize(new { success = true, idTarea = nuevaTareaId, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    throw new InvalidOperationException("Operación no reconocida.");
                }
            }
            catch (System.Threading.ThreadAbortException) { }
            catch (InvalidOperationException ex)
            {
                Response.StatusCode = 400;
                Response.Write(js.Serialize(new { success = false, error = ex.Message }));
                Response.End();
            }
            catch (Exception)
            {
                Response.StatusCode = 500;
                Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la operación de calendario." }));
                Response.End();
            }
        }

        private static string ConstruirIcsTexto(int id, string titulo, string codExp, string tipoAct, DateTime fecha, string hIniTxt, string hFinTxt, string modalidad, string enlace, string correos, string resumen, string organizerEmail = null, string organizerName = null, string attendeeEmail = null)
        {
            int hi, mi, hf, mf;
            ParseHoraTexto(hIniTxt, 9, out hi, out mi);
            ParseHoraTexto(hFinTxt, Math.Min(23, hi + 1), out hf, out mf);
            DateTime dtStart = fecha.Date.AddHours(hi).AddMinutes(mi);
            DateTime dtEnd = fecha.Date.AddHours(hf).AddMinutes(mf);
            if (dtEnd <= dtStart) dtEnd = dtStart.AddHours(1);
            // La hora capturada es hora Ecuador (UTC-5, sin horario de verano); emitir en UTC ('Z') para que cada calendario muestre la hora local del participante.
            DateTime dtStartUtc = dtStart.AddHours(5);
            DateTime dtEndUtc = dtEnd.AddHours(5);
            string modLabel = modalidad == "ZOOM" ? "Videollamada Zoom"
                : (modalidad == "TEAMS" ? "Videollamada Microsoft Teams"
                : (modalidad == "PRESENCIAL" ? "Cita Presencial" : modalidad));
            string desc = "Modalidad: " + modLabel +
                          (string.IsNullOrEmpty(codExp) ? "" : "\nExpediente: " + codExp) +
                          (string.IsNullOrEmpty(enlace) ? "" : "\nUnirse: " + enlace) +
                          (string.IsNullOrEmpty(resumen) ? "" : "\nHorarios locales: " + resumen) +
                          (string.IsNullOrEmpty(correos) ? "" : "\nInvitados: " + correos);
            string uidDomain = (!string.IsNullOrWhiteSpace(organizerEmail) && organizerEmail.Contains("@"))
                ? organizerEmail.Substring(organizerEmail.IndexOf('@') + 1).Trim()
                : "numerosasesores.com";

            var sb = new StringBuilder();
            sb.AppendLine("BEGIN:VCALENDAR");
            sb.AppendLine("VERSION:2.0");
            sb.AppendLine("PRODID:-//Numeros-Asesoría Legal y Tributaria//Modulo Legal//ES");
            sb.AppendLine("METHOD:REQUEST");
            sb.AppendLine("BEGIN:VEVENT");
            sb.AppendLine("UID:legal-evt-" + id + "@" + uidDomain);
            sb.AppendLine("DTSTAMP:" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ"));
            sb.AppendLine("DTSTART:" + dtStartUtc.ToString("yyyyMMddTHHmmssZ"));
            sb.AppendLine("DTEND:" + dtEndUtc.ToString("yyyyMMddTHHmmssZ"));
            if (!string.IsNullOrWhiteSpace(organizerEmail))
                sb.AppendLine("ORGANIZER;CN=" + LimpiarIcs(organizerName ?? "Área Legal") + ":mailto:" + organizerEmail.Trim());
            if (!string.IsNullOrWhiteSpace(attendeeEmail))
                sb.AppendLine("ATTENDEE;ROLE=REQ-PARTICIPANT;PARTSTAT=NEEDS-ACTION;RSVP=TRUE:mailto:" + attendeeEmail.Trim());
            sb.AppendLine("SUMMARY:" + LimpiarIcs(titulo + (string.IsNullOrEmpty(codExp) ? "" : " (" + codExp + ")")));
            sb.AppendLine("DESCRIPTION:" + LimpiarIcs(desc));
            sb.AppendLine("STATUS:CONFIRMED");
            sb.AppendLine("SEQUENCE:0");
            if (!string.IsNullOrWhiteSpace(enlace))
            {
                sb.AppendLine("LOCATION:" + LimpiarIcs(enlace));
                if (enlace.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                    sb.AppendLine("URL:" + enlace.Trim());
            }
            else if (modalidad == "PRESENCIAL")
            {
                sb.AppendLine("LOCATION:" + LimpiarIcs("Oficina / Cita Presencial"));
            }
            sb.AppendLine("BEGIN:VALARM");
            sb.AppendLine("TRIGGER:-P1D");
            sb.AppendLine("ACTION:DISPLAY");
            sb.AppendLine("DESCRIPTION:Recordatorio Legal Numeros-Asesoría Legal y Tributaria");
            sb.AppendLine("END:VALARM");
            sb.AppendLine("END:VEVENT");
            sb.AppendLine("END:VCALENDAR");
            return sb.ToString();
        }

        private static int DespacharInvitacionCorreoAsync(SqlConnection con, int idEvento, string titulo, string codExp, string tipoAct,
            DateTime fecha, string hIniTxt, string hFinTxt, string modalidad, string enlace, string meetingId, string meetingPasscode, string resumenHoras, string correos)
        {
            string host = "", remCorreo = "", remNombre = "Números - Asesoría Legal y Tributaria", clave = "";
            string provOAuth = "", encAcc = "", encRef = "", encCorp = "";
            DateTime expOAuth = DateTime.MinValue;
            int puerto = 587;
            bool usarSsl = true;

            if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalConfigSmtp','U')", con).ExecuteScalar() != DBNull.Value)
            {
                using (var cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalConfigSmtp','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;", con))
                    cmdCol.ExecuteNonQuery();
                using (SqlCommand cmdS = new SqlCommand(@"
                    SELECT TOP 1 ISNULL(Host,''), ISNULL(Puerto,587), ISNULL(CorreoRemitente,''), ISNULL(NombreRemitente,''),
                           ISNULL(ClaveApp,''), ISNULL(UsarSsl,1), ISNULL(ProveedorOAuth,''),
                           ISNULL(AccessTokenCifrado,''), ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'),
                           ISNULL(ClaveCifradaCorp,'')
                    FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                using (SqlDataReader rs = cmdS.ExecuteReader())
                {
                    if (rs.Read())
                    {
                        host = Convert.ToString(rs[0]);
                        puerto = Convert.ToInt32(rs[1]);
                        remCorreo = Convert.ToString(rs[2]);
                        remNombre = Convert.ToString(rs[3]);
                        clave = Convert.ToString(rs[4]);
                        usarSsl = Convert.ToBoolean(rs[5]);
                        provOAuth = Convert.ToString(rs[6]).Trim().ToUpperInvariant();
                        encAcc = Convert.ToString(rs[7]).Trim();
                        encRef = Convert.ToString(rs[8]).Trim();
                        expOAuth = Convert.ToDateTime(rs[9]);
                        encCorp = Convert.ToString(rs[10]).Trim();
                    }
                }
            }
            bool usaCorp = (provOAuth == "CORPORATIVO_IMAP" && !string.IsNullOrEmpty(encCorp) && !string.IsNullOrEmpty(remCorreo));
            bool usaOAuth = usaCorp;
            ValidarPoliticaEnvioCalendario(usaOAuth, remCorreo);
            if (!usaOAuth && (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(remCorreo) || string.IsNullOrWhiteSpace(clave)))
                throw new InvalidOperationException("El correo institucional aún no está configurado en Configuración → Integraciones.");

            var rxEmail = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$");
            var destinos = new List<string>();
            foreach (string raw in correos.Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string em = raw.Trim();
                if (!string.IsNullOrEmpty(em) && rxEmail.IsMatch(em)) destinos.Add(em);
            }
            if (destinos.Count == 0) return 0;

            string modCorreo = modalidad == "ZOOM" ? "Videollamada por Zoom"
                : (modalidad == "TEAMS" ? "Videollamada por Microsoft Teams"
                : (modalidad == "PRESENCIAL" ? "Presencial" : modalidad));
            string subject = "Invitación Legal: " + titulo + (string.IsNullOrEmpty(codExp) ? "" : " [" + codExp + "]");
            string plainBody =
                "Estimado/a,\r\n\r\n" +
                "Le compartimos los detalles de la reunión agendada por " + remNombre + ":\r\n\r\n" +
                "Tema: " + titulo + "\r\n" +
                "Fecha: " + fecha.ToString("dd/MM/yyyy") + "\r\n" +
                "Horario: " + hIniTxt + " - " + hFinTxt + "\r\n" +
                (string.IsNullOrEmpty(codExp) ? "" : "Expediente: " + codExp + "\r\n") +
                "Modalidad: " + modCorreo + "\r\n" +
                (string.IsNullOrEmpty(enlace) ? "" : "Enlace / Ubicación: " + enlace + "\r\n") +
                (string.IsNullOrEmpty(meetingId) ? "" : "Meeting ID: " + meetingId + "\r\n") +
                (string.IsNullOrEmpty(meetingPasscode) ? "" : "Passcode: " + meetingPasscode + "\r\n") +
                (string.IsNullOrEmpty(resumenHoras) ? "" : "Zonas horarias: " + resumenHoras + "\r\n") +
                "\r\nAtentamente,\r\n" + remNombre;

            var filasDetalle = new StringBuilder();
            filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;width:130px;vertical-align:top;'>Fecha y horario</td><td style='padding:6px 0;color:#0f172a;font-size:13.5px;font-weight:700;'>" + fecha.ToString("dd/MM/yyyy") + " &nbsp;·&nbsp; " + HttpUtility.HtmlEncode(hIniTxt) + " – " + HttpUtility.HtmlEncode(hFinTxt) + "</td></tr>");
            if (!string.IsNullOrEmpty(codExp))
                filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Expediente</td><td style='padding:6px 0;color:#0f172a;font-size:13.5px;font-weight:600;'>" + HttpUtility.HtmlEncode(codExp) + "</td></tr>");
            filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Modalidad</td><td style='padding:6px 0;color:#0f172a;font-size:13.5px;font-weight:600;'>" + HttpUtility.HtmlEncode(modCorreo) + "</td></tr>");
            if (!string.IsNullOrEmpty(enlace))
            {
                if (enlace.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    filasDetalle.Append(
                        "<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Enlace</td><td style='padding:6px 0;'>" +
                        "<table role='presentation' cellspacing='0' cellpadding='0' border='0' style='margin:0 0 6px;'><tr>" +
                        "<td align='center' bgcolor='#0f4c81' style='border-radius:6px;padding:8px 16px;line-height:18px;'>" +
                        "<a href='" + HttpUtility.HtmlAttributeEncode(enlace) + "' target='_blank' style='color:#ffffff;text-decoration:none;font-weight:700;font-size:13px;font-family:Segoe UI,Arial,sans-serif;display:inline-block;'>Unirse a la reunión &rarr;</a>" +
                        "</td></tr></table>" +
                        "<div style='font-size:11.5px;color:#64748b;word-break:break-all;'><a href='" + HttpUtility.HtmlAttributeEncode(enlace) + "' style='color:#0f4c81;text-decoration:underline;'>" + HttpUtility.HtmlEncode(enlace) + "</a></div>" +
                        "</td></tr>");
                }
                else
                {
                    filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Ubicación</td><td style='padding:6px 0;color:#0f172a;font-size:13.5px;'>" + HttpUtility.HtmlEncode(enlace) + "</td></tr>");
                }
            }
            if (!string.IsNullOrEmpty(meetingId))
                filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Meeting ID</td><td style='padding:6px 0;color:#0f4c81;font-size:14px;font-weight:700;font-family:Consolas,monospace;'>" + HttpUtility.HtmlEncode(meetingId) + "</td></tr>");
            if (!string.IsNullOrEmpty(meetingPasscode))
                filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Passcode</td><td style='padding:6px 0;color:#0f4c81;font-size:14px;font-weight:700;font-family:Consolas,monospace;'>" + HttpUtility.HtmlEncode(meetingPasscode) + "</td></tr>");
            if (!string.IsNullOrEmpty(resumenHoras))
                filasDetalle.Append("<tr><td style='padding:6px 0;color:#64748b;font-size:13px;vertical-align:top;'>Zonas horarias</td><td style='padding:6px 0;color:#0f4c81;font-size:13px;font-weight:600;'>" + HttpUtility.HtmlEncode(resumenHoras) + "</td></tr>");

            string htmlBody =
                "<!DOCTYPE html><html lang='es'><head><meta charset='utf-8'></head>" +
                "<body style='margin:0;padding:24px 12px;background-color:#f1f5f9;font-family:Segoe UI,Arial,sans-serif;'>" +
                "<table role='presentation' width='100%' cellspacing='0' cellpadding='0' border='0'><tr><td align='center'>" +
                "<table role='presentation' width='600' cellspacing='0' cellpadding='0' border='0' style='max-width:600px;width:100%;background-color:#ffffff;border:1px solid #cbd5e1;border-radius:12px;overflow:hidden;'>" +
                "<tr><td bgcolor='#0f4c81' style='padding:20px 24px;'>" +
                "<div style='font-size:11px;font-weight:700;letter-spacing:0.8px;text-transform:uppercase;color:#bae6fd;margin-bottom:4px;'>Invitación a reunión</div>" +
                "<div style='font-size:18px;font-weight:700;color:#ffffff;line-height:1.3;'>" + HttpUtility.HtmlEncode(titulo) + "</div>" +
                "<div style='font-size:12.5px;color:#e0f2fe;margin-top:4px;'>" + HttpUtility.HtmlEncode(remNombre) + "</div>" +
                "</td></tr>" +
                "<tr><td style='padding:22px 24px;color:#0f172a;font-size:14px;line-height:1.6;'>" +
                "<p style='margin:0 0 16px;color:#334155;'>Estimado/a, se ha programado la siguiente reunión en su agenda:</p>" +
                "<table role='presentation' width='100%' cellspacing='0' cellpadding='0' border='0' style='background-color:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;'>" +
                "<tr><td style='padding:14px 18px;'><table role='presentation' width='100%' cellspacing='0' cellpadding='0' border='0'>" +
                filasDetalle.ToString() +
                "</table></td></tr></table>" +
                "<p style='margin:20px 0 0;padding-top:14px;border-top:1px solid #e2e8f0;font-size:12.5px;color:#64748b;'>Atentamente,<br/><strong style='color:#334155;'>" + HttpUtility.HtmlEncode(remNombre) + "</strong></p>" +
                "</td></tr></table>" +
                "</td></tr></table></body></html>";

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            if (usaOAuth)
            {
                foreach (string d in destinos)
                {
                    EnviarMailInstitucionalOAuth(con, provOAuth, usaCorp ? encCorp : encAcc, encRef, expOAuth, remCorreo, remNombre, d, subject, plainBody, htmlBody, null, null, null);
                }
            }
            else
            {
                using (var smtp = new SmtpClient(host, puerto))
                {
                    smtp.EnableSsl = usarSsl;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(remCorreo, clave);
                    smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtp.Timeout = 15000;

                    foreach (string d in destinos)
                    {
                        using (var mail = new MailMessage())
                        {
                            var fromAddr = new MailAddress(remCorreo, remNombre, Encoding.UTF8);
                            mail.From = fromAddr;
                            mail.Sender = fromAddr;
                            mail.ReplyToList.Add(fromAddr);
                            mail.To.Add(d);
                            mail.Subject = subject;
                            mail.SubjectEncoding = Encoding.UTF8;
                            mail.BodyEncoding = Encoding.UTF8;
                            mail.Priority = MailPriority.Normal;
                            mail.Headers.Add("X-Auto-Response-Suppress", "OOF, AutoReply");

                            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(plainBody, Encoding.UTF8, "text/plain"));
                            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(htmlBody, Encoding.UTF8, "text/html"));

                            smtp.Send(mail);
                        }
                    }
                }
            }

            return destinos.Count;
        }

        private void DescargarEvidenciaEvento(SqlConnection con)
        {
            int idEvento = 0;
            int.TryParse(Request["id"], out idEvento);
            if (idEvento <= 0) throw new InvalidOperationException("Evento inválido.");

            bool inline = Request["inline"] == "1";
            string nombre = "evidencia", contentType = "application/octet-stream";
            byte[] contenido = null;

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT TOP 1 NombreArchivo, ContentType, Contenido
                FROM dbo.Legal_CalendarioEvidencias
                WHERE IdEvento = @Id
                ORDER BY IdEvidencia DESC;", con))
            {
                cmd.Parameters.AddWithValue("@Id", idEvento);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) throw new InvalidOperationException("No se encontró evidencia para este evento.");
                    nombre = Convert.ToString(r["NombreArchivo"]);
                    contentType = Convert.ToString(r["ContentType"]);
                    contenido = (byte[])r["Contenido"];
                }
            }

            Response.Clear();
            Response.ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;
            string disp = inline ? "inline" : "attachment";
            Response.AddHeader("Content-Disposition", disp + "; filename=\"" + nombre.Replace("\"", "_") + "\"");
            Response.BinaryWrite(contenido);
            Response.End();
        }

        private void DescargarIcsEvento(SqlConnection con)
        {
            int id = 0;
            int.TryParse(Request["id"], out id);
            if (id <= 0) throw new InvalidOperationException("Evento inválido.");

            string titulo = "", codExp = "", tipoAct = "", modalidad = "", enlace = "", correos = "", resumen = "", hIniTxt = "", hFinTxt = "";
            DateTime fecha = DateTime.Today;
            int hIni = 9, hFin = 10;

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT Titulo, ISNULL(CodigoExpediente,'') AS CodigoExpediente, TipoActuacion, FechaEvento,
                       HoraInicio, HoraFin, ISNULL(HoraInicioTexto,'') AS HoraInicioTexto, ISNULL(HoraFinTexto,'') AS HoraFinTexto,
                       ISNULL(Modalidad,'') AS Modalidad, ISNULL(EnlaceODireccion,'') AS EnlaceODireccion,
                       ISNULL(CorreosInvitados,'') AS CorreosInvitados, ISNULL(ResumenHorasLocales,'') AS ResumenHorasLocales
                FROM dbo.Legal_CalendarioEventos WHERE IdEvento = @Id", con))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (!r.Read()) throw new InvalidOperationException("No se encontró el evento.");
                    titulo = Convert.ToString(r["Titulo"]);
                    codExp = Convert.ToString(r["CodigoExpediente"]);
                    tipoAct = Convert.ToString(r["TipoActuacion"]);
                    fecha = Convert.ToDateTime(r["FechaEvento"]);
                    hIni = Convert.ToInt32(r["HoraInicio"]);
                    hFin = Convert.ToInt32(r["HoraFin"]);
                    hIniTxt = Convert.ToString(r["HoraInicioTexto"]);
                    hFinTxt = Convert.ToString(r["HoraFinTexto"]);
                    modalidad = Convert.ToString(r["Modalidad"]);
                    enlace = Convert.ToString(r["EnlaceODireccion"]);
                    correos = Convert.ToString(r["CorreosInvitados"]);
                    resumen = Convert.ToString(r["ResumenHorasLocales"]);
                }
            }
            if (string.IsNullOrEmpty(hIniTxt)) hIniTxt = hIni.ToString("00") + ":00";
            if (string.IsNullOrEmpty(hFinTxt)) hFinTxt = hFin.ToString("00") + ":00";

            string ics = ConstruirIcsTexto(id, titulo, codExp, tipoAct, fecha, hIniTxt, hFinTxt, modalidad, enlace, correos, resumen);
            Response.Clear();
            Response.ContentType = "text/calendar; charset=utf-8";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=Evento_Legal_" + id + ".ics");
            Response.Write(ics);
            Response.End();
        }

        private static string LimpiarIcs(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace(",", "\\,").Replace(";", "\\;").Replace("\r\n", "\\n").Replace("\n", "\\n");
        }

        private static string ParseHoraTexto(string raw, int fallbackHour, out int hourPart, out int minPart)
        {
            hourPart = Math.Max(0, Math.Min(23, fallbackHour));
            minPart = 0;
            string s = (raw ?? "").Trim();
            if (!string.IsNullOrEmpty(s))
            {
                string[] pts = s.Split(':');
                int h, m = 0;
                if (pts.Length >= 1 && int.TryParse(pts[0], out h))
                {
                    if (pts.Length >= 2) int.TryParse(pts[1], out m);
                    hourPart = Math.Max(0, Math.Min(23, h));
                    minPart = Math.Max(0, Math.Min(59, m));
                }
            }
            return hourPart.ToString("00") + ":" + minPart.ToString("00");
        }

        private static void AsignarParametrosEvento(SqlCommand cmd, string codExp, string titulo, string tipoAct, string codPais, string zona,
            DateTime fecha, int hIni, int hFin, string hIniTxt, string hFinTxt, string tipoComp, DateTime? fNotif, int? diasPlazo, bool confirmado,
            int idTitular, int idSuplente, string modalidad, string enlace, string meetingId, string meetingPasscode, string correos, string resumen)
        {
            cmd.Parameters.AddWithValue("@CodExp", string.IsNullOrEmpty(codExp) ? (object)DBNull.Value : codExp);
            cmd.Parameters.AddWithValue("@Tit", titulo);
            cmd.Parameters.AddWithValue("@Tip", tipoAct);
            cmd.Parameters.AddWithValue("@Pais", codPais);
            cmd.Parameters.AddWithValue("@Zona", zona);
            cmd.Parameters.AddWithValue("@Fec", fecha.Date);
            cmd.Parameters.AddWithValue("@HIni", hIni);
            cmd.Parameters.AddWithValue("@HFin", hFin);
            cmd.Parameters.AddWithValue("@HIniTxt", string.IsNullOrEmpty(hIniTxt) ? (hIni.ToString("00") + ":00") : hIniTxt);
            cmd.Parameters.AddWithValue("@HFinTxt", string.IsNullOrEmpty(hFinTxt) ? (hFin.ToString("00") + ":00") : hFinTxt);
            cmd.Parameters.AddWithValue("@TComp", string.IsNullOrEmpty(tipoComp) ? (object)DBNull.Value : tipoComp);
            cmd.Parameters.AddWithValue("@FNot", fNotif.HasValue ? (object)fNotif.Value.Date : DBNull.Value);
            cmd.Parameters.AddWithValue("@Dias", diasPlazo.HasValue ? (object)diasPlazo.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@Conf", confirmado);
            cmd.Parameters.AddWithValue("@TitId", idTitular);
            cmd.Parameters.AddWithValue("@SupId", idSuplente);
            cmd.Parameters.AddWithValue("@Mod", string.IsNullOrEmpty(modalidad) ? "NINGUNA" : modalidad);
            cmd.Parameters.AddWithValue("@Enl", string.IsNullOrEmpty(enlace) ? (object)DBNull.Value : enlace);
            cmd.Parameters.AddWithValue("@MId", string.IsNullOrEmpty(meetingId) ? (object)DBNull.Value : meetingId);
            cmd.Parameters.AddWithValue("@MPass", string.IsNullOrEmpty(meetingPasscode) ? (object)DBNull.Value : meetingPasscode);
            cmd.Parameters.AddWithValue("@Cor", string.IsNullOrEmpty(correos) ? (object)DBNull.Value : correos);
            cmd.Parameters.AddWithValue("@Res", string.IsNullOrEmpty(resumen) ? (object)DBNull.Value : resumen);
        }

        private sealed class AlertaResumenItem
        {
            public int IdAlerta, IdEvento;
            public string Titulo, CodigoExp, HoraTxt;
            public DateTime FechaEvento;
            public int DiasAnticipacion;
            public bool EsTitular;
        }

        private static object EnviarResumenDiarioAlertas(SqlConnection con)
        {
            string host = "", remCorreo = "", remNombre = "Números - Asesoría Legal y Tributaria", clave = "";
            string provOAuth = "", encAcc = "", encRef = "", encCorp = "";
            DateTime expOAuth = DateTime.MinValue;
            int puerto = 587;
            bool usarSsl = true;
            if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalConfigSmtp','U')", con).ExecuteScalar() != DBNull.Value)
            {
                using (var cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalConfigSmtp','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSmtp ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;", con))
                    cmdCol.ExecuteNonQuery();
                using (SqlCommand cmdS = new SqlCommand(@"
                    SELECT TOP 1 ISNULL(Host,''), ISNULL(Puerto,587), ISNULL(CorreoRemitente,''), ISNULL(NombreRemitente,''),
                           ISNULL(ClaveApp,''), ISNULL(UsarSsl,1), ISNULL(ProveedorOAuth,''),
                           ISNULL(AccessTokenCifrado,''), ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'),
                           ISNULL(ClaveCifradaCorp,'')
                    FROM dbo.LegalConfigSmtp WHERE ConfigId = 1", con))
                using (SqlDataReader rs = cmdS.ExecuteReader())
                {
                    if (rs.Read())
                    {
                        host = Convert.ToString(rs[0]);
                        puerto = Convert.ToInt32(rs[1]);
                        remCorreo = Convert.ToString(rs[2]);
                        remNombre = Convert.ToString(rs[3]);
                        clave = Convert.ToString(rs[4]);
                        usarSsl = Convert.ToBoolean(rs[5]);
                        provOAuth = Convert.ToString(rs[6]).Trim().ToUpperInvariant();
                        encAcc = Convert.ToString(rs[7]).Trim();
                        encRef = Convert.ToString(rs[8]).Trim();
                        expOAuth = Convert.ToDateTime(rs[9]);
                        encCorp = Convert.ToString(rs[10]).Trim();
                    }
                }
            }
            bool usaCorp = (provOAuth == "CORPORATIVO_IMAP" && !string.IsNullOrEmpty(encCorp) && !string.IsNullOrEmpty(remCorreo));
            bool usaOAuth = usaCorp;
            ValidarPoliticaEnvioCalendario(usaOAuth, remCorreo);
            if (!usaOAuth && (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(remCorreo) || string.IsNullOrWhiteSpace(clave)))
                throw new InvalidOperationException("El correo institucional aún no está configurado en Configuración → Integraciones.");

            var respInfo = new Dictionary<int, Tuple<string, string>>();
            using (SqlCommand cmdR = new SqlCommand("SELECT ResponsableId, Nombre, ISNULL(Correo,'') AS Correo FROM dbo.LegalResponsables WHERE Activo = 1", con))
            using (SqlDataReader rr = cmdR.ExecuteReader())
            {
                while (rr.Read())
                    respInfo[Convert.ToInt32(rr["ResponsableId"])] = Tuple.Create(Convert.ToString(rr["Nombre"]), Convert.ToString(rr["Correo"]).Trim());
            }

            var porResp = new Dictionary<int, List<AlertaResumenItem>>();
            using (SqlCommand cmdA = new SqlCommand(@"
                SELECT a.IdAlerta, a.IdEvento, a.DiasAnticipacion, a.EnviadoTitular, a.EnviadoSuplente,
                       e.Titulo, ISNULL(e.CodigoExpediente,'') AS CodigoExpediente,
                       e.FechaEvento, ISNULL(e.HoraInicioTexto, RIGHT('0' + CAST(e.HoraInicio AS VARCHAR(2)), 2) + ':00') AS HoraTxt,
                       e.IdResponsableTitular, e.IdResponsableSuplente
                FROM dbo.Legal_EventoAlertas a
                INNER JOIN dbo.Legal_CalendarioEventos e ON a.IdEvento = e.IdEvento
                WHERE a.FechaProgramada <= CAST(GETDATE() AS DATE)
                  AND e.FechaEvento >= CAST(GETDATE() AS DATE)
                  AND ISNULL(e.EstadoEvento, 'PENDIENTE') <> 'CUMPLIDO'
                  AND (a.EnviadoTitular = 0 OR a.EnviadoSuplente = 0)
                ORDER BY e.FechaEvento ASC, e.HoraInicio ASC", con))
            using (SqlDataReader ra = cmdA.ExecuteReader())
            {
                while (ra.Read())
                {
                    int idAl = Convert.ToInt32(ra["IdAlerta"]);
                    int idEv = Convert.ToInt32(ra["IdEvento"]);
                    int dias = Convert.ToInt32(ra["DiasAnticipacion"]);
                    bool envT = Convert.ToBoolean(ra["EnviadoTitular"]);
                    bool envS = Convert.ToBoolean(ra["EnviadoSuplente"]);
                    string tit = Convert.ToString(ra["Titulo"]);
                    string cod = Convert.ToString(ra["CodigoExpediente"]);
                    DateTime fec = Convert.ToDateTime(ra["FechaEvento"]);
                    string hr = Convert.ToString(ra["HoraTxt"]);
                    int idT = Convert.ToInt32(ra["IdResponsableTitular"]);
                    int idS = Convert.ToInt32(ra["IdResponsableSuplente"]);

                    if (!envT)
                    {
                        if (!porResp.ContainsKey(idT)) porResp[idT] = new List<AlertaResumenItem>();
                        porResp[idT].Add(new AlertaResumenItem { IdAlerta = idAl, IdEvento = idEv, Titulo = tit, CodigoExp = cod, FechaEvento = fec, HoraTxt = hr, DiasAnticipacion = dias, EsTitular = true });
                    }
                    if (!envS)
                    {
                        if (!porResp.ContainsKey(idS)) porResp[idS] = new List<AlertaResumenItem>();
                        porResp[idS].Add(new AlertaResumenItem { IdAlerta = idAl, IdEvento = idEv, Titulo = tit, CodigoExp = cod, FechaEvento = fec, HoraTxt = hr, DiasAnticipacion = dias, EsTitular = false });
                    }
                }
            }

            int correosEnviados = 0, alertasMarcadas = 0;
            var sinCorreo = new List<string>();
            var rxEmail = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$");

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            using (var smtp = usaOAuth ? null : new SmtpClient(host, puerto))
            {
                if (smtp != null)
                {
                    smtp.EnableSsl = usarSsl;
                    smtp.UseDefaultCredentials = false;
                    smtp.Credentials = new NetworkCredential(remCorreo, clave);
                    smtp.Timeout = 20000;
                }

                foreach (var kv in porResp)
                {
                    if (!respInfo.ContainsKey(kv.Key)) continue;
                    string nomResp = respInfo[kv.Key].Item1;
                    string corResp = respInfo[kv.Key].Item2;
                    if (string.IsNullOrEmpty(corResp) || !rxEmail.IsMatch(corResp))
                    {
                        sinCorreo.Add(nomResp);
                        continue;
                    }

                    var agrupados = new List<Tuple<AlertaResumenItem, string>>();
                    var vistos = new Dictionary<string, List<int>>();
                    var ordenKeys = new List<string>();
                    var primeroPorKey = new Dictionary<string, AlertaResumenItem>();
                    foreach (var it in kv.Value)
                    {
                        string k = it.IdEvento + "_" + (it.EsTitular ? "T" : "S");
                        if (!vistos.ContainsKey(k))
                        {
                            vistos[k] = new List<int>();
                            ordenKeys.Add(k);
                            primeroPorKey[k] = it;
                        }
                        if (!vistos[k].Contains(it.DiasAnticipacion)) vistos[k].Add(it.DiasAnticipacion);
                    }
                    foreach (string k in ordenKeys)
                    {
                        vistos[k].Sort((a, b) => b.CompareTo(a));
                        string avisoTxt = string.Join(" / ", vistos[k].ConvertAll(d => d + "d")) + " antes";
                        agrupados.Add(Tuple.Create(primeroPorKey[k], avisoTxt));
                    }

                    byte[] pdfBytes = GenerarResumenDiarioPdf(nomResp, DateTime.Today, agrupados);
                    int nEv = agrupados.Count;

                    string plainBody =
                        "Estimado/a " + nomResp + ",\r\n\r\n" +
                        "Tiene " + nEv + " actuación(es) o vencimiento(s) próximo(s) en su agenda legal.\r\n" +
                        "Por confidencialidad, el detalle completo se encuentra en el documento PDF adjunto.\r\n\r\n" +
                        "Atentamente,\r\n" + remNombre;

                    string htmlBody =
                        "<!DOCTYPE html><html lang='es'><head><meta charset='utf-8'></head><body style='margin:0;padding:16px;background:#f8fafc;font-family:Segoe UI,Arial,sans-serif;'>" +
                        "<div style='max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #e2e8f0;border-radius:12px;overflow:hidden;'>" +
                        "<div style='background:#0f4c81;color:#ffffff;padding:16px 20px;'>" +
                        "<h2 style='margin:0;font-size:16px;'>Agenda Legal · Resumen Diario</h2>" +
                        "<div style='font-size:12px;color:#bae6fd;margin-top:3px;'>" + DateTime.Today.ToString("dd/MM/yyyy") + "</div></div>" +
                        "<div style='padding:18px 20px;color:#0f172a;font-size:13.5px;line-height:1.6;'>" +
                        "<p style='margin:0 0 10px;'>Estimado/a <strong>" + HttpUtility.HtmlEncode(nomResp) + "</strong>,</p>" +
                        "<p style='margin:0 0 10px;'>Tiene <strong>" + nEv + "</strong> actuación(es) o vencimiento(s) próximo(s) en su agenda.</p>" +
                        "<p style='margin:0 0 14px;color:#475569;font-size:12.5px;background:#f1f5f9;padding:10px 12px;border-radius:8px;'>🔒 Por confidencialidad, el detalle completo de expedientes y plazos se adjunta en el documento PDF.</p>" +
                        "<p style='margin:0;font-size:12px;color:#64748b;'>Atentamente,<br/>" + HttpUtility.HtmlEncode(remNombre) + "</p>" +
                        "</div></div></body></html>";

                    string pdfNom = "Resumen_Legal_" + DateTime.Today.ToString("yyyyMMdd") + ".pdf";
                    string subjRes = "Agenda Legal · Resumen Diario (" + DateTime.Today.ToString("dd/MM/yyyy") + ")";
                    if (usaOAuth)
                    {
                        EnviarMailInstitucionalOAuth(con, provOAuth, usaCorp ? encCorp : encAcc, encRef, expOAuth, remCorreo, remNombre, corResp, subjRes, plainBody, htmlBody, null, pdfBytes, pdfNom);
                        correosEnviados++;
                    }
                    else
                    {
                        using (var mail = new MailMessage())
                        {
                            mail.From = new MailAddress(remCorreo, remNombre, Encoding.UTF8);
                            mail.ReplyToList.Add(new MailAddress(remCorreo, remNombre));
                            mail.To.Add(corResp);
                            mail.Subject = subjRes;
                            mail.SubjectEncoding = Encoding.UTF8;
                            mail.BodyEncoding = Encoding.UTF8;
                            mail.Priority = MailPriority.Normal;
                            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(plainBody, Encoding.UTF8, "text/plain"));
                            mail.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(htmlBody, Encoding.UTF8, "text/html"));
                            mail.Attachments.Add(new Attachment(new MemoryStream(pdfBytes), pdfNom, "application/pdf"));
                            smtp.Send(mail);
                            correosEnviados++;
                        }
                    }

                    foreach (var it in kv.Value)
                    {
                        string colUpd = it.EsTitular ? "EnviadoTitular = 1" : "EnviadoSuplente = 1";
                        using (SqlCommand cmdU = new SqlCommand("UPDATE dbo.Legal_EventoAlertas SET " + colUpd + " WHERE IdAlerta = @Id", con))
                        {
                            cmdU.Parameters.AddWithValue("@Id", it.IdAlerta);
                            cmdU.ExecuteNonQuery();
                            alertasMarcadas++;
                        }
                    }
                }
            }

            return new
            {
                success = true,
                correosEnviados = correosEnviados,
                alertasMarcadas = alertasMarcadas,
                sinCorreo = sinCorreo
            };
        }

        private static string LimpiarTextoPdf(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s)
            {
                if (ch >= 32 && ch <= 255) sb.Append(ch);
                else if (ch == '\u2013' || ch == '\u2014') sb.Append('-');
                else if (ch == '\u00b7') sb.Append('-');
                else sb.Append(' ');
            }
            return sb.ToString();
        }

        private static List<string> EnvolverTextoPdf(string texto, int maxChars)
        {
            var lineas = new List<string>();
            string clean = LimpiarTextoPdf(texto).Trim();
            if (string.IsNullOrEmpty(clean)) return lineas;
            string[] palabras = clean.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var actual = new StringBuilder();
            foreach (string p in palabras)
            {
                if (actual.Length + p.Length + 1 > maxChars && actual.Length > 0)
                {
                    lineas.Add(actual.ToString());
                    actual.Clear();
                }
                if (actual.Length > 0) actual.Append(' ');
                actual.Append(p);
            }
            if (actual.Length > 0) lineas.Add(actual.ToString());
            return lineas;
        }

        private static byte[] GenerarResumenDiarioPdf(string nombreResp, DateTime fechaHoy, List<Tuple<AlertaResumenItem, string>> items)
        {
            var builder = new UglyToad.PdfPig.Writer.PdfDocumentBuilder();
            var fontReg = builder.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.Helvetica);
            var fontBold = builder.AddStandard14Font(UglyToad.PdfPig.Fonts.Standard14Fonts.Standard14Font.HelveticaBold);

            Func<UglyToad.PdfPig.Writer.PdfPageBuilder> nuevaPagina = () =>
            {
                var p = builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
                p.SetTextAndFillColor(15, 76, 129);
                p.DrawRectangle(new UglyToad.PdfPig.Core.PdfPoint(36, 750), 523, 56, 0, true);
                p.SetTextAndFillColor(255, 255, 255);
                p.AddText("Resumen Diario Legal - " + fechaHoy.ToString("dd/MM/yyyy"), 15, new UglyToad.PdfPig.Core.PdfPoint(50, 783), fontBold);
                p.SetTextAndFillColor(186, 230, 253);
                p.AddText("Responsable: " + LimpiarTextoPdf(nombreResp) + "   |   Documento Confidencial", 9.5, new UglyToad.PdfPig.Core.PdfPoint(50, 764), fontReg);

                p.SetTextAndFillColor(241, 245, 249);
                p.DrawRectangle(new UglyToad.PdfPig.Core.PdfPoint(36, 720), 523, 22, 0, true);
                p.SetTextAndFillColor(71, 85, 105);
                p.AddText("FECHA / HORA", 8.5, new UglyToad.PdfPig.Core.PdfPoint(44, 727), fontBold);
                p.AddText("ACTUACION / EXPEDIENTE", 8.5, new UglyToad.PdfPig.Core.PdfPoint(132, 727), fontBold);
                p.AddText("ROL", 8.5, new UglyToad.PdfPig.Core.PdfPoint(400, 727), fontBold);
                p.AddText("AVISO", 8.5, new UglyToad.PdfPig.Core.PdfPoint(466, 727), fontBold);
                return p;
            };

            var page = nuevaPagina();
            double y = 702;

            foreach (var par in items)
            {
                var it = par.Item1;
                string aviso = par.Item2;
                var titLineas = EnvolverTextoPdf(it.Titulo, 42);
                if (titLineas.Count == 0) titLineas.Add("-");
                double rowH = Math.Max(34, titLineas.Count * 13 + (string.IsNullOrEmpty(it.CodigoExp) ? 8 : 20));

                if (y - rowH < 56)
                {
                    page.SetTextAndFillColor(100, 116, 139);
                    page.AddText("Numeros-Asesoría Legal y Tributaria (Uso Confidencial)", 8, new UglyToad.PdfPig.Core.PdfPoint(36, 28), fontReg);
                    page = nuevaPagina();
                    y = 702;
                }

                page.SetTextAndFillColor(15, 23, 42);
                page.AddText(it.FechaEvento.ToString("dd/MM/yyyy"), 9.5, new UglyToad.PdfPig.Core.PdfPoint(44, y), fontBold);
                page.SetTextAndFillColor(100, 116, 139);
                page.AddText(LimpiarTextoPdf(it.HoraTxt), 8.5, new UglyToad.PdfPig.Core.PdfPoint(44, y - 12), fontReg);

                double ty = y;
                page.SetTextAndFillColor(15, 23, 42);
                foreach (string ln in titLineas)
                {
                    page.AddText(ln, 9.5, new UglyToad.PdfPig.Core.PdfPoint(132, ty), fontBold);
                    ty -= 12.5;
                }
                if (!string.IsNullOrEmpty(it.CodigoExp))
                {
                    page.SetTextAndFillColor(15, 76, 129);
                    page.AddText(LimpiarTextoPdf(it.CodigoExp), 8.5, new UglyToad.PdfPig.Core.PdfPoint(132, ty), fontReg);
                }

                page.SetTextAndFillColor(15, 23, 42);
                page.AddText(it.EsTitular ? "Titular" : "Suplente", 9, new UglyToad.PdfPig.Core.PdfPoint(400, y), fontReg);
                page.SetTextAndFillColor(190, 18, 60);
                page.AddText(LimpiarTextoPdf(aviso), 8.5, new UglyToad.PdfPig.Core.PdfPoint(466, y), fontBold);

                double lineY = y - rowH + 8;
                page.SetStrokeColor(226, 232, 240);
                page.DrawLine(new UglyToad.PdfPig.Core.PdfPoint(36, lineY), new UglyToad.PdfPig.Core.PdfPoint(559, lineY), 0.7);
                y = lineY - 14;
            }

            page.SetTextAndFillColor(100, 116, 139);
            page.AddText("Numeros-Asesoría Legal y Tributaria (Documento Confidencial)", 8, new UglyToad.PdfPig.Core.PdfPoint(36, 28), fontReg);
            return builder.Build();
        }

        private static void AsegurarFeriadosAutomaticos(SqlConnection con, int anio, JavaScriptSerializer js)
        {
            try
            {
                var faltantes = new List<Tuple<string, string>>();
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT DISTINCT UPPER(LTRIM(RTRIM(p.CodigoISO))) AS Cod, LTRIM(RTRIM(p.Nombre)) AS Nom
                    FROM dbo.LegalPaises p
                    WHERE ISNULL(p.Activo, 1) = 1
                      AND LEN(LTRIM(RTRIM(ISNULL(p.CodigoISO, '')))) = 2
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.Legal_FeriadosPais f
                          WHERE f.CodigoPais = UPPER(LTRIM(RTRIM(p.CodigoISO)))
                            AND YEAR(f.FechaFeriado) = @Anio
                      )", con))
                {
                    cmd.Parameters.AddWithValue("@Anio", anio);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                            faltantes.Add(Tuple.Create(Convert.ToString(r["Cod"]), Convert.ToString(r["Nom"])));
                    }
                }
                if (faltantes.Count == 0) return;

                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                foreach (var p in faltantes)
                {
                    try
                    {
                        var req = (HttpWebRequest)WebRequest.Create("https://date.nager.at/api/v3/PublicHolidays/" + anio + "/" + p.Item1);
                        req.Method = "GET";
                        req.Timeout = 3500;
                        string jsonApi;
                        using (var resp = (HttpWebResponse)req.GetResponse())
                        using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                            jsonApi = sr.ReadToEnd();

                        var lista = js.Deserialize<List<Dictionary<string, object>>>(jsonApi);
                        if (lista == null) continue;
                        foreach (var item in lista)
                        {
                            DateTime? fFer = ParseFecha(Str(item, "date"));
                            if (!fFer.HasValue) continue;
                            string nomFer = Str(item, "localName");
                            if (string.IsNullOrWhiteSpace(nomFer)) nomFer = Str(item, "name");
                            if (string.IsNullOrWhiteSpace(nomFer)) continue;
                            if (nomFer.Length > 140) nomFer = nomFer.Substring(0, 140);
                            bool esGlobal = !item.ContainsKey("global") || item["global"] == null || Convert.ToBoolean(item["global"]);
                            string ambito = esGlobal ? "Nacional" : "Local / Regional";

                            using (SqlCommand cmdIns = new SqlCommand(@"
                                IF NOT EXISTS (SELECT 1 FROM dbo.Legal_FeriadosPais WHERE CodigoPais = @Cod AND FechaFeriado = @Fec)
                                    INSERT INTO dbo.Legal_FeriadosPais (CodigoPais, NombrePais, FechaFeriado, NombreFeriado, Ambito, Activo)
                                    VALUES (@Cod, @NomP, @Fec, @NomF, @Amb, 1);", con))
                            {
                                cmdIns.Parameters.AddWithValue("@Cod", p.Item1);
                                cmdIns.Parameters.AddWithValue("@NomP", p.Item2);
                                cmdIns.Parameters.AddWithValue("@Fec", fFer.Value);
                                cmdIns.Parameters.AddWithValue("@NomF", nomFer);
                                cmdIns.Parameters.AddWithValue("@Amb", ambito);
                                cmdIns.ExecuteNonQuery();
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static object GenerarEnlaceVideoCorporativo(SqlConnection con, Dictionary<string, object> data, JavaScriptSerializer js)
        {
            string mod = Str(data, "modalidad", "ZOOM").ToUpperInvariant();
            string titulo = Str(data, "titulo", "Reunión Legal");
            DateTime fEv = ParseFecha(Str(data, "fechaEvento")) ?? DateTime.Today;
            int hIni, mIni, hFin, mFin;
            ParseHoraTexto(Str(data, "horaInicioTexto"), 9, out hIni, out mIni);
            ParseHoraTexto(Str(data, "horaFinTexto"), Math.Min(23, hIni + 1), out hFin, out mFin);
            DateTime dtIni = fEv.Date.AddHours(hIni).AddMinutes(mIni);
            DateTime dtFin = fEv.Date.AddHours(hFin).AddMinutes(mFin);
            if (dtFin <= dtIni) dtFin = dtIni.AddHours(1);
            int durMin = Math.Max(15, (int)Math.Round((dtFin - dtIni).TotalMinutes));

            string zAcc = "", zCli = "", zSec = "", tTen = "", tCli = "", tSec = "", tOrg = "";
            using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 * FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    zAcc = Convert.ToString(r["ZoomAccountId"] ?? "");
                    zCli = Convert.ToString(r["ZoomClientId"] ?? "");
                    zSec = Convert.ToString(r["ZoomClientSecret"] ?? "");
                    tTen = Convert.ToString(r["TeamsTenantId"] ?? "");
                    tCli = Convert.ToString(r["TeamsClientId"] ?? "");
                    tSec = Convert.ToString(r["TeamsClientSecret"] ?? "");
                    tOrg = Convert.ToString(r["TeamsOrganizerUser"] ?? "");
                }
            }

            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

            if (mod == "ZOOM")
            {
                if (string.IsNullOrWhiteSpace(zAcc) || string.IsNullOrWhiteSpace(zCli) || string.IsNullOrWhiteSpace(zSec))
                    return new { success = false, needsConfig = true, error = "Las credenciales corporativas de Zoom aún no están configuradas en Configuración Legal." };

                string tokUrl = "https://zoom.us/oauth/token?grant_type=account_credentials&account_id=" + HttpUtility.UrlEncode(zAcc);
                string basic = Convert.ToBase64String(Encoding.UTF8.GetBytes(zCli + ":" + zSec));
                string tokJson = HttpJsonRequest("POST", tokUrl, "Basic " + basic, null);
                var tokObj = js.Deserialize<Dictionary<string, object>>(tokJson);
                string access = (tokObj != null && tokObj.ContainsKey("access_token")) ? Convert.ToString(tokObj["access_token"]) : "";
                if (string.IsNullOrEmpty(access))
                    return new { success = false, error = "No se pudo autenticar con Zoom." };

                string body = js.Serialize(new
                {
                    topic = titulo,
                    type = 2,
                    start_time = dtIni.ToString("yyyy-MM-ddTHH:mm:00"),
                    duration = durMin,
                    timezone = "America/Guayaquil"
                });
                string meetJson = HttpJsonRequest("POST", "https://api.zoom.us/v2/users/me/meetings", "Bearer " + access, body);
                var meetObj = js.Deserialize<Dictionary<string, object>>(meetJson);
                string joinUrl = (meetObj != null && meetObj.ContainsKey("join_url")) ? Convert.ToString(meetObj["join_url"]) : "";
                string zoomId = (meetObj != null && meetObj.ContainsKey("id")) ? Convert.ToString(meetObj["id"]) : "";
                string zoomPass = (meetObj != null && meetObj.ContainsKey("password")) ? Convert.ToString(meetObj["password"]) : "";
                if (string.IsNullOrEmpty(joinUrl))
                    return new { success = false, error = "Zoom no devolvió un enlace de reunión." };
                return new { success = true, url = joinUrl, meetingId = zoomId, passcode = zoomPass };
            }

            if (mod == "TEAMS")
            {
                if (string.IsNullOrWhiteSpace(tTen) || string.IsNullOrWhiteSpace(tCli) || string.IsNullOrWhiteSpace(tSec) || string.IsNullOrWhiteSpace(tOrg))
                    return new { success = false, needsConfig = true, error = "Las credenciales corporativas de Microsoft Teams aún no están configuradas en Configuración Legal." };

                string tokUrl = "https://login.microsoftonline.com/" + HttpUtility.UrlEncode(tTen) + "/oauth2/v2.0/token";
                string formBody = "client_id=" + HttpUtility.UrlEncode(tCli) + "&scope=" + HttpUtility.UrlEncode("https://graph.microsoft.com/.default") +
                    "&client_secret=" + HttpUtility.UrlEncode(tSec) + "&grant_type=client_credentials";
                string tokJson = HttpFormPost(tokUrl, formBody);
                var tokObj = js.Deserialize<Dictionary<string, object>>(tokJson);
                string access = (tokObj != null && tokObj.ContainsKey("access_token")) ? Convert.ToString(tokObj["access_token"]) : "";
                if (string.IsNullOrEmpty(access))
                    return new { success = false, error = "No se pudo autenticar con Microsoft 365." };

                string body = js.Serialize(new
                {
                    subject = titulo,
                    startDateTime = dtIni.ToString("yyyy-MM-ddTHH:mm:00-05:00"),
                    endDateTime = dtFin.ToString("yyyy-MM-ddTHH:mm:00-05:00")
                });
                string meetUrl = "https://graph.microsoft.com/v1.0/users/" + HttpUtility.UrlEncode(tOrg) + "/onlineMeetings";
                string meetJson = HttpJsonRequest("POST", meetUrl, "Bearer " + access, body);
                var meetObj = js.Deserialize<Dictionary<string, object>>(meetJson);
                string joinUrl = (meetObj != null && meetObj.ContainsKey("joinWebUrl")) ? Convert.ToString(meetObj["joinWebUrl"]) : "";
                if (string.IsNullOrEmpty(joinUrl))
                    return new { success = false, error = "Microsoft Teams no devolvió un enlace de reunión." };
                return new { success = true, url = joinUrl };
            }

            return new { success = false, error = "Selecciona modalidad Zoom o Microsoft Teams." };
        }

        private static string HttpJsonRequest(string method, string url, string authHeader, string jsonBody)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Headers["Authorization"] = authHeader;
            req.ContentType = "application/json; charset=utf-8";
            if (jsonBody != null)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(jsonBody);
                req.ContentLength = bytes.Length;
                using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    return sr.ReadToEnd();
            }
            catch (WebException wex)
            {
                if (wex.Response != null)
                {
                    using (var sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8))
                    {
                        string errBody = sr.ReadToEnd();
                        throw new Exception("Error API Video: " + errBody);
                    }
                }
                throw;
            }
        }

        private static string HttpFormPost(string url, string formBody)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/x-www-form-urlencoded";
            byte[] bytes = Encoding.UTF8.GetBytes(formBody);
            req.ContentLength = bytes.Length;
            using (var s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                return sr.ReadToEnd();
        }

        private static void RegenerarAlertasEvento(SqlConnection con, int idEvento, string tipoActuacion, DateTime fechaEvento)
        {
            using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.Legal_EventoAlertas WHERE IdEvento = @Id", con))
            {
                cmdDel.Parameters.AddWithValue("@Id", idEvento);
                cmdDel.ExecuteNonQuery();
            }

            int[] diasLista;
            if (tipoActuacion == "PODER" || tipoActuacion == "SOCIETARIO") diasLista = new[] { 90, 60 };
            else if (tipoActuacion == "REUNION") diasLista = new[] { 1 };
            else diasLista = new[] { 30, 15, 7, 3, 1 };

            foreach (int d in diasLista)
            {
                DateTime fProg = fechaEvento.Date.AddDays(-d);
                using (SqlCommand cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.Legal_EventoAlertas (IdEvento, DiasAnticipacion, FechaProgramada, EnviadoTitular, EnviadoSuplente)
                    VALUES (@Ev, @D, @F, 0, 0);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Ev", idEvento);
                    cmdIns.Parameters.AddWithValue("@D", d);
                    cmdIns.Parameters.AddWithValue("@F", fProg);
                    cmdIns.ExecuteNonQuery();
                }
            }
        }

        private static void AsegurarEsquemaYSemilla(SqlConnection con)
        {
            if (_esquemaInicializado) return;

            string ddl = @"
                IF OBJECT_ID('dbo.Legal_CalendarioEventos', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_CalendarioEventos (
                        IdEvento INT IDENTITY(1,1) PRIMARY KEY,
                        CodigoExpediente NVARCHAR(40) NULL,
                        Titulo NVARCHAR(200) NOT NULL,
                        TipoActuacion NVARCHAR(30) NOT NULL,
                        CodigoPais NVARCHAR(10) NOT NULL,
                        ZonaHoraria NVARCHAR(60) NOT NULL,
                        FechaEvento DATE NOT NULL,
                        HoraInicio INT NOT NULL,
                        HoraFin INT NOT NULL,
                        TipoComputo NVARCHAR(20) NULL,
                        FechaNotificacion DATE NULL,
                        DiasPlazo INT NULL,
                        ConfirmadoPorAbogada BIT NOT NULL DEFAULT 1,
                        IdResponsableTitular INT NOT NULL,
                        IdResponsableSuplente INT NOT NULL,
                        Modalidad NVARCHAR(20) NULL,
                        EnlaceODireccion NVARCHAR(400) NULL,
                        CorreosInvitados NVARCHAR(500) NULL,
                        ResumenHorasLocales NVARCHAR(300) NULL,
                        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'HoraInicioTexto') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD HoraInicioTexto NVARCHAR(5) NULL;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'HoraFinTexto') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD HoraFinTexto NVARCHAR(5) NULL;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'EstadoEvento') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD EstadoEvento NVARCHAR(20) NOT NULL CONSTRAINT DF_LegalCalEv_Estado DEFAULT ('PENDIENTE');
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'FechaCumplimiento') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD FechaCumplimiento DATETIME NULL;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'ObservacionCierre') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD ObservacionCierre NVARCHAR(500) NULL;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'CerradoSinArchivo') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD CerradoSinArchivo BIT NOT NULL CONSTRAINT DF_LegalCalEv_SinArch DEFAULT (0);
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'MeetingId') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD MeetingId NVARCHAR(60) NULL;
                IF COL_LENGTH('dbo.Legal_CalendarioEventos', 'MeetingPasscode') IS NULL
                    ALTER TABLE dbo.Legal_CalendarioEventos ADD MeetingPasscode NVARCHAR(60) NULL;
                IF OBJECT_ID('dbo.Legal_CalendarioEvidencias', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_CalendarioEvidencias (
                        IdEvidencia INT IDENTITY(1,1) PRIMARY KEY,
                        IdEvento INT NOT NULL,
                        NombreArchivo NVARCHAR(260) NOT NULL,
                        ContentType NVARCHAR(120) NOT NULL,
                        TamanoBytes BIGINT NOT NULL,
                        Contenido VARBINARY(MAX) NOT NULL,
                        SubidoPor NVARCHAR(120) NULL,
                        FechaSubida DATETIME NOT NULL DEFAULT GETDATE()
                    );
                    CREATE INDEX IX_LegalCalEvidencias_IdEvento ON dbo.Legal_CalendarioEvidencias (IdEvento);
                END;
                IF OBJECT_ID('dbo.LegalResponsables', 'U') IS NOT NULL AND COL_LENGTH('dbo.LegalResponsables', 'Correo') IS NULL
                    ALTER TABLE dbo.LegalResponsables ADD Correo NVARCHAR(150) NULL;
                IF OBJECT_ID('dbo.LegalConfigVideo', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalConfigVideo (
                        ConfigId INT PRIMARY KEY,
                        ZoomAccountId NVARCHAR(150) NULL,
                        ZoomClientId NVARCHAR(150) NULL,
                        ZoomClientSecret NVARCHAR(250) NULL,
                        TeamsTenantId NVARCHAR(150) NULL,
                        TeamsClientId NVARCHAR(150) NULL,
                        TeamsClientSecret NVARCHAR(250) NULL,
                        TeamsOrganizerUser NVARCHAR(150) NULL,
                        FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;

                IF OBJECT_ID('dbo.Legal_FeriadosPais', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_FeriadosPais (
                        IdFeriado INT IDENTITY(1,1) PRIMARY KEY,
                        CodigoPais NVARCHAR(10) NOT NULL,
                        NombrePais NVARCHAR(60) NOT NULL,
                        FechaFeriado DATE NOT NULL,
                        NombreFeriado NVARCHAR(150) NOT NULL,
                        Ambito NVARCHAR(40) NOT NULL,
                        Activo BIT NOT NULL DEFAULT 1
                    );
                END;

                IF OBJECT_ID('dbo.Legal_EventoAlertas', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_EventoAlertas (
                        IdAlerta INT IDENTITY(1,1) PRIMARY KEY,
                        IdEvento INT NOT NULL,
                        DiasAnticipacion INT NOT NULL,
                        FechaProgramada DATE NOT NULL,
                        EnviadoTitular BIT NOT NULL DEFAULT 0,
                        EnviadoSuplente BIT NOT NULL DEFAULT 0
                    );
                END;

                IF OBJECT_ID('dbo.Legal_ReunionAcuerdos', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_ReunionAcuerdos (
                        IdAcuerdo INT IDENTITY(1,1) PRIMARY KEY,
                        IdEvento INT NOT NULL,
                        DescripcionAcuerdo NVARCHAR(400) NOT NULL,
                        IdTareaGenerada INT NULL,
                        ConvertidoATarea BIT NOT NULL DEFAULT 0,
                        FechaRegistro DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;";
            using (SqlCommand cmd = new SqlCommand(ddl, con))
                cmd.ExecuteNonQuery();

            int cFer = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.Legal_FeriadosPais", con).ExecuteScalar());
            if (cFer == 0)
            {
                string seedFer = @"
                    INSERT INTO dbo.Legal_FeriadosPais (CodigoPais, NombrePais, FechaFeriado, NombreFeriado, Ambito, Activo) VALUES
                    ('EC', N'Ecuador', '2026-01-01', N'Año Nuevo', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-02-16', N'Carnaval (Lunes)', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-02-17', N'Carnaval (Martes)', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-04-03', N'Viernes Santo', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-05-01', N'Día del Trabajo', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-05-24', N'Batalla del Pichincha', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-08-10', N'Primer Grito de Independencia', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-10-09', N'Independencia de Guayaquil', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-11-02', N'Día de los Difuntos', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-11-03', N'Independencia de Cuenca', N'Nacional', 1),
                    ('EC', N'Ecuador', '2026-12-06', N'Fundación de Quito', N'Local / Cantonal', 1),
                    ('EC', N'Ecuador', '2026-12-25', N'Navidad', N'Nacional', 1),

                    ('BR', N'Brasil', '2026-01-01', N'Confraternização Universal', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-02-17', N'Carnaval', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-04-03', N'Sexta-feira Santa', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-04-21', N'Tiradentes', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-05-01', N'Dia do Trabalho', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-09-07', N'Independência do Brasil', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-10-12', N'Nossa Senhora Aparecida', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-11-02', N'Finados', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-11-15', N'Proclamação da República', N'Nacional', 1),
                    ('BR', N'Brasil', '2026-12-25', N'Natal', N'Nacional', 1),

                    ('CO', N'Colombia', '2026-01-01', N'Año Nuevo', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-04-02', N'Jueves Santo', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-04-03', N'Viernes Santo', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-05-01', N'Día del Trabajo', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-07-20', N'Día de la Independencia', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-08-07', N'Batalla de Boyacá', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-12-08', N'Inmaculada Concepción', N'Nacional', 1),
                    ('CO', N'Colombia', '2026-12-25', N'Navidad', N'Nacional', 1),

                    ('PE', N'Perú', '2026-01-01', N'Año Nuevo', N'Nacional', 1),
                    ('PE', N'Perú', '2026-04-02', N'Jueves Santo', N'Nacional', 1),
                    ('PE', N'Perú', '2026-04-03', N'Viernes Santo', N'Nacional', 1),
                    ('PE', N'Perú', '2026-05-01', N'Día del Trabajo', N'Nacional', 1),
                    ('PE', N'Perú', '2026-07-28', N'Fiestas Patrias', N'Nacional', 1),
                    ('PE', N'Perú', '2026-07-29', N'Fiestas Patrias', N'Nacional', 1),
                    ('PE', N'Perú', '2026-08-30', N'Santa Rosa de Lima', N'Nacional', 1),
                    ('PE', N'Perú', '2026-12-25', N'Navidad', N'Nacional', 1),

                    ('MX', N'México', '2026-01-01', N'Año Nuevo', N'Nacional', 1),
                    ('MX', N'México', '2026-02-02', N'Día de la Constitución', N'Nacional', 1),
                    ('MX', N'México', '2026-03-16', N'Natalicio de Benito Juárez', N'Nacional', 1),
                    ('MX', N'México', '2026-05-01', N'Día del Trabajo', N'Nacional', 1),
                    ('MX', N'México', '2026-09-16', N'Día de la Independencia', N'Nacional', 1),
                    ('MX', N'México', '2026-11-16', N'Revolución Mexicana', N'Nacional', 1),
                    ('MX', N'México', '2026-12-25', N'Navidad', N'Nacional', 1);";
                using (SqlCommand cmdSF = new SqlCommand(seedFer, con))
                    cmdSF.ExecuteNonQuery();
            }

            int cEv = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.Legal_CalendarioEventos", con).ExecuteScalar());
            if (cEv == 0)
            {
                int idTit = 1, idSup = 2;
                using (SqlCommand cmdR = new SqlCommand("SELECT TOP 2 ResponsableId FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY ResponsableId ASC", con))
                using (SqlDataReader rr = cmdR.ExecuteReader())
                {
                    if (rr.Read()) idTit = Convert.ToInt32(rr[0]);
                    if (rr.Read()) idSup = Convert.ToInt32(rr[0]);
                }
                if (idSup == idTit) idSup = idTit + 1;

                string cod1 = "", cod2 = "";
                using (SqlCommand cmdE = new SqlCommand("SELECT TOP 2 CodigoIdentificador FROM dbo.LegalExpedientes ORDER BY ExpedienteId ASC", con))
                using (SqlDataReader re = cmdE.ExecuteReader())
                {
                    if (re.Read()) cod1 = Convert.ToString(re[0]);
                    if (re.Read()) cod2 = Convert.ToString(re[0]);
                }

                DateTime lunes = DateTime.Today.AddDays(-((7 + (int)DateTime.Today.DayOfWeek - (int)DayOfWeek.Monday) % 7));
                string seedEv = @"
                    INSERT INTO dbo.Legal_CalendarioEventos
                        (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin, TipoComputo, FechaNotificacion, DiasPlazo, ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente, Modalidad, EnlaceODireccion, CorreosInvitados, ResumenHorasLocales)
                    VALUES
                        (@C1, N'Contestación de demanda laboral (Término judicial)', 'PLAZO', 'EC', 'America/Guayaquil', @D1, 10, 12, 'HABILES', DATEADD(day, -10, @D1), 10, 1, @T, @S, 'NINGUNA', NULL, NULL, N'Ecuador 10:00'),
                        (@C2, N'Revisión de contrato regional Nipponflex', 'REUNION', 'BR', 'America/Guayaquil', @D2, 11, 12, NULL, NULL, NULL, 1, @T, @S, 'ZOOM', N'https://zoom.us/j/9482710394', N'legal@nipponflex.com; gerencia@numerosasesores.com', N'EC/CO/PE 11:00 · BR 13:00 · MX 10:00'),
                        (@C2, N'Vencimiento Nombramiento Gerente General', 'PODER', 'EC', 'America/Guayaquil', @D3, 15, 16, 'CALENDARIO', DATEADD(day, -30, @D3), 30, 1, @T, @S, 'NINGUNA', NULL, NULL, N'Ecuador 15:00'),
                        (@C1, N'Protocolización de Acta y Firma en Notaría 18', 'NOTARIAL', 'EC', 'America/Guayaquil', @D4, 9, 11, 'HABILES', DATEADD(day, -5, @D4), 5, 1, @T, @S, 'PRESENCIAL', N'Notaría 18 del Cantón Quito, Av. Amazonas', N'notaria18@uio.ec', N'Ecuador 09:00');";

                using (SqlCommand cmdSE = new SqlCommand(seedEv, con))
                {
                    cmdSE.Parameters.AddWithValue("@C1", string.IsNullOrEmpty(cod1) ? (object)DBNull.Value : cod1);
                    cmdSE.Parameters.AddWithValue("@C2", string.IsNullOrEmpty(cod2) ? (object)DBNull.Value : cod2);
                    cmdSE.Parameters.AddWithValue("@D1", lunes.AddDays(1));
                    cmdSE.Parameters.AddWithValue("@D2", lunes.AddDays(2));
                    cmdSE.Parameters.AddWithValue("@D3", lunes.AddDays(3));
                    cmdSE.Parameters.AddWithValue("@D4", lunes.AddDays(4));
                    cmdSE.Parameters.AddWithValue("@T", idTit);
                    cmdSE.Parameters.AddWithValue("@S", idSup);
                    cmdSE.ExecuteNonQuery();
                }

                var evIds = new List<Tuple<int, string, DateTime>>();
                using (SqlCommand cmdL = new SqlCommand("SELECT IdEvento, TipoActuacion, FechaEvento FROM dbo.Legal_CalendarioEventos", con))
                using (SqlDataReader rl = cmdL.ExecuteReader())
                {
                    while (rl.Read())
                        evIds.Add(Tuple.Create(Convert.ToInt32(rl[0]), Convert.ToString(rl[1]), Convert.ToDateTime(rl[2])));
                }
                foreach (var item in evIds) RegenerarAlertasEvento(con, item.Item1, item.Item2, item.Item3);
            }

            _esquemaInicializado = true;
        }

        private static object ObtenerPayloadCompleto(SqlConnection con)
        {
            var responsables = new List<object>();
            var mapResp = new Dictionary<int, string>();
            using (SqlCommand cmdR = new SqlCommand("SELECT ResponsableId, Nombre, ISNULL(Cargo,'Abogada') AS Cargo, ISNULL(Correo,'') AS Correo FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
            using (SqlDataReader rr = cmdR.ExecuteReader())
            {
                while (rr.Read())
                {
                    int rId = Convert.ToInt32(rr["ResponsableId"]);
                    string rNom = Convert.ToString(rr["Nombre"]);
                    mapResp[rId] = rNom;
                    responsables.Add(new { id = rId, nombre = rNom, cargo = Convert.ToString(rr["Cargo"]), correo = Convert.ToString(rr["Correo"]) });
                }
            }

            var asuntos = new List<object>();
            var rxCorAsunto = new Regex(@"[^\s,;<>""']+@[^\s,;<>""']+\.[^\s,;<>""']{2,}", RegexOptions.IgnoreCase);
            using (SqlCommand cmdA = new SqlCommand(@"
                SELECT TOP 150 e.ExpedienteId, e.CodigoIdentificador, e.Titulo,
                       ISNULL(c.Email, '') AS ClienteEmail,
                       ISNULL(cp.ContactoAbogado, '') AS ContactoContra
                FROM dbo.LegalExpedientes e
                LEFT JOIN dbo.LegalClientes c ON e.ClienteId = c.ClienteId
                LEFT JOIN dbo.LegalContrapartes cp ON e.ContraparteId = cp.ContraparteId
                ORDER BY e.ExpedienteId DESC", con))
            using (SqlDataReader ra = cmdA.ExecuteReader())
            {
                while (ra.Read())
                {
                    var correosAsunto = new List<string>();
                    var seenCor = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    string rawCor = (Convert.ToString(ra["ClienteEmail"]) ?? "") + ";" + (Convert.ToString(ra["ContactoContra"]) ?? "");
                    foreach (Match m in rxCorAsunto.Matches(rawCor))
                    {
                        string em = m.Value.Trim();
                        if (seenCor.Add(em)) correosAsunto.Add(em);
                    }
                    asuntos.Add(new
                    {
                        id = Convert.ToInt32(ra["ExpedienteId"]),
                        codigo = Convert.ToString(ra["CodigoIdentificador"]),
                        titulo = Convert.ToString(ra["Titulo"]),
                        correos = correosAsunto
                    });
                }
            }

            var feriados = new List<object>();
            using (SqlCommand cmdF = new SqlCommand("SELECT IdFeriado, CodigoPais, NombrePais, FechaFeriado, NombreFeriado, Ambito, Activo FROM dbo.Legal_FeriadosPais WHERE Activo = 1 ORDER BY FechaFeriado ASC", con))
            using (SqlDataReader rf = cmdF.ExecuteReader())
            {
                while (rf.Read())
                {
                    DateTime ff = Convert.ToDateTime(rf["FechaFeriado"]);
                    feriados.Add(new
                    {
                        idFeriado = Convert.ToInt32(rf["IdFeriado"]),
                        codigoPais = Convert.ToString(rf["CodigoPais"]),
                        nombrePais = Convert.ToString(rf["NombrePais"]),
                        fecha = ff.ToString("yyyy-MM-dd"),
                        fechaFmt = ff.ToString("dd/MM/yyyy"),
                        nombreFeriado = Convert.ToString(rf["NombreFeriado"]),
                        ambito = Convert.ToString(rf["Ambito"])
                    });
                }
            }

            var alertasPorEv = new Dictionary<int, List<object>>();
            using (SqlCommand cmdAl = new SqlCommand("SELECT IdAlerta, IdEvento, DiasAnticipacion, FechaProgramada, EnviadoTitular, EnviadoSuplente FROM dbo.Legal_EventoAlertas ORDER BY DiasAnticipacion DESC", con))
            using (SqlDataReader ral = cmdAl.ExecuteReader())
            {
                while (ral.Read())
                {
                    int evId = Convert.ToInt32(ral["IdEvento"]);
                    if (!alertasPorEv.ContainsKey(evId)) alertasPorEv[evId] = new List<object>();
                    alertasPorEv[evId].Add(new
                    {
                        idAlerta = Convert.ToInt32(ral["IdAlerta"]),
                        diasAnticipacion = Convert.ToInt32(ral["DiasAnticipacion"]),
                        fechaProgramada = Convert.ToDateTime(ral["FechaProgramada"]).ToString("dd/MM/yyyy"),
                        enviadoTitular = Convert.ToBoolean(ral["EnviadoTitular"]),
                        enviadoSuplente = Convert.ToBoolean(ral["EnviadoSuplente"])
                    });
                }
            }

            var acuerdosPorEv = new Dictionary<int, List<object>>();
            using (SqlCommand cmdAc = new SqlCommand("SELECT IdAcuerdo, IdEvento, DescripcionAcuerdo, IdTareaGenerada, ConvertidoATarea, FechaRegistro FROM dbo.Legal_ReunionAcuerdos ORDER BY IdAcuerdo ASC", con))
            using (SqlDataReader rac = cmdAc.ExecuteReader())
            {
                while (rac.Read())
                {
                    int evId = Convert.ToInt32(rac["IdEvento"]);
                    if (!acuerdosPorEv.ContainsKey(evId)) acuerdosPorEv[evId] = new List<object>();
                    acuerdosPorEv[evId].Add(new
                    {
                        idAcuerdo = Convert.ToInt32(rac["IdAcuerdo"]),
                        descripcionAcuerdo = Convert.ToString(rac["DescripcionAcuerdo"]),
                        idTareaGenerada = rac["IdTareaGenerada"] == DBNull.Value ? 0 : Convert.ToInt32(rac["IdTareaGenerada"]),
                        convertidoATarea = Convert.ToBoolean(rac["ConvertidoATarea"])
                    });
                }
            }

            var evidenciaPorEv = new Dictionary<int, object>();
            using (SqlCommand cmdEvd = new SqlCommand(@"
                SELECT IdEvidencia, IdEvento, NombreArchivo, ISNULL(ContentType,'') AS ContentType, TamanoBytes, ISNULL(SubidoPor,'') AS SubidoPor, FechaSubida
                FROM dbo.Legal_CalendarioEvidencias
                ORDER BY IdEvidencia ASC;", con))
            using (SqlDataReader rEvd = cmdEvd.ExecuteReader())
            {
                while (rEvd.Read())
                {
                    int evId = Convert.ToInt32(rEvd["IdEvento"]);
                    string ct = Convert.ToString(rEvd["ContentType"]);
                    string nom = Convert.ToString(rEvd["NombreArchivo"]);
                    bool esImg = ct.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ||
                                 nom.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                                 nom.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                                 nom.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                                 nom.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ||
                                 nom.EndsWith(".gif", StringComparison.OrdinalIgnoreCase);
                    evidenciaPorEv[evId] = new
                    {
                        idEvidencia = Convert.ToInt32(rEvd["IdEvidencia"]),
                        nombreArchivo = nom,
                        contentType = ct,
                        tamanoBytes = Convert.ToInt64(rEvd["TamanoBytes"]),
                        esImagen = esImg,
                        subidoPor = Convert.ToString(rEvd["SubidoPor"]),
                        fechaSubidaFmt = Convert.ToDateTime(rEvd["FechaSubida"]).ToString("dd/MM/yyyy HH:mm")
                    };
                }
            }

            var eventos = new List<object>();
            using (SqlCommand cmdEv = new SqlCommand(@"
                SELECT IdEvento, ISNULL(CodigoExpediente,'') AS CodigoExpediente, Titulo, TipoActuacion,
                       CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin,
                       ISNULL(HoraInicioTexto, RIGHT('0' + CAST(HoraInicio AS VARCHAR(2)), 2) + ':00') AS HoraInicioTexto,
                       ISNULL(HoraFinTexto, RIGHT('0' + CAST(HoraFin AS VARCHAR(2)), 2) + ':00') AS HoraFinTexto,
                       ISNULL(TipoComputo,'') AS TipoComputo, FechaNotificacion, DiasPlazo,
                       ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente,
                       ISNULL(Modalidad,'NINGUNA') AS Modalidad, ISNULL(EnlaceODireccion,'') AS EnlaceODireccion,
                       ISNULL(MeetingId,'') AS MeetingId, ISNULL(MeetingPasscode,'') AS MeetingPasscode,
                       ISNULL(CorreosInvitados,'') AS CorreosInvitados, ISNULL(ResumenHorasLocales,'') AS ResumenHorasLocales,
                       ISNULL(EstadoEvento,'PENDIENTE') AS EstadoEvento, FechaCumplimiento,
                       ISNULL(ObservacionCierre,'') AS ObservacionCierre,
                       ISNULL(CerradoSinArchivo, 0) AS CerradoSinArchivo
                FROM dbo.Legal_CalendarioEventos
                ORDER BY FechaEvento ASC, HoraInicio ASC", con))
            using (SqlDataReader re = cmdEv.ExecuteReader())
            {
                while (re.Read())
                {
                    int evId = Convert.ToInt32(re["IdEvento"]);
                    int idT = Convert.ToInt32(re["IdResponsableTitular"]);
                    int idS = Convert.ToInt32(re["IdResponsableSuplente"]);
                    string nomT = mapResp.ContainsKey(idT) ? mapResp[idT] : ("Resp. #" + idT);
                    string nomS = mapResp.ContainsKey(idS) ? mapResp[idS] : ("Resp. #" + idS);
                    DateTime fEv = Convert.ToDateTime(re["FechaEvento"]);

                    eventos.Add(new
                    {
                        idEvento = evId,
                        codigoExpediente = Convert.ToString(re["CodigoExpediente"]),
                        titulo = Convert.ToString(re["Titulo"]),
                        tipoActuacion = Convert.ToString(re["TipoActuacion"]),
                        codigoPais = Convert.ToString(re["CodigoPais"]),
                        zonaHoraria = Convert.ToString(re["ZonaHoraria"]),
                        fechaEvento = fEv.ToString("yyyy-MM-dd"),
                        fechaEventoFmt = fEv.ToString("dd/MM/yyyy"),
                        horaInicio = Convert.ToInt32(re["HoraInicio"]),
                        horaFin = Convert.ToInt32(re["HoraFin"]),
                        horaInicioTxt = Convert.ToString(re["HoraInicioTexto"]),
                        horaFinTxt = Convert.ToString(re["HoraFinTexto"]),
                        tipoComputo = Convert.ToString(re["TipoComputo"]),
                        fechaNotificacion = re["FechaNotificacion"] == DBNull.Value ? "" : Convert.ToDateTime(re["FechaNotificacion"]).ToString("yyyy-MM-dd"),
                        diasPlazo = re["DiasPlazo"] == DBNull.Value ? (int?)null : Convert.ToInt32(re["DiasPlazo"]),
                        confirmadoPorAbogada = Convert.ToBoolean(re["ConfirmadoPorAbogada"]),
                        idResponsableTitular = idT,
                        idResponsableSuplente = idS,
                        nombreTitular = nomT,
                        nombreSuplente = nomS,
                        modalidad = Convert.ToString(re["Modalidad"]),
                        enlaceODireccion = Convert.ToString(re["EnlaceODireccion"]),
                        meetingId = Convert.ToString(re["MeetingId"]),
                        meetingPasscode = Convert.ToString(re["MeetingPasscode"]),
                        correosInvitados = Convert.ToString(re["CorreosInvitados"]),
                        resumenHorasLocales = Convert.ToString(re["ResumenHorasLocales"]),
                        estadoEvento = Convert.ToString(re["EstadoEvento"]),
                        fechaCumplimientoFmt = re["FechaCumplimiento"] == DBNull.Value ? "" : Convert.ToDateTime(re["FechaCumplimiento"]).ToString("dd/MM/yyyy HH:mm"),
                        observacionCierre = Convert.ToString(re["ObservacionCierre"]),
                        cerradoSinArchivo = Convert.ToBoolean(re["CerradoSinArchivo"]),
                        evidencia = evidenciaPorEv.ContainsKey(evId) ? evidenciaPorEv[evId] : null,
                        alertas = alertasPorEv.ContainsKey(evId) ? alertasPorEv[evId] : new List<object>(),
                        acuerdos = acuerdosPorEv.ContainsKey(evId) ? acuerdosPorEv[evId] : new List<object>()
                    });
                }
            }

            return new
            {
                success = true,
                eventos = eventos,
                feriados = feriados,
                asuntos = asuntos,
                responsables = responsables
            };
        }

        private Dictionary<string, object> LeerParametrosRequest(JavaScriptSerializer js)
        {
            var data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            if (Request.Form != null && Request.Form.AllKeys != null)
            {
                foreach (string fk in Request.Form.AllKeys)
                    if (!string.IsNullOrEmpty(fk)) data[fk] = Request.Form[fk];
            }
            string body = "";
            try
            {
                if (Request.InputStream != null)
                {
                    if (Request.InputStream.CanSeek) Request.InputStream.Position = 0;
                    using (var reader = new StreamReader(Request.InputStream, Encoding.UTF8, true, 1024, true))
                        body = reader.ReadToEnd();
                }
            }
            catch { }
            if (!string.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{"))
            {
                var jsonObj = js.Deserialize<Dictionary<string, object>>(body);
                if (jsonObj != null)
                    foreach (var kv in jsonObj) data[kv.Key] = kv.Value;
            }
            return data;
        }

        private static string Str(Dictionary<string, object> d, string k, string def = "")
        {
            return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]).Trim() : def;
        }

        private static int IntVal(Dictionary<string, object> d, string k)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return 0;
            int v;
            return int.TryParse(Convert.ToString(d[k]).Trim(), out v) ? v : 0;
        }

        private static int? NullableIntVal(Dictionary<string, object> d, string k)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return null;
            int v;
            return int.TryParse(Convert.ToString(d[k]).Trim(), out v) ? (int?)v : null;
        }

        private static bool BoolVal(Dictionary<string, object> d, string k, bool def = false)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return def;
            string s = Convert.ToString(d[k]).Trim().ToLowerInvariant();
            if (s == "true" || s == "1" || s == "on") return true;
            if (s == "false" || s == "0" || s == "off") return false;
            return def;
        }

        private static DateTime? ParseFecha(string s)
        {
            DateTime d;
            return (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d)) ? (DateTime?)d.Date : null;
        }

        private static readonly HttpClient HttpInstOAuth = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        private static string DesprotegerTokenInstCal(string cipher)
        {
            if (string.IsNullOrEmpty(cipher)) return "";
            try
            {
                byte[] prot = HttpServerUtility.UrlTokenDecode(cipher);
                if (prot == null || prot.Length == 0) return "";
                return Encoding.UTF8.GetString(MachineKey.Unprotect(prot, "Legal.CorreoInst.OAuthToken"));
            }
            catch { return ""; }
        }

        private static string DesprotegerCredencialCorpCal(string cipher)
        {
            if (string.IsNullOrEmpty(cipher) || !cipher.StartsWith("CORP_AES:", StringComparison.Ordinal)) return "";
            try
            {
                byte[] buf = Convert.FromBase64String(cipher.Substring(9));
                if (buf.Length < 49) return "";
                string decHex = "", valHex = "";
                try
                {
                    var cfg = System.Web.Configuration.WebConfigurationManager.OpenWebConfiguration("~");
                    var mk = cfg.GetSection("system.web/machineKey") as System.Web.Configuration.MachineKeySection;
                    if (mk != null) { decHex = mk.DecryptionKey ?? ""; valHex = mk.ValidationKey ?? ""; }
                }
                catch { }
                byte[] aesKey, hmacKey;
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.AES|" + decHex));
                    hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.CorpMail.HMAC|" + valHex));
                }
                int dataLen = buf.Length - 32;
                byte[] combined = new byte[dataLen];
                System.Buffer.BlockCopy(buf, 0, combined, 0, dataLen);
                byte[] tag;
                using (var hmac = new System.Security.Cryptography.HMACSHA256(hmacKey))
                    tag = hmac.ComputeHash(combined);
                int diff = 0;
                for (int i = 0; i < 32; i++) diff |= (tag[i] ^ buf[dataLen + i]);
                if (diff != 0) return "";
                using (var aes = System.Security.Cryptography.Aes.Create())
                {
                    aes.Key = aesKey;
                    byte[] iv = new byte[16];
                    System.Buffer.BlockCopy(combined, 0, iv, 0, 16);
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(combined, 16, combined.Length - 16));
                }
            }
            catch { return ""; }
        }

        private static void ValidarPoliticaEnvioCalendario(bool usaOAuth, string remCorreo)
        {
            if (!usaOAuth)
            {
                bool esDev = HttpContext.Current != null && HttpContext.Current.Request.IsLocal && HttpContext.Current.IsDebuggingEnabled;
                if (!esDev)
                    throw new InvalidOperationException("Vincula el correo en Legal → Configuración → Integraciones para enviar desde el calendario.");
            }
        }

        private static void EnviarMailInstitucionalOAuth(SqlConnection con, string prov, string encAcc, string encRef, DateTime expUtc,
            string remCorreo, string remNombre, string para, string subject, string plainBody, string htmlBody, string icsText, byte[] pdfBytes, string pdfNombre)
        {
            if (prov == "CORPORATIVO_IMAP")
            {
                string claveCorp = DesprotegerCredencialCorpCal(encAcc);
                if (string.IsNullOrEmpty(claveCorp))
                    throw new InvalidOperationException("La credencial del correo corporativo no pudo descifrarse. Reconéctalo en Configuración.");

                string defSmtp = (ConfigurationManager.AppSettings["CorreoCorp:SmtpHost"] ?? ConfigurationManager.AppSettings["CorreoCorp:ImapHost"] ?? "").Trim();
                int defSmtpPort = 465;
                int.TryParse(ConfigurationManager.AppSettings["CorreoCorp:SmtpPort"] ?? "465", out defSmtpPort);
                string dummyImap, smtpHost;
                int dummyImapPort, smtpPort;
                LegalConexion.ResolverServidorCorreo(remCorreo, defSmtp, 993, defSmtp, defSmtpPort, out dummyImap, out dummyImapPort, out smtpHost, out smtpPort);
                if (string.IsNullOrEmpty(smtpHost))
                    throw new InvalidOperationException("No está configurado CorreoCorp:SmtpHost en Web.config.");

                var mime = new MimeKit.MimeMessage();
                mime.From.Add(new MimeKit.MailboxAddress(remNombre, remCorreo));
                mime.To.Add(MimeKit.MailboxAddress.Parse(para));
                mime.Subject = subject;
                var bb = new MimeKit.BodyBuilder { TextBody = plainBody, HtmlBody = htmlBody };
                if (!string.IsNullOrEmpty(icsText))
                    bb.Attachments.Add("invitacion.ics", Encoding.UTF8.GetBytes(icsText), new MimeKit.ContentType("text", "calendar"));
                if (pdfBytes != null && pdfBytes.Length > 0)
                    bb.Attachments.Add(pdfNombre ?? "Resumen.pdf", pdfBytes, new MimeKit.ContentType("application", "pdf"));
                mime.Body = bb.ToMessageBody();

                using (var smtp = new MailKit.Net.Smtp.SmtpClient())
                {
                    smtp.Timeout = 20000;
                    smtp.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
                    var secOpt = (smtpPort == 587) ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.SslOnConnect;
                    smtp.Connect(smtpHost, smtpPort > 0 ? smtpPort : 465, secOpt);
                    smtp.Authenticate(remCorreo, claveCorp);
                    smtp.Send(mime);
                    smtp.Disconnect(true);
                }
                return;
            }

            var js = new JavaScriptSerializer();
            string token = DesprotegerTokenInstCal(encAcc);
            if (expUtc <= DateTime.UtcNow.AddMinutes(2))
            {
                string refTok = DesprotegerTokenInstCal(encRef);
                if (!string.IsNullOrEmpty(refTok))
                {
                    string tokUrl, cid, csec;
                    if (prov == "GOOGLE")
                    {
                        tokUrl = "https://oauth2.googleapis.com/token";
                        cid = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
                        csec = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();
                    }
                    else
                    {
                        string ten = (ConfigurationManager.AppSettings["OAuth:MicrosoftTenantId"] ?? "common").Trim();
                        if (string.IsNullOrEmpty(ten)) ten = "common";
                        tokUrl = "https://login.microsoftonline.com/" + Uri.EscapeDataString(ten) + "/oauth2/v2.0/token";
                        cid = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
                        csec = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
                    }
                    if (!string.IsNullOrEmpty(cid) && !string.IsNullOrEmpty(csec))
                    {
                        var resp = HttpInstOAuth.PostAsync(tokUrl, new FormUrlEncodedContent(new[]
                        {
                            new KeyValuePair<string, string>("client_id", cid),
                            new KeyValuePair<string, string>("client_secret", csec),
                            new KeyValuePair<string, string>("refresh_token", refTok),
                            new KeyValuePair<string, string>("grant_type", "refresh_token")
                        })).GetAwaiter().GetResult();
                        if (resp.IsSuccessStatusCode)
                        {
                            var tokObj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            if (tokObj != null && tokObj.ContainsKey("access_token"))
                            {
                                token = Convert.ToString(tokObj["access_token"]);
                                int exp = tokObj.ContainsKey("expires_in") ? Convert.ToInt32(tokObj["expires_in"]) : 3600;
                                byte[] protNew = MachineKey.Protect(Encoding.UTF8.GetBytes(token), "Legal.CorreoInst.OAuthToken");
                                using (var cmd = new SqlCommand("UPDATE dbo.LegalConfigSmtp SET AccessTokenCifrado = @A, ExpiraUtc = @E WHERE ConfigId = 1", con))
                                {
                                    cmd.Parameters.AddWithValue("@A", HttpServerUtility.UrlTokenEncode(protNew));
                                    cmd.Parameters.AddWithValue("@E", DateTime.UtcNow.AddSeconds(Math.Max(300, exp - 120)));
                                    cmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
            }
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("La autorización del correo institucional expiró. Reautoriza en Configuración.");

            if (prov == "GOOGLE")
            {
                var mime = new MimeKit.MimeMessage();
                mime.From.Add(new MimeKit.MailboxAddress(remNombre, remCorreo));
                mime.To.Add(MimeKit.MailboxAddress.Parse(para));
                mime.Subject = subject;
                var bb = new MimeKit.BodyBuilder { TextBody = plainBody, HtmlBody = htmlBody };
                if (!string.IsNullOrEmpty(icsText))
                    bb.Attachments.Add("invitacion.ics", Encoding.UTF8.GetBytes(icsText), new MimeKit.ContentType("text", "calendar"));
                if (pdfBytes != null && pdfBytes.Length > 0)
                    bb.Attachments.Add(pdfNombre ?? "Resumen.pdf", pdfBytes, new MimeKit.ContentType("application", "pdf"));
                mime.Body = bb.ToMessageBody();
                using (var ms = new MemoryStream())
                {
                    mime.WriteTo(ms);
                    string raw = Convert.ToBase64String(ms.ToArray()).Replace('+', '-').Replace('/', '_').TrimEnd('=');
                    var payload = js.Serialize(new { raw = raw });
                    using (var req = new HttpRequestMessage(HttpMethod.Post, "https://gmail.googleapis.com/gmail/v1/users/me/messages/send"))
                    {
                        req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                        req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                        var r = HttpInstOAuth.SendAsync(req).GetAwaiter().GetResult();
                        if (!r.IsSuccessStatusCode) throw new InvalidOperationException("No se pudo enviar por Gmail institucional.");
                    }
                }
            }
            else
            {
                var atts = new List<object>();
                if (!string.IsNullOrEmpty(icsText))
                    atts.Add(new Dictionary<string, object> { { "@odata.type", "#microsoft.graph.fileAttachment" }, { "name", "invitacion.ics" }, { "contentType", "text/calendar" }, { "contentBytes", Convert.ToBase64String(Encoding.UTF8.GetBytes(icsText)) } });
                if (pdfBytes != null && pdfBytes.Length > 0)
                    atts.Add(new Dictionary<string, object> { { "@odata.type", "#microsoft.graph.fileAttachment" }, { "name", pdfNombre ?? "Resumen.pdf" }, { "contentType", "application/pdf" }, { "contentBytes", Convert.ToBase64String(pdfBytes) } });

                var msg = new Dictionary<string, object>
                {
                    { "subject", subject },
                    { "body", new Dictionary<string, object> { { "contentType", "HTML" }, { "content", htmlBody } } },
                    { "toRecipients", new[] { new Dictionary<string, object> { { "emailAddress", new Dictionary<string, object> { { "address", para } } } } } }
                };
                if (atts.Count > 0) msg["attachments"] = atts;
                var payload = js.Serialize(new Dictionary<string, object> { { "message", msg }, { "saveToSentItems", true } });
                using (var req = new HttpRequestMessage(HttpMethod.Post, "https://graph.microsoft.com/v1.0/me/sendMail"))
                {
                    req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                    var r = HttpInstOAuth.SendAsync(req).GetAwaiter().GetResult();
                    if (!r.IsSuccessStatusCode) throw new InvalidOperationException("No se pudo enviar por Microsoft 365 institucional.");
                }
            }
        }
    }
}
