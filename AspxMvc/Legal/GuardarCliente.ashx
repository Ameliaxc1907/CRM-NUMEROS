<%@ WebHandler Language="C#" Class="GuardarClienteHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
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

    public bool IsReusable { get { return false; } }
}
