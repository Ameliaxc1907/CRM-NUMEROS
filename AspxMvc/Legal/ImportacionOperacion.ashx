<%@ WebHandler Language="C#" Class="ImportacionOperacion" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="ExcelDataReader" %>
<%@ Assembly Name="EPPlus" %>
<%@ Assembly Name="UglyToad.PdfPig" %>
<%@ Assembly Name="Tesseract" %>
<%@ Assembly Name="DocumentFormat.OpenXml" %>

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;
using ExcelDataReader;
using OfficeOpenXml;
using Tesseract;
using UglyToad.PdfPig;

public class ImportacionOperacion : IHttpHandler, IRequiresSessionState
{
    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.TrySkipIisCustomErrors = true;
        context.Response.SuppressFormsAuthenticationRedirect = true;
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        object sesUsu = (context.Session != null)
            ? (context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"])
            : null;
        string usuario = Convert.ToString(sesUsu).Trim();
        if (string.IsNullOrWhiteSpace(usuario))
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada. Recarga la página." }));
            return;
        }

        string op = (context.Request["op"] ?? "previsualizar").Trim().ToLowerInvariant();
        if (context.Request.HttpMethod != "POST")
        {
            context.Response.StatusCode = 405;
            context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
            return;
        }

        try
        {
            ValidarOrigenCsrf(context);
            if (!ThemisPoliticaHerramientas.TieneRol(context.User, "RolAcceso", false))
                throw new UnauthorizedAccessException("Tu cuenta no tiene acceso al módulo de importación.");

            if (op == "previsualizar")
            {
                if (context.Request.Files == null || context.Request.Files.Count == 0)
                    throw new InvalidOperationException("Adjunta un archivo Excel, CSV, Word, PDF o imagen.");

                HttpPostedFile file = context.Request.Files[0];
                if (file == null || file.ContentLength <= 0)
                    throw new InvalidOperationException("El archivo está vacío.");
                if (file.ContentLength > 20 * 1024 * 1024)
                    throw new InvalidOperationException("El archivo supera el límite de 20 MB.");

                string modulo = NormalizarModulo(context.Request["modulo"]);
                if (!TienePermisoModulo(context, usuario, modulo, false))
                    throw new UnauthorizedAccessException("No tienes permiso para importar en " + modulo + ".");

                byte[] bytes = new byte[file.ContentLength];
                file.InputStream.Read(bytes, 0, file.ContentLength);
                string ext = Path.GetExtension(file.FileName ?? "").ToLowerInvariant();
                ValidarArchivoReal(bytes, ext);

                var hojas = ExtraerHojasLocales(bytes, file.FileName, ext, context.Server);
                if (hojas.Count == 0)
                    throw new InvalidOperationException("No se pudo extraer contenido legible del archivo '" + file.FileName + "'.");

                LoteImportacion lote = MapearLote(hojas, modulo, file.FileName);
                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    DetectarDuplicados(con, lote);
                    DetectarDuplicadosGenericos(con, lote);
                }

                string batchId = Guid.NewGuid().ToString("N").Substring(0, 16);
                lote.BatchId = batchId;
                lote.Usuario = usuario;
                lote.Confirmado = false;
                lote.Token = FirmarBatch(context, batchId, usuario, modulo);
                GuardarLoteEnSesion(context, batchId, lote, js);

                context.Response.Write(js.Serialize(SerializarPreview(lote, hojas)));
                return;
            }

