using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    internal sealed class Cliente360IndicadoresResumen
    {
        public int Conversaciones { get; set; }
        public int EventosAutomaticos { get; set; }
        public int EventosDocumentales { get; set; }
        public int CompromisosVigentes { get; set; }
        public int CompromisosVencidos { get; set; }
        public int AlertasManualesAbiertas { get; set; }
        public int AlertasAutomaticas { get; set; }
        public int PreferenciasActivas { get; set; }
        public int AlertasTotales { get { return AlertasManualesAbiertas + AlertasAutomaticas; } }
        public int CompromisosTotales { get { return CompromisosVigentes + CompromisosVencidos; } }
    }

    internal static class Cliente360ResumenService
    {
        private static string CadenaConexion()
        {
            return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        }

        internal static Cliente360IndicadoresResumen ObtenerIndicadores(int clienteId, int alertasAutomaticas = 0)
        {
            var res = new Cliente360IndicadoresResumen { AlertasAutomaticas = Math.Max(0, alertasAutomaticas) };
            if (clienteId <= 0) return res;

            bool tieneCrm, tieneServ;
            Cliente360ComunicacionesService.DetectarModulos(out tieneCrm, out tieneServ);

            using (var cn = new SqlConnection(CadenaConexion()))
            {
                cn.Open();

                bool tieneCobranza = ExisteTabla(cn, "CobranzaGestion") && ExisteTabla(cn, "CobranzaRecordatorio");
                string filtroDedup = "";
                if (tieneCrm)
                    filtroDedup += " AND NOT (a.TipoAtencion LIKE N'Interacción registrada:%' AND a.Comentario LIKE N'Oportunidad #%')";
                if (tieneServ)
                    filtroDedup += " AND NOT (a.TipoAtencion LIKE N'Interacción registrada:%' AND a.Comentario LIKE N'Seguimiento #%')";
                if (tieneCobranza)
                    filtroDedup += " AND NOT (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE N'Acción automática: Cobranza:%Gestion #%' OR a.Comentario LIKE N'Acción automática: Cobranza:%Recordatorio #%'))";

                bool tieneInteraccion = ExisteTabla(cn, "Xperticia360Interaccion");
                string exprNat = tieneInteraccion
                    ? @"CASE
                        WHEN EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion i WHERE i.AtencionId = a.Id AND i.ClienteId = a.ClienteId) THEN 'CONVERSACION'
                        WHEN a.TipoAtencion IN (N'Propuesta comercial', N'Documento firmado del cliente', N'Contrato de servicios', N'Contrato firmado', N'Formulario 104 original')
                             OR a.TipoAtencion LIKE N'Informe de Diagnóstico%'
                             OR a.TipoAtencion LIKE N'Contrato%'
                             OR a.TipoAtencion LIKE N'Propuesta%'
                             OR a.TipoAtencion LIKE N'Documento firmado%'
                             OR (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%documento%' OR a.Comentario LIKE '%archivo%' OR a.Comentario LIKE '%acta%' OR a.Comentario LIKE '%104%' OR a.Comentario LIKE '%Autorización firmada%')) THEN 'DOCUMENTO'
                        WHEN a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%correo%' OR a.Comentario LIKE '%email%' OR a.Comentario LIKE '%WhatsApp%') THEN 'CONVERSACION'
                        WHEN a.TipoAtencion = N'Actividad automática'
                             OR a.TipoAtencion LIKE N'Autorización%'
                             OR a.TipoAtencion LIKE N'Acción automática%'
                             OR a.TipoAtencion LIKE N'Gestión automática%'
                             OR a.TipoAtencion LIKE N'Liquidación%'
                             OR a.TipoAtencion LIKE N'Post-liquidación%'
                             OR a.TipoAtencion LIKE N'Notificación%'
                             OR a.TipoAtencion LIKE N'Interacción registrada:%'
                             OR a.Comentario LIKE N'Acción automática:%' THEN 'SISTEMA'
                        ELSE 'CONVERSACION'
                       END"
                    : @"CASE
                        WHEN a.TipoAtencion IN (N'Propuesta comercial', N'Documento firmado del cliente', N'Contrato de servicios', N'Contrato firmado', N'Formulario 104 original')
                             OR a.TipoAtencion LIKE N'Informe de Diagnóstico%'
                             OR a.TipoAtencion LIKE N'Contrato%'
                             OR a.TipoAtencion LIKE N'Propuesta%'
                             OR a.TipoAtencion LIKE N'Documento firmado%'
                             OR (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%documento%' OR a.Comentario LIKE '%archivo%' OR a.Comentario LIKE '%acta%' OR a.Comentario LIKE '%104%' OR a.Comentario LIKE '%Autorización firmada%')) THEN 'DOCUMENTO'
                        WHEN a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%correo%' OR a.Comentario LIKE '%email%' OR a.Comentario LIKE '%WhatsApp%') THEN 'CONVERSACION'
                        WHEN a.TipoAtencion = N'Actividad automática'
                             OR a.TipoAtencion LIKE N'Autorización%'
                             OR a.TipoAtencion LIKE N'Acción automática%'
                             OR a.TipoAtencion LIKE N'Gestión automática%'
                             OR a.TipoAtencion LIKE N'Liquidación%'
                             OR a.TipoAtencion LIKE N'Post-liquidación%'
                             OR a.TipoAtencion LIKE N'Notificación%'
                             OR a.TipoAtencion LIKE N'Interacción registrada:%'
                             OR a.Comentario LIKE N'Acción automática:%' THEN 'SISTEMA'
                        ELSE 'CONVERSACION'
                       END";

                string sqlAtenciones = @"SELECT
                    SUM(CASE WHEN Nat = 'CONVERSACION' THEN 1 ELSE 0 END) AS Conv,
                    SUM(CASE WHEN Nat = 'SISTEMA' THEN 1 ELSE 0 END) AS Sist,
                    SUM(CASE WHEN Nat = 'DOCUMENTO' THEN 1 ELSE 0 END) AS Doc
                    FROM (
                        SELECT DISTINCT a.Id, " + exprNat + @" AS Nat
                        FROM dbo.Xperticia360Atencion a
                        WHERE a.ClienteId = @cliente" + filtroDedup + @"
                    ) t;";

                using (var cmd = new SqlCommand(sqlAtenciones, cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            res.Conversaciones = rd.IsDBNull(0) ? 0 : Convert.ToInt32(rd.GetValue(0), CultureInfo.InvariantCulture);
                            res.EventosAutomaticos = rd.IsDBNull(1) ? 0 : Convert.ToInt32(rd.GetValue(1), CultureInfo.InvariantCulture);
                            res.EventosDocumentales = rd.IsDBNull(2) ? 0 : Convert.ToInt32(rd.GetValue(2), CultureInfo.InvariantCulture);
                        }
                    }
                }

                if (tieneCrm)
                {
                    using (var cmd = new SqlCommand(@"SELECT COUNT(DISTINCT c.Id)
                        FROM dbo.GTCrmInteracciones c
                        JOIN dbo.ComercialOportunidad o ON o.Id = c.IdOportunidad
                        WHERE o.ClienteId = @cliente", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        res.Conversaciones += Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                }

                if (tieneServ)
                {
                    using (var cmd = new SqlCommand(@"SELECT COUNT(DISTINCT sc.Id)
                        FROM dbo.ServicioClienteInteracciones sc
                        JOIN dbo.ServicioClienteSeguimiento s ON s.Id = sc.IdSeguimiento
                        WHERE s.ClienteId = @cliente", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        res.Conversaciones += Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                }

                if (tieneCobranza)
                {
                    string filtroNoDupGes = tieneInteraccion
                        ? " AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion ix WHERE ix.ClienteId = @cliente AND ix.OperacionId = CONVERT(uniqueidentifier, HASHBYTES('MD5', 'AspxMvc.Cobranza.CobranzaGestion:' + CONVERT(varchar(20), cg.IdGestion))))"
                        : "";
                    string filtroNoDupRec = tieneInteraccion
                        ? " AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion ix WHERE ix.ClienteId = @cliente AND ix.OperacionId = CONVERT(uniqueidentifier, HASHBYTES('MD5', 'AspxMvc.Cobranza.CobranzaRecordatorio:' + CONVERT(varchar(20), cr.IdRecordatorio))))"
                        : "";
                    using (var cmd = new SqlCommand(@"SELECT
                        (SELECT SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, '')))) IN ('WHATSAPP', 'LLAMADA', 'CORREO', 'ACUERDO', 'RECORDATORIO', 'VISITA', 'REUNION', 'MENSAJE') THEN 1 ELSE 0 END)
                         FROM dbo.CobranzaGestion cg WHERE cg.IdCliente = @cliente" + filtroNoDupGes + @")
                      + (SELECT COUNT(1) FROM dbo.CobranzaRecordatorio cr WHERE cr.IdCliente = @cliente AND ISNULL(cr.EsAutomatico, 0) = 0 AND ISNULL(cr.Descripcion, N'') LIKE N'%Gestión de Cartera%'" + filtroNoDupRec + @"),
                        (SELECT SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, '')))) IN ('WHATSAPP', 'LLAMADA', 'CORREO', 'ACUERDO', 'RECORDATORIO', 'VISITA', 'REUNION', 'MENSAJE') THEN 0 ELSE 1 END)
                         FROM dbo.CobranzaGestion cg WHERE cg.IdCliente = @cliente" + filtroNoDupGes + @")", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                res.Conversaciones += rd.IsDBNull(0) ? 0 : Convert.ToInt32(rd.GetValue(0), CultureInfo.InvariantCulture);
                                res.EventosAutomaticos += rd.IsDBNull(1) ? 0 : Convert.ToInt32(rd.GetValue(1), CultureInfo.InvariantCulture);
                            }
                        }
                    }
                }

                if (ExisteTabla(cn, "Xperticia360InteraccionTarea") && ExisteTabla(cn, "Tarea"))
                {
                    DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                    using (var cmd = new SqlCommand(@"SELECT
                        SUM(CASE WHEN t.tar_fin >= @ahora THEN 1 ELSE 0 END) AS Vigentes,
                        SUM(CASE WHEN t.tar_fin < @ahora THEN 1 ELSE 0 END) AS Vencidos
                        FROM (
                            SELECT DISTINCT tr.tar_secuencial, tr.tar_fin
                            FROM dbo.Xperticia360InteraccionTarea xt
                            JOIN dbo.Tarea tr ON tr.tar_secuencial = xt.TareaId
                            WHERE xt.ClienteId = @cliente
                              AND UPPER(LTRIM(RTRIM(ISNULL(tr.tar_estado, 'PENDIENTE')))) NOT IN ('COMPLETADA', 'CANCELADA', 'ELIMINADA')
                        ) t;", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        cmd.Parameters.Add("@ahora", SqlDbType.DateTime).Value = ahoraLocal;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                res.CompromisosVigentes = rd.IsDBNull(0) ? 0 : Convert.ToInt32(rd.GetValue(0), CultureInfo.InvariantCulture);
                                res.CompromisosVencidos = rd.IsDBNull(1) ? 0 : Convert.ToInt32(rd.GetValue(1), CultureInfo.InvariantCulture);
                            }
                        }
                    }
                }

                if (ExisteTabla(cn, "Xperticia360AlertaManual"))
                {
                    using (var cmd = new SqlCommand(@"SELECT COUNT(DISTINCT Id)
                        FROM dbo.Xperticia360AlertaManual
                        WHERE ClienteId = @cliente AND Estado IN ('ABIERTA', 'ATENDIDA')", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        res.AlertasManualesAbiertas = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                }

                if (ExisteTabla(cn, "Xperticia360Preferencia"))
                {
                    using (var cmd = new SqlCommand(@"SELECT COUNT(DISTINCT Id)
                        FROM dbo.Xperticia360Preferencia
                        WHERE ClienteId = @cliente AND Estado = 'VIGENTE'", cn))
                    {
                        cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                        res.PreferenciasActivas = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }
                }
            }

            return res;
        }

        internal static string SanearCeldaHojaCalculo(object valor)
        {
            string texto = Convert.ToString(valor, CultureInfo.InvariantCulture) ?? string.Empty;
            if (texto.Length == 0) return string.Empty;
            char primero = texto[0];
            if (primero == '=' || primero == '+' || primero == '-' || primero == '@' || primero == '\t' || primero == '\r')
                return "'" + texto;
            return texto;
        }

        private static bool ExisteTabla(SqlConnection cn, string tabla)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.' + @tabla, N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
            {
                cmd.Parameters.Add("@tabla", SqlDbType.NVarChar, 128).Value = tabla;
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            }
        }
    }
}
