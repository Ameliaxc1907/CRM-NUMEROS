
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;

namespace AspxMvc.Legal
{
    public partial class Sociedades : Page
    {
        private static readonly string CadenaConexionLegal =
            @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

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
                ProcesarOperacionAjax(op);
                return;
            }

            try
            {
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    AsegurarTablasYSemilla(con);
                    JsonInicial = new JavaScriptSerializer().Serialize(ObtenerPayloadCompleto(con));
                }
            }
            catch (Exception ex)
            {
                JsonInicial = new JavaScriptSerializer().Serialize(new { success = false, error = ex.Message });
            }
        }

        private void ProcesarOperacionAjax(string op)
        {
            var js = new JavaScriptSerializer();

            bool autenticado = (Context.User != null && Context.User.Identity != null && Context.User.Identity.IsAuthenticated) ||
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
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    AsegurarTablasYSemilla(con);

                    if (op == "exportar_excel")
                    {
                        ExportarResumenSocietarioExcel(con);
                        return;
                    }

                    Response.Clear();
                    Response.ContentType = "application/json; charset=utf-8";

                    if (op == "listar")
                    {
                        Response.Write(js.Serialize(ObtenerPayloadCompleto(con)));
                        Response.End();
                        return;
                    }

                    var data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                    if (Request.Form != null && Request.Form.AllKeys != null)
                    {
                        foreach (string fk in Request.Form.AllKeys)
                        {
                            if (!string.IsNullOrEmpty(fk))
                                data[fk] = Request.Form[fk];
                        }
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
                        {
                            foreach (var kv in jsonObj)
                                data[kv.Key] = kv.Value;
                        }
                    }

                    if (op == "guardar_sociedad")
                    {
                        int id = IntVal(data, "id");
                        string razon = Str(data, "razonSocial");
                        if (string.IsNullOrWhiteSpace(razon))
                            throw new InvalidOperationException("La razón social de la sociedad (razonSocial) es obligatoria.");

                        string ruc = Str(data, "rucTaxId");
                        int clienteId = IntVal(data, "clienteId");
                        string pais = Str(data, "pais", "Ecuador");
                        string tipoSoc = Str(data, "tipoSocietario", "S.A.S.");
                        string formaConst = Str(data, "formaConstitucion");
                        int matrizId = IntVal(data, "sociedadMatrizId");
                        decimal pctMatriz = matrizId > 0 ? DecVal(data, "porcentajeControlMatriz") : 0m;
                        decimal capSus = DecVal(data, "capitalSuscrito");
                        decimal capPag = DecVal(data, "capitalPagado");
                        string moneda = Str(data, "moneda", "USD").ToUpperInvariant();
                        string fechaConstStr = Str(data, "fechaConstitucion");
                        string regInsc = Str(data, "registroInscripcion");
                        string repLegal = Str(data, "representanteLegal");
                        string estado = Str(data, "estado", "Activa");

                        if (string.IsNullOrWhiteSpace(ruc))
                            throw new InvalidOperationException("El RUC / Tax ID de la sociedad es obligatorio.");
                        if (pais.Trim().Equals("Ecuador", StringComparison.OrdinalIgnoreCase))
                        {
                            if (!System.Text.RegularExpressions.Regex.IsMatch(ruc, @"^\d{10}001$"))
                                throw new InvalidOperationException("Para sociedades en Ecuador, el RUC debe tener exactamente 13 dígitos numéricos y terminar en 001.");
                        }
                        else
                        {
                            if (!System.Text.RegularExpressions.Regex.IsMatch(ruc, @"^[A-Za-z0-9.\-/]{6,35}$"))
                                throw new InvalidOperationException("Para sociedades internacionales, el Tax ID debe tener al menos 6 caracteres alfanuméricos, guiones o puntos válidos (sin espacios ni símbolos).");
                        }

                        using (SqlCommand cmdDup = new SqlCommand(@"
                            SELECT COUNT(*) FROM dbo.LegalSociedades
                            WHERE Id <> @Id
                              AND LOWER(LTRIM(RTRIM(Pais))) = LOWER(@Pais)
                              AND LOWER(LTRIM(RTRIM(ISNULL(RucTaxId,'')))) = LOWER(@Ruc)", con))
                        {
                            cmdDup.Parameters.AddWithValue("@Id", id);
                            cmdDup.Parameters.AddWithValue("@Pais", pais.Trim());
                            cmdDup.Parameters.AddWithValue("@Ruc", ruc.Trim());
                            if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Ya existe una sociedad registrada en " + pais + " con el RUC / Tax ID '" + ruc + "'.");
                        }

                        if (id > 0 && matrizId == id)
                            throw new InvalidOperationException("Una sociedad no puede ser su propia Sociedad Matriz.");
                        if (id > 0 && matrizId > 0 && EsDescendienteDeSociedad(con, matrizId, id))
                            throw new InvalidOperationException("No puedes asignar como Sociedad Matriz a una filial o subsidiaria de esta misma sociedad (ciclo jerárquico).");
                        if (matrizId > 0)
                        {
                            if (pctMatriz <= 0m || pctMatriz > 100m)
                                throw new InvalidOperationException("Si seleccionas una Sociedad Matriz, el porcentaje de control de la Matriz debe ser mayor a 0% y hasta 100%.");
                        }
                        else
                        {
                            pctMatriz = 0m;
                        }
                        if (capSus <= 0m)
                            throw new InvalidOperationException("El Capital Suscrito debe ser mayor a 0.");
                        if (capPag < 0m)
                            throw new InvalidOperationException("El Capital Pagado no puede ser negativo.");
                        if (capPag > capSus)
                            throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                                "Coherencia financiera: el Capital Pagado ({0} {1:N2}) no puede superar al Capital Suscrito ({0} {2:N2}).",
                                moneda, capPag, capSus));

                        if (id > 0)
                        {
                            decimal pctAccionistas = ObtenerSumaAccionistas(con, id, 0);
                            if (pctMatriz + pctAccionistas > 100.00m)
                            {
                                decimal disp = Math.Max(0m, 100.00m - pctAccionistas);
                                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                                    "La suma del % de la Matriz ({0:0.##}%) y los accionistas registrados ({1:0.##}%) supera el 100%. Máximo disponible para Matriz: {2:0.##}%.",
                                    pctMatriz, pctAccionistas, disp));
                            }
                        }

                        DateTime? fechaConst = ParseFecha(fechaConstStr);
                        if (fechaConst.HasValue && fechaConst.Value.Date > DateTime.Today)
                            throw new InvalidOperationException("La Fecha de Constitución no puede ser mayor a la fecha actual.");

                        if (id > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE dbo.LegalSociedades
                                SET RazonSocial = @Raz, RucTaxId = @Ruc, ClienteId = @Cli, Pais = @Pais,
                                    TipoSocietario = @Tip, FormaConstitucion = @For, SociedadMatrizId = @Mat,
                                    PorcentajeControlMatriz = @Pct, CapitalSuscrito = @CSus, CapitalPagado = @CPag,
                                    Moneda = @Mon, FechaConstitucion = @Fec, RegistroInscripcion = @Reg,
                                    RepresentanteLegal = @Rep, Estado = @Est
                                WHERE Id = @Id", con))
                            {
                                cmd.Parameters.AddWithValue("@Raz", razon);
                                cmd.Parameters.AddWithValue("@Ruc", string.IsNullOrEmpty(ruc) ? (object)DBNull.Value : ruc);
                                cmd.Parameters.AddWithValue("@Cli", clienteId > 0 ? (object)clienteId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Pais", pais);
                                cmd.Parameters.AddWithValue("@Tip", tipoSoc);
                                cmd.Parameters.AddWithValue("@For", string.IsNullOrEmpty(formaConst) ? (object)DBNull.Value : formaConst);
                                cmd.Parameters.AddWithValue("@Mat", matrizId > 0 ? (object)matrizId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Pct", pctMatriz);
                                cmd.Parameters.AddWithValue("@CSus", capSus);
                                cmd.Parameters.AddWithValue("@CPag", capPag);
                                cmd.Parameters.AddWithValue("@Mon", moneda);
                                cmd.Parameters.AddWithValue("@Fec", fechaConst.HasValue ? (object)fechaConst.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Reg", string.IsNullOrEmpty(regInsc) ? (object)DBNull.Value : regInsc);
                                cmd.Parameters.AddWithValue("@Rep", string.IsNullOrEmpty(repLegal) ? (object)DBNull.Value : repLegal);
                                cmd.Parameters.AddWithValue("@Est", estado);
                                cmd.Parameters.AddWithValue("@Id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            string codigoAuto = ObtenerSiguienteCodigo(con, "dbo.LegalSociedades", "Codigo", "SOC-2026-");
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.LegalSociedades
                                    (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion,
                                     SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda,
                                     FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                                VALUES
                                    (@Cod, @Raz, @Ruc, @Cli, @Pais, @Tip, @For, @Mat, @Pct, @CSus, @CPag, @Mon, @Fec, @Reg, @Rep, @Est);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                            {
                                cmd.Parameters.AddWithValue("@Cod", codigoAuto);
                                cmd.Parameters.AddWithValue("@Raz", razon);
                                cmd.Parameters.AddWithValue("@Ruc", string.IsNullOrEmpty(ruc) ? (object)DBNull.Value : ruc);
                                cmd.Parameters.AddWithValue("@Cli", clienteId > 0 ? (object)clienteId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Pais", pais);
                                cmd.Parameters.AddWithValue("@Tip", tipoSoc);
                                cmd.Parameters.AddWithValue("@For", string.IsNullOrEmpty(formaConst) ? (object)DBNull.Value : formaConst);
                                cmd.Parameters.AddWithValue("@Mat", matrizId > 0 ? (object)matrizId : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Pct", pctMatriz);
                                cmd.Parameters.AddWithValue("@CSus", capSus);
                                cmd.Parameters.AddWithValue("@CPag", capPag);
                                cmd.Parameters.AddWithValue("@Mon", moneda);
                                cmd.Parameters.AddWithValue("@Fec", fechaConst.HasValue ? (object)fechaConst.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Reg", string.IsNullOrEmpty(regInsc) ? (object)DBNull.Value : regInsc);
                                cmd.Parameters.AddWithValue("@Rep", string.IsNullOrEmpty(repLegal) ? (object)DBNull.Value : repLegal);
                                cmd.Parameters.AddWithValue("@Est", estado);
                                id = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                        }

                        Response.Write(js.Serialize(new { success = true, sociedadId = id, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_sociedad")
                    {
                        int id = IntVal(data, "id");
                        if (id <= 0) throw new InvalidOperationException("Sociedad inválida.");
                        using (SqlCommand cmdChk = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalSociedades WHERE SociedadMatrizId = @Id", con))
                        {
                            cmdChk.Parameters.AddWithValue("@Id", id);
                            if (Convert.ToInt32(cmdChk.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("No se puede eliminar esta sociedad porque tiene filiales vinculadas. Primero debe desvincular o reasignar sus subsidiarias.");
                        }
                        using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.LegalSociedades WHERE Id = @Id", con))
                        {
                            cmdDel.Parameters.AddWithValue("@Id", id);
                            cmdDel.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "guardar_accionista")
                    {
                        int socId = IntVal(data, "sociedadId");
                        int accId = IntVal(data, "id");
                        string nombre = Str(data, "nombreAccionista");
                        string ident = Str(data, "identificacion");
                        string tipoPer = Str(data, "tipoPersona", "Persona Natural");
                        decimal pct = DecVal(data, "porcentajeParticipacion");
                        decimal capAp = DecVal(data, "capitalAportado");
                        string fIngStr = Str(data, "fechaIngreso");

                        if (socId <= 0) throw new InvalidOperationException("Sociedad inválida.");
                        if (string.IsNullOrWhiteSpace(nombre) || nombre.Trim().Length < 4 || !System.Text.RegularExpressions.Regex.IsMatch(nombre, @"[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]"))
                            throw new InvalidOperationException("El nombre o razón social del accionista debe tener al menos 4 caracteres válidos.");
                        if (System.Text.RegularExpressions.Regex.IsMatch(nombre, @"[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]\d|\d[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]"))
                            throw new InvalidOperationException("El nombre o razón social no debe mezclar números dentro de las palabras.");
                        if (System.Text.RegularExpressions.Regex.IsMatch(nombre, @"(.)\1{3,}") || System.Text.RegularExpressions.Regex.IsMatch(nombre, @"\b(prueba|test|asdf|qwer|zxcv|asdsaf|gffdgd|1234)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                            throw new InvalidOperationException("El nombre o razón social contiene texto no válido.");
                        if (tipoPer == "Persona Natural" && System.Text.RegularExpressions.Regex.Matches(nombre, @"[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]{2,}").Count < 2)
                            throw new InvalidOperationException("Para Persona Natural debes ingresar al menos 2 palabras.");
                        if (!string.IsNullOrEmpty(ident))
                        {
                            string soloDig = System.Text.RegularExpressions.Regex.Replace(ident, @"\D", "");
                            if (!System.Text.RegularExpressions.Regex.IsMatch(ident, @"^[A-Za-z0-9.\-/]{6,20}$") ||
                                soloDig.Length < 5 ||
                                System.Text.RegularExpressions.Regex.IsMatch(ident, @"^\d{15,}$") ||
                                System.Text.RegularExpressions.Regex.IsMatch(soloDig, @"(\d)\1{5,}") ||
                                System.Text.RegularExpressions.Regex.IsMatch(soloDig, @"(012345|123456|234567|345678|456789|567890|987654|876543|765432|654321|543210)"))
                                throw new InvalidOperationException("La Cédula / RUC / Tax ID tiene un formato inválido (6 a 20 caracteres, mínimo 5 dígitos, sin secuencias repetidas).");
                            using (SqlCommand cmdDupId = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalAccionistas WHERE SociedadId = @S AND Id <> @Id AND UPPER(LTRIM(RTRIM(ISNULL(Identificacion,'')))) = UPPER(@Idn)", con))
                            {
                                cmdDupId.Parameters.AddWithValue("@S", socId);
                                cmdDupId.Parameters.AddWithValue("@Id", accId);
                                cmdDupId.Parameters.AddWithValue("@Idn", ident.Trim());
                                if (Convert.ToInt32(cmdDupId.ExecuteScalar()) > 0)
                                    throw new InvalidOperationException("Ya existe un accionista registrado en esta sociedad con esa identificación.");
                            }
                        }
                        if (pct <= 0m || pct > 100m)
                            throw new InvalidOperationException("El porcentaje de participación debe ser mayor a 0% y hasta 100%.");
                        if (capAp < 0m)
                            throw new InvalidOperationException("El capital aportado no puede ser negativo.");

                        decimal pctMatriz = 0m;
                        decimal capSusSoc = 0m;
                        using (SqlCommand cmdM = new SqlCommand("SELECT ISNULL(PorcentajeControlMatriz,0), ISNULL(CapitalSuscrito,0) FROM dbo.LegalSociedades WHERE Id = @S", con))
                        {
                            cmdM.Parameters.AddWithValue("@S", socId);
                            using (SqlDataReader rm = cmdM.ExecuteReader())
                            {
                                if (!rm.Read()) throw new InvalidOperationException("No se encontró la sociedad.");
                                pctMatriz = Convert.ToDecimal(rm[0]);
                                capSusSoc = Convert.ToDecimal(rm[1]);
                            }
                        }
                        if (capSusSoc > 0m && capAp > capSusSoc + 0.01m)
                            throw new InvalidOperationException("El capital aportado no puede superar el capital suscrito de la sociedad.");

                        decimal pctOtros = ObtenerSumaAccionistas(con, socId, accId);
                        decimal totalNuevo = pctMatriz + pctOtros + pct;
                        if (totalNuevo > 100.00m)
                        {
                            decimal disponible = Math.Max(0m, 100.00m - (pctMatriz + pctOtros));
                            throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                                "La participación total ({0:0.##}%) superaría el 100.00% del capital social (Matriz: {1:0.##}% + Accionistas: {2:0.##}%). Porcentaje máximo disponible: {3:0.##}%.",
                                totalNuevo, pctMatriz, pctOtros, disponible));
                        }

                        DateTime? fIng = ParseFecha(fIngStr);
                        if (fIng.HasValue && fIng.Value.Date > DateTime.Today)
                            throw new InvalidOperationException("La Fecha de Ingreso del accionista no puede ser una fecha futura.");

                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.LegalAccionistas
                                (SociedadId, NombreAccionista, Identificacion, TipoPersona, PorcentajeParticipacion, CapitalAportado, FechaIngreso)
                            VALUES
                                (@Soc, @Nom, @Idn, @Tip, @Pct, @Cap, @Fec);", con))
                        {
                            cmd.Parameters.AddWithValue("@Soc", socId);
                            cmd.Parameters.AddWithValue("@Nom", nombre);
                            cmd.Parameters.AddWithValue("@Idn", string.IsNullOrEmpty(ident) ? (object)DBNull.Value : ident);
                            cmd.Parameters.AddWithValue("@Tip", tipoPer);
                            cmd.Parameters.AddWithValue("@Pct", pct);
                            cmd.Parameters.AddWithValue("@Cap", capAp);
                            cmd.Parameters.AddWithValue("@Fec", fIng.HasValue ? (object)fIng.Value : (object)DateTime.Today);
                            cmd.ExecuteNonQuery();
                        }

                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_accionista")
                    {
                        int accId = IntVal(data, "id");
                        if (accId <= 0) throw new InvalidOperationException("Accionista inválido.");
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalAccionistas WHERE Id = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Id", accId);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "guardar_poder")
                    {
                        int id = IntVal(data, "id");
                        int socId = IntVal(data, "sociedadId");
                        string apoderado = Str(data, "apoderado");
                        string ident = Str(data, "identificacion");
                        string tipoInst = Str(data, "tipoInstrumento", "Nombramiento Estatutario");
                        string cargo = Str(data, "cargoTipoPoder", "Gerente General");
                        string facultades = Str(data, "facultadesLimites");
                        string notaria = Str(data, "notariaRegistro");
                        string fOtoStr = Str(data, "fechaOtorgamiento");
                        string fVenStr = Str(data, "fechaVencimiento");
                        string estado = Str(data, "estado", "Vigente");

                        if (socId <= 0) throw new InvalidOperationException("Selecciona la sociedad.");
                        if (string.IsNullOrWhiteSpace(apoderado)) throw new InvalidOperationException("El nombre del representante o apoderado es obligatorio.");
                        if (string.IsNullOrWhiteSpace(cargo)) throw new InvalidOperationException("El cargo o tipo de poder es obligatorio.");

                        DateTime fOto = ParseFecha(fOtoStr) ?? DateTime.Today;
                        if (fOto.Date > DateTime.Today)
                            throw new InvalidOperationException("La Fecha de Otorgamiento del nombramiento o poder no puede ser una fecha futura.");
                        DateTime? fVen = ParseFecha(fVenStr);

                        if (id > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE dbo.LegalPoderes
                                SET SociedadId = @Soc, Apoderado = @Apo, Identificacion = @Idn,
                                    TipoInstrumento = @Tip, CargoTipoPoder = @Car, FacultadesLimites = @Fac,
                                    NotariaRegistro = @Not, FechaOtorgamiento = @FOto, FechaVencimiento = @FVen,
                                    Estado = @Est
                                WHERE Id = @Id", con))
                            {
                                cmd.Parameters.AddWithValue("@Soc", socId);
                                cmd.Parameters.AddWithValue("@Apo", apoderado);
                                cmd.Parameters.AddWithValue("@Idn", string.IsNullOrEmpty(ident) ? (object)DBNull.Value : ident);
                                cmd.Parameters.AddWithValue("@Tip", tipoInst);
                                cmd.Parameters.AddWithValue("@Car", cargo);
                                cmd.Parameters.AddWithValue("@Fac", string.IsNullOrEmpty(facultades) ? (object)DBNull.Value : facultades);
                                cmd.Parameters.AddWithValue("@Not", string.IsNullOrEmpty(notaria) ? (object)DBNull.Value : notaria);
                                cmd.Parameters.AddWithValue("@FOto", fOto);
                                cmd.Parameters.AddWithValue("@FVen", fVen.HasValue ? (object)fVen.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Est", estado);
                                cmd.Parameters.AddWithValue("@Id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.LegalPoderes
                                    (SociedadId, Apoderado, Identificacion, TipoInstrumento, CargoTipoPoder,
                                     FacultadesLimites, NotariaRegistro, FechaOtorgamiento, FechaVencimiento, Estado)
                                VALUES
                                    (@Soc, @Apo, @Idn, @Tip, @Car, @Fac, @Not, @FOto, @FVen, @Est);", con))
                            {
                                cmd.Parameters.AddWithValue("@Soc", socId);
                                cmd.Parameters.AddWithValue("@Apo", apoderado);
                                cmd.Parameters.AddWithValue("@Idn", string.IsNullOrEmpty(ident) ? (object)DBNull.Value : ident);
                                cmd.Parameters.AddWithValue("@Tip", tipoInst);
                                cmd.Parameters.AddWithValue("@Car", cargo);
                                cmd.Parameters.AddWithValue("@Fac", string.IsNullOrEmpty(facultades) ? (object)DBNull.Value : facultades);
                                cmd.Parameters.AddWithValue("@Not", string.IsNullOrEmpty(notaria) ? (object)DBNull.Value : notaria);
                                cmd.Parameters.AddWithValue("@FOto", fOto);
                                cmd.Parameters.AddWithValue("@FVen", fVen.HasValue ? (object)fVen.Value : DBNull.Value);
                                cmd.Parameters.AddWithValue("@Est", estado);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_poder")
                    {
                        int id = IntVal(data, "id");
                        if (id <= 0) throw new InvalidOperationException("Registro inválido.");
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalPoderes WHERE Id = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "generar_tarea_poder" || op == "generar_tarea")
                    {
                        int podId = IntVal(data, "id");
                        if (podId <= 0) podId = IntVal(data, "poderId");
                        if (podId <= 0)
                        {
                            int qId;
                            if (int.TryParse(Convert.ToString(Request["id"] ?? Request["poderId"] ?? "0").Trim(), out qId))
                                podId = qId;
                        }
                        if (podId <= 0) throw new InvalidOperationException("Nombramiento o poder inválido.");

                        string razon = "", pais = "", apoderado = "", tipoInst = "", cargo = "", notaria = "", codExist = "";
                        DateTime? fVen = null;

                        using (SqlCommand cmdP = new SqlCommand(@"
                            SELECT p.Apoderado, p.TipoInstrumento, p.CargoTipoPoder, ISNULL(p.NotariaRegistro,'') AS NotariaRegistro,
                                   p.FechaVencimiento, ISNULL(p.TareaRenovacionCodigo,'') AS TareaRenovacionCodigo,
                                   s.RazonSocial, s.Pais
                            FROM dbo.LegalPoderes p
                            INNER JOIN dbo.LegalSociedades s ON p.SociedadId = s.Id
                            WHERE p.Id = @Id", con))
                        {
                            cmdP.Parameters.AddWithValue("@Id", podId);
                            using (SqlDataReader r = cmdP.ExecuteReader())
                            {
                                if (!r.Read()) throw new InvalidOperationException("No se encontró el nombramiento o poder.");
                                apoderado = Convert.ToString(r["Apoderado"]);
                                tipoInst = Convert.ToString(r["TipoInstrumento"]);
                                cargo = Convert.ToString(r["CargoTipoPoder"]);
                                notaria = Convert.ToString(r["NotariaRegistro"]);
                                if (r["FechaVencimiento"] != DBNull.Value) fVen = Convert.ToDateTime(r["FechaVencimiento"]);
                                codExist = Convert.ToString(r["TareaRenovacionCodigo"]).Trim();
                                razon = Convert.ToString(r["RazonSocial"]);
                                pais = Convert.ToString(r["Pais"]);
                            }
                        }

                        if (!string.IsNullOrEmpty(codExist))
                            throw new InvalidOperationException("Ya existe la tarea de renovación " + codExist + " vinculada a este registro.");

                        string abogada = "Dra. Ana Luz";
                        using (SqlCommand cmdResp = new SqlCommand("SELECT TOP 1 Nombre FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY CASE WHEN Nombre LIKE '%Ana Luz%' THEN 0 ELSE 1 END, ResponsableId ASC", con))
                        {
                            object or = cmdResp.ExecuteScalar();
                            if (or != null && or != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(or)))
                                abogada = Convert.ToString(or).Trim();
                        }

                        DateTime fechaLim = DateTime.Today.AddDays(5);
                        if (fVen.HasValue)
                        {
                            DateTime f15 = fVen.Value.Date.AddDays(-15);
                            fechaLim = f15 > DateTime.Today ? f15 : DateTime.Today.AddDays(5);
                        }
                        string prio = "ALTA";
                        string tituloTar = "Renovación de " + tipoInst + " (" + cargo + ") · " + razon;
                        string descTar = "Renovar " + tipoInst + " de " + apoderado + " (" + cargo + ") en " + razon + " (" + pais + "). Registro actual: " + (string.IsNullOrEmpty(notaria) ? "Por verificar" : notaria) + ".";
                        string sigAcc = "Elaborar acta de junta / minuta de renovación e ingresar a Registro Mercantil / SuperCías";
                        string usr = Convert.ToString(Session != null ? (Session["userName"] ?? Session["usuario"] ?? "LEGAL") : "LEGAL");

                        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        using (SqlCommand cmdCols = new SqlCommand("SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'LegalTareas'", con))
                        using (SqlDataReader rc = cmdCols.ExecuteReader())
                        {
                            while (rc.Read()) cols.Add(Convert.ToString(rc[0]));
                        }

                        var colNames = new List<string>();
                        var colParams = new List<string>();
                        using (SqlCommand cmdIns = new SqlCommand())
                        {
                            cmdIns.Connection = con;
                            if (cols.Contains("Titulo")) { colNames.Add("Titulo"); colParams.Add("@Tit"); cmdIns.Parameters.AddWithValue("@Tit", tituloTar); }
                            if (cols.Contains("Descripcion")) { colNames.Add("Descripcion"); colParams.Add("@Desc"); cmdIns.Parameters.AddWithValue("@Desc", descTar); }
                            if (cols.Contains("Responsable")) { colNames.Add("Responsable"); colParams.Add("@Resp"); cmdIns.Parameters.AddWithValue("@Resp", abogada); }
                            if (cols.Contains("Colaboradoras")) { colNames.Add("Colaboradoras"); colParams.Add("''"); }
                            if (cols.Contains("Prioridad")) { colNames.Add("Prioridad"); colParams.Add("@Prio"); cmdIns.Parameters.AddWithValue("@Prio", prio); }
                            if (cols.Contains("Estado")) { colNames.Add("Estado"); colParams.Add("'PENDIENTE'"); }
                            if (cols.Contains("PorcentajeAvance")) { colNames.Add("PorcentajeAvance"); colParams.Add("0"); }
                            if (cols.Contains("FechaLimite")) { colNames.Add("FechaLimite"); colParams.Add("@Lim"); cmdIns.Parameters.AddWithValue("@Lim", fechaLim); }
                            if (cols.Contains("Dependencia")) { colNames.Add("Dependencia"); colParams.Add("''"); }
                            if (cols.Contains("SiguienteAccion")) { colNames.Add("SiguienteAccion"); colParams.Add("@Sig"); cmdIns.Parameters.AddWithValue("@Sig", sigAcc); }
                            if (cols.Contains("UsuarioRegistro")) { colNames.Add("UsuarioRegistro"); colParams.Add("@Usr"); cmdIns.Parameters.AddWithValue("@Usr", usr); }

                            cmdIns.CommandText = "INSERT INTO dbo.LegalTareas (" + string.Join(", ", colNames) + ") VALUES (" + string.Join(", ", colParams) + "); SELECT CAST(SCOPE_IDENTITY() AS INT);";
                            int nuevaTareaId = Convert.ToInt32(cmdIns.ExecuteScalar());
                            string codigoTarea = "TR-2026-" + nuevaTareaId.ToString("000");

                            using (SqlCommand cmdUpd = new SqlCommand("UPDATE dbo.LegalPoderes SET TareaRenovacionCodigo = @Cod WHERE Id = @Id", con))
                            {
                                cmdUpd.Parameters.AddWithValue("@Cod", codigoTarea);
                                cmdUpd.Parameters.AddWithValue("@Id", podId);
                                cmdUpd.ExecuteNonQuery();
                            }

                            Response.Write(js.Serialize(new
                            {
                                success = true,
                                codigoTarea = codigoTarea,
                                responsable = abogada,
                                payload = ObtenerPayloadCompleto(con)
                            }));
                            Response.End();
                            return;
                        }
                    }

                    if (op == "guardar_acta")
                    {
                        int id = IntVal(data, "id");
                        int socId = IntVal(data, "sociedadId");
                        string tipoJunta = Str(data, "tipoJunta", "Junta General Ordinaria");
                        string fJuntaStr = Str(data, "fechaJunta");
                        decimal quorum = DecVal(data, "quorumPorcentaje");
                        string ordenDia = Str(data, "ordenDelDia");
                        string resoluciones = Str(data, "resolucionesClave");
                        string estInsc = Str(data, "estadoInscripcion", "Aprobada y Firmada");

                        if (socId <= 0) throw new InvalidOperationException("Selecciona la sociedad.");
                        if (string.IsNullOrWhiteSpace(ordenDia)) throw new InvalidOperationException("El orden del día es obligatorio.");
                        if (quorum < 0.01m || quorum > 100.00m) throw new InvalidOperationException("El quórum debe estar entre 0.01% y 100.00%.");
                        if (tipoJunta.Equals("Junta Universal", StringComparison.OrdinalIgnoreCase) && Math.Abs(quorum - 100.00m) > 0.001m)
                            throw new InvalidOperationException("En una Junta Universal el quórum de instalación debe ser obligatoriamente del 100.00%.");

                        DateTime fJunta = ParseFecha(fJuntaStr) ?? DateTime.Today;
                        if (fJunta.Date > DateTime.Today)
                            throw new InvalidOperationException("La Fecha de Junta no puede ser mayor a la fecha actual.");

                        if (id > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(@"
                                UPDATE dbo.LegalActas
                                SET SociedadId = @Soc, TipoJunta = @Tip, FechaJunta = @Fec,
                                    QuorumPorcentaje = @Quo, OrdenDelDia = @Ord, ResolucionesClave = @Res,
                                    EstadoInscripcion = @Est
                                WHERE Id = @Id", con))
                            {
                                cmd.Parameters.AddWithValue("@Soc", socId);
                                cmd.Parameters.AddWithValue("@Tip", tipoJunta);
                                cmd.Parameters.AddWithValue("@Fec", fJunta);
                                cmd.Parameters.AddWithValue("@Quo", quorum);
                                cmd.Parameters.AddWithValue("@Ord", ordenDia);
                                cmd.Parameters.AddWithValue("@Res", string.IsNullOrEmpty(resoluciones) ? (object)DBNull.Value : resoluciones);
                                cmd.Parameters.AddWithValue("@Est", estInsc);
                                cmd.Parameters.AddWithValue("@Id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            string numActa = ObtenerSiguienteCodigo(con, "dbo.LegalActas", "NumeroActa", "ACT-2026-");
                            using (SqlCommand cmd = new SqlCommand(@"
                                INSERT INTO dbo.LegalActas
                                    (SociedadId, NumeroActa, TipoJunta, FechaJunta, QuorumPorcentaje, OrdenDelDia, ResolucionesClave, EstadoInscripcion)
                                VALUES
                                    (@Soc, @Num, @Tip, @Fec, @Quo, @Ord, @Res, @Est);", con))
                            {
                                cmd.Parameters.AddWithValue("@Soc", socId);
                                cmd.Parameters.AddWithValue("@Num", numActa);
                                cmd.Parameters.AddWithValue("@Tip", tipoJunta);
                                cmd.Parameters.AddWithValue("@Fec", fJunta);
                                cmd.Parameters.AddWithValue("@Quo", quorum);
                                cmd.Parameters.AddWithValue("@Ord", ordenDia);
                                cmd.Parameters.AddWithValue("@Res", string.IsNullOrEmpty(resoluciones) ? (object)DBNull.Value : resoluciones);
                                cmd.Parameters.AddWithValue("@Est", estInsc);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
                        Response.End();
                        return;
                    }

                    if (op == "eliminar_acta")
                    {
                        int id = IntVal(data, "id");
                        if (id <= 0) throw new InvalidOperationException("Acta inválida.");
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalActas WHERE Id = @Id", con))
                        {
                            cmd.Parameters.AddWithValue("@Id", id);
                            cmd.ExecuteNonQuery();
                        }
                        Response.Write(js.Serialize(new { success = true, payload = ObtenerPayloadCompleto(con) }));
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
                Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la operación societaria." }));
                Response.End();
            }
        }

        private static string ObtenerSiguienteCodigo(SqlConnection con, string tabla, string colCodigo, string prefijo)
        {
            int maxNum = 0;
            using (SqlCommand cmd = new SqlCommand("SELECT " + colCodigo + " FROM " + tabla, con))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string c = Convert.ToString(r[0] ?? "").Trim();
                    int idx = c.LastIndexOf('-');
                    int n;
                    if (idx >= 0 && int.TryParse(c.Substring(idx + 1), out n) && n > maxNum)
                        maxNum = n;
                }
            }
            int countId = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(Id),0) FROM " + tabla, con).ExecuteScalar());
            int sig = Math.Max(maxNum, countId) + 1;
            return prefijo + sig.ToString("000");
        }

        private static bool EsDescendienteDeSociedad(SqlConnection con, int candidatoMatrizId, int sociedadActualId)
        {
            if (candidatoMatrizId <= 0 || sociedadActualId <= 0) return false;
            var visitados = new HashSet<int>();
            int cursor = candidatoMatrizId;
            while (cursor > 0 && !visitados.Contains(cursor))
            {
                if (cursor == sociedadActualId) return true;
                visitados.Add(cursor);
                using (SqlCommand cmd = new SqlCommand("SELECT ISNULL(SociedadMatrizId, 0) FROM dbo.LegalSociedades WHERE Id = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Id", cursor);
                    object o = cmd.ExecuteScalar();
                    cursor = (o != null && o != DBNull.Value) ? Convert.ToInt32(o) : 0;
                }
            }
            return false;
        }

        private static decimal ObtenerSumaAccionistas(SqlConnection con, int sociedadId, int excluirId)
        {
            using (SqlCommand cmd = new SqlCommand(
                "SELECT ISNULL(SUM(PorcentajeParticipacion), 0) FROM dbo.LegalAccionistas WHERE SociedadId = @S AND Id <> @E", con))
            {
                cmd.Parameters.AddWithValue("@S", sociedadId);
                cmd.Parameters.AddWithValue("@E", excluirId);
                return Convert.ToDecimal(cmd.ExecuteScalar());
            }
        }

        private static void AsegurarTablasYSemilla(SqlConnection con)
        {
            if (_esquemaInicializado) return;

            string ddl = @"
                IF OBJECT_ID('dbo.LegalSociedades', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalSociedades (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Codigo VARCHAR(30) NOT NULL,
                        RazonSocial NVARCHAR(200) NOT NULL,
                        RucTaxId VARCHAR(50) NULL,
                        ClienteId INT NULL,
                        Pais NVARCHAR(100) NOT NULL DEFAULT 'Ecuador',
                        TipoSocietario NVARCHAR(80) NOT NULL DEFAULT 'S.A.S.',
                        FormaConstitucion NVARCHAR(120) NULL,
                        SociedadMatrizId INT NULL REFERENCES dbo.LegalSociedades(Id),
                        PorcentajeControlMatriz DECIMAL(5,2) NOT NULL DEFAULT 0,
                        CapitalSuscrito DECIMAL(18,2) NOT NULL DEFAULT 0,
                        CapitalPagado DECIMAL(18,2) NOT NULL DEFAULT 0,
                        Moneda VARCHAR(10) NOT NULL DEFAULT 'USD',
                        FechaConstitucion DATE NULL,
                        RegistroInscripcion NVARCHAR(150) NULL,
                        RepresentanteLegal NVARCHAR(150) NULL,
                        Estado VARCHAR(30) NOT NULL DEFAULT 'Activa',
                        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;

                IF OBJECT_ID('dbo.LegalAccionistas', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalAccionistas (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        SociedadId INT NOT NULL REFERENCES dbo.LegalSociedades(Id) ON DELETE CASCADE,
                        NombreAccionista NVARCHAR(200) NOT NULL,
                        Identificacion VARCHAR(50) NULL,
                        TipoPersona VARCHAR(30) NOT NULL DEFAULT 'Persona Natural',
                        PorcentajeParticipacion DECIMAL(5,2) NOT NULL DEFAULT 0,
                        CapitalAportado DECIMAL(18,2) NOT NULL DEFAULT 0,
                        FechaIngreso DATE NULL
                    );
                END;

                IF OBJECT_ID('dbo.LegalPoderes', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalPoderes (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        SociedadId INT NOT NULL REFERENCES dbo.LegalSociedades(Id) ON DELETE CASCADE,
                        Apoderado NVARCHAR(150) NOT NULL,
                        Identificacion VARCHAR(50) NULL,
                        TipoInstrumento VARCHAR(60) NOT NULL DEFAULT 'Nombramiento Estatutario',
                        CargoTipoPoder NVARCHAR(120) NOT NULL,
                        FacultadesLimites NVARCHAR(500) NULL,
                        NotariaRegistro NVARCHAR(150) NULL,
                        FechaOtorgamiento DATE NOT NULL,
                        FechaVencimiento DATE NULL,
                        TareaRenovacionCodigo VARCHAR(30) NULL,
                        Estado VARCHAR(30) NOT NULL DEFAULT 'Vigente',
                        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;

                IF OBJECT_ID('dbo.LegalPoderes', 'U') IS NOT NULL AND COL_LENGTH('dbo.LegalPoderes', 'TipoInstrumento') < 240
                BEGIN
                    DECLARE @dfName NVARCHAR(200);
                    SELECT @dfName = dc.name
                    FROM sys.default_constraints dc
                    INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
                    WHERE dc.parent_object_id = OBJECT_ID('dbo.LegalPoderes') AND c.name = 'TipoInstrumento';
                    IF @dfName IS NOT NULL
                        EXEC('ALTER TABLE dbo.LegalPoderes DROP CONSTRAINT [' + @dfName + ']');
                    ALTER TABLE dbo.LegalPoderes ALTER COLUMN TipoInstrumento NVARCHAR(120) NOT NULL;
                    ALTER TABLE dbo.LegalPoderes ADD CONSTRAINT DF_LegalPoderes_TipoInstrumento DEFAULT N'Nombramiento Estatutario' FOR TipoInstrumento;
                END;

                IF OBJECT_ID('dbo.LegalActas', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.LegalActas (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        SociedadId INT NOT NULL REFERENCES dbo.LegalSociedades(Id) ON DELETE CASCADE,
                        NumeroActa VARCHAR(40) NOT NULL,
                        TipoJunta NVARCHAR(80) NOT NULL,
                        FechaJunta DATE NOT NULL,
                        QuorumPorcentaje DECIMAL(5,2) NOT NULL DEFAULT 100,
                        OrdenDelDia NVARCHAR(500) NULL,
                        ResolucionesClave NVARCHAR(MAX) NULL,
                        EstadoInscripcion VARCHAR(50) NOT NULL DEFAULT 'Aprobada y Firmada',
                        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END;";
            using (SqlCommand cmd = new SqlCommand(ddl, con))
                cmd.ExecuteNonQuery();

            int countSoc = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalSociedades", con).ExecuteScalar());
            if (countSoc == 0)
            {
                string seedSql = @"
                    DECLARE @CliNippon INT = (SELECT TOP 1 ClienteId FROM dbo.LegalClientes WHERE NombreRazonSocial LIKE '%Nipponflex%' ORDER BY ClienteId);
                    DECLARE @CliFav INT = (SELECT TOP 1 ClienteId FROM dbo.LegalClientes WHERE NombreRazonSocial LIKE '%Favorita%' ORDER BY ClienteId);
                    DECLARE @CliAndino INT = (SELECT TOP 1 ClienteId FROM dbo.LegalClientes WHERE NombreRazonSocial LIKE '%Andino%' ORDER BY ClienteId);
                    DECLARE @CliDefault INT = (SELECT TOP 1 ClienteId FROM dbo.LegalClientes ORDER BY ClienteId);
                    IF @CliNippon IS NULL SET @CliNippon = @CliDefault;
                    IF @CliFav IS NULL SET @CliFav = @CliDefault;
                    IF @CliAndino IS NULL SET @CliAndino = @CliDefault;

                    INSERT INTO dbo.LegalSociedades
                        (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion, SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                    VALUES
                        ('SOC-2026-001', N'Nipponflex Internacional Holding S.A.', '12.345.678/0001-90', @CliNippon, N'Brasil', N'Holding / Matriz', N'Escritura pública / Registro Mercantil', NULL, 0, 500000.00, 500000.00, 'USD', '2018-03-15', N'Junta Comercial SP #449102', N'Carlos Eduardo Mendes', 'Activa');
                    DECLARE @IdMatriz INT = CAST(SCOPE_IDENTITY() AS INT);

                    INSERT INTO dbo.LegalSociedades
                        (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion, SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                    VALUES
                        ('SOC-2026-002', N'Nipponflex Ecuador S.A.S.', '1793148201001', @CliNippon, N'Ecuador', N'S.A.S.', N'Documento privado / Registro SuperCías', @IdMatriz, 80.00, 100000.00, 100000.00, 'USD', '2022-06-10', N'SuperCías Exp. #314820', N'Dra. Ana Luz', 'Activa');
                    DECLARE @IdEcu INT = CAST(SCOPE_IDENTITY() AS INT);

                    INSERT INTO dbo.LegalSociedades
                        (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion, SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                    VALUES
                        ('SOC-2026-003', N'Nipponflex Perú S.A.C.', '20608891234', @CliNippon, N'Perú', N'S.A.', N'Escritura pública / Registro Mercantil', @IdMatriz, 70.00, 150000.00, 150000.00, 'USD', '2023-02-20', N'SUNARP Partida #14892011', N'Luis Alberto Vargas', 'Activa');
                    DECLARE @IdPeru INT = CAST(SCOPE_IDENTITY() AS INT);

                    INSERT INTO dbo.LegalSociedades
                        (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion, SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                    VALUES
                        ('SOC-2026-004', N'Corporación Favorita Comercial S.A.', '1790016919001', @CliFav, N'Ecuador', N'S.A.', N'Escritura pública / Registro Mercantil', NULL, 0, 250000.00, 250000.00, 'USD', '2015-09-01', N'Reg. Mercantil Quito #1892', N'Roberto Wright', 'Activa');
                    DECLARE @IdFav INT = CAST(SCOPE_IDENTITY() AS INT);

                    INSERT INTO dbo.LegalSociedades
                        (Codigo, RazonSocial, RucTaxId, ClienteId, Pais, TipoSocietario, FormaConstitucion, SociedadMatrizId, PorcentajeControlMatriz, CapitalSuscrito, CapitalPagado, Moneda, FechaConstitucion, RegistroInscripcion, RepresentanteLegal, Estado)
                    VALUES
                        ('SOC-2026-005', N'Grupo Andino Logística Cía. Ltda.', '901.442.819-3', @CliAndino, N'Colombia', N'Cía. Ltda.', N'Escritura pública / Registro Mercantil', NULL, 0, 80000.00, 60000.00, 'USD', '2025-11-12', N'Cámara de Comercio Bogotá #99214', N'Andrés Felipe Gómez', 'En Constitución');

                    INSERT INTO dbo.LegalAccionistas (SociedadId, NombreAccionista, Identificacion, TipoPersona, PorcentajeParticipacion, CapitalAportado, FechaIngreso)
                    VALUES
                        (@IdMatriz, N'Inversiones Nipponflex Global Ltda.', '11.222.333/0001-81', 'Persona Jurídica', 65.00, 325000.00, '2018-03-15'),
                        (@IdMatriz, N'Carlos Eduardo Mendes', '284.910.448-09', 'Persona Natural', 35.00, 175000.00, '2018-03-15'),
                        (@IdEcu, N'Operadora Andina de Salud S.A.', '1792049182001', 'Persona Jurídica', 20.00, 20000.00, '2022-06-10'),
                        (@IdPeru, N'Inversiones Lima Sur S.A.C.', '20554129811', 'Persona Jurídica', 30.00, 45000.00, '2023-02-20'),
                        (@IdFav, N'Inversiones Equinoccial S.A.', '1791123456001', 'Persona Jurídica', 60.00, 150000.00, '2015-09-01'),
                        (@IdFav, N'Fundación Favorita', '1791987654001', 'Persona Jurídica', 40.00, 100000.00, '2017-04-12');";
                using (SqlCommand cmdSeed = new SqlCommand(seedSql, con))
                    cmdSeed.ExecuteNonQuery();
            }

            int countPod = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalPoderes", con).ExecuteScalar());
            if (countPod == 0)
            {
                string seedPod = @"
                    DECLARE @S1 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-001');
                    DECLARE @S2 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-002');
                    DECLARE @S3 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-003');
                    DECLARE @S4 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-004');
                    DECLARE @S5 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-005');
                    DECLARE @SDef INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades ORDER BY Id);
                    IF @S1 IS NULL SET @S1 = @SDef;
                    IF @S2 IS NULL SET @S2 = @SDef;
                    IF @S3 IS NULL SET @S3 = @SDef;
                    IF @S4 IS NULL SET @S4 = @SDef;
                    IF @S5 IS NULL SET @S5 = @SDef;

                    IF @SDef IS NOT NULL
                    BEGIN
                        INSERT INTO dbo.LegalPoderes
                            (SociedadId, Apoderado, Identificacion, TipoInstrumento, CargoTipoPoder, FacultadesLimites, NotariaRegistro, FechaOtorgamiento, FechaVencimiento, Estado)
                        VALUES
                            (@S2, N'Dra. Ana Luz', '1718293045', 'Nombramiento Estatutario', N'Gerente General', N'Representación legal, judicial y extrajudicial; firma individual hasta USD 250,000.', N'Registro Mercantil Quito / SuperCías #8812', DATEADD(year, -4, CAST(GETDATE() AS DATE)), DATEADD(day, 42, CAST(GETDATE() AS DATE)), 'Vigente'),
                            (@S3, N'Luis Alberto Vargas', '44819203', 'Nombramiento Estatutario', N'Gerente General', N'Facultades bancarias, laborales y contractuales a sola firma hasta USD 150,000.', N'SUNARP Lima Partida #14892011', DATEADD(year, -3, CAST(GETDATE() AS DATE)), DATEADD(day, 76, CAST(GETDATE() AS DATE)), 'Vigente'),
                            (@S5, N'Andrés Felipe Gómez', '79.841.220', 'Poder Notarial', N'Poder Especial Aduanero y Tributario', N'Representación ante DIAN, Cámara de Comercio y autoridades administrativas en Colombia.', N'Notaría 14 del Círculo de Bogotá #4120', DATEADD(year, -1, CAST(GETDATE() AS DATE)), DATEADD(day, -8, CAST(GETDATE() AS DATE)), 'Vencido'),
                            (@S4, N'Roberto Wright', '1704918273', 'Nombramiento Estatutario', N'Presidente Ejecutivo', N'Representación legal amplia por período estatutario de 5 años.', N'Registro Mercantil Quito #1892', DATEADD(year, -1, CAST(GETDATE() AS DATE)), DATEADD(day, 420, CAST(GETDATE() AS DATE)), 'Vigente'),
                            (@S1, N'Carlos Eduardo Mendes', '284.910.448-09', 'Poder Notarial', N'Poder General Corporativo', N'Administración plenipotenciaria de filiales regionales en Latinoamérica.', N'2º Tabelionato de Notas de São Paulo', '2021-05-10', NULL, 'Vigente');
                    END;";
                using (SqlCommand cmdSP = new SqlCommand(seedPod, con))
                    cmdSP.ExecuteNonQuery();
            }

            int countAct = Convert.ToInt32(new SqlCommand("SELECT COUNT(*) FROM dbo.LegalActas", con).ExecuteScalar());
            if (countAct == 0)
            {
                string seedAct = @"
                    DECLARE @S2 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-002');
                    DECLARE @S3 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-003');
                    DECLARE @S4 INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades WHERE Codigo = 'SOC-2026-004');
                    DECLARE @SDef INT = (SELECT TOP 1 Id FROM dbo.LegalSociedades ORDER BY Id);
                    IF @S2 IS NULL SET @S2 = @SDef;
                    IF @S3 IS NULL SET @S3 = @SDef;
                    IF @S4 IS NULL SET @S4 = @SDef;

                    IF @SDef IS NOT NULL
                    BEGIN
                        INSERT INTO dbo.LegalActas
                            (SociedadId, NumeroActa, TipoJunta, FechaJunta, QuorumPorcentaje, OrdenDelDia, ResolucionesClave, EstadoInscripcion)
                        VALUES
                            (@S2, 'ACT-2026-001', N'Junta Universal', DATEADD(day, -35, CAST(GETDATE() AS DATE)), 100.00,
                             N'1. Conocimiento y aprobación de estados financieros. 2. Ratificación de gestiones de Gerencia General.',
                             N'Se aprueban por unanimidad los balances auditados del ejercicio y se autoriza renovación de líneas de crédito corporativas hasta USD 120,000.',
                             'Inscrita en Registro/SuperCías'),
                            (@S3, 'ACT-2026-002', N'Junta General Extraordinaria', DATEADD(day, -18, CAST(GETDATE() AS DATE)), 100.00,
                             N'1. Aumento de capital social por capitalización de utilidades. 2. Reforma parcial del artículo 5 del estatuto.',
                             N'Se aprueba capitalizar USD 50,000 y se faculta al Gerente General a suscribir la minuta y escritura pública ante Notaría de Lima.',
                             'En Marginación Notarial'),
                            (@S4, 'ACT-2026-003', N'Junta General Ordinaria', DATEADD(day, -7, CAST(GETDATE() AS DATE)), 94.50,
                             N'1. Distribución de dividendos. 2. Designación de auditores externos para el ejercicio 2026.',
                             N'Se aprueba el reparto de dividendos conforme política financiera del grupo y se designa la firma auditora externa.',
                             'Aprobada y Firmada');
                    END;";
                using (SqlCommand cmdSA = new SqlCommand(seedAct, con))
                    cmdSA.ExecuteNonQuery();
            }

            _esquemaInicializado = true;
        }

        private static object ObtenerPayloadCompleto(SqlConnection con)
        {
            var paises = new List<string>();
            var monedasPais = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool tieneColMon = Convert.ToInt32(new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.LegalPaises','MonedaDefault') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar()) == 1;
            string sqlPaises = tieneColMon
                ? "SELECT Nombre, ISNULL(MonedaDefault,'') AS MonedaDefault FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY CASE WHEN Nombre='Ecuador' THEN 0 ELSE 1 END, Nombre"
                : "SELECT Nombre, '' AS MonedaDefault FROM dbo.LegalPaises WHERE ISNULL(Activo, 1) = 1 ORDER BY CASE WHEN Nombre='Ecuador' THEN 0 ELSE 1 END, Nombre";
            using (SqlCommand cmdP = new SqlCommand(sqlPaises, con))
            using (SqlDataReader rp = cmdP.ExecuteReader())
            {
                while (rp.Read())
                {
                    string nomP = Convert.ToString(rp["Nombre"]);
                    paises.Add(nomP);
                    string rawMon = Convert.ToString(rp["MonedaDefault"] ?? "").Trim().ToUpperInvariant();
                    if (!string.IsNullOrEmpty(rawMon))
                    {
                        string tok = rawMon.Split(new[] { '/', ' ', '-', '·' }, StringSplitOptions.RemoveEmptyEntries)[0];
                        if (tok.Length == 3) monedasPais[nomP] = tok;
                    }
                }
            }

            var clientes = new List<object>();
            using (SqlCommand cmdC = new SqlCommand("SELECT ClienteId, NombreRazonSocial FROM dbo.LegalClientes WHERE ISNULL(Activo, 1) = 1 ORDER BY NombreRazonSocial", con))
            using (SqlDataReader rc = cmdC.ExecuteReader())
            {
                while (rc.Read())
                    clientes.Add(new { id = Convert.ToInt32(rc["ClienteId"]), nombre = Convert.ToString(rc["NombreRazonSocial"]) });
            }

            var accPorSoc = new Dictionary<int, List<object>>();
            using (SqlCommand cmdA = new SqlCommand(@"
                SELECT Id, SociedadId, NombreAccionista, ISNULL(Identificacion,'') AS Identificacion,
                       ISNULL(TipoPersona,'Persona Natural') AS TipoPersona,
                       PorcentajeParticipacion, CapitalAportado, FechaIngreso
                FROM dbo.LegalAccionistas
                ORDER BY PorcentajeParticipacion DESC, Id ASC", con))
            using (SqlDataReader ra = cmdA.ExecuteReader())
            {
                while (ra.Read())
                {
                    int sId = Convert.ToInt32(ra["SociedadId"]);
                    if (!accPorSoc.ContainsKey(sId)) accPorSoc[sId] = new List<object>();
                    accPorSoc[sId].Add(new
                    {
                        id = Convert.ToInt32(ra["Id"]),
                        sociedadId = sId,
                        nombreAccionista = Convert.ToString(ra["NombreAccionista"]),
                        identificacion = Convert.ToString(ra["Identificacion"]),
                        tipoPersona = Convert.ToString(ra["TipoPersona"]),
                        porcentajeParticipacion = Convert.ToDecimal(ra["PorcentajeParticipacion"]),
                        capitalAportado = Convert.ToDecimal(ra["CapitalAportado"]),
                        fechaIngreso = ra["FechaIngreso"] == DBNull.Value ? "" : Convert.ToDateTime(ra["FechaIngreso"]).ToString("yyyy-MM-dd"),
                        fechaIngresoFmt = ra["FechaIngreso"] == DBNull.Value ? "-" : Convert.ToDateTime(ra["FechaIngreso"]).ToString("dd/MM/yyyy")
                    });
                }
            }

            var sociedades = new List<object>();
            int activas = 0;
            using (SqlCommand cmdS = new SqlCommand(@"
                SELECT s.Id, s.Codigo, s.RazonSocial, ISNULL(s.RucTaxId,'') AS RucTaxId,
                       ISNULL(s.ClienteId, 0) AS ClienteId, ISNULL(c.NombreRazonSocial, '') AS ClienteNombre,
                       s.Pais, s.TipoSocietario, ISNULL(s.FormaConstitucion,'') AS FormaConstitucion,
                       ISNULL(s.SociedadMatrizId, 0) AS SociedadMatrizId, ISNULL(m.RazonSocial, '') AS MatrizNombre,
                       ISNULL(m.Codigo, '') AS MatrizCodigo,
                       s.PorcentajeControlMatriz, s.CapitalSuscrito, s.CapitalPagado, s.Moneda,
                       s.FechaConstitucion, ISNULL(s.RegistroInscripcion,'') AS RegistroInscripcion,
                       ISNULL(s.RepresentanteLegal,'') AS RepresentanteLegal, s.Estado
                FROM dbo.LegalSociedades s
                LEFT JOIN dbo.LegalClientes c ON s.ClienteId = c.ClienteId
                LEFT JOIN dbo.LegalSociedades m ON s.SociedadMatrizId = m.Id
                ORDER BY CASE WHEN s.SociedadMatrizId IS NULL THEN 0 ELSE 1 END, s.Codigo ASC", con))
            using (SqlDataReader rs = cmdS.ExecuteReader())
            {
                while (rs.Read())
                {
                    int id = Convert.ToInt32(rs["Id"]);
                    string est = Convert.ToString(rs["Estado"] ?? "Activa");
                    if (est.Equals("Activa", StringComparison.OrdinalIgnoreCase)) activas++;

                    sociedades.Add(new
                    {
                        id = id,
                        codigo = Convert.ToString(rs["Codigo"]),
                        razonSocial = Convert.ToString(rs["RazonSocial"]),
                        rucTaxId = Convert.ToString(rs["RucTaxId"]),
                        clienteId = Convert.ToInt32(rs["ClienteId"]),
                        clienteNombre = Convert.ToString(rs["ClienteNombre"]),
                        pais = Convert.ToString(rs["Pais"]),
                        tipoSocietario = Convert.ToString(rs["TipoSocietario"]),
                        formaConstitucion = Convert.ToString(rs["FormaConstitucion"]),
                        sociedadMatrizId = Convert.ToInt32(rs["SociedadMatrizId"]),
                        matrizNombre = Convert.ToString(rs["MatrizNombre"]),
                        matrizCodigo = Convert.ToString(rs["MatrizCodigo"]),
                        porcentajeControlMatriz = Convert.ToDecimal(rs["PorcentajeControlMatriz"]),
                        capitalSuscrito = Convert.ToDecimal(rs["CapitalSuscrito"]),
                        capitalPagado = Convert.ToDecimal(rs["CapitalPagado"]),
                        moneda = Convert.ToString(rs["Moneda"]),
                        fechaConstitucion = rs["FechaConstitucion"] == DBNull.Value ? "" : Convert.ToDateTime(rs["FechaConstitucion"]).ToString("yyyy-MM-dd"),
                        fechaConstitucionFmt = rs["FechaConstitucion"] == DBNull.Value ? "Por definir" : Convert.ToDateTime(rs["FechaConstitucion"]).ToString("dd/MM/yyyy"),
                        registroInscripcion = Convert.ToString(rs["RegistroInscripcion"]),
                        representanteLegal = Convert.ToString(rs["RepresentanteLegal"]),
                        estado = est,
                        accionistas = accPorSoc.ContainsKey(id) ? accPorSoc[id] : new List<object>()
                    });
                }
            }

            var poderes = new List<object>();
            int nomb90 = 0;
            int crit60 = 0;
            DateTime hoy = DateTime.Today;
            using (SqlCommand cmdPod = new SqlCommand(@"
                SELECT p.Id, p.SociedadId, s.Codigo AS SociedadCodigo, s.RazonSocial AS SociedadNombre,
                       s.Pais AS SociedadPais, ISNULL(s.ClienteId,0) AS ClienteId,
                       p.Apoderado, ISNULL(p.Identificacion,'') AS Identificacion,
                       p.TipoInstrumento, p.CargoTipoPoder, ISNULL(p.FacultadesLimites,'') AS FacultadesLimites,
                       ISNULL(p.NotariaRegistro,'') AS NotariaRegistro,
                       p.FechaOtorgamiento, p.FechaVencimiento,
                       ISNULL(p.TareaRenovacionCodigo,'') AS TareaRenovacionCodigo, p.Estado
                FROM dbo.LegalPoderes p
                INNER JOIN dbo.LegalSociedades s ON p.SociedadId = s.Id
                ORDER BY CASE WHEN p.FechaVencimiento IS NULL THEN 1 ELSE 0 END, p.FechaVencimiento ASC, p.Id DESC", con))
            using (SqlDataReader rp = cmdPod.ExecuteReader())
            {
                while (rp.Read())
                {
                    bool tieneVen = rp["FechaVencimiento"] != DBNull.Value;
                    DateTime fOto = Convert.ToDateTime(rp["FechaOtorgamiento"]);
                    DateTime fVen = tieneVen ? Convert.ToDateTime(rp["FechaVencimiento"]) : DateTime.MaxValue;
                    int? diasRest = tieneVen ? (int?)(int)(fVen.Date - hoy).TotalDays : null;
                    string estPod = Convert.ToString(rp["Estado"] ?? "Vigente").Trim();

                    string nivel = "INDEFINIDO";
                    if (estPod.Equals("Revocado", StringComparison.OrdinalIgnoreCase))
                    {
                        nivel = "REVOCADO";
                    }
                    else if (diasRest.HasValue)
                    {
                        if (diasRest.Value <= 0) { nivel = "VENCIDO"; nomb90++; crit60++; }
                        else if (diasRest.Value <= 60) { nivel = "CRITICO_60"; nomb90++; crit60++; }
                        else if (diasRest.Value <= 90) { nivel = "ALERTA_90"; nomb90++; }
                        else { nivel = "VIGENTE"; }
                    }

                    poderes.Add(new
                    {
                        id = Convert.ToInt32(rp["Id"]),
                        sociedadId = Convert.ToInt32(rp["SociedadId"]),
                        sociedadCodigo = Convert.ToString(rp["SociedadCodigo"]),
                        sociedadNombre = Convert.ToString(rp["SociedadNombre"]),
                        sociedadPais = Convert.ToString(rp["SociedadPais"]),
                        clienteId = Convert.ToInt32(rp["ClienteId"]),
                        apoderado = Convert.ToString(rp["Apoderado"]),
                        identificacion = Convert.ToString(rp["Identificacion"]),
                        tipoInstrumento = Convert.ToString(rp["TipoInstrumento"]),
                        cargoTipoPoder = Convert.ToString(rp["CargoTipoPoder"]),
                        facultadesLimites = Convert.ToString(rp["FacultadesLimites"]),
                        notariaRegistro = Convert.ToString(rp["NotariaRegistro"]),
                        fechaOtorgamiento = fOto.ToString("yyyy-MM-dd"),
                        fechaOtorgamientoFmt = fOto.ToString("dd/MM/yyyy"),
                        fechaVencimiento = tieneVen ? fVen.ToString("yyyy-MM-dd") : "",
                        fechaVencimientoFmt = tieneVen ? fVen.ToString("dd/MM/yyyy") : "Indefinido",
                        diasRestantes = diasRest,
                        nivelAlerta = nivel,
                        tareaRenovacionCodigo = Convert.ToString(rp["TareaRenovacionCodigo"]),
                        estado = Convert.ToString(rp["Estado"])
                    });
                }
            }

            var actas = new List<object>();
            using (SqlCommand cmdAct = new SqlCommand(@"
                SELECT a.Id, a.SociedadId, s.Codigo AS SociedadCodigo, s.RazonSocial AS SociedadNombre,
                       s.Pais AS SociedadPais, ISNULL(s.ClienteId,0) AS ClienteId,
                       a.NumeroActa, a.TipoJunta, a.FechaJunta, a.QuorumPorcentaje,
                       ISNULL(a.OrdenDelDia,'') AS OrdenDelDia, ISNULL(a.ResolucionesClave,'') AS ResolucionesClave,
                       a.EstadoInscripcion
                FROM dbo.LegalActas a
                INNER JOIN dbo.LegalSociedades s ON a.SociedadId = s.Id
                ORDER BY a.FechaJunta DESC, a.Id DESC", con))
            using (SqlDataReader ra = cmdAct.ExecuteReader())
            {
                while (ra.Read())
                {
                    DateTime fJ = Convert.ToDateTime(ra["FechaJunta"]);
                    actas.Add(new
                    {
                        id = Convert.ToInt32(ra["Id"]),
                        sociedadId = Convert.ToInt32(ra["SociedadId"]),
                        sociedadCodigo = Convert.ToString(ra["SociedadCodigo"]),
                        sociedadNombre = Convert.ToString(ra["SociedadNombre"]),
                        sociedadPais = Convert.ToString(ra["SociedadPais"]),
                        clienteId = Convert.ToInt32(ra["ClienteId"]),
                        numeroActa = Convert.ToString(ra["NumeroActa"]),
                        tipoJunta = Convert.ToString(ra["TipoJunta"]),
                        fechaJunta = fJ.ToString("yyyy-MM-dd"),
                        fechaJuntaFmt = fJ.ToString("dd/MM/yyyy"),
                        quorumPorcentaje = Convert.ToDecimal(ra["QuorumPorcentaje"]),
                        ordenDelDia = Convert.ToString(ra["OrdenDelDia"]),
                        resolucionesClave = Convert.ToString(ra["ResolucionesClave"]),
                        estadoInscripcion = Convert.ToString(ra["EstadoInscripcion"])
                    });
                }
            }

            return new
            {
                success = true,
                siguienteCodigoSociedad = ObtenerSiguienteCodigo(con, "dbo.LegalSociedades", "Codigo", "SOC-2026-"),
                siguienteNumeroActa = ObtenerSiguienteCodigo(con, "dbo.LegalActas", "NumeroActa", "ACT-2026-"),
                kpis = new
                {
                    sociedadesActivas = activas,
                    totalSociedades = sociedades.Count,
                    nombramientos90 = nomb90,
                    alertasCriticas60 = crit60,
                    actasRegistradas = actas.Count
                },
                catalogos = new
                {
                    paises = paises,
                    monedasPais = monedasPais,
                    clientes = clientes
                },
                sociedades = sociedades,
                poderes = poderes,
                actas = actas
            };
        }

        private void ExportarResumenSocietarioExcel(SqlConnection con)
        {
            Response.Clear();
            Response.ContentType = "application/vnd.ms-excel";
            Response.ContentEncoding = Encoding.UTF8;
            Response.Charset = "utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=Resumen_Gobierno_Societario_Legal.xls");

            var sb = new StringBuilder();
            sb.AppendLine("<html><head><meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\" />");
            sb.AppendLine("<style>");
            sb.AppendLine("body{font-family:Calibri,Arial,sans-serif;font-size:10.5pt;color:#0F172A;}");
            sb.AppendLine("table{border-collapse:collapse;width:100%;margin-bottom:18px;}");
            sb.AppendLine("th{background-color:#0F294A;color:#FFFFFF;font-weight:bold;border:1px solid #D1D5DB;padding:7px 9px;text-align:left;}");
            sb.AppendLine("td{border:1px solid #D1D5DB;padding:6px 9px;vertical-align:middle;}");
            sb.AppendLine("</style></head><body>");

            string fGen = DateTime.UtcNow.AddHours(-5).ToString("dd/MM/yyyy HH:mm");
            sb.AppendLine("<table>");
            sb.AppendLine("<tr><td colspan=\"8\" style=\"background:#0F294A;color:#FFFFFF;font-size:13pt;font-weight:bold;padding:11px;\">GOBIERNO SOCIETARIO, PODERES Y LIBRO DE ACTAS — Numeros-Asesoría Legal y Tributaria</td></tr>");
            sb.AppendLine("<tr><td colspan=\"8\" style=\"background:#EFF6FF;color:#334155;font-size:9.5pt;padding:6px 10px;\">Generado el: " + HttpUtility.HtmlEncode(fGen) + "</td></tr>");
            sb.AppendLine("<tr><th>Código</th><th>Razón Social</th><th>RUC / Tax ID</th><th>País</th><th>Tipo Societario</th><th>Matriz (% Control)</th><th>Capital Suscrito</th><th>Representante / Estado</th></tr>");

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT s.Codigo, s.RazonSocial, ISNULL(s.RucTaxId,'-') AS RucTaxId, s.Pais, s.TipoSocietario,
                       ISNULL(m.RazonSocial,'Matriz / Independiente') AS Matriz, s.PorcentajeControlMatriz,
                       s.Moneda, s.CapitalSuscrito, ISNULL(s.RepresentanteLegal,'-') AS Rep, s.Estado
                FROM dbo.LegalSociedades s
                LEFT JOIN dbo.LegalSociedades m ON s.SociedadMatrizId = m.Id
                ORDER BY s.Codigo ASC", con))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                int i = 0;
                while (r.Read())
                {
                    string bg = (i++ % 2 == 1) ? "#F8FAFC" : "#FFFFFF";
                    decimal pctM = Convert.ToDecimal(r["PorcentajeControlMatriz"]);
                    string matTxt = Convert.ToString(r["Matriz"]) + (pctM > 0 ? " (" + pctM.ToString("0.##") + "%)" : "");
                    sb.Append("<tr style=\"background:").Append(bg).Append(";\">")
                      .Append("<td style=\"font-weight:bold;\">").Append(HttpUtility.HtmlEncode(r["Codigo"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["RazonSocial"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["RucTaxId"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["Pais"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["TipoSocietario"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(matTxt)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["Moneda"] + " " + Convert.ToDecimal(r["CapitalSuscrito"]).ToString("N2"))).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(r["Rep"] + " · " + r["Estado"])).Append("</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<table>");
            sb.AppendLine("<tr><td colspan=\"7\" style=\"background:#0F294A;color:#FFFFFF;font-size:11.5pt;font-weight:bold;padding:8px 10px;\">2. NOMBRAMIENTOS Y PODERES (CONTROL DE VENCIMIENTOS 90 / 60 DÍAS)</td></tr>");
            sb.AppendLine("<tr><th>Sociedad</th><th>Apoderado / Representante</th><th>Instrumento / Cargo</th><th>Notaría / Registro</th><th>Otorgamiento</th><th>Vencimiento</th><th>Estado / Tarea</th></tr>");
            using (SqlCommand cmdP = new SqlCommand(@"
                SELECT s.RazonSocial, p.Apoderado, p.TipoInstrumento, p.CargoTipoPoder, ISNULL(p.NotariaRegistro,'-') AS Notaria,
                       p.FechaOtorgamiento, p.FechaVencimiento, ISNULL(p.TareaRenovacionCodigo,'') AS Tarea, ISNULL(p.Estado,'Vigente') AS Estado
                FROM dbo.LegalPoderes p
                INNER JOIN dbo.LegalSociedades s ON p.SociedadId = s.Id
                ORDER BY CASE WHEN p.FechaVencimiento IS NULL THEN 1 ELSE 0 END, p.FechaVencimiento ASC", con))
            using (SqlDataReader rp = cmdP.ExecuteReader())
            {
                int i = 0;
                while (rp.Read())
                {
                    string bg = (i++ % 2 == 1) ? "#F8FAFC" : "#FFFFFF";
                    string fO = Convert.ToDateTime(rp["FechaOtorgamiento"]).ToString("dd/MM/yyyy");
                    string fV = rp["FechaVencimiento"] == DBNull.Value ? "Indefinido" : Convert.ToDateTime(rp["FechaVencimiento"]).ToString("dd/MM/yyyy");
                    string estDb = Convert.ToString(rp["Estado"] ?? "Vigente").Trim();
                    string estV = "Vigente";
                    if (estDb.Equals("Revocado", StringComparison.OrdinalIgnoreCase))
                    {
                        estV = "REVOCADO";
                    }
                    else if (rp["FechaVencimiento"] != DBNull.Value)
                    {
                        int d = (int)(Convert.ToDateTime(rp["FechaVencimiento"]).Date - DateTime.Today).TotalDays;
                        if (d <= 0) estV = "VENCIDO (" + Math.Abs(d) + "d)";
                        else if (d <= 60) estV = "CRÍTICO ≤ 60d (" + d + "d)";
                        else if (d <= 90) estV = "ALERTA ≤ 90d (" + d + "d)";
                        else estV = "Vigente (" + d + "d)";
                    }
                    string tar = Convert.ToString(rp["Tarea"]);
                    if (!string.IsNullOrEmpty(tar)) estV += " · " + tar;

                    sb.Append("<tr style=\"background:").Append(bg).Append(";\">")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(rp["RazonSocial"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(rp["Apoderado"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(rp["TipoInstrumento"] + " · " + rp["CargoTipoPoder"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(rp["Notaria"])).Append("</td>")
                      .Append("<td>").Append(fO).Append("</td>")
                      .Append("<td>").Append(fV).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(estV)).Append("</td></tr>");
                }
            }
            sb.AppendLine("</table>");

            sb.AppendLine("<table>");
            sb.AppendLine("<tr><td colspan=\"7\" style=\"background:#0F294A;color:#FFFFFF;font-size:11.5pt;font-weight:bold;padding:8px 10px;\">3. LIBRO DIGITAL DE ACTAS DE JUNTA</td></tr>");
            sb.AppendLine("<tr><th>N.° Acta</th><th>Sociedad</th><th>Tipo de Junta</th><th>Fecha</th><th>Quórum</th><th>Resoluciones Clave</th><th>Estado Inscripción</th></tr>");
            using (SqlCommand cmdA = new SqlCommand(@"
                SELECT a.NumeroActa, s.RazonSocial, a.TipoJunta, a.FechaJunta, a.QuorumPorcentaje,
                       ISNULL(a.ResolucionesClave,'-') AS Res, a.EstadoInscripcion
                FROM dbo.LegalActas a
                INNER JOIN dbo.LegalSociedades s ON a.SociedadId = s.Id
                ORDER BY a.FechaJunta DESC", con))
            using (SqlDataReader ra = cmdA.ExecuteReader())
            {
                int i = 0;
                while (ra.Read())
                {
                    string bg = (i++ % 2 == 1) ? "#F8FAFC" : "#FFFFFF";
                    sb.Append("<tr style=\"background:").Append(bg).Append(";\">")
                      .Append("<td style=\"font-weight:bold;\">").Append(HttpUtility.HtmlEncode(ra["NumeroActa"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(ra["RazonSocial"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(ra["TipoJunta"])).Append("</td>")
                      .Append("<td>").Append(Convert.ToDateTime(ra["FechaJunta"]).ToString("dd/MM/yyyy")).Append("</td>")
                      .Append("<td>").Append(Convert.ToDecimal(ra["QuorumPorcentaje"]).ToString("0.##") + "%").Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(ra["Res"])).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(ra["EstadoInscripcion"])).Append("</td></tr>");
                }
            }
            sb.AppendLine("</table></body></html>");
            Response.Write(sb.ToString());
            Response.End();
        }

        private static DateTime? ParseFecha(string s)
        {
            DateTime d;
            if (!string.IsNullOrWhiteSpace(s) && DateTime.TryParse(s, out d))
                return d.Date;
            return null;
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

        private static decimal DecVal(Dictionary<string, object> d, string k)
        {
            if (d == null || !d.ContainsKey(k) || d[k] == null) return 0m;
            string s = Convert.ToString(d[k]).Trim().Replace(",", ".");
            decimal v;
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0m;
        }
    }
}
