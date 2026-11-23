<%@ WebHandler Language="C#" Class="GuardarClienteHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarClienteHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    private static string Str(Dictionary<string, object> d, string key, string def = "")
    {
        return (d != null && d.ContainsKey(key) && d[key] != null) ? Convert.ToString(d[key]).Trim() : def;
    }

    private static int IntVal(Dictionary<string, object> d, string key)
    {
        int v = 0;
        if (d != null && d.ContainsKey(key) && d[key] != null) int.TryParse(Convert.ToString(d[key]), out v);
        return v;
    }

    private static string UsuarioActual(HttpContext ctx)
    {
        if (ctx != null && ctx.Session != null)
        {
            string u = Convert.ToString(ctx.Session["userName"] ?? ctx.Session["usuario"] ?? "").Trim();
            if (!string.IsNullOrEmpty(u)) return u;
        }
        return "Usuario Legal";
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, int? regId, string detalle)
    {
        try
        {
            string ip = ctx != null && ctx.Request != null ? (ctx.Request.UserHostAddress ?? "") : "";
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente) " +
                "VALUES (@U, 'LEGAL', @A, 'LegalClientes', @R, @D, @IP)", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@R", regId.HasValue ? (object)regId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@D", string.IsNullOrEmpty(detalle) ? (object)DBNull.Value : (detalle.Length > 300 ? detalle.Substring(0, 300) : detalle));
                cmd.Parameters.AddWithValue("@IP", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer();

        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            string accion = Str(data, "accion", "crear").ToLowerInvariant();
            int clienteId = IntVal(data, "clienteId");
            string usuario = UsuarioActual(context);

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "eliminar")
                {
                    if (clienteId <= 0) throw new InvalidOperationException("Cliente inválido.");

                    using (SqlCommand cmdRef = new SqlCommand(
                        "SELECT (SELECT COUNT(*) FROM dbo.LegalExpedientes WHERE ClienteId = @Id) + (SELECT COUNT(*) FROM dbo.LegalSolicitudes WHERE ClienteId = @Id)", con))
                    {
                        cmdRef.Parameters.AddWithValue("@Id", clienteId);
                        if (Convert.ToInt32(cmdRef.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Tiene asuntos o solicitudes asociadas; puedes editarlo y marcarlo como Inactivo.");
                    }

                    using (SqlCommand cmdDel = new SqlCommand("DELETE FROM dbo.LegalClientes WHERE ClienteId = @Id", con))
                    {
                        cmdDel.Parameters.AddWithValue("@Id", clienteId);
                        if (cmdDel.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("No se encontró el cliente.");
                    }

                    RegistrarAuditoria(con, context, usuario, "ELIMINAR", clienteId, "Eliminación de cliente");
                    context.Response.Write(js.Serialize(new { success = true, clienteId = clienteId }));
                    return;
                }

                string nombre = Str(data, "nombre");
                if (string.IsNullOrWhiteSpace(nombre))
                    throw new InvalidOperationException("El nombre o razón social es obligatorio.");

                string ident = Str(data, "identificacion");
                string tipo = Str(data, "tipo", "EMPRESA").ToUpperInvariant();
                if (tipo != "EMPRESA" && tipo != "PERSONA") tipo = "EMPRESA";
                int paisId = IntVal(data, "paisId");
                string email = Str(data, "email");
                string telefono = Str(data, "telefono");
                string direccion = Str(data, "direccion");
                bool activo = data == null || !data.ContainsKey("activo") || data["activo"] == null || Convert.ToBoolean(data["activo"]);

                ValidarDatosCliente(con, nombre, ident, tipo, paisId, email, telefono);

                if (accion == "editar")
                {
                    if (clienteId <= 0) throw new InvalidOperationException("Cliente inválido.");

                    using (SqlCommand cmdUpd = new SqlCommand(@"
                        UPDATE dbo.LegalClientes
                        SET NombreRazonSocial = @Nom, Identificacion = @Idn, TipoCliente = @Tip,
                            PaisId = @Pais, Email = @Eml, Telefono = @Tel, Direccion = @Dir, Activo = @Act
                        WHERE ClienteId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@Nom", nombre);
                        cmdUpd.Parameters.AddWithValue("@Idn", string.IsNullOrEmpty(ident) ? (object)DBNull.Value : ident);
                        cmdUpd.Parameters.AddWithValue("@Tip", tipo);
                        cmdUpd.Parameters.AddWithValue("@Pais", paisId > 0 ? (object)paisId : DBNull.Value);
                        cmdUpd.Parameters.AddWithValue("@Eml", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                        cmdUpd.Parameters.AddWithValue("@Tel", string.IsNullOrEmpty(telefono) ? (object)DBNull.Value : telefono);
                        cmdUpd.Parameters.AddWithValue("@Dir", string.IsNullOrEmpty(direccion) ? (object)DBNull.Value : direccion);
                        cmdUpd.Parameters.AddWithValue("@Act", activo);
                        cmdUpd.Parameters.AddWithValue("@Id", clienteId);
                        if (cmdUpd.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("No se encontró el cliente.");
                    }

                    RegistrarAuditoria(con, context, usuario, "EDITAR", clienteId, nombre);
                    context.Response.Write(js.Serialize(new { success = true, clienteId = clienteId }));
                    return;
                }

                // crear
                using (SqlCommand cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.LegalClientes
                        (NombreRazonSocial, Identificacion, TipoCliente, PaisId, Email, Telefono, Direccion, Activo)
                    VALUES
                        (@Nom, @Idn, @Tip, @Pais, @Eml, @Tel, @Dir, @Act);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Nom", nombre);
                    cmdIns.Parameters.AddWithValue("@Idn", string.IsNullOrEmpty(ident) ? (object)DBNull.Value : ident);
                    cmdIns.Parameters.AddWithValue("@Tip", tipo);
                    cmdIns.Parameters.AddWithValue("@Pais", paisId > 0 ? (object)paisId : DBNull.Value);
                    cmdIns.Parameters.AddWithValue("@Eml", string.IsNullOrEmpty(email) ? (object)DBNull.Value : email);
                    cmdIns.Parameters.AddWithValue("@Tel", string.IsNullOrEmpty(telefono) ? (object)DBNull.Value : telefono);
                    cmdIns.Parameters.AddWithValue("@Dir", string.IsNullOrEmpty(direccion) ? (object)DBNull.Value : direccion);
                    cmdIns.Parameters.AddWithValue("@Act", activo);
                    clienteId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                RegistrarAuditoria(con, context, usuario, "CREAR", clienteId, nombre);
                context.Response.Write(js.Serialize(new { success = true, clienteId = clienteId }));
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la solicitud." }));
        }
    }

    private static bool EsCedulaEcuadorValida(string ced)
    {
        if (!Regex.IsMatch(ced ?? "", @"^\d{10}$")) return false;
        int prov = int.Parse(ced.Substring(0, 2));
        if (!((prov >= 1 && prov <= 24) || prov == 30)) return false;
        int d3 = ced[2] - '0';
        if (d3 >= 6) return false;
        int[] coef = { 2, 1, 2, 1, 2, 1, 2, 1, 2 };
        int sum = 0;
        for (int i = 0; i < 9; i++)
        {
            int p = (ced[i] - '0') * coef[i];
            if (p >= 10) p -= 9;
            sum += p;
        }
        int verif = (10 - (sum % 10)) % 10;
        return verif == (ced[9] - '0');
    }

    private static bool EsRucEcuadorValido(string ruc, bool soloNatural)
    {
        if (!Regex.IsMatch(ruc ?? "", @"^\d{13}$")) return false;
        if (!ruc.EndsWith("001", StringComparison.Ordinal)) return false;
        int prov = int.Parse(ruc.Substring(0, 2));
        if (!((prov >= 1 && prov <= 24) || prov == 30)) return false;
        int d3 = ruc[2] - '0';
        if (d3 < 6) return EsCedulaEcuadorValida(ruc.Substring(0, 10));
        if (soloNatural) return false;
        if (d3 == 9)
        {
            int[] c9 = { 4, 3, 2, 7, 6, 5, 4, 3, 2 };
            int s9 = 0;
            for (int i = 0; i < 9; i++) s9 += (ruc[i] - '0') * c9[i];
            int r9 = s9 % 11;
            int v9 = r9 == 0 ? 0 : 11 - r9;
            return v9 < 10 && v9 == (ruc[9] - '0');
        }
        if (d3 == 6)
        {
            int[] c6 = { 3, 2, 7, 6, 5, 4, 3, 2 };
            int s6 = 0;
            for (int i = 0; i < 8; i++) s6 += (ruc[i] - '0') * c6[i];
            int r6 = s6 % 11;
            int v6 = r6 == 0 ? 0 : 11 - r6;
            return v6 < 10 && v6 == (ruc[8] - '0');
        }
        return false;
    }

    private static void ValidarDatosCliente(SqlConnection con, string nombre, string ident, string tipo, int paisId, string email, string telefono)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new InvalidOperationException("El nombre o razón social es obligatorio.");

        string paisNombre = "";
        if (paisId > 0)
        {
            using (SqlCommand cmdP = new SqlCommand("SELECT TOP 1 Nombre FROM dbo.LegalPaises WHERE PaisId = @P", con))
            {
                cmdP.Parameters.AddWithValue("@P", paisId);
                object o = cmdP.ExecuteScalar();
                if (o != null && o != DBNull.Value) paisNombre = Convert.ToString(o).Trim();
            }
        }

        bool esEcuador = paisNombre.Equals("Ecuador", StringComparison.OrdinalIgnoreCase);
        if (esEcuador)
        {
            if (tipo == "EMPRESA")
            {
                if (!EsRucEcuadorValido(ident, false))
                    throw new InvalidOperationException("Para Ecuador (Empresa), el RUC debe tener 13 dígitos válidos, terminar en 001 y cumplir el dígito verificador.");
            }
            else
            {
                if (!(EsCedulaEcuadorValida(ident) || EsRucEcuadorValido(ident, true)))
                    throw new InvalidOperationException("Para Ecuador (Persona), ingresa una cédula válida de 10 dígitos o un RUC persona natural de 13 dígitos.");
            }
        }
        else
        {
            if (!Regex.IsMatch(ident ?? "", @"^[A-Za-z0-9-]{5,20}$"))
                throw new InvalidOperationException("Para clientes internacionales, la identificación debe tener entre 5 y 20 caracteres alfanuméricos o guiones.");
        }

        if (!string.IsNullOrEmpty(telefono) && !Regex.IsMatch(telefono, @"^\+?[0-9\s-]{6,25}$"))
            throw new InvalidOperationException("El teléfono solo puede contener dígitos, espacios, guiones y un '+' inicial.");

        if (!string.IsNullOrEmpty(email) && !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            throw new InvalidOperationException("El correo electrónico no tiene un formato válido.");
    }

    public bool IsReusable { get { return false; } }
}