            if (op == "remapear")
            {
                string rawBody;
                using (var sr = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                    rawBody = sr.ReadToEnd();
                var reqObj = js.Deserialize<Dictionary<string, object>>(rawBody);
                if (reqObj == null) throw new InvalidOperationException("Solicitud inválida.");
                string batchId = Str(reqObj, "batchId");
                string token = Str(reqObj, "token");
                var lote = LeerLoteDeSesion(context, batchId, js);
                if (lote == null) throw new InvalidOperationException("El lote expiró. Vuelve a subir el archivo.");
                ValidarBatchToken(context, batchId, token, usuario, lote.Modulo);

                var mapeoReq = reqObj.ContainsKey("mapeo") ? reqObj["mapeo"] as Dictionary<string, object> : null;
                if (mapeoReq != null)
                {
                    var nuevoMapeo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    foreach (var kv in mapeoReq)
                    {
                        int colIdx;
                        if (int.TryParse(Convert.ToString(kv.Value), out colIdx) && colIdx >= 0)
                            nuevoMapeo[kv.Key] = colIdx;
                    }
                    lote.MapeoAplicado = nuevoMapeo;
                    AplicarMapeoGenerico(lote);
                    using (var con = LegalConexion.ObtenerConexion())
                    {
                        con.Open();
                        DetectarDuplicadosGenericos(con, lote);
                    }
                }
                context.Response.Write(js.Serialize(SerializarPreview(lote, null)));
                return;
            }

            if (op == "asistir_themis")
            {
                string batchId = (context.Request["batchId"] ?? "").Trim();
                string token = (context.Request["token"] ?? "").Trim();
                var lote = LeerLoteDeSesion(context, batchId, js);
                if (lote == null) throw new InvalidOperationException("El lote expiró. Vuelve a subir el archivo.");
                ValidarBatchToken(context, batchId, token, usuario, lote.Modulo);
                if (string.IsNullOrWhiteSpace(lote.TextoLibre))
                    throw new InvalidOperationException("El documento ya fue estructurado localmente; no requiere asistencia de Themis.");

                string jsonResp = ThemisOrquestadorIa.EjecutarAsync(new SolicitudIaThemis
                {
                    ProveedorId = "openai",
                    Modo = "RESUMIR",
                    ContextoTexto = lote.TextoLibre,
                    InstruccionUsuario = "Estructura este texto extraído localmente indicando qué sociedades, accionistas o contratos/arrendamientos aparecen, sin inventar datos faltantes.",
                    UsarWeb = false,
                    RevisionDocumental = false,
                    PermitePropuesta = false
                }).GetAwaiter().GetResult();

                var obj = js.Deserialize<Dictionary<string, object>>(jsonResp);
                string resumen = (obj != null && obj.ContainsKey("resumenEjecutivo")) ? Convert.ToString(obj["resumenEjecutivo"]) : jsonResp;
                context.Response.Write(js.Serialize(new { success = true, asistencia = resumen }));
                return;
            }

            if (op == "confirmar")
            {
                string rawBody;
                using (var sr = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                    rawBody = sr.ReadToEnd();
                var reqObj = js.Deserialize<Dictionary<string, object>>(rawBody);
                if (reqObj == null) throw new InvalidOperationException("Solicitud inválida.");

                string batchId = Str(reqObj, "batchId");
                string token = Str(reqObj, "token");
                var lote = LeerLoteDeSesion(context, batchId, js);
                if (lote == null) throw new InvalidOperationException("El lote expiró o no existe. Sube el archivo nuevamente.");
                ValidarBatchToken(context, batchId, token, usuario, lote.Modulo);
                if (!TienePermisoModulo(context, usuario, lote.Modulo, true))
                    throw new UnauthorizedAccessException("No tienes permiso para confirmar importaciones en " + lote.Modulo + ".");
                if (lote.Confirmado) throw new InvalidOperationException("Este lote ya fue importado. No se permiten ejecuciones duplicadas.");

                lote.Confirmado = true;
                int insSoc = 0, insPod = 0, insAcc = 0, insCtr = 0, insCal = 0;
                var itemsCreados = new List<ItemLoteTrack>();

                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarTablasHistorial(con);
                    using (var tx = con.BeginTransaction())
                    {
                        try
                        {
                            var socPorPais = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

                            // 1. Sociedades (GENERAL) + Poderes/Administradores
                            var listaSoc = reqObj.ContainsKey("sociedades") ? reqObj["sociedades"] as System.Collections.IList : null;
                            if (listaSoc != null)
                            {
                                foreach (Dictionary<string, object> s in listaSoc)
                                {
                                    if (!BoolVal(s, "incluir")) continue;
                                    string pais = NormalizarPais(Str(s, "pais"));
                                    string razon = Str(s, "razonSocial");
                                    string rucVal = Str(s, "ruc");
                                    if (string.IsNullOrWhiteSpace(pais) || string.IsNullOrWhiteSpace(razon))
                                        throw new InvalidOperationException("Toda sociedad incluida debe tener País y Denominación Social.");
                                    if (!string.IsNullOrEmpty(rucVal) && !EsRucValido(rucVal))
                                        throw new InvalidOperationException("La sociedad '" + razon + "' tiene un RUC/NIT/CUIT inválido: '" + rucVal + "'.");

                                    int socId = BuscarSociedadExistente(con, tx, razon, Str(s, "ruc"));
                                    if (socId <= 0)
                                    {
                                        string cod = GenerarCodigoSociedad(con, tx);
                                        using (var cmd = new SqlCommand(@"
                                            INSERT INTO dbo.LegalSociedades
                                                (Codigo, RazonSocial, RucTaxId, Pais, TipoSocietario, RepresentanteLegal, Moneda, Estado)
                                            VALUES (@Cod, @Raz, @Ruc, @Pais, @Tipo, @Rep, @Mon, 'Activa');
                                            SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                                        {
                                            cmd.Parameters.AddWithValue("@Cod", cod);
                                            cmd.Parameters.AddWithValue("@Raz", razon);
                                            cmd.Parameters.AddWithValue("@Ruc", DbStr(Str(s, "ruc")));
                                            cmd.Parameters.AddWithValue("@Pais", string.IsNullOrEmpty(pais) ? "Ecuador" : pais);
                                            cmd.Parameters.AddWithValue("@Tipo", string.IsNullOrEmpty(Str(s, "tipoSocietario")) ? "S.A.S." : Str(s, "tipoSocietario"));
                                            cmd.Parameters.AddWithValue("@Rep", DbStr(Str(s, "representanteLegal")));
                                            cmd.Parameters.AddWithValue("@Mon", MonedaPorPais(pais));
                                            socId = Convert.ToInt32(cmd.ExecuteScalar());
                                            insSoc++;
                                            itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalSociedades", RegistroId = socId, OrdenBorrado = 30, HashInicial = HashItem(con, tx, "LegalSociedades", socId) });
                                        }
                                    }
                                    if (!string.IsNullOrEmpty(pais) && !socPorPais.ContainsKey(pais))
                                        socPorPais[pais] = socId;

                                    int podId1 = InsertarPoderSiNoExiste(con, tx, socId, Str(s, "gerenteGeneral"), "Gerente General");
                                    if (podId1 > 0) { insPod++; itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalPoderes", RegistroId = podId1, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalPoderes", podId1) }); }
                                    int podId2 = InsertarPoderSiNoExiste(con, tx, socId, Str(s, "presidente"), "Presidente");
                                    if (podId2 > 0) { insPod++; itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalPoderes", RegistroId = podId2, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalPoderes", podId2) }); }
                                    int podId3 = InsertarPoderSiNoExiste(con, tx, socId, Str(s, "apoderado"), "Apoderado / Representante");
                                    if (podId3 > 0) { insPod++; itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalPoderes", RegistroId = podId3, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalPoderes", podId3) }); }
                                }
                            }

                            // 2. Accionistas (ACCIONISTAS) con tope 100% y actualización de capital societario si era 0
                            var listaAcc = reqObj.ContainsKey("accionistas") ? reqObj["accionistas"] as System.Collections.IList : null;
                            if (listaAcc != null)
                            {
                                var capAgregadoPorSoc = new Dictionary<int, decimal>();
                                foreach (Dictionary<string, object> a in listaAcc)
                                {
                                    if (!BoolVal(a, "incluir")) continue;
                                    string nombre = Str(a, "nombre");
                                    string pais = NormalizarPais(Str(a, "pais"));
                                    if (string.IsNullOrWhiteSpace(pais) || string.IsNullOrWhiteSpace(nombre))
                                        throw new InvalidOperationException("Todo accionista incluido debe tener País y Nombre.");
                                    decimal pctChk = DecVal(a, "porcentaje");
                                    if (pctChk <= 0 || pctChk > 100)
                                        throw new InvalidOperationException("El accionista '" + nombre + "' tiene un porcentaje inválido (" + pctChk + "%).");
                                    string fecAccStr = Str(a, "fechaAdquisicion");
                                    DateTime fecAccChk;
                                    if (!string.IsNullOrEmpty(fecAccStr) && !FechaIso(fecAccStr, out fecAccChk))
                                        throw new InvalidOperationException("El accionista '" + nombre + "' tiene una fecha inválida ('" + fecAccStr + "').");

                                    int socId = ResolverSociedadParaPais(con, tx, socPorPais, pais);
                                    if (socId <= 0)
                                        throw new InvalidOperationException("No se encontró una sociedad única para '" + pais + "' al asignar al accionista '" + nombre + "'.");

                                    if (ExisteAccionista(con, tx, socId, nombre, Str(a, "pasaporte"))) continue;

                                    decimal pct = Math.Round(pctChk, 2);
                                    decimal cap = Math.Max(0m, DecVal(a, "capitalMonto"));

                                    // Validar tope 100% vigente (Matriz + Accionistas existentes + nuevo)
                                    decimal pctMatriz = 0m, pctActual = 0m;
                                    using (var cmdLim = new SqlCommand(@"
                                        SELECT ISNULL((SELECT PorcentajeControlMatriz FROM dbo.LegalSociedades WHERE Id=@S),0),
                                               ISNULL((SELECT SUM(PorcentajeParticipacion) FROM dbo.LegalAccionistas WHERE SociedadId=@S),0)", con, tx))
                                    {
                                        cmdLim.Parameters.AddWithValue("@S", socId);
                                        using (var rl = cmdLim.ExecuteReader())
                                        {
                                            if (rl.Read()) { pctMatriz = Convert.ToDecimal(rl[0]); pctActual = Convert.ToDecimal(rl[1]); }
                                        }
                                    }
                                    if (pctMatriz + pctActual + pct > 100.00m)
                                        throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                                            "La composición accionaria de la sociedad ({0}) superaría el 100% (Matriz: {1:0.##}% + Existentes: {2:0.##}% + Nuevo: {3:0.##}%).",
                                            pais, pctMatriz, pctActual, pct));

                                    DateTime fAdq;
                                    bool hasF = FechaIso(fecAccStr, out fAdq);

                                    using (var cmd = new SqlCommand(@"
                                        INSERT INTO dbo.LegalAccionistas
                                            (SociedadId, NombreAccionista, Identificacion, TipoPersona, PorcentajeParticipacion, CapitalAportado, FechaIngreso)
                                        VALUES (@Soc, @Nom, @Iden, 'Persona Natural', @Pct, @Cap, @Fec);
                                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                                    {
                                        cmd.Parameters.AddWithValue("@Soc", socId);
                                        cmd.Parameters.AddWithValue("@Nom", nombre);
                                        cmd.Parameters.AddWithValue("@Iden", DbStr(Str(a, "pasaporte")));
                                        cmd.Parameters.AddWithValue("@Pct", pct);
                                        cmd.Parameters.AddWithValue("@Cap", cap);
                                        cmd.Parameters.AddWithValue("@Fec", hasF ? (object)fAdq.Date : DBNull.Value);
                                        int accId = Convert.ToInt32(cmd.ExecuteScalar());
                                        insAcc++;
                                        itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalAccionistas", RegistroId = accId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalAccionistas", accId) });
                                    }

                                    if (cap > 0m)
                                        capAgregadoPorSoc[socId] = (capAgregadoPorSoc.ContainsKey(socId) ? capAgregadoPorSoc[socId] : 0m) + cap;
                                }

                                foreach (var kv in capAgregadoPorSoc)
                                {
                                    decimal capSusAnt = 0m, capPagAnt = 0m;
                                    using (var cmdPre = new SqlCommand("SELECT ISNULL(CapitalSuscrito,0), ISNULL(CapitalPagado,0) FROM dbo.LegalSociedades WHERE Id = @S", con, tx))
                                    {
                                        cmdPre.Parameters.AddWithValue("@S", kv.Key);
                                        using (var rp = cmdPre.ExecuteReader())
                                        {
                                            if (rp.Read()) { capSusAnt = Convert.ToDecimal(rp[0]); capPagAnt = Convert.ToDecimal(rp[1]); }
                                        }
                                    }
                                    if (capSusAnt == 0m || capPagAnt == 0m)
                                    {
                                        decimal capSusPost = capSusAnt == 0m ? kv.Value : capSusAnt;
                                        decimal capPagPost = capPagAnt == 0m ? kv.Value : capPagAnt;
                                        using (var cmdCap = new SqlCommand(@"
                                            UPDATE dbo.LegalSociedades
                                            SET CapitalSuscrito = @CS,
                                                CapitalPagado = @CP
                                            WHERE Id = @S", con, tx))
                                        {
                                            cmdCap.Parameters.AddWithValue("@CS", capSusPost);
                                            cmdCap.Parameters.AddWithValue("@CP", capPagPost);
                                            cmdCap.Parameters.AddWithValue("@S", kv.Key);
                                            cmdCap.ExecuteNonQuery();
                                        }
                                        bool socCreadaEnLote = itemsCreados.Any(x => x.Tabla == "LegalSociedades" && x.RegistroId == kv.Key);
                                        if (!socCreadaEnLote)
                                        {
                                            itemsCreados.Add(new ItemLoteTrack
                                            {
                                                Tabla = "LegalSociedades_CapitalUpdate",
                                                RegistroId = kv.Key,
                                                OrdenBorrado = 40,
                                                HashInicial = HashItem(con, tx, "LegalSociedades_CapitalUpdate", kv.Key),
                                                DatosPrevios = string.Format(CultureInfo.InvariantCulture, "{0:0.00}|{1:0.00}", capSusAnt, capPagAnt)
                                            });
                                        }
                                        RegistrarAuditoria(con, tx, context, usuario, lote.Modulo, "IMPORTACION_CAPITAL_SOCIEDAD",
                                            string.Format("Sociedad #{0}: CapitalSuscrito {1:0.##}->{2:0.##}, CapitalPagado {3:0.##}->{4:0.##}",
                                                kv.Key, capSusAnt, capSusPost, capPagAnt, capPagPost));
                                    }
                                }
                            }

                            // 3. Locales (LOCALES -> Contratos de Arrendamiento + Vencimientos en Calendario)
                            var listaLoc = reqObj.ContainsKey("locales") ? reqObj["locales"] as System.Collections.IList : null;
                            if (listaLoc != null)
                            {
                                int defTit = 1, defSup = 2;
                                using (var cmdDef = new SqlCommand("SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con, tx))
                                using (var rd = cmdDef.ExecuteReader())
                                {
                                    if (rd.Read()) { defTit = rd.GetInt32(0); defSup = rd.GetInt32(1); }
                                }

                                foreach (Dictionary<string, object> l in listaLoc)
                                {
                                    if (!BoolVal(l, "incluir")) continue;
                                    string pais = NormalizarPais(Str(l, "pais"));
                                    string ubic = Str(l, "ubicacion");
                                    string tipoLoc = Str(l, "tipoLocal");
                                    string arr = Str(l, "arrendador");
                                    if (string.IsNullOrWhiteSpace(ubic) && string.IsNullOrWhiteSpace(arr)) continue;

                                    string titulo = "Arrendamiento " + (string.IsNullOrEmpty(tipoLoc) ? "Local" : Trunc(tipoLoc, 80)) + (string.IsNullOrEmpty(pais) ? "" : " - " + pais);
                                    DateTime fVenc;
                                    bool hasVenc = FechaIso(Str(l, "fechaVencimientoIso"), out fVenc);

                                    if (ExisteContratoArrendamiento(con, tx, titulo, pais, hasVenc ? (DateTime?)fVenc : null))
                                        continue;

                                    string codCtr = GenerarCodigoContrato(con, tx);
                                    string obl = string.Format("Arrendador: {0} | Ubicación: {1} | Valor mensual: {2} {3} | Garantía: {4}",
                                        arr, ubic, Str(l, "valorMensual"), Str(l, "moneda"), Str(l, "garantia")).Trim();

                                    using (var cmd = new SqlCommand(@"
                                        INSERT INTO dbo.LegalContratos
                                            (CodigoContrato, Titulo, ClienteNombre, Ambito, Pais, EtapaActual, QuienLoTiene,
                                             DesdeCuando, FechaVencimiento, Vigencia, Moneda, Obligaciones, IaHabilitada)
                                        VALUES
                                            (@Cod, @Tit, @Cli, @Amb, @Pais, 'ACTIVO', @Usr,
                                             DATEADD(hour, -5, GETUTCDATE()), @FecV, @Vig, @Mon, @Obl, 1);
                                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                                    {
                                        cmd.Parameters.AddWithValue("@Cod", codCtr);
                                        cmd.Parameters.AddWithValue("@Tit", Trunc(titulo, 200));
                                        cmd.Parameters.AddWithValue("@Cli", DbStr(string.IsNullOrEmpty(arr) ? pais : Trunc(arr, 150)));
                                        cmd.Parameters.AddWithValue("@Amb", string.Equals(pais, "Ecuador", StringComparison.OrdinalIgnoreCase) ? "LOCAL" : "INTERNACIONAL");
                                        cmd.Parameters.AddWithValue("@Pais", string.IsNullOrEmpty(pais) ? "Ecuador" : pais);
                                        cmd.Parameters.AddWithValue("@Usr", usuario);
                                        cmd.Parameters.AddWithValue("@FecV", hasVenc ? (object)fVenc.Date : DBNull.Value);
                                        cmd.Parameters.AddWithValue("@Vig", DbStr(Str(l, "vigenciaTexto")));
                                        cmd.Parameters.AddWithValue("@Mon", DbStr(Trunc(Str(l, "moneda"), 20)));
                                        cmd.Parameters.AddWithValue("@Obl", DbStr(obl));
                                        int ctrId = Convert.ToInt32(cmd.ExecuteScalar());
                                        insCtr++;
                                        itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalContratos", RegistroId = ctrId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalContratos", ctrId) });
                                    }

                                    if (hasVenc)
                                    {
                                        using (var cmdEv = new SqlCommand(@"
                                            INSERT INTO dbo.Legal_CalendarioEventos
                                                (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento,
                                                 HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada,
                                                 IdResponsableTitular, IdResponsableSuplente, Modalidad, EstadoEvento)
                                            VALUES
                                                (@Cod, @Tit, 'VENCIMIENTO', @CodP, 'America/Guayaquil', @Fec,
                                                 9, 10, '09:00', '10:00', 0, @TitId, @SupId, 'PRESENCIAL', 'PENDIENTE');
                                            SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                                        {
                                            cmdEv.Parameters.AddWithValue("@Cod", codCtr);
                                            cmdEv.Parameters.AddWithValue("@Tit", Trunc("Vencimiento " + titulo, 200));
                                            cmdEv.Parameters.AddWithValue("@CodP", CodigoPaisIso(pais));
                                            cmdEv.Parameters.AddWithValue("@Fec", fVenc.Date);
                                            cmdEv.Parameters.AddWithValue("@TitId", defTit);
                                            cmdEv.Parameters.AddWithValue("@SupId", defSup);
                                            int evId = Convert.ToInt32(cmdEv.ExecuteScalar());
                                            insCal++;
                                            itemsCreados.Add(new ItemLoteTrack { Tabla = "Legal_CalendarioEventos", RegistroId = evId, OrdenBorrado = 10, HashInicial = HashItem(con, tx, "Legal_CalendarioEventos", evId) });
                                        }
                                    }
                                }
                            }

                            int insGen = 0;
                            var listaGen = reqObj.ContainsKey("registros") ? reqObj["registros"] as System.Collections.IList : null;
                            if (listaGen != null && listaGen.Count > 0)
                            {
                                insGen = InsertarRegistrosGenericos(con, tx, lote.Modulo, usuario, listaGen, itemsCreados);
                            }

                            string resumenTxt = insGen > 0
                                ? string.Format("Archivo: {0} | Genéricos ({1}): {2}", lote.Archivo, lote.Modulo, insGen)
                                : string.Format("Archivo: {0} | Sociedades: {1}, Poderes: {2}, Accionistas: {3}, Contratos: {4}, Vencimientos: {5}",
                                    lote.Archivo, insSoc, insPod, insAcc, insCtr, insCal);

                            int loteDbId = GuardarLoteHistorial(con, tx, lote.Modulo, lote.Archivo, usuario, resumenTxt, itemsCreados);

                            RegistrarAuditoria(con, tx, context, usuario, lote.Modulo, "IMPORTACION_DOCUMENTAL",
                                string.Format("Lote #{0} | {1}", loteDbId, resumenTxt));

                            tx.Commit();
                            context.Session.Remove("LegalImportBatch_" + batchId);

                            context.Response.Write(js.Serialize(new
                            {
                                success = true,
                                mensaje = insGen > 0
                                    ? string.Format("Importación confirmada en {0}: {1} registro(s) guardado(s).", lote.Modulo, insGen)
                                    : string.Format("Importación confirmada: {0} sociedad(es), {1} poder(es), {2} accionista(s), {3} arrendamiento(s) y {4} vencimiento(s).",
                                        insSoc, insPod, insAcc, insCtr, insCal),
                                totales = new { sociedades = insSoc, poderes = insPod, accionistas = insAcc, contratos = insCtr, vencimientos = insCal, genericos = insGen }
                            }));
                            return;
                        }
                        catch
                        {
                            tx.Rollback();
                            lote.Confirmado = false;
                            throw;
                        }
                    }
                }
            }

            if (op == "listar_lotes")
            {
                string mod = NormalizarModulo(context.Request["modulo"]);
                if (!TienePermisoModulo(context, usuario, mod, false))
                    throw new UnauthorizedAccessException("No tienes permiso para ver el historial de importaciones.");
                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarTablasHistorial(con);
                    var lotes = new List<object>();
                    using (var cmd = new SqlCommand(@"
                        SELECT TOP 30 l.LoteId, l.Modulo, l.NombreArchivo, l.Usuario, l.FechaImportacion, l.Estado,
                               ISNULL(l.ResumenTexto,'') AS ResumenTexto, ISNULL(l.UsuarioReversion,'') AS UsuarioReversion,
                               l.FechaReversion, ISNULL(l.MotivoReversion,'') AS MotivoReversion,
                               (SELECT COUNT(*) FROM dbo.LegalImportacionLoteItems i WHERE i.LoteId = l.LoteId) AS TotalItems
                        FROM dbo.LegalImportacionLotes l
                        WHERE (@Todos = 1 OR UPPER(l.Modulo) = UPPER(@Mod))
                        ORDER BY l.LoteId DESC;", con))
                    {
                        cmd.Parameters.AddWithValue("@Todos", (context.Request["todos"] ?? "") == "1" ? 1 : 0);
                        cmd.Parameters.AddWithValue("@Mod", mod);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                lotes.Add(new
                                {
                                    loteId = Convert.ToInt32(r["LoteId"]),
                                    modulo = Convert.ToString(r["Modulo"]),
                                    archivo = Convert.ToString(r["NombreArchivo"]),
                                    usuario = Convert.ToString(r["Usuario"]),
                                    fechaImportacion = Convert.ToDateTime(r["FechaImportacion"]).ToString("dd/MM/yyyy HH:mm"),
                                    estado = Convert.ToString(r["Estado"]),
                                    resumen = Convert.ToString(r["ResumenTexto"]),
                                    usuarioReversion = Convert.ToString(r["UsuarioReversion"]),
                                    fechaReversion = r["FechaReversion"] == DBNull.Value ? "" : Convert.ToDateTime(r["FechaReversion"]).ToString("dd/MM/yyyy HH:mm"),
                                    motivoReversion = Convert.ToString(r["MotivoReversion"]),
                                    totalItems = Convert.ToInt32(r["TotalItems"])
                                });
                            }
                        }
                    }
                    context.Response.Write(js.Serialize(new { success = true, lotes = lotes }));
                    return;
                }
            }

            if (op == "previsualizar_reversion")
            {
                int loteId = 0;
                int.TryParse(context.Request["loteId"] ?? "0", out loteId);
                if (loteId <= 0) throw new InvalidOperationException("Lote inválido.");
                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarTablasHistorial(con);
                    string modLote = "", estLote = "", archLote = "";
                    using (var cmdL = new SqlCommand("SELECT Modulo, Estado, NombreArchivo FROM dbo.LegalImportacionLotes WHERE LoteId=@L", con))
                    {
                        cmdL.Parameters.AddWithValue("@L", loteId);
                        using (var r = cmdL.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("Lote no encontrado.");
                            modLote = Convert.ToString(r[0]); estLote = Convert.ToString(r[1]); archLote = Convert.ToString(r[2]);
                        }
                    }
                    if (!TienePermisoModulo(context, usuario, modLote, true))
                        throw new UnauthorizedAccessException("No tienes permiso para revertir importaciones en " + modLote + ".");
                    if (!string.Equals(estLote, "ACTIVO", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Este lote ya fue revertido anteriormente.");

                    List<string> conflictos;
                    int totalItems, eliminables;
                    AnalizarConflictosReversion(con, null, loteId, out totalItems, out eliminables, out conflictos);
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        loteId = loteId,
                        archivo = archLote,
                        modulo = modLote,
                        totalItems = totalItems,
                        eliminables = eliminables,
                        puedeRevertir = conflictos.Count == 0 && totalItems > 0,
                        conflictos = conflictos
                    }));
                    return;
                }
            }

            if (op == "revertir_lote")
            {
                string rawBody;
                using (var sr = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                    rawBody = sr.ReadToEnd();
                var reqObj = js.Deserialize<Dictionary<string, object>>(rawBody) ?? new Dictionary<string, object>();
                int loteId = 0;
                if (reqObj.ContainsKey("loteId")) int.TryParse(Convert.ToString(reqObj["loteId"]), out loteId);
                string motivo = Str(reqObj, "motivo");
                bool confirmado = BoolVal(reqObj, "confirmado");
                if (loteId <= 0) throw new InvalidOperationException("Lote inválido.");
                if (!confirmado) throw new InvalidOperationException("Se requiere confirmación explícita para revertir el lote.");
                if (string.IsNullOrWhiteSpace(motivo) || motivo.Length < 5)
                    throw new InvalidOperationException("Indica un motivo de reversión (mínimo 5 caracteres).");

                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarTablasHistorial(con);
                    using (var tx = con.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            string modLote = "", estLote = "", archLote = "";
                            using (var cmdL = new SqlCommand("SELECT Modulo, Estado, NombreArchivo FROM dbo.LegalImportacionLotes WITH (UPDLOCK, HOLDLOCK) WHERE LoteId=@L", con, tx))
                            {
                                cmdL.Parameters.AddWithValue("@L", loteId);
                                using (var r = cmdL.ExecuteReader())
                                {
                                    if (!r.Read()) throw new InvalidOperationException("Lote no encontrado.");
                                    modLote = Convert.ToString(r[0]); estLote = Convert.ToString(r[1]); archLote = Convert.ToString(r[2]);
                                }
                            }
                            if (!TienePermisoModulo(context, usuario, modLote, true))
                                throw new UnauthorizedAccessException("No tienes permiso para revertir importaciones en " + modLote + ".");
                            if (!string.Equals(estLote, "ACTIVO", StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("Este lote ya fue revertido anteriormente.");

                            List<string> conflictos;
                            int totalItems, eliminables;
                            AnalizarConflictosReversion(con, tx, loteId, out totalItems, out eliminables, out conflictos);
                            if (conflictos.Count > 0)
                                throw new InvalidOperationException("Reversión bloqueada por seguridad: " + string.Join(" | ", conflictos.Take(3)));

                            int eliminados = RevertirLoteTransaccional(con, tx, loteId, usuario, motivo);
                            RegistrarAuditoria(con, tx, context, usuario, modLote, "REVERTIR_IMPORTACION",
                                string.Format("Lote #{0} ({1}) revertido | Eliminados: {2} | Motivo: {3}", loteId, archLote, eliminados, Trunc(motivo, 180)));

                            tx.Commit();
                            context.Response.Write(js.Serialize(new
                            {
                                success = true,
                                loteId = loteId,
                                eliminados = eliminados,
                                mensaje = string.Format("Lote #{0} revertido correctamente ({1} registro(s) eliminado(s)).", loteId, eliminados)
                            }));
                            return;
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
            }

            throw new InvalidOperationException("Operación no soportada.");
        }
        catch (UnauthorizedAccessException ex)
        {
            context.Response.StatusCode = 403;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Error controlado al procesar la importación: " + ex.Message }));
        }
    }

    // ========================
    // EXTRACCIÓN LOCAL MULTIFORMATO
    // ========================
    private sealed class HojaExtraida
    {
        public string Nombre = "Hoja1";
        public List<List<string>> Filas = new List<List<string>>();
    }

    private static List<HojaExtraida> ExtraerHojasLocales(byte[] bytes, string nombreArchivo, string ext, HttpServerUtility server)
    {
        var hojas = new List<HojaExtraida>();
        if (ext == ".xlsx" || ext == ".xls")
        {
            if (ext == ".xlsx")
            {
                try
                {
                    using (var ms = new MemoryStream(bytes))
                    using (var pkg = new ExcelPackage(ms))
                    {
                        foreach (var ws in pkg.Workbook.Worksheets)
                        {
                            if (hojas.Count >= 10) break;
                            if (ws.Dimension == null) continue;
                            int maxR = Math.Min(ws.Dimension.End.Row, 2000);
                            int maxC = Math.Min(ws.Dimension.End.Column, 100);
                            var grid = new string[maxR + 1, maxC + 1];
                            for (int r = 1; r <= maxR; r++)
                                for (int c = 1; c <= maxC; c++)
                                    grid[r, c] = LimpiarCelda(ws.Cells[r, c].Text);

                            // Propagar celdas combinadas únicamente en horizontal (encabezados multinivel) para evitar duplicar filas en fusiones verticales
                            foreach (var rngAddr in ws.MergedCells)
                            {
                                var addr = new ExcelAddress(rngAddr);
                                if (addr.Start.Row != addr.End.Row) continue;
                                string topVal = grid[addr.Start.Row, addr.Start.Column];
                                if (string.IsNullOrEmpty(topVal)) continue;
                                for (int c = addr.Start.Column; c <= addr.End.Column && c <= maxC; c++)
                                    if (string.IsNullOrEmpty(grid[addr.Start.Row, c])) grid[addr.Start.Row, c] = topVal;
                            }

                            var h = new HojaExtraida { Nombre = ws.Name ?? "Hoja" };
                            for (int r = 1; r <= maxR; r++)
                            {
                                var fila = new List<string>();
                                bool tieneDatos = false;
                                for (int c = 1; c <= maxC; c++)
                                {
                                    string v = grid[r, c] ?? "";
                                    if (!string.IsNullOrEmpty(v)) tieneDatos = true;
                                    fila.Add(v);
                                }
                                if (tieneDatos) h.Filas.Add(fila);
                            }
                            if (h.Filas.Count > 0) hojas.Add(h);
                        }
                    }
                    if (hojas.Count > 0) return hojas;
                }
                catch { }
            }

            using (var ms = new MemoryStream(bytes))
            using (var reader = ExcelReaderFactory.CreateReader(ms))
            {
                int sheetIdx = 1;
                do
                {
                    var h = new HojaExtraida { Nombre = reader.Name ?? ("Hoja" + sheetIdx++) };
                    while (reader.Read() && h.Filas.Count < 2000)
                    {
                        var fila = new List<string>();
                        bool tieneDatos = false;
                        int cols = Math.Min(reader.FieldCount, 100);
                        for (int i = 0; i < cols; i++)
                        {
                            string v = LimpiarCelda(Convert.ToString(reader.GetValue(i)));
                            if (!string.IsNullOrEmpty(v)) tieneDatos = true;
                            fila.Add(v);
                        }
                        if (tieneDatos) h.Filas.Add(fila);
                    }
                    if (h.Filas.Count > 0) hojas.Add(h);
                } while (reader.NextResult() && hojas.Count < 10);
            }
            return hojas;
        }

        if (ext == ".csv" || ext == ".txt")
        {
            string txt = Encoding.UTF8.GetString(bytes);
            if (txt.Contains("\uFFFD")) txt = Encoding.GetEncoding(1252).GetString(bytes);
            var h = new HojaExtraida { Nombre = Path.GetFileNameWithoutExtension(nombreArchivo) };
            char sep = DetectarSeparadorCsv(txt);
            foreach (var fila in ParsearCsv(txt, sep))
                if (fila.Any(c => !string.IsNullOrWhiteSpace(c))) h.Filas.Add(fila);
            if (h.Filas.Count > 0) hojas.Add(h);
            return hojas;
        }

        if (ext == ".docx")
        {
            string txt = LegalAiService.ExtraerTextoArchivo(bytes, nombreArchivo);
            if (!string.IsNullOrWhiteSpace(txt))
                hojas.Add(TextoAHoja(txt, "Word"));
            return hojas;
        }

        if (ext == ".pdf")
        {
            var sb = new StringBuilder();
            using (var ms = new MemoryStream(bytes))
            using (var pdf = PdfDocument.Open(ms))
            {
                foreach (var page in pdf.GetPages())
                    sb.AppendLine(page.Text);
            }
            if (sb.Length > 0) hojas.Add(TextoAHoja(sb.ToString(), "PDF"));
            return hojas;
        }

        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".tif" || ext == ".tiff")
        {
            string tessPath = server != null ? server.MapPath("~/App_Data/tessdata") : "";
            if (!Directory.Exists(tessPath))
                throw new InvalidOperationException("El lector de imágenes no está disponible en este momento. Intenta con un archivo Excel, CSV, Word o PDF.");
            using (var engine = new TesseractEngine(tessPath, "spa", EngineMode.Default))
            using (var img = Pix.LoadFromMemory(bytes))
            using (var page = engine.Process(img))
            {
                string txt = page.GetText();
                if (!string.IsNullOrWhiteSpace(txt)) hojas.Add(TextoAHoja(txt, "OCR"));
            }
            return hojas;
        }

        throw new InvalidOperationException("Formato no compatible (" + ext + "). Usa Excel, CSV, Word, PDF o imagen.");
    }

    private static HojaExtraida TextoAHoja(string txt, string nombre)
    {
        var h = new HojaExtraida { Nombre = nombre };
        var lineas = new List<string>();
        foreach (string ln in txt.Replace("\r\n", "\n").Split('\n'))
        {
            string t = LimpiarCelda(ln);
            if (!string.IsNullOrEmpty(t)) lineas.Add(t);
        }
        if (lineas.Count == 0) return h;

        // 1. Si hay filas con tabuladores o pipes (|), dividir en columnas
        int conSep = lineas.Count(l => l.Contains("\t") || l.Contains("|"));
        if (conSep >= 2)
        {
            char sep = lineas.Count(l => l.Contains("\t")) >= lineas.Count(l => l.Contains("|")) ? '\t' : '|';
            foreach (string l in lineas)
            {
                var cols = l.Split(sep).Select(c => LimpiarCelda(c)).ToList();
                h.Filas.Add(cols);
            }
            return h;
        }

        // 2. Si hay pares "Clave: Valor" (típico de Word/PDF/OCR), convertirlos a tabla de encabezados + filas
        var kvRegex = new System.Text.RegularExpressions.Regex(@"^([^:]{2,60}):\s*(.+)$");
        var pares = new List<KeyValuePair<string, string>>();
        foreach (string l in lineas)
        {
            if (l.StartsWith("-") || l.StartsWith("*") || l.StartsWith("•")) continue;
            var m = kvRegex.Match(l);
            if (!m.Success) continue;
            string k = LimpiarCelda(m.Groups[1].Value);
            string v = LimpiarCelda(m.Groups[2].Value);
            if (k.StartsWith("http", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(v)) continue;
            pares.Add(new KeyValuePair<string, string>(k, v));
        }

        if (pares.Count >= 2)
        {
            var headers = new List<string>();
            var rows = new List<Dictionary<string, string>>();
            var cur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in pares)
            {
                if (cur.ContainsKey(kv.Key))
                {
                    rows.Add(cur);
                    cur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                }
                cur[kv.Key] = kv.Value;
                if (!headers.Any(x => string.Equals(x, kv.Key, StringComparison.OrdinalIgnoreCase)))
                    headers.Add(kv.Key);
            }
            if (cur.Count > 0) rows.Add(cur);

            h.Filas.Add(headers);
            foreach (var r in rows)
            {
                var fila = new List<string>();
                foreach (string hd in headers)
                    fila.Add(r.ContainsKey(hd) ? r[hd] : "");
                h.Filas.Add(fila);
            }
            return h;
        }

        foreach (string l in lineas)
            h.Filas.Add(new List<string> { l });
        return h;
    }

    // ========================
    // MAPEO AUTOMÁTICO DE BLOQUES (GENERAL / ACCIONISTAS / LOCALES)
    // ========================
    public sealed class SocPreview
    {
        public bool Incluir = true;
        public string Pais = "";
        public string RazonSocial = "";
        public string Ruc = "";
        public string TipoSocietario = "";
        public string AdministracionTributaria = "";
        public string RepresentanteLegal = "";
        public string GerenteGeneral = "";
        public string Presidente = "";
        public string Apoderado = "";
        public bool Duplicado = false;
        public string Estado = "NUEVO";
        public List<string> Errores = new List<string>();
    }

    public sealed class AccPreview
    {
        public bool Incluir = true;
        public string Pais = "";
        public string Fundador = "";
        public string Nombre = "";
        public string Nacionalidad = "";
        public string Pasaporte = "";
        public string Correo = "";
        public string Telefono = "";
        public decimal CapitalMonto = 0;
        public string CapitalTexto = "";
        public decimal Porcentaje = 0;
        public string FechaAdquisicion = "";
        public bool Duplicado = false;
        public string Estado = "NUEVO";
        public List<string> Errores = new List<string>();
    }

    public sealed class LocPreview
    {
        public bool Incluir = true;
        public string Pais = "";
        public string Ubicacion = "";
        public string TipoLocal = "";
        public string Arrendador = "";
        public string VigenciaTexto = "";
        public string FechaVencimientoIso = "";
        public string FechaVencimientoDisplay = "";
        public string ValorMensual = "";
        public string Garantia = "";
        public string Moneda = "";
        public bool Duplicado = false;
        public string Estado = "NUEVO";
        public List<string> Errores = new List<string>();
    }

    private sealed class CampoDef
    {
        public string Key = "";
        public string Label = "";
        public bool Required = false;
        public string[] Aliases = new string[0];
    }

    private sealed class RegGenericoPreview
    {
        public int Idx = 0;
        public bool Incluir = true;
        public bool Duplicado = false;
        public string Estado = "NUEVO";
        public List<string> Errores = new List<string>();
        public Dictionary<string, string> Campos = new Dictionary<string, string>();
    }

    private sealed class LoteImportacion
    {
        public string BatchId = "";
        public string Token = "";
        public string Usuario = "";
        public string Archivo = "";
        public string Modulo = "";
        public bool Confirmado = false;
        public List<SocPreview> Sociedades = new List<SocPreview>();
        public List<AccPreview> Accionistas = new List<AccPreview>();
        public List<LocPreview> Locales = new List<LocPreview>();
        public List<string> EncabezadosDetectados = new List<string>();
        public List<List<string>> FilasCrudas = new List<List<string>>();
        public List<CampoDef> CamposModulo = new List<CampoDef>();
        public Dictionary<string, int> MapeoAplicado = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        public List<RegGenericoPreview> RegistrosGenericos = new List<RegGenericoPreview>();
        public string TextoLibre = "";
    }

    private static LoteImportacion MapearLote(List<HojaExtraida> hojas, string modulo, string archivo)
    {
        var lote = new LoteImportacion { Archivo = archivo, Modulo = modulo };
        var sbLibre = new StringBuilder();

        foreach (var hoja in hojas)
        {
            string hNom = hoja.Nombre.ToUpperInvariant();
            if (hoja.Filas.All(f => f.Count == 1))
            {
                sbLibre.AppendLine("=== " + hoja.Nombre + " ===");
                foreach (var f in hoja.Filas) sbLibre.AppendLine(f[0]);
                continue;
            }

            if (modulo == "SOCIEDADES")
            {
                var bloques = DetectarSubBloques(hoja.Filas, hNom);
                foreach (var b in bloques)
                {
                    if (b.Tipo == "GENERAL") MapearBloqueGeneral(b.Filas, lote.Sociedades);
                    else if (b.Tipo == "ACCIONISTAS") MapearBloqueAccionistas(b.Filas, lote.Accionistas);
                    else if (b.Tipo == "LOCALES") MapearBloqueLocales(b.Filas, lote.Locales);
                }
            }
        }

        // Reconocimiento dinámico genérico para todos los módulos (o para Sociedades cuando no siga la plantilla corporativa multi-bloque)
        if (lote.Sociedades.Count == 0 && lote.Accionistas.Count == 0 && lote.Locales.Count == 0)
        {
            var tabular = hojas.FirstOrDefault(h => h.Filas.Count >= 2 && h.Filas.Any(f => f.Count(c => !string.IsNullOrEmpty(c)) >= 2));
            if (tabular != null)
            {
                int idxHdr = 0;
                int maxNonEmpty = 0;
                for (int i = 0; i < Math.Min(8, tabular.Filas.Count - 1); i++)
                {
                    int cnt = tabular.Filas[i].Count(c => !string.IsNullOrEmpty(c));
                    if (cnt > maxNonEmpty) { maxNonEmpty = cnt; idxHdr = i; }
                }
                lote.EncabezadosDetectados = tabular.Filas[idxHdr].Select((c, i) => string.IsNullOrEmpty(c) ? ("Columna " + (i + 1)) : c).ToList();
                for (int i = idxHdr + 1; i < Math.Min(tabular.Filas.Count, idxHdr + 2001); i++)
                    lote.FilasCrudas.Add(tabular.Filas[i]);

                lote.CamposModulo = ObtenerEsquemaModulo(modulo);
                lote.MapeoAplicado = AutoMapearCampos(lote.CamposModulo, lote.EncabezadosDetectados);
                bool faltaRequerido = lote.CamposModulo.Any(c => c.Required && !lote.MapeoAplicado.ContainsKey(c.Key));
                int minCols = Math.Min(2, lote.CamposModulo.Count);
                if (maxNonEmpty < 2 || lote.MapeoAplicado.Count < minCols || faltaRequerido)
                    throw new InvalidOperationException("No se encontraron campos que coincidan con lo que se solicita para el módulo " + modulo + ". Verifica que el archivo tenga una tabla con encabezados válidos.");
                AplicarMapeoGenerico(lote);
            }
            else if (sbLibre.Length > 0)
            {
                var esquema = ObtenerEsquemaModulo(modulo);
                var claves = esquema.Select(c => c.Key).ToList();
                var extraidos = LegalAiService.ExtraerRegistrosJsonParaModulo(modulo, sbLibre.ToString(), claves);
                if (extraidos.Count > 0)
                {
                    lote.CamposModulo = esquema;
                    lote.EncabezadosDetectados = esquema.Select(c => c.Label).ToList();
                    foreach (var regDict in extraidos)
                    {
                        var fila = new List<string>();
                        foreach (var c in esquema)
                            fila.Add(regDict.ContainsKey(c.Key) ? regDict[c.Key] : "");
                        lote.FilasCrudas.Add(fila);
                    }
                    for (int i = 0; i < esquema.Count; i++)
                        lote.MapeoAplicado[esquema[i].Key] = i;
                    AplicarMapeoGenerico(lote);
                }
                else
                {
                    lote.TextoLibre = sbLibre.ToString();
                }
            }
        }

        return lote;
    }

    private sealed class SubBloque
    {
        public string Tipo = "";
        public List<List<string>> Filas = new List<List<string>>();
    }

    private static List<SubBloque> DetectarSubBloques(List<List<string>> filas, string nombreHoja)
    {
        var res = new List<SubBloque>();
        SubBloque actual = null;

        foreach (var fila in filas)
        {
            string join = string.Join(" | ", fila).ToUpperInvariant();
            if (join.Contains("DENOMINACIÓN SOCIAL") || join.Contains("DENOMINACION SOCIAL"))
            {
                actual = new SubBloque { Tipo = "GENERAL" };
                res.Add(actual);
            }
            else if (join.Contains("ACCIONISTAS") && (join.Contains("PAÍS") || join.Contains("PAIS") || join.Contains("FUNDADORES")))
            {
                actual = new SubBloque { Tipo = "ACCIONISTAS" };
                res.Add(actual);
            }
            else if (join.Contains("UBICACIÓN") && join.Contains("ARRENDADOR"))
            {
                actual = new SubBloque { Tipo = "LOCALES" };
                res.Add(actual);
            }
            else if (actual == null)
            {
                if (nombreHoja.Contains("ACCION")) actual = new SubBloque { Tipo = "ACCIONISTAS" };
                else if (nombreHoja.Contains("LOCAL")) actual = new SubBloque { Tipo = "LOCALES" };
                else if (nombreHoja.Contains("GENERAL") || nombreHoja.Contains("SOCIED")) actual = new SubBloque { Tipo = "GENERAL" };
                if (actual != null) res.Add(actual);
            }

            if (actual != null) actual.Filas.Add(fila);
        }
        return res;
    }

    private static void MapearBloqueGeneral(List<List<string>> filas, List<SocPreview> destino)
    {
        int idxHead = -1;
        for (int i = 0; i < filas.Count; i++)
        {
            string j = string.Join(" ", filas[i]).ToUpperInvariant();
            if (j.Contains("DENOMINACIÓN SOCIAL") || j.Contains("DENOMINACION SOCIAL") || j.Contains("RAZÓN SOCIAL") || j.Contains("RAZON SOCIAL"))
            {
                idxHead = i;
                break;
            }
        }
        if (idxHead < 0) return;

        var topHdr = filas[idxHead];
        var subHdr = (idxHead + 1 < filas.Count) ? filas[idxHead + 1] : new List<string>();
        bool tieneSub = subHdr.Any(x =>
        {
            string u = (x ?? "").ToUpperInvariant();
            return u.Contains("GERENTE") || u.Contains("PRESIDENTE") || u.Contains("APODERADO") || u.Contains("NÚMERO") || u.Contains("NUMERO");
        });

        int maxCols = Math.Max(topHdr.Count, tieneSub ? subHdr.Count : 0);
        var combHdr = new List<string>(maxCols);
        for (int c = 0; c < maxCols; c++)
        {
            string t = c < topHdr.Count ? (topHdr[c] ?? "") : "";
            string s = (tieneSub && c < subHdr.Count) ? (subHdr[c] ?? "") : "";
            combHdr.Add((t + " " + s).Trim().ToUpperInvariant());
        }

        int colPais = BuscarColComb(combHdr, h => h.Contains("PAÍS") || h.Contains("PAIS"));
        int colRaz = BuscarColComb(combHdr, h => h.Contains("DENOMINACIÓN SOCIAL") || h.Contains("DENOMINACION SOCIAL") || h.Contains("RAZÓN SOCIAL") || h.Contains("RAZON SOCIAL"));
        int colNum = BuscarColComb(combHdr, h => (h.Contains("NÚMERO") || h.Contains("NUMERO")) && (h.Contains("IDENTIFICACI") || h.Contains("TRIBUTARIA") || h.Contains("RUC") || h.Contains("NIT") || h.Contains("CUIT")));
        if (colNum < 0) colNum = BuscarColComb(combHdr, h => (h.Contains("RUC") || h.Contains("NIT") || h.Contains("CUIT")) && !h.Contains("EQUIVALENTE") && !h.Contains("TIPO"));
        int colAdm = BuscarColComb(combHdr, h => h.Contains("ADMINISTRACIÓN TRIBUTARIA") || h.Contains("ADMINISTRACION TRIBUTARIA"));
        int colGer = BuscarColComb(combHdr, h => h.Contains("GERENTE GENERAL") || (h.Contains("ADMINISTRADORES") && h.Contains("GERENTE")));
        int colPre = BuscarColComb(combHdr, h => h.Contains("PRESIDENTE"));
        int colApo = BuscarColComb(combHdr, h => h.Contains("APODERADO") || (h.Contains("REPRESENTANTE") && !h.Contains("DENOMINACI")));

        int start = tieneSub ? idxHead + 2 : idxHead + 1;
        for (int i = start; i < filas.Count; i++)
        {
            var f = filas[i];
            string pais = NormalizarPais(Celda(f, colPais));
            string razon = Celda(f, colRaz);
            if (string.IsNullOrWhiteSpace(pais) || string.IsNullOrWhiteSpace(razon)) continue;

            string rucRaw = Regex.Replace(Celda(f, colNum), @"\s+", " ").Trim();
            string ger = Celda(f, colGer);
            string pre = Celda(f, colPre);
            string apo = Celda(f, colApo);
            string rep = ExtraerNombrePersona(ger);
            if (string.IsNullOrEmpty(rep)) rep = ExtraerNombrePersona(apo);

            var item = new SocPreview
            {
                Pais = pais,
                RazonSocial = razon,
                Ruc = rucRaw,
                TipoSocietario = ExtraerTipoSocietario(razon),
                AdministracionTributaria = Celda(f, colAdm),
                RepresentanteLegal = rep,
                GerenteGeneral = ExtraerNombrePersona(ger),
                Presidente = string.Equals(pre, "N/A", StringComparison.OrdinalIgnoreCase) ? "" : ExtraerNombrePersona(pre),
                Apoderado = ExtraerNombrePersona(apo)
            };

            if (!string.IsNullOrEmpty(rucRaw) && !EsRucValido(rucRaw))
            {
                item.Ruc = "";
                item.Errores.Add("Identificación tributaria inválida: '" + Trunc(rucRaw, 35) + "'");
            }
            if (string.IsNullOrEmpty(item.RazonSocial)) item.Errores.Add("Falta razón social");
            destino.Add(item);
        }
    }

    private static void MapearBloqueAccionistas(List<List<string>> filas, List<AccPreview> destino)
    {
        int idxSub = -1;
        for (int i = 0; i < filas.Count; i++)
        {
            string j = string.Join(" ", filas[i]).ToUpperInvariant();
            if (j.Contains("NOMBRE") && (j.Contains("ACCIONES") || j.Contains("PASAPORTE") || j.Contains("PARTICIPACI"))) { idxSub = i; break; }
        }
        if (idxSub < 0) return;

        var hdr = filas[idxSub];
        int colPais = BuscarCol(hdr, "PAÍS", "PAIS");
        if (colPais < 0 && idxSub > 0) colPais = BuscarCol(filas[idxSub - 1], "PAÍS", "PAIS");
        if (colPais < 0) colPais = 1;
        int colFund = idxSub > 0 ? BuscarCol(filas[idxSub - 1], "FUNDADORES") : -1;
        int colNom = BuscarCol(hdr, "NOMBRE", "ACCIONISTA");
        int colNac = BuscarCol(hdr, "NACIONALIDAD");
        int colPas = BuscarCol(hdr, "PASAPORTE", "IDENTIFICACIÓN", "IDENTIFICACION");
        int colTel = BuscarCol(hdr, "TELÉFONO", "TELEFONO");
        int colCor = BuscarCol(hdr, "CORREO", "EMAIL");
        int colCap = BuscarCol(hdr, "CAPITAL");
        int colPct = BuscarCol(hdr, "% DE ACCIONES", "PORCENTAJE", "%");
        int colFec = BuscarCol(hdr, "FECHA DE ADQUISICIÓN", "FECHA DE ADQUISICION", "FECHA");

        string paisActual = "";
        string fundadorActual = "";
        for (int i = idxSub + 1; i < filas.Count; i++)
        {
            var f = filas[i];
            string pCel = NormalizarPais(Celda(f, colPais));
            if (!string.IsNullOrEmpty(pCel)) paisActual = pCel;
            string fuCel = Celda(f, colFund);
            if (!string.IsNullOrEmpty(fuCel)) fundadorActual = fuCel;

            string nombre = Celda(f, colNom);
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Equals("NOMBRE", StringComparison.OrdinalIgnoreCase)) continue;
            if (Regex.IsMatch(nombre, @"^(TOTAL|SUMA|SUBTOTAL)\b", RegexOptions.IgnoreCase)) continue;

            string rawPctTxt = Celda(f, colPct);
            decimal pctRaw = ParseDecimalFlexible(rawPctTxt);
            bool tieneSimboloPct = rawPctTxt.Contains("%");
            decimal pctFinal = tieneSimboloPct
                ? Math.Round(pctRaw, 2)
                : ((pctRaw > 0m && pctRaw < 1m) ? Math.Round(pctRaw * 100m, 2) : Math.Round(pctRaw, 2));

            string capTxt = Celda(f, colCap);
            decimal capNum = ParseCapitalNumero(capTxt);

            string fecRaw = Celda(f, colFec);
            DateTime fecDt;
            bool okFec = string.IsNullOrWhiteSpace(fecRaw) || ParseFechaFlexible(fecRaw, out fecDt);
            string fecIso = (!string.IsNullOrWhiteSpace(fecRaw) && ParseFechaFlexible(fecRaw, out fecDt)) ? fecDt.ToString("yyyy-MM-dd") : "";
            string correo = Celda(f, colCor);

            var acc = new AccPreview
            {
                Pais = paisActual,
                Fundador = fundadorActual,
                Nombre = nombre,
                Nacionalidad = Celda(f, colNac),
                Pasaporte = Celda(f, colPas),
                Telefono = Celda(f, colTel),
                Correo = correo,
                CapitalTexto = capTxt,
                CapitalMonto = capNum,
                Porcentaje = pctFinal,
                FechaAdquisicion = fecIso
            };
            if (string.IsNullOrEmpty(acc.Pais)) acc.Errores.Add("País no identificado");
            if (acc.Porcentaje <= 0 || acc.Porcentaje > 100) acc.Errores.Add("Porcentaje fuera de rango (0-100%)");
            if (!okFec) acc.Errores.Add("Fecha inválida: '" + fecRaw + "'");
            if (!string.IsNullOrEmpty(correo) && !Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                acc.Errores.Add("Correo inválido: '" + correo + "'");
            destino.Add(acc);
        }
    }

    private static void MapearBloqueLocales(List<List<string>> filas, List<LocPreview> destino)
    {
        int idxHead = -1;
        for (int i = 0; i < filas.Count; i++)
        {
            string j = string.Join(" ", filas[i]).ToUpperInvariant();
            if (j.Contains("UBICACIÓN") && j.Contains("ARRENDADOR")) { idxHead = i; break; }
        }
        if (idxHead < 0) return;

        var hdr = filas[idxHead];
        int colPais = BuscarCol(hdr, "PAÍS", "PAIS");
        int colUbic = BuscarCol(hdr, "UBICACIÓN", "UBICACION");
        int colTipo = BuscarCol(hdr, "TIPO DE LOCAL");
        int colArr = BuscarCol(hdr, "ARRENDADOR");
        int colVig = BuscarCol(hdr, "VIGENCIA");
        int colVal = BuscarCol(hdr, "VALOR MENSUAL");
        int colGar = BuscarCol(hdr, "GARANTIA", "GARANTÍA");
        int colMon = BuscarCol(hdr, "MONEDA");

        for (int i = idxHead + 1; i < filas.Count; i++)
        {
            var f = filas[i];
            string pais = NormalizarPais(Celda(f, colPais));
            string ubic = Celda(f, colUbic);
            string arr = Celda(f, colArr);
            if (string.IsNullOrWhiteSpace(pais) || (string.IsNullOrWhiteSpace(ubic) && string.IsNullOrWhiteSpace(arr))) continue;

            string vigTxt = Celda(f, colVig);
            DateTime fVenc;
            bool tieneF = ParseFechaTextoEspanol(vigTxt, out fVenc);

            destino.Add(new LocPreview
            {
                Pais = pais,
                Ubicacion = ubic,
                TipoLocal = Celda(f, colTipo),
                Arrendador = arr,
                VigenciaTexto = vigTxt,
                FechaVencimientoIso = tieneF ? fVenc.ToString("yyyy-MM-dd") : "",
                FechaVencimientoDisplay = tieneF ? fVenc.ToString("dd/MM/yyyy") : (string.IsNullOrEmpty(vigTxt) ? "Sin fecha" : vigTxt),
                ValorMensual = Celda(f, colVal),
                Garantia = Celda(f, colGar),
                Moneda = Celda(f, colMon)
            });
        }
    }

    // ========================
    // DETECCIÓN DE DUPLICADOS (MISMO LOTE + BASE DE DATOS, SOLO LECTURA)
    // ========================
    private static void DetectarDuplicados(SqlConnection con, LoteImportacion lote)
    {
        var seenSoc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenSocRuc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in lote.Sociedades)
        {
            string keySoc = s.Pais.Trim().ToUpperInvariant() + "|" + s.RazonSocial.Trim().ToUpperInvariant();
            string rucNorm = Regex.Replace(s.Ruc ?? "", @"\s+", "").ToUpperInvariant();
            bool dupLote = !seenSoc.Add(keySoc) || (!string.IsNullOrEmpty(rucNorm) && !seenSocRuc.Add(rucNorm));

            if (s.Errores.Count > 0)
            {
                s.Incluir = false;
                s.Estado = "CON ERROR";
                continue;
            }
            if (dupLote)
            {
                s.Duplicado = true;
                s.Incluir = false;
                s.Estado = "DUPLICADO EN LOTE";
                continue;
            }
            if (BuscarSociedadExistente(con, null, s.RazonSocial, s.Ruc) > 0)
            {
                s.Duplicado = true;
                s.Estado = "YA EXISTE (se reutilizará)";
            }
        }

        var seenAcc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in lote.Accionistas)
        {
            string idKey = !string.IsNullOrEmpty(a.Pasaporte) ? a.Pasaporte.Trim().ToUpperInvariant() : a.Nombre.Trim().ToUpperInvariant();
            string keyAcc = a.Pais.Trim().ToUpperInvariant() + "|" + idKey;
            bool dupLote = !seenAcc.Add(keyAcc);

            if (a.Errores.Count > 0)
            {
                a.Incluir = false;
                a.Estado = "CON ERROR";
                continue;
            }
            if (dupLote)
            {
                a.Duplicado = true;
                a.Incluir = false;
                a.Estado = "DUPLICADO EN LOTE";
                continue;
            }
            using (var cmd = new SqlCommand(@"
                SELECT COUNT(*) FROM dbo.LegalAccionistas ac
                INNER JOIN dbo.LegalSociedades s ON s.Id = ac.SociedadId
                WHERE UPPER(s.Pais) = @P AND (UPPER(ac.NombreAccionista) = @N OR (@Id <> '' AND UPPER(ISNULL(ac.Identificacion,'')) = @Id))", con))
            {
                cmd.Parameters.AddWithValue("@P", a.Pais.ToUpperInvariant());
                cmd.Parameters.AddWithValue("@N", a.Nombre.ToUpperInvariant());
                cmd.Parameters.AddWithValue("@Id", (a.Pasaporte ?? "").ToUpperInvariant());
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                {
                    a.Duplicado = true;
                    a.Incluir = false;
                    a.Estado = "DUPLICADO";
                }
            }
        }

        // Validar composición <= 100% por sociedad/país en vista previa
        var socBatchByPais = new Dictionary<string, SocPreview>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in lote.Sociedades)
            if (!string.IsNullOrEmpty(s.Pais) && !socBatchByPais.ContainsKey(s.Pais)) socBatchByPais[s.Pais] = s;

        foreach (var grp in lote.Accionistas.Where(x => x.Incluir && x.Errores.Count == 0).GroupBy(x => x.Pais, StringComparer.OrdinalIgnoreCase))
        {
            decimal sumaNuevos = grp.Sum(x => x.Porcentaje);
            decimal pctBd = 0m;
            SocPreview sp = socBatchByPais.ContainsKey(grp.Key) ? socBatchByPais[grp.Key] : null;
            int socIdBd = sp != null ? BuscarSociedadExistente(con, null, sp.RazonSocial, sp.Ruc) : ResolverSociedadParaPais(con, null, new Dictionary<string, int>(), grp.Key);
            if (socIdBd > 0)
            {
                using (var cmdS = new SqlCommand(@"
                    SELECT ISNULL((SELECT PorcentajeControlMatriz FROM dbo.LegalSociedades WHERE Id=@S),0) +
                           ISNULL((SELECT SUM(PorcentajeParticipacion) FROM dbo.LegalAccionistas WHERE SociedadId=@S),0)", con))
                {
                    cmdS.Parameters.AddWithValue("@S", socIdBd);
                    pctBd = Convert.ToDecimal(cmdS.ExecuteScalar());
                }
            }
            if (pctBd + sumaNuevos > 100.00m)
            {
                foreach (var a in grp)
                {
                    a.Errores.Add(string.Format(CultureInfo.InvariantCulture, "Composición superaría 100% ({0:0.##}% + {1:0.##}%)", pctBd, sumaNuevos));
                    a.Incluir = false;
                    a.Estado = "CON ERROR";
                }
            }
        }

        var seenLoc = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in lote.Locales)
        {
            string keyLoc = l.Pais.Trim().ToUpperInvariant() + "|" + l.Ubicacion.Trim().ToUpperInvariant() + "|" + l.Arrendador.Trim().ToUpperInvariant() + "|" + l.FechaVencimientoIso;
            bool dupLote = !seenLoc.Add(keyLoc);

            if (l.Errores.Count > 0)
            {
                l.Incluir = false;
                l.Estado = "CON ERROR";
                continue;
            }
            if (dupLote)
            {
                l.Duplicado = true;
                l.Incluir = false;
                l.Estado = "DUPLICADO EN LOTE";
                continue;
            }
            string titulo = "Arrendamiento " + (string.IsNullOrEmpty(l.TipoLocal) ? "Local" : Trunc(l.TipoLocal, 80)) + (string.IsNullOrEmpty(l.Pais) ? "" : " - " + l.Pais);
            DateTime fv;
            bool hasF = FechaIso(l.FechaVencimientoIso, out fv);
            if (ExisteContratoArrendamiento(con, null, titulo, l.Pais, hasF ? (DateTime?)fv : null))
            {
                l.Duplicado = true;
                l.Incluir = false;
                l.Estado = "DUPLICADO";
            }
        }
    }

    // ========================
    // HELPERS SQL & PARSING
    // ========================
    private static int BuscarSociedadExistente(SqlConnection con, SqlTransaction tx, string razon, string ruc)
    {
        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 Id FROM dbo.LegalSociedades
            WHERE UPPER(LTRIM(RTRIM(RazonSocial))) = @R
               OR (@Ruc <> '' AND UPPER(REPLACE(ISNULL(RucTaxId,''),' ','')) = @Ruc)", con, tx))
        {
            cmd.Parameters.AddWithValue("@R", (razon ?? "").Trim().ToUpperInvariant());
            cmd.Parameters.AddWithValue("@Ruc", Regex.Replace(ruc ?? "", @"\s+", "").ToUpperInvariant());
            object o = cmd.ExecuteScalar();
            return (o != null && o != DBNull.Value) ? Convert.ToInt32(o) : 0;
        }
    }

    private static int ResolverSociedadParaPais(SqlConnection con, SqlTransaction tx, Dictionary<string, int> mapa, string pais)
    {
        if (!string.IsNullOrEmpty(pais) && mapa.ContainsKey(pais)) return mapa[pais];
        using (var cmd = new SqlCommand("SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE UPPER(Pais) = @P ORDER BY Id DESC", con, tx))
        {
            cmd.Parameters.AddWithValue("@P", (pais ?? "").ToUpperInvariant());
            object o = cmd.ExecuteScalar();
            if (o != null && o != DBNull.Value) return Convert.ToInt32(o);
        }
        return 0;
    }

    private static string GenerarCodigoSociedad(SqlConnection con, SqlTransaction tx)
    {
        int n = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(Id),0) + 1 FROM dbo.LegalSociedades", con, tx).ExecuteScalar());
        return string.Format("SOC-{0}-{1:D3}", DateTime.UtcNow.AddHours(-5).Year, n);
    }

    private static string GenerarCodigoContrato(SqlConnection con, SqlTransaction tx)
    {
        int n = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(ContratoId),0) + 1 FROM dbo.LegalContratos", con, tx).ExecuteScalar());
        return string.Format("CTR-{0}-{1:D3}", DateTime.UtcNow.AddHours(-5).Year, n);
    }

    private static int InsertarPoderSiNoExiste(SqlConnection con, SqlTransaction tx, int socId, string apoderado, string cargo)
    {
        if (socId <= 0 || string.IsNullOrWhiteSpace(apoderado)) return 0;
        using (var chk = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalPoderes WHERE SociedadId=@S AND UPPER(Apoderado)=@A AND UPPER(CargoTipoPoder)=@C", con, tx))
        {
            chk.Parameters.AddWithValue("@S", socId);
            chk.Parameters.AddWithValue("@A", apoderado.ToUpperInvariant());
            chk.Parameters.AddWithValue("@C", cargo.ToUpperInvariant());
            if (Convert.ToInt32(chk.ExecuteScalar()) > 0) return 0;
        }
        using (var cmd = new SqlCommand(@"
            INSERT INTO dbo.LegalPoderes (SociedadId, Apoderado, TipoInstrumento, CargoTipoPoder, FechaOtorgamiento, Estado)
            VALUES (@S, @A, 'Nombramiento Estatutario', @C, CAST(DATEADD(hour, -5, GETUTCDATE()) AS DATE), 'Vigente');
            SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
        {
            cmd.Parameters.AddWithValue("@S", socId);
            cmd.Parameters.AddWithValue("@A", Trunc(apoderado, 150));
            cmd.Parameters.AddWithValue("@C", cargo);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }
    }

    private static bool ExisteAccionista(SqlConnection con, SqlTransaction tx, int socId, string nombre, string pasaporte)
    {
        using (var cmd = new SqlCommand(@"
            SELECT COUNT(*) FROM dbo.LegalAccionistas
            WHERE SociedadId=@S AND (UPPER(NombreAccionista)=@N OR (@Id<>'' AND UPPER(ISNULL(Identificacion,''))=@Id))", con, tx))
        {
            cmd.Parameters.AddWithValue("@S", socId);
            cmd.Parameters.AddWithValue("@N", nombre.ToUpperInvariant());
            cmd.Parameters.AddWithValue("@Id", (pasaporte ?? "").ToUpperInvariant());
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    private static bool ExisteContratoArrendamiento(SqlConnection con, SqlTransaction tx, string titulo, string pais, DateTime? fecV)
    {
        using (var cmd = new SqlCommand(@"
            SELECT COUNT(*) FROM dbo.LegalContratos
            WHERE UPPER(Titulo)=@T AND UPPER(ISNULL(Pais,''))=@P
              AND (@F IS NULL OR FechaVencimiento = @F)", con, tx))
        {
            cmd.Parameters.AddWithValue("@T", Trunc(titulo, 200).ToUpperInvariant());
            cmd.Parameters.AddWithValue("@P", (pais ?? "").ToUpperInvariant());
            cmd.Parameters.AddWithValue("@F", fecV.HasValue ? (object)fecV.Value.Date : DBNull.Value);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }
    }

    private static void RegistrarAuditoria(SqlConnection con, SqlTransaction tx, HttpContext ctx, string usuario, string modulo, string accion, string detalle)
    {
        try
        {
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, Ip)
                VALUES (@U, @M, @A, 'ImportacionDocumental', 0, @D, @Ip)", con, tx))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@M", modulo);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@D", Trunc(detalle, 450));
                cmd.Parameters.AddWithValue("@Ip", ctx.Request.UserHostAddress ?? "");
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private static string FirmarBatch(HttpContext ctx, string batchId, string usuario, string modulo)
    {
        byte[] raw = Encoding.UTF8.GetBytes(ctx.Session.SessionID + "|" + usuario + "|" + modulo + "|" + batchId);
        return HttpServerUtility.UrlTokenEncode(MachineKey.Protect(raw, "Legal.Importacion.Batch"));
    }

    private static void ValidarBatchToken(HttpContext ctx, string batchId, string token, string usuario, string modulo)
    {
        if (string.IsNullOrEmpty(batchId) || string.IsNullOrEmpty(token))
            throw new UnauthorizedAccessException("Token de aprobación faltante.");
        byte[] dec = MachineKey.Unprotect(HttpServerUtility.UrlTokenDecode(token), "Legal.Importacion.Batch");
        string expected = ctx.Session.SessionID + "|" + usuario + "|" + modulo + "|" + batchId;
        if (dec == null || !string.Equals(Encoding.UTF8.GetString(dec), expected, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Token de aprobación inválido.");
    }

    private static void ValidarOrigenCsrf(HttpContext ctx)
    {
        string origin = (ctx.Request.Headers["Origin"] ?? "").Trim();
        string referer = (ctx.Request.Headers["Referer"] ?? "").Trim();
        string host = ctx.Request.Url != null ? ctx.Request.Url.Host : "";
        if (!string.IsNullOrEmpty(origin))
        {
            Uri u;
            if (!Uri.TryCreate(origin, UriKind.Absolute, out u) || !string.Equals(u.Host, host, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Origen de solicitud no autorizado (CSRF).");
        }
        else if (!string.IsNullOrEmpty(referer))
        {
            Uri u;
            if (!Uri.TryCreate(referer, UriKind.Absolute, out u) || !string.Equals(u.Host, host, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Referrer de solicitud no autorizado (CSRF).");
        }
    }

    private static string NormalizarModulo(string m)
    {
        string u = (m ?? "SOCIEDADES").Trim().ToUpperInvariant();
        var permitidos = new HashSet<string> { "SOCIEDADES", "SOLICITUDES", "ASUNTOS", "CLIENTES", "CONTRATOS", "TAREAS", "CALENDARIO", "BIBLIOTECA" };
        if (!permitidos.Contains(u)) throw new InvalidOperationException("Módulo de importación no soportado: " + u);
        return u;
    }

    private static bool TienePermisoModulo(HttpContext ctx, string usuario, string modulo, bool esEscritura)
    {
        if (string.IsNullOrWhiteSpace(usuario)) return false;
        var user = ctx != null ? ctx.User : null;
        if (!ThemisPoliticaHerramientas.TieneRol(user, "RolAcceso", false)) return false;
        if (!ThemisPoliticaHerramientas.TieneRol(user, "RolImportar:" + modulo, false)) return false;
        if (esEscritura)
        {
            string rolCfg = System.Configuration.ConfigurationManager.AppSettings["Legal:Themis:RolOperaciones"];
            if (!string.IsNullOrWhiteSpace(rolCfg))
                return ThemisPoliticaHerramientas.TieneRol(user, "RolOperaciones", true);
            string perfil = (ctx != null && ctx.Session != null) ? Convert.ToString(ctx.Session["perfil"] ?? ctx.Session["rol"] ?? "").Trim().ToUpperInvariant() : "";
            if (perfil == "LECTURA" || perfil == "SOLO_LECTURA" || perfil == "INVITADO" || perfil == "CONSULTA")
                return false;
        }
        return true;
    }

    private static void ValidarArchivoReal(byte[] bytes, string ext)
    {
        if (bytes == null || bytes.Length < 4)
            throw new InvalidOperationException("Archivo corrupto o vacío.");

        if (ext == ".xlsx" || ext == ".docx")
        {
            if (!(bytes[0] == 0x50 && bytes[1] == 0x4B && bytes[2] == 0x03 && bytes[3] == 0x04))
                throw new InvalidOperationException("La firma binaria del archivo no corresponde a " + ext + ".");
            return;
        }
        if (ext == ".xls")
        {
            if (!(bytes[0] == 0xD0 && bytes[1] == 0xCF && bytes[2] == 0x11 && bytes[3] == 0xE0))
                throw new InvalidOperationException("La firma binaria no corresponde a un Excel .xls válido.");
            return;
        }
        if (ext == ".pdf")
        {
            if (!(bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46))
                throw new InvalidOperationException("El archivo no tiene encabezado %PDF válido.");
            return;
        }
        if (ext == ".png")
        {
            if (!(bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47))
                throw new InvalidOperationException("La firma binaria no corresponde a un PNG válido.");
            return;
        }
        if (ext == ".jpg" || ext == ".jpeg")
        {
            if (!(bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF))
                throw new InvalidOperationException("La firma binaria no corresponde a un JPEG válido.");
            return;
        }
        if (ext == ".csv" || ext == ".txt")
        {
            if (bytes[0] == 0x4D && bytes[1] == 0x5A)
                throw new InvalidOperationException("Se rechazó un archivo ejecutable disfrazado.");
            string head = Encoding.UTF8.GetString(bytes, 0, Math.Min(bytes.Length, 4096));
            if (Regex.IsMatch(head, @"<\s*(script|iframe|object|embed)\b|<\?php", RegexOptions.IgnoreCase))
                throw new InvalidOperationException("El archivo contiene etiquetas potencialmente maliciosas.");
        }
    }

    private static bool ValidarIdentificacionPorPais(string pais, string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return true;
        if (!EsRucValido(id)) return false;
        string p = (pais ?? "").ToUpperInvariant();
        string d = new string(id.Where(char.IsDigit).ToArray());
        if (p.Contains("ECUADOR")) return d.Length == 10 || (d.Length == 13 && d.EndsWith("001"));
        if (p.Contains("COLOM")) return d.Length >= 9 && d.Length <= 10;
        if (p.Contains("PER")) return d.Length == 11 && (d.StartsWith("10") || d.StartsWith("15") || d.StartsWith("17") || d.StartsWith("20"));
        if (p.Contains("ARGENT")) return d.Length == 11;
        return d.Length >= 5;
    }

    private static List<CampoDef> ObtenerEsquemaModulo(string modulo)
    {
        switch (modulo)
        {
            case "CLIENTES":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "nombre", Label = "Nombre / Razón Social", Required = true, Aliases = new[] { "nombre", "razon social", "razón social", "cliente", "denominacion" } },
                    new CampoDef { Key = "identificacion", Label = "RUC / Cédula / NIT", Required = false, Aliases = new[] { "identificacion", "identificación", "ruc", "cedula", "cédula", "nit", "cuit", "numero" } },
                    new CampoDef { Key = "tipo", Label = "Tipo", Required = false, Aliases = new[] { "tipo", "tipo cliente", "persona" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "email", Label = "Correo", Required = false, Aliases = new[] { "correo", "email", "mail" } },
                    new CampoDef { Key = "telefono", Label = "Teléfono", Required = false, Aliases = new[] { "telefono", "teléfono", "celular" } },
                    new CampoDef { Key = "direccion", Label = "Dirección", Required = false, Aliases = new[] { "direccion", "dirección", "ubicacion" } }
                };
            case "SOLICITUDES":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título / Asunto", Required = true, Aliases = new[] { "titulo", "título", "solicitud", "asunto", "tema" } },
                    new CampoDef { Key = "descripcion", Label = "Descripción", Required = false, Aliases = new[] { "descripcion", "descripción", "detalle" } },
                    new CampoDef { Key = "solicitante", Label = "Solicitante / Cliente", Required = false, Aliases = new[] { "solicitante", "cliente", "area solicitante" } },
                    new CampoDef { Key = "materia", Label = "Materia", Required = false, Aliases = new[] { "materia", "categoria" } },
                    new CampoDef { Key = "prioridad", Label = "Prioridad", Required = false, Aliases = new[] { "prioridad", "urgencia" } },
                    new CampoDef { Key = "responsable", Label = "Responsable", Required = false, Aliases = new[] { "responsable", "abogada", "asignado" } },
                    new CampoDef { Key = "fechaEntrega", Label = "Fecha entrega", Required = false, Aliases = new[] { "fecha", "entrega", "plazo", "vencimiento" } }
                };
            case "ASUNTOS":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título del asunto", Required = true, Aliases = new[] { "titulo", "título", "asunto", "expediente", "caso" } },
                    new CampoDef { Key = "materia", Label = "Materia", Required = false, Aliases = new[] { "materia", "area" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "estado", Label = "Estado", Required = false, Aliases = new[] { "estado", "etapa" } },
                    new CampoDef { Key = "responsable", Label = "Responsable", Required = false, Aliases = new[] { "responsable", "abogada" } },
                    new CampoDef { Key = "fechaCierre", Label = "Fecha cierre", Required = false, Aliases = new[] { "cierre", "fecha", "vencimiento" } }
                };
            case "CONTRATOS":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título del contrato", Required = true, Aliases = new[] { "titulo", "título", "contrato", "objeto", "tipo de local" } },
                    new CampoDef { Key = "cliente", Label = "Contraparte / Cliente", Required = false, Aliases = new[] { "cliente", "arrendador", "contraparte", "proveedor" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "etapa", Label = "Etapa", Required = false, Aliases = new[] { "etapa", "estado" } },
                    new CampoDef { Key = "fechaVencimiento", Label = "Vencimiento", Required = false, Aliases = new[] { "vencimiento", "vigencia", "fecha" } },
                    new CampoDef { Key = "moneda", Label = "Moneda", Required = false, Aliases = new[] { "moneda" } },
                    new CampoDef { Key = "obligaciones", Label = "Obligaciones / Detalle", Required = false, Aliases = new[] { "obligaciones", "detalle", "ubicacion", "valor" } }
                };
            case "TAREAS":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título de la tarea", Required = true, Aliases = new[] { "titulo", "título", "tarea", "actividad" } },
                    new CampoDef { Key = "responsable", Label = "Responsable", Required = false, Aliases = new[] { "responsable", "abogada", "asignado" } },
                    new CampoDef { Key = "prioridad", Label = "Prioridad", Required = false, Aliases = new[] { "prioridad" } },
                    new CampoDef { Key = "estado", Label = "Estado", Required = false, Aliases = new[] { "estado" } },
                    new CampoDef { Key = "fechaLimite", Label = "Fecha límite", Required = false, Aliases = new[] { "fecha", "limite", "límite", "vencimiento" } }
                };
            case "CALENDARIO":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título del evento", Required = true, Aliases = new[] { "titulo", "título", "evento", "reunion", "reunión", "audiencia" } },
                    new CampoDef { Key = "tipo", Label = "Tipo actuación", Required = false, Aliases = new[] { "tipo", "actuacion" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "fecha", Label = "Fecha evento", Required = true, Aliases = new[] { "fecha", "dia", "vencimiento" } },
                    new CampoDef { Key = "hora", Label = "Hora", Required = false, Aliases = new[] { "hora", "inicio" } },
                    new CampoDef { Key = "modalidad", Label = "Modalidad", Required = false, Aliases = new[] { "modalidad", "lugar" } }
                };
            case "BIBLIOTECA":
                return new List<CampoDef>
                {
                    new CampoDef { Key = "titulo", Label = "Título norma / criterio", Required = true, Aliases = new[] { "titulo", "título", "norma", "documento", "ley" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "categoria", Label = "Categoría", Required = false, Aliases = new[] { "categoria", "categoría", "materia" } },
                    new CampoDef { Key = "resumen", Label = "Resumen", Required = false, Aliases = new[] { "resumen", "descripcion", "detalle" } },
                    new CampoDef { Key = "fuente", Label = "Fuente / Registro", Required = false, Aliases = new[] { "fuente", "registro", "entidad" } },
                    new CampoDef { Key = "url", Label = "URL", Required = false, Aliases = new[] { "url", "enlace", "link" } }
                };
            default:
                return new List<CampoDef>
                {
                    new CampoDef { Key = "razonSocial", Label = "Denominación Social", Required = true, Aliases = new[] { "razon social", "denominacion", "sociedad", "nombre" } },
                    new CampoDef { Key = "ruc", Label = "RUC / NIT / CUIT", Required = false, Aliases = new[] { "ruc", "nit", "cuit", "identificacion" } },
                    new CampoDef { Key = "pais", Label = "País", Required = false, Aliases = new[] { "pais", "país" } },
                    new CampoDef { Key = "tipoSocietario", Label = "Tipo Societario", Required = false, Aliases = new[] { "tipo societario", "tipo sociedad", "tipo" } },
                    new CampoDef { Key = "formaConstitucion", Label = "Forma de Constitución", Required = false, Aliases = new[] { "forma constitucion", "forma de constitucion", "constitucion" } },
                    new CampoDef { Key = "capitalSuscrito", Label = "Capital Suscrito", Required = false, Aliases = new[] { "capital suscrito", "capital social", "capital" } },
                    new CampoDef { Key = "capitalPagado", Label = "Capital Pagado", Required = false, Aliases = new[] { "capital pagado", "monto pagado" } },
                    new CampoDef { Key = "fechaConstitucion", Label = "Fecha Constitución", Required = false, Aliases = new[] { "fecha constitucion", "fecha de constitucion" } },
                    new CampoDef { Key = "registroInscripcion", Label = "Registro / Inscripción", Required = false, Aliases = new[] { "registro inscripcion", "inscripcion", "registro mercantil" } },
                    new CampoDef { Key = "representante", Label = "Representante Legal", Required = false, Aliases = new[] { "representante", "gerente", "apoderado" } },
                    new CampoDef { Key = "estado", Label = "Estado Societario", Required = false, Aliases = new[] { "estado societario", "estado" } }
                };
        }
    }

    private static string NormalizarSinTildes(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        string norm = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(norm.Length);
        bool prevSpace = false;
        foreach (char ch in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                continue;
            char low = char.ToLowerInvariant(ch);
            if (char.IsLetterOrDigit(low))
            {
                sb.Append(low);
                prevSpace = false;
            }
            else if (!prevSpace)
            {
                sb.Append(' ');
                prevSpace = true;
            }
        }
        return sb.ToString().Trim();
    }

    private static Dictionary<string, int> AutoMapearCampos(List<CampoDef> campos, List<string> encabezados)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var usados = new HashSet<int>();
        foreach (var c in campos)
        {
            for (int i = 0; i < encabezados.Count; i++)
            {
                if (usados.Contains(i)) continue;
                string rawH = (encabezados[i] ?? "").Trim();
                if (rawH.Length == 0 || rawH.Length > 45) continue;
                string h = NormalizarSinTildes(rawH);
                if (c.Aliases.Any(a => h.Contains(NormalizarSinTildes(a))))
                {
                    map[c.Key] = i;
                    usados.Add(i);
                    break;
                }
            }
        }
        return map;
    }

    private static void AplicarMapeoGenerico(LoteImportacion lote)
    {
        lote.RegistrosGenericos.Clear();
        for (int r = 0; r < lote.FilasCrudas.Count; r++)
        {
            var f = lote.FilasCrudas[r];
            if (f.All(string.IsNullOrWhiteSpace)) continue;
            var reg = new RegGenericoPreview { Idx = r };
            foreach (var c in lote.CamposModulo)
            {
                int col;
                string val = (lote.MapeoAplicado.TryGetValue(c.Key, out col) && col >= 0 && col < f.Count) ? LimpiarCelda(f[col]) : "";
                if ((c.Key == "capitalSuscrito" || c.Key == "capitalPagado" || c.Key == "valorMensual" || c.Key == "garantia" || c.Key == "cuantia" || c.Key == "honorarios") && !string.IsNullOrEmpty(val))
                {
                    string numTxt = System.Text.RegularExpressions.Regex.Replace(val, @"[^0-9.,]", "");
                    if (!string.IsNullOrEmpty(numTxt))
                    {
                        if (numTxt.Contains(",") && numTxt.Contains(".")) numTxt = numTxt.Replace(",", "");
                        else if (numTxt.Contains(",") && !numTxt.Contains(".")) numTxt = numTxt.Replace(",", ".");
                        decimal dNum;
                        val = decimal.TryParse(numTxt, NumberStyles.Any, CultureInfo.InvariantCulture, out dNum)
                            ? dNum.ToString("0.00", CultureInfo.InvariantCulture)
                            : "";
                    }
                    else val = "";
                }
                if ((c.Key.Contains("fecha") || c.Key == "fechaVencimiento" || c.Key == "fechaLimite" || c.Key == "fechaCierre" || c.Key == "fechaEntrega") && !string.IsNullOrEmpty(val))
                {
                    DateTime dt;
                    if (ParseFechaTextoEspanol(val, out dt)) val = dt.ToString("yyyy-MM-dd");
                    else reg.Errores.Add(c.Label + " inválida");
                }
                reg.Campos[c.Key] = val;
                if (c.Required && string.IsNullOrWhiteSpace(val)) reg.Errores.Add("Falta " + c.Label);
            }
            string paisVal = reg.Campos.ContainsKey("pais") ? reg.Campos["pais"] : "";
            string idVal = reg.Campos.ContainsKey("identificacion") ? reg.Campos["identificacion"] : (reg.Campos.ContainsKey("ruc") ? reg.Campos["ruc"] : "");
            if (!string.IsNullOrEmpty(idVal) && !ValidarIdentificacionPorPais(paisVal, idVal))
                reg.Errores.Add("ID tributaria inválida para " + (string.IsNullOrEmpty(paisVal) ? "el país" : paisVal));

            string mailVal = reg.Campos.ContainsKey("email") ? reg.Campos["email"] : "";
            if (!string.IsNullOrEmpty(mailVal) && !Regex.IsMatch(mailVal, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                reg.Errores.Add("Correo inválido");

            if (reg.Errores.Count > 0) { reg.Incluir = false; reg.Estado = "CON ERROR"; }
            lote.RegistrosGenericos.Add(reg);
        }
    }

    private static void DetectarDuplicadosGenericos(SqlConnection con, LoteImportacion lote)
    {
        if (lote.RegistrosGenericos.Count == 0) return;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var reg in lote.RegistrosGenericos)
        {
            if (reg.Errores.Count > 0) { reg.Incluir = false; reg.Estado = "CON ERROR"; continue; }
            string clave = string.Join("|", reg.Campos.Values.Take(2)).ToUpperInvariant();
            if (!seen.Add(clave))
            {
                reg.Duplicado = true; reg.Incluir = false; reg.Estado = "DUPLICADO EN LOTE";
                continue;
            }
            bool existeBd = false;
            if (lote.Modulo == "CLIENTES")
            {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalClientes WHERE UPPER(NombreRazonSocial)=@N OR (@I<>'' AND UPPER(ISNULL(Identificacion,''))=@I)", con))
                {
                    cmd.Parameters.AddWithValue("@N", (reg.Campos.ContainsKey("nombre") ? reg.Campos["nombre"] : "").ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@I", (reg.Campos.ContainsKey("identificacion") ? reg.Campos["identificacion"] : "").ToUpperInvariant());
                    existeBd = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            else if (lote.Modulo == "CONTRATOS")
            {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalContratos WHERE UPPER(Titulo)=@T", con))
                {
                    cmd.Parameters.AddWithValue("@T", (reg.Campos.ContainsKey("titulo") ? reg.Campos["titulo"] : "").ToUpperInvariant());
                    existeBd = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            else if (lote.Modulo == "ASUNTOS")
            {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalExpedientes WHERE UPPER(Titulo)=@T", con))
                {
                    cmd.Parameters.AddWithValue("@T", (reg.Campos.ContainsKey("titulo") ? reg.Campos["titulo"] : "").ToUpperInvariant());
                    existeBd = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            else if (lote.Modulo == "BIBLIOTECA")
            {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalBibliotecaDocumentos WHERE UPPER(Titulo)=@T", con))
                {
                    cmd.Parameters.AddWithValue("@T", (reg.Campos.ContainsKey("titulo") ? reg.Campos["titulo"] : "").ToUpperInvariant());
                    existeBd = Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
            if (existeBd) { reg.Duplicado = true; reg.Incluir = false; reg.Estado = "DUPLICADO"; }
            else { reg.Duplicado = false; reg.Estado = "NUEVO"; }
        }
    }

    private static int InsertarRegistrosGenericos(SqlConnection con, SqlTransaction tx, string modulo, string usuario, System.Collections.IList regs, List<ItemLoteTrack> itemsCreados)
    {
        int ins = 0;
        foreach (Dictionary<string, object> r in regs)
        {
            if (!BoolVal(r, "incluir")) continue;
            var c = r.ContainsKey("campos") ? r["campos"] as Dictionary<string, object> : r;
            if (c == null) continue;

            if (modulo == "CLIENTES")
            {
                string nom = Str(c, "nombre"); string idn = Str(c, "identificacion"); string pais = NormalizarPais(Str(c, "pais"));
                if (string.IsNullOrWhiteSpace(nom)) throw new InvalidOperationException("Cliente sin nombre.");
                if (!string.IsNullOrEmpty(idn) && !ValidarIdentificacionPorPais(pais, idn))
                    throw new InvalidOperationException("Identificación tributaria inválida para " + nom);
                string tipoCli = Str(c, "tipo");
                if (string.IsNullOrWhiteSpace(tipoCli)) tipoCli = "Empresa";
                else if (tipoCli.IndexOf("natural", StringComparison.OrdinalIgnoreCase) >= 0) tipoCli = "Persona";
                else if (tipoCli.Length > 20) tipoCli = "Empresa";
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalClientes (NombreRazonSocial, Identificacion, TipoCliente, Email, Telefono, Direccion, Activo)
                    VALUES (@N, @I, @T, @E, @Tel, @D, 1); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@N", Trunc(nom, 250));
                    cmd.Parameters.AddWithValue("@I", DbStr(Trunc(idn, 30)));
                    cmd.Parameters.AddWithValue("@T", Trunc(tipoCli, 20));
                    cmd.Parameters.AddWithValue("@E", DbStr(Trunc(Str(c, "email"), 150)));
                    cmd.Parameters.AddWithValue("@Tel", DbStr(Trunc(Str(c, "telefono"), 50)));
                    cmd.Parameters.AddWithValue("@D", DbStr(Str(c, "direccion")));
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalClientes", RegistroId = newId, OrdenBorrado = 30, HashInicial = HashItem(con, tx, "LegalClientes", newId) });
                }
            }
            else if (modulo == "SOLICITUDES")
            {
                string tit = Str(c, "titulo");
                if (string.IsNullOrWhiteSpace(tit)) throw new InvalidOperationException("Solicitud sin título.");
                int n = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(SolicitudId),0)+1 FROM dbo.LegalSolicitudes", con, tx).ExecuteScalar());
                DateTime fe; bool hasF = FechaIso(Str(c, "fechaEntrega"), out fe);
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalSolicitudes (CodigoSolicitud, Titulo, Descripcion, CanalOrigen, SolicitanteTexto, Ambito, Materia, Prioridad, Estado, ResponsableAsignado, FechaEntrega, UsuarioRegistro)
                    VALUES (@Cod, @Tit, @Desc, 'IMPORTACION', @Sol, 'LOCAL', @Mat, @Prio, 'RECIBIDA', @Resp, @Fec, @Usr); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@Cod", string.Format("SOL-{0}-{1:D3}", DateTime.UtcNow.AddHours(-5).Year, n));
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 200));
                    cmd.Parameters.AddWithValue("@Desc", DbStr(Str(c, "descripcion")));
                    cmd.Parameters.AddWithValue("@Sol", DbStr(Trunc(Str(c, "solicitante"), 180)));
                    cmd.Parameters.AddWithValue("@Mat", Trunc(string.IsNullOrEmpty(Str(c, "materia")) ? "General" : Str(c, "materia"), 80));
                    cmd.Parameters.AddWithValue("@Prio", Trunc(string.IsNullOrEmpty(Str(c, "prioridad")) ? "MEDIA" : Str(c, "prioridad").ToUpperInvariant(), 30));
                    cmd.Parameters.AddWithValue("@Resp", DbStr(Trunc(Str(c, "responsable"), 120)));
                    cmd.Parameters.AddWithValue("@Fec", hasF ? (object)fe.Date : DateTime.UtcNow.AddHours(-5).Date.AddDays(5));
                    cmd.Parameters.AddWithValue("@Usr", Trunc(usuario, 120));
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalSolicitudes", RegistroId = newId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalSolicitudes", newId) });
                }
            }
            else if (modulo == "ASUNTOS")
            {
                string tit = Str(c, "titulo");
                if (string.IsNullOrWhiteSpace(tit)) throw new InvalidOperationException("Asunto sin título.");
                int n = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(ExpedienteId),0)+1 FROM dbo.LegalExpedientes", con, tx).ExecuteScalar());
                DateTime fc; bool hasF = FechaIso(Str(c, "fechaCierre"), out fc);
                string pais = NormalizarPais(Str(c, "pais"));
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalExpedientes (CodigoIdentificador, Titulo, ClienteId, PaisId, Ambito, Materia, Estado, AbogadaResponsable, FechaApertura, FechaCierre, IaHabilitada)
                    VALUES (@Cod, @Tit, 1, 1, @Amb, @Mat, @Est, @Resp, DATEADD(hour, -5, GETUTCDATE()), @Fec, 1); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@Cod", string.Format("EXP-EC-{0}-{1:D3}", DateTime.UtcNow.AddHours(-5).Year, n));
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 200));
                    cmd.Parameters.AddWithValue("@Amb", string.Equals(pais, "Ecuador", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(pais) ? "LOCAL" : "INTERNACIONAL");
                    cmd.Parameters.AddWithValue("@Mat", Trunc(string.IsNullOrEmpty(Str(c, "materia")) ? "Corporativo" : Str(c, "materia"), 100));
                    cmd.Parameters.AddWithValue("@Est", Trunc(string.IsNullOrEmpty(Str(c, "estado")) ? "ACTIVO" : Str(c, "estado").ToUpperInvariant(), 50));
                    cmd.Parameters.AddWithValue("@Resp", Trunc(string.IsNullOrEmpty(Str(c, "responsable")) ? usuario : Str(c, "responsable"), 150));
                    cmd.Parameters.AddWithValue("@Fec", hasF ? (object)fc.Date : DBNull.Value);
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalExpedientes", RegistroId = newId, OrdenBorrado = 30, HashInicial = HashItem(con, tx, "LegalExpedientes", newId) });
                }
            }
            else if (modulo == "CONTRATOS")
            {
                string tit = Str(c, "titulo");
                if (string.IsNullOrWhiteSpace(tit)) throw new InvalidOperationException("Contrato sin título.");
                string cod = GenerarCodigoContrato(con, tx);
                DateTime fv; bool hasF = FechaIso(Str(c, "fechaVencimiento"), out fv);
                string pais = NormalizarPais(Str(c, "pais"));
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalContratos (CodigoContrato, Titulo, ClienteNombre, Ambito, Pais, EtapaActual, QuienLoTiene, DesdeCuando, FechaVencimiento, Moneda, Obligaciones, IaHabilitada)
                    VALUES (@Cod, @Tit, @Cli, @Amb, @Pais, @Est, @Usr, DATEADD(hour, -5, GETUTCDATE()), @Fec, @Mon, @Obl, 1); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@Cod", cod);
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 250));
                    cmd.Parameters.AddWithValue("@Cli", DbStr(Trunc(Str(c, "cliente"), 200)));
                    cmd.Parameters.AddWithValue("@Amb", string.Equals(pais, "Ecuador", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(pais) ? "LOCAL" : "INTERNACIONAL");
                    cmd.Parameters.AddWithValue("@Pais", Trunc(string.IsNullOrEmpty(pais) ? "Ecuador" : pais, 80));
                    cmd.Parameters.AddWithValue("@Est", Trunc(string.IsNullOrEmpty(Str(c, "etapa")) ? "ACTIVO" : Str(c, "etapa").ToUpperInvariant(), 40));
                    cmd.Parameters.AddWithValue("@Usr", Trunc(usuario, 150));
                    cmd.Parameters.AddWithValue("@Fec", hasF ? (object)fv.Date : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Mon", DbStr(Trunc(Str(c, "moneda"), 40)));
                    cmd.Parameters.AddWithValue("@Obl", DbStr(Str(c, "obligaciones")));
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalContratos", RegistroId = newId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalContratos", newId) });
                }
            }
            else if (modulo == "TAREAS")
            {
                string tit = Str(c, "titulo");
                if (string.IsNullOrWhiteSpace(tit)) throw new InvalidOperationException("Tarea sin título.");
                DateTime fl; bool hasF = FechaIso(Str(c, "fechaLimite"), out fl);
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalTareas (Titulo, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, UsuarioRegistro)
                    VALUES (@Tit, @Resp, @Prio, @Est, 0, @Lim, @Usr); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 200));
                    cmd.Parameters.AddWithValue("@Resp", Trunc(string.IsNullOrEmpty(Str(c, "responsable")) ? usuario : Str(c, "responsable"), 120));
                    cmd.Parameters.AddWithValue("@Prio", Trunc(string.IsNullOrEmpty(Str(c, "prioridad")) ? "MEDIA" : Str(c, "prioridad").ToUpperInvariant(), 30));
                    cmd.Parameters.AddWithValue("@Est", Trunc(string.IsNullOrEmpty(Str(c, "estado")) ? "PENDIENTE" : Str(c, "estado").ToUpperInvariant(), 40));
                    cmd.Parameters.AddWithValue("@Lim", hasF ? (object)fl.Date : DBNull.Value);
                    cmd.Parameters.AddWithValue("@Usr", Trunc(usuario, 120));
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalTareas", RegistroId = newId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalTareas", newId) });
                }
            }
            else if (modulo == "CALENDARIO")
            {
                string tit = Str(c, "titulo");
                DateTime fev;
                if (string.IsNullOrWhiteSpace(tit) || !FechaIso(Str(c, "fecha"), out fev))
                    throw new InvalidOperationException("Todo evento de calendario requiere título y fecha válida (YYYY-MM-DD).");
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.Legal_CalendarioEventos (Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente, Modalidad, EstadoEvento)
                    VALUES (@Tit, @Tip, @CP, 'America/Guayaquil', @Fec, 9, 10, @HIni, '10:00', 0, 1, 2, @Mod, 'PENDIENTE'); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 200));
                    cmd.Parameters.AddWithValue("@Tip", string.IsNullOrEmpty(Str(c, "tipo")) ? "REUNION" : Str(c, "tipo").ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@CP", CodigoPaisIso(Str(c, "pais")));
                    cmd.Parameters.AddWithValue("@Fec", fev.Date);
                    cmd.Parameters.AddWithValue("@HIni", string.IsNullOrEmpty(Str(c, "hora")) ? "09:00" : Trunc(Str(c, "hora"), 5));
                    cmd.Parameters.AddWithValue("@Mod", string.IsNullOrEmpty(Str(c, "modalidad")) ? "PRESENCIAL" : Str(c, "modalidad").ToUpperInvariant());
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "Legal_CalendarioEventos", RegistroId = newId, OrdenBorrado = 10, HashInicial = HashItem(con, tx, "Legal_CalendarioEventos", newId) });
                }
            }
            else if (modulo == "BIBLIOTECA")
            {
                string tit = Str(c, "titulo");
                if (string.IsNullOrWhiteSpace(tit)) throw new InvalidOperationException("Documento de biblioteca sin título.");
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalBibliotecaDocumentos (Pais, Categoria, Titulo, Resumen, Estado, FuenteTipo, FuenteDetalle, UrlExterna)
                    VALUES (@P, @Cat, @Tit, @Res, 'PENDIENTE', 'NORMATIVA', @Fte, @Url); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                {
                    cmd.Parameters.AddWithValue("@P", string.IsNullOrEmpty(Str(c, "pais")) ? "Ecuador" : NormalizarPais(Str(c, "pais")));
                    cmd.Parameters.AddWithValue("@Cat", string.IsNullOrEmpty(Str(c, "categoria")) ? "General" : Str(c, "categoria"));
                    cmd.Parameters.AddWithValue("@Tit", Trunc(tit, 200));
                    cmd.Parameters.AddWithValue("@Res", DbStr(Str(c, "resumen")));
                    cmd.Parameters.AddWithValue("@Fte", DbStr(Str(c, "fuente")));
                    cmd.Parameters.AddWithValue("@Url", DbStr(Str(c, "url")));
                    int newId = Convert.ToInt32(cmd.ExecuteScalar()); ins++;
                    itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalBibliotecaDocumentos", RegistroId = newId, OrdenBorrado = 20, HashInicial = HashItem(con, tx, "LegalBibliotecaDocumentos", newId) });
                }
            }
            else if (modulo == "SOCIEDADES")
            {
                string razon = Str(c, "razonSocial");
                if (string.IsNullOrWhiteSpace(razon)) throw new InvalidOperationException("Sociedad sin Denominación Social.");
                string pais = NormalizarPais(Str(c, "pais"));
                if (string.IsNullOrWhiteSpace(pais)) pais = "Ecuador";
                string rucVal = Str(c, "ruc");
                if (!string.IsNullOrEmpty(rucVal) && !EsRucValido(rucVal))
                    throw new InvalidOperationException("La sociedad '" + razon + "' tiene un RUC/NIT/CUIT inválido: '" + rucVal + "'.");
                int socId = BuscarSociedadExistente(con, tx, razon, rucVal);
                if (socId <= 0)
                {
                    string cod = GenerarCodigoSociedad(con, tx);
                    string tipoSoc = Str(c, "tipoSocietario");
                    if (string.IsNullOrWhiteSpace(tipoSoc)) tipoSoc = "S.A.S.";
                    else if (tipoSoc.IndexOf("S.A.S", StringComparison.OrdinalIgnoreCase) >= 0) tipoSoc = "S.A.S.";
                    else if (tipoSoc.IndexOf("Cía. Ltda", StringComparison.OrdinalIgnoreCase) >= 0 || tipoSoc.IndexOf("Cia. Ltda", StringComparison.OrdinalIgnoreCase) >= 0) tipoSoc = "Cía. Ltda.";
                    else if (tipoSoc.IndexOf("S.A.", StringComparison.OrdinalIgnoreCase) >= 0) tipoSoc = "S.A.";
                    decimal capSus = 0m, capPag = 0m;
                    string capTxt = System.Text.RegularExpressions.Regex.Replace(Str(c, "capitalSuscrito"), @"[^0-9.,]", "");
                    if (!string.IsNullOrEmpty(capTxt))
                    {
                        if (capTxt.Contains(",") && capTxt.Contains(".")) capTxt = capTxt.Replace(",", "");
                        else if (capTxt.Contains(",") && !capTxt.Contains(".")) capTxt = capTxt.Replace(",", ".");
                        decimal.TryParse(capTxt, NumberStyles.Any, CultureInfo.InvariantCulture, out capSus);
                    }
                    string pagTxt = System.Text.RegularExpressions.Regex.Replace(Str(c, "capitalPagado"), @"[^0-9.,]", "");
                    if (!string.IsNullOrEmpty(pagTxt))
                    {
                        if (pagTxt.Contains(",") && pagTxt.Contains(".")) pagTxt = pagTxt.Replace(",", "");
                        else if (pagTxt.Contains(",") && !pagTxt.Contains(".")) pagTxt = pagTxt.Replace(",", ".");
                        decimal.TryParse(pagTxt, NumberStyles.Any, CultureInfo.InvariantCulture, out capPag);
                    }
                    DateTime fecConst; bool hasFecConst = FechaIso(Str(c, "fechaConstitucion"), out fecConst);
                    string estSoc = Str(c, "estado");
                    if (string.IsNullOrWhiteSpace(estSoc)) estSoc = "Activa";
                    using (var cmd = new SqlCommand(@"INSERT INTO dbo.LegalSociedades (Codigo, RazonSocial, RucTaxId, Pais, TipoSocietario, FormaConstitucion, CapitalSuscrito, CapitalPagado, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Moneda, Estado)
                        VALUES (@Cod, @Raz, @Ruc, @Pais, @Tipo, @Forma, @Cap, @Pag, @Fec, @Reg, @Rep, @Mon, @Est); SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
                    {
                        cmd.Parameters.AddWithValue("@Cod", cod);
                        cmd.Parameters.AddWithValue("@Raz", Trunc(razon, 200));
                        cmd.Parameters.AddWithValue("@Ruc", DbStr(Trunc(rucVal, 50)));
                        cmd.Parameters.AddWithValue("@Pais", pais);
                        cmd.Parameters.AddWithValue("@Tipo", Trunc(tipoSoc, 60));
                        cmd.Parameters.AddWithValue("@Forma", DbStr(Trunc(Str(c, "formaConstitucion"), 120)));
                        cmd.Parameters.AddWithValue("@Cap", capSus);
                        cmd.Parameters.AddWithValue("@Pag", capPag);
                        cmd.Parameters.AddWithValue("@Fec", hasFecConst ? (object)fecConst.Date : DBNull.Value);
                        cmd.Parameters.AddWithValue("@Reg", DbStr(Trunc(Str(c, "registroInscripcion"), 120)));
                        string repLimpio = Str(c, "representante");
                        int idxC = repLimpio.IndexOfAny(new[] { ',', '(' });
                        if (idxC > 3) repLimpio = repLimpio.Substring(0, idxC).Trim();
                        cmd.Parameters.AddWithValue("@Rep", DbStr(Trunc(repLimpio, 120)));
                        cmd.Parameters.AddWithValue("@Mon", MonedaPorPais(pais));
                        cmd.Parameters.AddWithValue("@Est", Trunc(estSoc, 40));
                        socId = Convert.ToInt32(cmd.ExecuteScalar());
                        ins++;
                        itemsCreados.Add(new ItemLoteTrack { Tabla = "LegalSociedades", RegistroId = socId, OrdenBorrado = 30, HashInicial = HashItem(con, tx, "LegalSociedades", socId) });
                    }
                }
            }
        }
        return ins;
    }

    private static void GuardarLoteEnSesion(HttpContext ctx, string batchId, LoteImportacion lote, JavaScriptSerializer js)
    {
        if (ctx != null && ctx.Session != null)
            ctx.Session["LegalImportBatch_" + batchId] = js.Serialize(lote);
    }

    private static LoteImportacion LeerLoteDeSesion(HttpContext ctx, string batchId, JavaScriptSerializer js)
    {
        if (ctx == null || ctx.Session == null) return null;
        object v = ctx.Session["LegalImportBatch_" + batchId];
        if (v is LoteImportacion) return (LoteImportacion)v;
        string s = v as string;
        if (string.IsNullOrEmpty(s)) return null;
        try { return js.Deserialize<LoteImportacion>(s); } catch { return null; }
    }

    private static object SerializarPreview(LoteImportacion lote, List<HojaExtraida> hojas)
    {
        return new
        {
            success = true,
            batchId = lote.BatchId,
            token = lote.Token,
            archivo = lote.Archivo,
            modulo = lote.Modulo,
            hojasDetectadas = hojas == null ? new List<object>() : hojas.Select(h => (object)new { nombre = h.Nombre, filas = h.Filas.Count }).ToList(),
            sociedades = lote.Sociedades,
            accionistas = lote.Accionistas,
            locales = lote.Locales,
            encabezadosDetectados = lote.EncabezadosDetectados,
            camposModulo = lote.CamposModulo,
            mapeoAplicado = lote.MapeoAplicado,
            registrosGenericos = lote.RegistrosGenericos,
            textoLibre = lote.TextoLibre,
            resumen = new
            {
                sociedades = lote.Sociedades.Count,
                accionistas = lote.Accionistas.Count,
                locales = lote.Locales.Count,
                genericos = lote.RegistrosGenericos.Count,
                duplicados = lote.Sociedades.Count(x => x.Duplicado) + lote.Accionistas.Count(x => x.Duplicado) + lote.Locales.Count(x => x.Duplicado) + lote.RegistrosGenericos.Count(x => x.Duplicado),
                conErrores = lote.Sociedades.Count(x => x.Errores.Count > 0) + lote.Accionistas.Count(x => x.Errores.Count > 0) + lote.Locales.Count(x => x.Errores.Count > 0) + lote.RegistrosGenericos.Count(x => x.Errores.Count > 0)
            }
        };
    }

    private static string LimpiarCelda(string s)
    {
        return Regex.Replace((s ?? "").Replace("\r", " ").Replace("\n", " "), @"\s+", " ").Trim();
    }

    private static string Celda(List<string> f, int idx)
    {
        return (idx >= 0 && idx < f.Count) ? LimpiarCelda(f[idx]) : "";
    }

    private static int BuscarColComb(List<string> hdr, Func<string, bool> pred)
    {
        for (int i = 0; i < hdr.Count; i++)
            if (pred(hdr[i] ?? "")) return i;
        return -1;
    }

    private static bool EsRucValido(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (s.Contains("@") || Regex.IsMatch(s, @"\b(gerente|presidente|apoderado|representante)\b", RegexOptions.IgnoreCase))
            return false;
        int digitos = s.Count(char.IsDigit);
        return digitos >= 5;
    }

    private static int BuscarCol(List<string> hdr, params string[] keys)
    {
        for (int i = 0; i < hdr.Count; i++)
        {
            string h = (hdr[i] ?? "").ToUpperInvariant();
            foreach (var k in keys)
                if (h.Contains(k.ToUpperInvariant())) return i;
        }
        return -1;
    }

    private static string NormalizarPais(string p)
    {
        string u = (p ?? "").Trim().ToUpperInvariant();
        if (u == "PERU" || u == "PERÚ") return "Perú";
        if (u == "ECUADOR") return "Ecuador";
        if (u == "ARGENTINA") return "Argentina";
        if (u == "COLOMBIA") return "Colombia";
        if (u == "BRASIL") return "Brasil";
        if (u == "MEXICO" || u == "MÉXICO") return "México";
        if (u == "CHILE") return "Chile";
        if (u == "PARAGUAY") return "Paraguay";
        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(u.ToLowerInvariant());
    }

    private static string CodigoPaisIso(string pais)
    {
        string u = (pais ?? "").ToUpperInvariant();
        if (u.Contains("ARGENT")) return "AR";
        if (u.Contains("PER")) return "PE";
        if (u.Contains("COLOM")) return "CO";
        if (u.Contains("BRAS")) return "BR";
        return "EC";
    }

    private static string MonedaPorPais(string pais)
    {
        string u = (pais ?? "").ToUpperInvariant();
        if (u.Contains("ARGENT")) return "ARS";
        if (u.Contains("PER")) return "PEN";
        if (u.Contains("COLOM")) return "COP";
        return "USD";
    }

    private static string ExtraerTipoSocietario(string razon)
    {
        var m = Regex.Match(razon ?? "", @"\b(S\.A\.S\.?|S\.A\.C\.?|S\.R\.L\.?|S\.A\.?|LTDA\.?)\b", RegexOptions.IgnoreCase);
        return m.Success ? m.Value.ToUpperInvariant() : "S.A.S.";
    }

    private static string ExtraerNombrePersona(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = Regex.Replace(raw, @"Correo\s*:.*$", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\((?:Gerente General|Presidente|Apoderado|Representante)[^)]*\)", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\b(?:Representante|Apoderado|Principal|Secundaria)\s*:?\s*", "", RegexOptions.IgnoreCase);
        return LimpiarCelda(s);
    }

    private static decimal ParseDecimalFlexible(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0m;
        string clean = Regex.Replace(s, @"[^\d.,]", "").Replace(",", ".");
        decimal val;
        return decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out val) ? val : 0m;
    }

    private static decimal ParseCapitalNumero(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0m;
        string clean = Regex.Replace(s, @"[^\d]", "");
        decimal val;
        return decimal.TryParse(clean, out val) ? val : 0m;
    }

    private static bool ParseFechaFlexible(string s, out DateTime dt)
    {
        dt = DateTime.MinValue;
        if (string.IsNullOrWhiteSpace(s)) return false;
        return DateTime.TryParseExact(s.Trim(), new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    private static bool ParseFechaTextoEspanol(string texto, out DateTime dt)
    {
        dt = DateTime.MinValue;
        if (string.IsNullOrWhiteSpace(texto)) return false;
        if (ParseFechaFlexible(texto, out dt)) return true;

        var meses = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["ENERO"] = 1, ["FEBRERO"] = 2, ["MARZO"] = 3, ["ABRIL"] = 4, ["MAYO"] = 5, ["JUNIO"] = 6,
            ["JULIO"] = 7, ["AGOSTO"] = 8, ["SEPTIEMBRE"] = 9, ["SETIEMBRE"] = 9, ["OCTUBRE"] = 10, ["NOVIEMBRE"] = 11, ["DICIEMBRE"] = 12
        };
        var m = Regex.Match(texto, @"(\d{1,2})\s+DE\s+([A-ZÁÉÍÓÚ]+)\s+DE\s+(\d{4})", RegexOptions.IgnoreCase);
        if (m.Success && meses.ContainsKey(m.Groups[2].Value))
        {
            int d = int.Parse(m.Groups[1].Value);
            int mes = meses[m.Groups[2].Value];
            int y = int.Parse(m.Groups[3].Value);
            try { dt = new DateTime(y, mes, d); return true; } catch { }
        }
        return false;
    }

    private static bool FechaIso(string s, out DateTime dt)
    {
        return DateTime.TryParseExact((s ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt);
    }

    private static char DetectarSeparadorCsv(string txt)
    {
        int comas = txt.Take(800).Count(c => c == ',');
        int pComas = txt.Take(800).Count(c => c == ';');
        return pComas > comas ? ';' : ',';
    }

    private static List<List<string>> ParsearCsv(string txt, char sep)
    {
        var filas = new List<List<string>>();
        var fila = new List<string>();
        var sb = new StringBuilder();
        bool enComillas = false;
        for (int i = 0; i < txt.Length; i++)
        {
            char c = txt[i];
            if (c == '"')
            {
                if (enComillas && i + 1 < txt.Length && txt[i + 1] == '"') { sb.Append('"'); i++; }
                else enComillas = !enComillas;
            }
            else if (c == sep && !enComillas)
            {
                fila.Add(LimpiarCelda(sb.ToString())); sb.Clear();
            }
            else if ((c == '\n' || c == '\r') && !enComillas)
            {
                if (c == '\r' && i + 1 < txt.Length && txt[i + 1] == '\n') i++;
                fila.Add(LimpiarCelda(sb.ToString())); sb.Clear();
                filas.Add(fila); fila = new List<string>();
            }
            else sb.Append(c);
        }
        if (sb.Length > 0 || fila.Count > 0)
        {
            fila.Add(LimpiarCelda(sb.ToString()));
            filas.Add(fila);
        }
        return filas;
    }

    private static string Str(Dictionary<string, object> d, string k)
    {
        object v;
        return (d != null && d.TryGetValue(k, out v) && v != null) ? Convert.ToString(v).Trim() : "";
    }

    private static bool BoolVal(Dictionary<string, object> d, string k)
    {
        object v;
        if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
        if (v is bool) return (bool)v;
        return string.Equals(Convert.ToString(v), "true", StringComparison.OrdinalIgnoreCase) || Convert.ToString(v) == "1";
    }

    private static decimal DecVal(Dictionary<string, object> d, string k)
    {
        object v;
        decimal res;
        if (d == null || !d.TryGetValue(k, out v) || v == null) return 0m;
        return decimal.TryParse(Convert.ToString(v).Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out res) ? res : 0m;
    }

    private static object DbStr(string s) { return string.IsNullOrWhiteSpace(s) ? (object)DBNull.Value : s; }
    private static string Trunc(string s, int max) { return (s != null && s.Length > max) ? s.Substring(0, max) : (s ?? ""); }

    private sealed class ItemLoteTrack
    {
        public string Tabla;
        public int RegistroId;
        public int OrdenBorrado;
        public string HashInicial;
        public string DatosPrevios;
    }

    private static void AsegurarTablasHistorial(SqlConnection con)
    {
        using (var cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalImportacionLotes', 'U') IS NULL
            CREATE TABLE dbo.LegalImportacionLotes (
                LoteId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                Modulo NVARCHAR(40) NOT NULL,
                NombreArchivo NVARCHAR(260) NOT NULL,
                Usuario NVARCHAR(120) NOT NULL,
                FechaImportacion DATETIME NOT NULL DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
                Estado NVARCHAR(20) NOT NULL DEFAULT ('ACTIVO'),
                ResumenTexto NVARCHAR(500) NULL,
                UsuarioReversion NVARCHAR(120) NULL,
                FechaReversion DATETIME NULL,
                MotivoReversion NVARCHAR(400) NULL
            );
            IF OBJECT_ID('dbo.LegalImportacionLoteItems', 'U') IS NULL
            CREATE TABLE dbo.LegalImportacionLoteItems (
                ItemId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                LoteId INT NOT NULL,
                TablaDestino NVARCHAR(80) NOT NULL,
                RegistroId INT NOT NULL,
                HashInicial NVARCHAR(64) NOT NULL,
                DatosPrevios NVARCHAR(200) NULL,
                OrdenBorrado INT NOT NULL DEFAULT (10),
                FechaCreacion DATETIME NOT NULL DEFAULT (DATEADD(hour, -5, GETUTCDATE())),
                CONSTRAINT FK_LegalImpItems_Lote FOREIGN KEY (LoteId) REFERENCES dbo.LegalImportacionLotes(LoteId)
            );
            IF COL_LENGTH('dbo.LegalImportacionLoteItems', 'DatosPrevios') IS NULL
                ALTER TABLE dbo.LegalImportacionLoteItems ADD DatosPrevios NVARCHAR(200) NULL;", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static int GuardarLoteHistorial(SqlConnection con, SqlTransaction tx, string modulo, string archivo, string usuario, string resumen, List<ItemLoteTrack> items)
    {
        int loteId = 0;
        using (var cmd = new SqlCommand(@"
            INSERT INTO dbo.LegalImportacionLotes (Modulo, NombreArchivo, Usuario, FechaImportacion, Estado, ResumenTexto)
            VALUES (@M, @A, @U, DATEADD(hour, -5, GETUTCDATE()), 'ACTIVO', @R);
            SELECT CAST(SCOPE_IDENTITY() AS INT);", con, tx))
        {
            cmd.Parameters.AddWithValue("@M", Trunc(modulo, 40));
            cmd.Parameters.AddWithValue("@A", Trunc(archivo, 260));
            cmd.Parameters.AddWithValue("@U", Trunc(usuario, 120));
            cmd.Parameters.AddWithValue("@R", Trunc(resumen, 500));
            loteId = Convert.ToInt32(cmd.ExecuteScalar());
        }
        if (items != null)
        {
            foreach (var it in items)
            {
                using (var cmdI = new SqlCommand(@"
                    INSERT INTO dbo.LegalImportacionLoteItems (LoteId, TablaDestino, RegistroId, HashInicial, DatosPrevios, OrdenBorrado, FechaCreacion)
                    VALUES (@L, @T, @R, @H, @DP, @O, DATEADD(hour, -5, GETUTCDATE()));", con, tx))
                {
                    cmdI.Parameters.AddWithValue("@L", loteId);
                    cmdI.Parameters.AddWithValue("@T", it.Tabla);
                    cmdI.Parameters.AddWithValue("@R", it.RegistroId);
                    cmdI.Parameters.AddWithValue("@H", it.HashInicial ?? "");
                    cmdI.Parameters.AddWithValue("@DP", string.IsNullOrEmpty(it.DatosPrevios) ? (object)DBNull.Value : it.DatosPrevios);
                    cmdI.Parameters.AddWithValue("@O", it.OrdenBorrado);
                    cmdI.ExecuteNonQuery();
                }
            }
        }
        return loteId;
    }

    private static string HashItem(SqlConnection con, SqlTransaction tx, string tabla, int id)
    {
        string sql = null;
        if (tabla == "LegalSociedades") sql = "SELECT ISNULL(Codigo,'') + '|' + ISNULL(RazonSocial,'') + '|' + ISNULL(RucTaxId,'') + '|' + ISNULL(Pais,'') + '|' + ISNULL(Estado,'') FROM dbo.LegalSociedades WHERE Id=@Id";
        else if (tabla == "LegalSociedades_CapitalUpdate") sql = "SELECT CONVERT(VARCHAR(40), CAST(ISNULL(CapitalSuscrito,0) AS DECIMAL(18,2))) + '|' + CONVERT(VARCHAR(40), CAST(ISNULL(CapitalPagado,0) AS DECIMAL(18,2))) FROM dbo.LegalSociedades WHERE Id=@Id";
        else if (tabla == "LegalPoderes") sql = "SELECT CAST(SociedadId AS VARCHAR(20)) + '|' + ISNULL(Apoderado,'') + '|' + ISNULL(CargoTipoPoder,'') + '|' + ISNULL(Estado,'') FROM dbo.LegalPoderes WHERE Id=@Id";
        else if (tabla == "LegalAccionistas") sql = "SELECT CAST(SociedadId AS VARCHAR(20)) + '|' + ISNULL(NombreAccionista,'') + '|' + CAST(PorcentajeParticipacion AS VARCHAR(30)) + '|' + CAST(ISNULL(CapitalAportado,0) AS VARCHAR(30)) FROM dbo.LegalAccionistas WHERE Id=@Id";
        else if (tabla == "LegalContratos") sql = "SELECT ISNULL(CodigoContrato,'') + '|' + ISNULL(Titulo,'') + '|' + ISNULL(Pais,'') + '|' + ISNULL(EtapaActual,'') + '|' + ISNULL(CONVERT(VARCHAR(10),FechaVencimiento,23),'') FROM dbo.LegalContratos WHERE ContratoId=@Id";
        else if (tabla == "Legal_CalendarioEventos") sql = "SELECT ISNULL(CodigoExpediente,'') + '|' + ISNULL(Titulo,'') + '|' + CONVERT(VARCHAR(10),FechaEvento,23) + '|' + ISNULL(EstadoEvento,'') FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id";
        else if (tabla == "LegalClientes") sql = "SELECT ISNULL(NombreRazonSocial,'') + '|' + ISNULL(Identificacion,'') + '|' + CAST(ISNULL(Activo,1) AS VARCHAR(5)) FROM dbo.LegalClientes WHERE ClienteId=@Id";
        else if (tabla == "LegalSolicitudes") sql = "SELECT ISNULL(CodigoSolicitud,'') + '|' + ISNULL(Titulo,'') + '|' + ISNULL(Estado,'') FROM dbo.LegalSolicitudes WHERE SolicitudId=@Id";
        else if (tabla == "LegalExpedientes") sql = "SELECT ISNULL(CodigoIdentificador,'') + '|' + ISNULL(Titulo,'') + '|' + ISNULL(Estado,'') + '|' + ISNULL(AbogadaResponsable,'') FROM dbo.LegalExpedientes WHERE ExpedienteId=@Id";
        else if (tabla == "LegalTareas") sql = "SELECT ISNULL(Titulo,'') + '|' + ISNULL(Responsable,'') + '|' + ISNULL(Estado,'') + '|' + CAST(ISNULL(PorcentajeAvance,0) AS VARCHAR(10)) FROM dbo.LegalTareas WHERE TareaId=@Id";
        else if (tabla == "LegalBibliotecaDocumentos") sql = "SELECT ISNULL(Pais,'') + '|' + ISNULL(Categoria,'') + '|' + ISNULL(Titulo,'') + '|' + ISNULL(Estado,'') FROM dbo.LegalBibliotecaDocumentos WHERE Id=@Id";
        if (sql == null) return "";
        object val;
        using (var cmd = new SqlCommand(sql, con, tx))
        {
            cmd.Parameters.AddWithValue("@Id", id);
            val = cmd.ExecuteScalar();
        }
        if (val == null || val == DBNull.Value) return "__MISSING__";
        using (var sha = System.Security.Cryptography.SHA256.Create())
        {
            byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(Convert.ToString(val)));
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }
    }

    private static void AnalizarConflictosReversion(SqlConnection con, SqlTransaction tx, int loteId, out int totalItems, out int eliminables, out List<string> conflictos)
    {
        conflictos = new List<string>();
        var items = new List<ItemLoteTrack>();
        using (var cmd = new SqlCommand("SELECT TablaDestino, RegistroId, HashInicial, ISNULL(DatosPrevios,''), OrdenBorrado FROM dbo.LegalImportacionLoteItems WHERE LoteId=@L ORDER BY OrdenBorrado ASC, ItemId DESC", con, tx))
        {
            cmd.Parameters.AddWithValue("@L", loteId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    items.Add(new ItemLoteTrack { Tabla = Convert.ToString(r[0]), RegistroId = Convert.ToInt32(r[1]), HashInicial = Convert.ToString(r[2]), DatosPrevios = Convert.ToString(r[3]), OrdenBorrado = Convert.ToInt32(r[4]) });
            }
        }
        totalItems = items.Count;
        eliminables = 0;
        var enLote = new HashSet<string>(items.Select(x => x.Tabla + ":" + x.RegistroId), StringComparer.OrdinalIgnoreCase);

        foreach (var it in items)
        {
            string hAct = HashItem(con, tx, it.Tabla, it.RegistroId);
            if (it.Tabla == "LegalSociedades_CapitalUpdate")
            {
                decimal sAnt, pAnt;
                string[] parts = (it.DatosPrevios ?? "").Split('|');
                if (hAct == "__MISSING__")
                {
                    conflictos.Add("Sociedad #" + it.RegistroId + " ya no existe para restaurar su capital.");
                    continue;
                }
                if (parts.Length != 2 || !decimal.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out sAnt) || !decimal.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out pAnt))
                {
                    conflictos.Add("No se dispone de los valores previos válidos de capital para la Sociedad #" + it.RegistroId + ".");
                    continue;
                }
                if (!string.IsNullOrEmpty(it.HashInicial) && !string.Equals(hAct, it.HashInicial, StringComparison.Ordinal))
                {
                    conflictos.Add("El capital de la Sociedad #" + it.RegistroId + " fue modificado después de la importación.");
                    continue;
                }
                eliminables++;
                continue;
            }
            if (hAct == "__MISSING__") continue;
            if (!string.IsNullOrEmpty(it.HashInicial) && !string.Equals(hAct, it.HashInicial, StringComparison.Ordinal))
            {
                conflictos.Add(it.Tabla + " #" + it.RegistroId + " fue modificado después de la importación.");
                continue;
            }
            if (it.Tabla == "LegalSociedades")
            {
                if (TieneHijosExternos(con, tx, "SELECT Id FROM dbo.LegalAccionistas WHERE SociedadId=@Id", "LegalAccionistas", it.RegistroId, enLote)
                    || TieneHijosExternos(con, tx, "SELECT Id FROM dbo.LegalPoderes WHERE SociedadId=@Id", "LegalPoderes", it.RegistroId, enLote)
                    || TieneHijosExternos(con, tx, "SELECT Id FROM dbo.LegalLocales WHERE SociedadId=@Id", "LegalLocales", it.RegistroId, enLote)
                    || TieneHijosExternos(con, tx, "SELECT Id FROM dbo.LegalActasJuntas WHERE SociedadId=@Id", "LegalActasJuntas", it.RegistroId, enLote))
                {
                    conflictos.Add("Sociedad #" + it.RegistroId + " tiene accionistas, poderes, locales o actas agregados posteriormente.");
                    continue;
                }
            }
            else if (it.Tabla == "LegalExpedientes")
            {
                if (TieneConteo(con, tx, "SELECT COUNT(*) FROM dbo.LegalTareas WHERE ExpedienteId=@Id", it.RegistroId) > 0
                    || TieneConteo(con, tx, "SELECT COUNT(*) FROM dbo.LegalExpedienteDocumentos WHERE ExpedienteId=@Id", it.RegistroId) > 0
                    || TieneConteo(con, tx, "SELECT COUNT(*) FROM dbo.LegalExpedienteBitacora WHERE ExpedienteId=@Id", it.RegistroId) > 0
                    || TieneConteo(con, tx, "SELECT COUNT(*) FROM dbo.LegalExpedienteCorreos WHERE ExpedienteId=@Id", it.RegistroId) > 0)
                {
                    conflictos.Add("Expediente #" + it.RegistroId + " tiene tareas, documentos, bitácora o correos vinculados.");
                    continue;
                }
            }
            else if (it.Tabla == "LegalClientes")
            {
                if (TieneHijosExternos(con, tx, "SELECT ExpedienteId FROM dbo.LegalExpedientes WHERE ClienteId=@Id", "LegalExpedientes", it.RegistroId, enLote))
                {
                    conflictos.Add("Cliente #" + it.RegistroId + " tiene expedientes vinculados.");
                    continue;
                }
            }
            else if (it.Tabla == "LegalContratos")
            {
                if (TieneConteo(con, tx, "SELECT COUNT(*) FROM dbo.LegalContratoVersiones WHERE ContratoId=@Id", it.RegistroId) > 0)
                {
                    conflictos.Add("Contrato #" + it.RegistroId + " tiene versiones o documentos cargados posteriormente.");
                    continue;
                }
            }
            eliminables++;
        }
    }

    private static bool TieneHijosExternos(SqlConnection con, SqlTransaction tx, string sql, string tablaHijo, int parentId, HashSet<string> enLote)
    {
        try
        {
            using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", parentId);
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        if (!enLote.Contains(tablaHijo + ":" + Convert.ToInt32(r[0]))) return true;
                    }
                }
            }
        }
        catch { }
        return false;
    }

    private static int TieneConteo(SqlConnection con, SqlTransaction tx, string sql, int id)
    {
        try
        {
            using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@Id", id);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }
        catch { return 0; }
    }

    private static int RevertirLoteTransaccional(SqlConnection con, SqlTransaction tx, int loteId, string usuario, string motivo)
    {
        var items = new List<ItemLoteTrack>();
        using (var cmd = new SqlCommand("SELECT TablaDestino, RegistroId, ISNULL(DatosPrevios,''), OrdenBorrado FROM dbo.LegalImportacionLoteItems WHERE LoteId=@L ORDER BY OrdenBorrado ASC, ItemId DESC", con, tx))
        {
            cmd.Parameters.AddWithValue("@L", loteId);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    items.Add(new ItemLoteTrack { Tabla = Convert.ToString(r[0]), RegistroId = Convert.ToInt32(r[1]), DatosPrevios = Convert.ToString(r[2]), OrdenBorrado = Convert.ToInt32(r[3]) });
            }
        }

        int eliminados = 0;
        foreach (var it in items)
        {
            if (it.Tabla == "LegalSociedades_CapitalUpdate")
            {
                string[] parts = (it.DatosPrevios ?? "").Split('|');
                decimal sAnt, pAnt;
                if (parts.Length == 2 && decimal.TryParse(parts[0], NumberStyles.Any, CultureInfo.InvariantCulture, out sAnt) && decimal.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out pAnt))
                {
                    using (var cmdRest = new SqlCommand("UPDATE dbo.LegalSociedades SET CapitalSuscrito=@CS, CapitalPagado=@CP WHERE Id=@Id", con, tx))
                    {
                        cmdRest.Parameters.AddWithValue("@CS", sAnt);
                        cmdRest.Parameters.AddWithValue("@CP", pAnt);
                        cmdRest.Parameters.AddWithValue("@Id", it.RegistroId);
                        eliminados += cmdRest.ExecuteNonQuery();
                    }
                }
                continue;
            }
            string delSql = null;
            if (it.Tabla == "Legal_CalendarioEventos")
            {
                using (var cmdAl = new SqlCommand("IF OBJECT_ID('dbo.Legal_EventoAlertas','U') IS NOT NULL DELETE FROM dbo.Legal_EventoAlertas WHERE IdEvento=@Id", con, tx))
                { cmdAl.Parameters.AddWithValue("@Id", it.RegistroId); cmdAl.ExecuteNonQuery(); }
                delSql = "DELETE FROM dbo.Legal_CalendarioEventos WHERE IdEvento=@Id";
            }
            else if (it.Tabla == "LegalAccionistas") delSql = "DELETE FROM dbo.LegalAccionistas WHERE Id=@Id";
            else if (it.Tabla == "LegalPoderes") delSql = "DELETE FROM dbo.LegalPoderes WHERE Id=@Id";
            else if (it.Tabla == "LegalContratos") delSql = "DELETE FROM dbo.LegalContratos WHERE ContratoId=@Id";
            else if (it.Tabla == "LegalSociedades") delSql = "DELETE FROM dbo.LegalSociedades WHERE Id=@Id";
            else if (it.Tabla == "LegalClientes") delSql = "DELETE FROM dbo.LegalClientes WHERE ClienteId=@Id";
            else if (it.Tabla == "LegalSolicitudes") delSql = "DELETE FROM dbo.LegalSolicitudes WHERE SolicitudId=@Id";
            else if (it.Tabla == "LegalExpedientes") delSql = "DELETE FROM dbo.LegalExpedientes WHERE ExpedienteId=@Id";
            else if (it.Tabla == "LegalTareas") delSql = "DELETE FROM dbo.LegalTareas WHERE TareaId=@Id";
            else if (it.Tabla == "LegalBibliotecaDocumentos") delSql = "DELETE FROM dbo.LegalBibliotecaDocumentos WHERE Id=@Id";
            if (delSql == null) continue;

            using (var cmdD = new SqlCommand(delSql, con, tx))
            {
                cmdD.Parameters.AddWithValue("@Id", it.RegistroId);
                eliminados += cmdD.ExecuteNonQuery();
            }
        }

        using (var cmdU = new SqlCommand(@"
            UPDATE dbo.LegalImportacionLotes
            SET Estado = 'REVERTIDO', UsuarioReversion = @U, FechaReversion = DATEADD(hour, -5, GETUTCDATE()), MotivoReversion = @M
            WHERE LoteId = @L;", con, tx))
        {
            cmdU.Parameters.AddWithValue("@U", Trunc(usuario, 120));
            cmdU.Parameters.AddWithValue("@M", Trunc(motivo, 400));
            cmdU.Parameters.AddWithValue("@L", loteId);
            cmdU.ExecuteNonQuery();
        }
        return eliminados;
    }

    public bool IsReusable { get { return false; } }
}
