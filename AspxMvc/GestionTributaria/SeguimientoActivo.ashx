<%@ WebHandler Language="C#" Class="AspxMvc.SeguimientoActivoHandler" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc
{
    public sealed class SeguimientoActivoHandler : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            JavaScriptSerializer json = new JavaScriptSerializer();

            if (context.Session == null || context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write(json.Serialize(new { ok = false, mensaje = "Sesión no válida." }));
                return;
            }

            try
            {
                string metodo = (context.Request.HttpMethod ?? "GET").ToUpperInvariant();
                if (metodo == "GET")
                {
                    List<object> items = new List<object>();
                    using (SqlConnection cn = new SqlConnection(CadenaConexion()))
                    using (SqlCommand cmd = new SqlCommand(@"
SELECT sec,activo
FROM dbo.GTSEGUIMIENTOTRAMITES
ORDER BY sec;", cn))
                    {
                        cn.Open();
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                items.Add(new
                                {
                                    sec = Convert.ToInt32(dr["sec"], CultureInfo.InvariantCulture),
                                    activo = dr["activo"] != DBNull.Value && Convert.ToBoolean(dr["activo"], CultureInfo.InvariantCulture)
                                });
                            }
                        }
                    }

                    context.Response.Write(json.Serialize(new { ok = true, items = items }));
                    return;
                }

                if (metodo != "POST")
                {
                    context.Response.StatusCode = 405;
                    context.Response.Write(json.Serialize(new { ok = false, mensaje = "Método no permitido." }));
                    return;
                }

                int sec;
                if (!int.TryParse(context.Request.Form["sec"], out sec) || sec <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(json.Serialize(new { ok = false, mensaje = "Trámite inválido." }));
                    return;
                }

                bool nuevoActivo;
                string proceso;
                using (SqlConnection cn = new SqlConnection(CadenaConexion()))
                {
                    cn.Open();
                    using (SqlTransaction tx = cn.BeginTransaction())
                    {
                        bool activoActual;
                        using (SqlCommand leer = new SqlCommand(@"
SELECT activo
FROM dbo.GTSEGUIMIENTOTRAMITES WITH (UPDLOCK,ROWLOCK)
WHERE sec=@sec;", cn, tx))
                        {
                            leer.Parameters.AddWithValue("@sec", sec);
                            object valor = leer.ExecuteScalar();
                            if (valor == null || valor == DBNull.Value)
                            {
                                tx.Rollback();
                                context.Response.StatusCode = 404;
                                context.Response.Write(json.Serialize(new { ok = false, mensaje = "No se encontró el trámite." }));
                                return;
                            }
                            activoActual = Convert.ToBoolean(valor, CultureInfo.InvariantCulture);
                        }

                        nuevoActivo = !activoActual;
                        proceso = "TRM-" + sec.ToString("000000", CultureInfo.InvariantCulture);

                        using (SqlCommand actualizar = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET activo=@activo,fechaActualizacion=GETDATE()
WHERE sec=@sec;", cn, tx))
                        {
                            actualizar.Parameters.AddWithValue("@activo", nuevoActivo ? 1 : 0);
                            actualizar.Parameters.AddWithValue("@sec", sec);
                            actualizar.ExecuteNonQuery();
                        }

                        if (ExisteLog(cn, tx))
                        {
                            using (SqlCommand log = new SqlCommand(@"
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,fecha,tipo,mensaje)
VALUES(@sec,GETDATE(),@tipo,@mensaje);", cn, tx))
                            {
                                log.Parameters.AddWithValue("@sec", sec);
                                log.Parameters.AddWithValue("@tipo", nuevoActivo ? "REACTIVADO" : "DESACTIVADO");
                                log.Parameters.AddWithValue("@mensaje", nuevoActivo
                                    ? "Trámite reactivado manualmente. El Worker volverá a incluirlo en próximas revisiones."
                                    : "Trámite desactivado manualmente. El Worker lo ignorará hasta que sea reactivado.");
                                log.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();
                    }
                }

                context.Response.Write(json.Serialize(new
                {
                    ok = true,
                    sec = sec,
                    proceso = proceso,
                    activo = nuevoActivo,
                    mensaje = nuevoActivo
                        ? proceso + " reactivado. El Worker volverá a procesarlo."
                        : proceso + " desactivado. El Worker lo ignorará."
                }));
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                context.Response.Write(json.Serialize(new { ok = false, mensaje = "No se pudo cambiar el estado del trámite: " + ex.Message }));
            }
        }

        private static string CadenaConexion()
        {
            ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                throw new InvalidOperationException("No se encontró la cadena de conexión del CRM.");
            return cs.ConnectionString;
        }

        private static bool ExisteLog(SqlConnection cn, SqlTransaction tx)
        {
            using (SqlCommand cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG','U') IS NULL THEN 0 ELSE 1 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }
    }
}
