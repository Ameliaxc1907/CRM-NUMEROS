using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio de registro y validación de Resoluciones Definitivas del SRI y diferenciación de saldos (Fase 5).
    /// </summary>
    public static class ResolucionDefinitivaService
    {
        public static string CadenaConexion
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            }
        }

        public static readonly string[] FormasPagoPermitidas = new[]
        {
            "BANCO",
            "NOTA DE CREDITO",
            "NO APLICA"
        };

        public static decimal LeerMontoResolucion(string texto)
        {
            return OrdenesDevolucionesGestionService.Importe(texto, true);
        }

        public static void ValidarRegistroResolucion(bool resolucionValidada, bool liquidacionExistente)
        {
            if (resolucionValidada)
                throw new InvalidOperationException("La resolución ya está validada. No puede regrabarse; solicite revisión del expediente.");
            if (liquidacionExistente)
                throw new InvalidOperationException("Existe una liquidación asociada. No puede modificar la resolución; solicite revisión del expediente.");
        }

        private static void ExigirResolucionEditable(SqlConnection cn, SqlTransaction tx, int sec)
        {
            bool validada;
            using (var estado = new SqlCommand(@"
SELECT ISNULL(resolucionValidada, 0)
FROM dbo.GTSEGUIMIENTOTRAMITES WITH (UPDLOCK, HOLDLOCK)
WHERE sec=@sec;", cn, tx))
            {
                estado.Parameters.AddWithValue("@sec", sec);
                object valor = estado.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    throw new InvalidOperationException("El trámite no existe.");
                validada = Convert.ToBoolean(valor);
            }
            using (var liquidacion = new SqlCommand(@"
IF OBJECT_ID('dbo.GTLiquidacionDevolucion', 'U') IS NULL
    SELECT CAST(0 AS bit);
ELSE
    SELECT CAST(CASE WHEN EXISTS
    (
        SELECT 1 FROM dbo.GTLiquidacionDevolucion l WITH (UPDLOCK, HOLDLOCK)
        WHERE l.TramiteId=@sec OR l.OrdenId IN
        (
            SELECT orden.Id FROM dbo.GTORDENESDEVOLUCIONES orden
            JOIN dbo.AnalisisOportunidadTramite oportunidad ON oportunidad.VentaId=orden.VentaId
            JOIN dbo.GTSEGUIMIENTOTRAMITES seguimiento ON seguimiento.idOportunidad=oportunidad.Id
            WHERE seguimiento.sec=@sec
        )
    ) THEN 1 ELSE 0 END AS bit);", cn, tx))
            {
                liquidacion.Parameters.AddWithValue("@sec", sec);
                ValidarRegistroResolucion(validada, Convert.ToBoolean(liquidacion.ExecuteScalar()));
            }
        }

        public sealed class ResolucionFinanciera
        {
            public int Id { get; set; }
            public int TramiteId { get; set; }
            public string NumeroTramite { get; set; }
            public int OrdenId { get; set; }
            public int VentaId { get; set; }
            public string NumeroResolucion { get; set; }
            public DateTime FechaResolucion { get; set; }
            public decimal Capital { get; set; }
            public decimal TotalConIntereses { get; set; }
            public decimal CompensacionSri { get; set; }
            public decimal NetoSri { get; set; }
            public string FormaPago { get; set; }
            public string NumeroNotaCredito { get; set; }
            public string Cliente { get; set; }
            public string Identificacion { get; set; }
        }

        internal static void ExigirEstructuraFinanciera(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(@"
SELECT CASE WHEN OBJECT_ID('dbo.GTResolucionFinancieraValidada','U') IS NOT NULL
 AND OBJECT_ID('dbo.GTLiquidacionDevolucionDocumento','U') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','ResolucionValidadaId') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','HuellaFinanciera') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','HojaLiquidacionDocumentoId') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','AceptacionFirmadaDocumentoId') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','EvidenciaEndosoDocumentoId') IS NOT NULL THEN 1 ELSE 0 END;", cn, tx))
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("Falta la estructura financiera. Solicite al DBA revisar db/20261023_004_resolucion_financiera_documentos_liquidacion.sql.");
        }

        public static void ValidarCoincidenciaFinanciera(ResolucionFinanciera validada, ResolucionFinanciera operativa)
        {
            if (validada == null || operativa == null || validada.TramiteId != operativa.TramiteId
                || validada.OrdenId != operativa.OrdenId || validada.VentaId != operativa.VentaId
                || !string.Equals(validada.NumeroResolucion, operativa.NumeroResolucion, StringComparison.Ordinal)
                || validada.FechaResolucion != operativa.FechaResolucion || validada.Capital != operativa.Capital
                || validada.TotalConIntereses != operativa.TotalConIntereses || validada.CompensacionSri != operativa.CompensacionSri
                || validada.NetoSri != operativa.NetoSri || validada.FormaPago != operativa.FormaPago
                || (validada.NumeroNotaCredito ?? "") != (operativa.NumeroNotaCredito ?? ""))
                throw new InvalidOperationException("El seguimiento operativo difiere de la resolución financiera validada. Se bloquea el avance; solicite revisión manual.");
        }

        public static ResolucionFinanciera ObtenerResolucionFinanciera(int tramiteId, int usuario)
        {
            if (tramiteId <= 0 || usuario <= 0) throw new InvalidOperationException("Trámite o usuario no válido.");
            DevolucionDocumentalService.VerificarPermisoValidacion(usuario);
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    var resultado = ObtenerResolucionFinanciera(cn, tx, tramiteId);
                    tx.Commit();
                    return resultado;
                }
            }
        }

        internal static ResolucionFinanciera ObtenerResolucionFinanciera(SqlConnection cn, SqlTransaction tx, int tramiteId)
        {
            ExigirEstructuraFinanciera(cn, tx);
            using (var cmd = new SqlCommand(@"
SELECT s.*, g.nroContestacion AS NumeroOperativo, g.fechaContestacion AS FechaOperativa,
 g.valorAprobado AS CapitalOperativo, g.valorAprobadoIntereses AS TotalOperativo,
 g.valorDeudaCompensada AS CompensacionOperativa, g.valorDevolucionCompensada AS NetoOperativo,
 g.formaPago AS FormaOperativa, g.numeroNotaCredito AS NotaOperativa,
 g.activo, g.resolucionValidada, g.estadoCrm, g.estadoSri, g.tramiteNum AS NumeroTramite,
 o.VentaId AS VentaOperativa, od.Id AS OrdenOperativa, od.Estado AS EstadoOrden,
 gestion.Etapa,gestion.Departamento, ISNULL(v.estadoEliminado,'NO') AS VentaEliminada, v.estado AS EstadoVenta,
 g.nombreRazonSocial AS Cliente, c.numeroIdentificacion AS Identificacion
FROM dbo.GTSEGUIMIENTOTRAMITES g WITH (UPDLOCK,HOLDLOCK)
LEFT JOIN dbo.GTResolucionFinancieraValidada s ON s.TramiteId=g.sec
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
LEFT JOIN dbo.GTCLIENTESSERVICIOS v WITH(HOLDLOCK) ON v.sec=o.VentaId
OUTER APPLY (SELECT TOP 1 Id,Estado FROM dbo.GTORDENESDEVOLUCIONES WITH(HOLDLOCK) WHERE VentaId=o.VentaId ORDER BY Id DESC) od
LEFT JOIN dbo.GTOrdenDevolucionGestion gestion WITH(HOLDLOCK) ON gestion.OrdenId=od.Id
LEFT JOIN dbo.CLIENTES c ON c.codCliente=v.idCliente
WHERE g.sec=@id;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", tramiteId);
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read() || dr["Id"] == DBNull.Value)
                        throw new InvalidOperationException("No existe una instantánea financiera validada. No se completan resoluciones históricas automáticamente; solicite revisión manual.");
                    if (!Convert.ToBoolean(dr["activo"]) || !Convert.ToBoolean(dr["resolucionValidada"])
                        || Convert.ToString(dr["estadoCrm"]) == "FINALIZADO"
                        || (Convert.ToString(dr["estadoCrm"]) != "CONTESTACION" && Convert.ToString(dr["estadoSri"]) != "CONTESTACION")
                        || Convert.ToString(dr["EstadoOrden"]) == "CANCELAR" || Convert.ToString(dr["EstadoOrden"]) == "FINALIZADO"
                        || (Convert.ToString(dr["Etapa"]) != "EN_SEGUIMIENTO" && Convert.ToString(dr["Etapa"]) != "EN_NEGOCIACION")
                        || Convert.ToString(dr["Departamento"]) != "ANALISIS"
                        || Convert.ToString(dr["VentaEliminada"]) == "SI"
                        || Convert.ToString(dr["EstadoVenta"]) == "ELIMINADO" || Convert.ToString(dr["EstadoVenta"]) == "COTIZACION")
                        throw new InvalidOperationException("El trámite o la orden no están habilitados para liquidar.");
                    var financiera = new ResolucionFinanciera
                    {
                        Id=Convert.ToInt32(dr["Id"]), TramiteId=tramiteId, NumeroTramite=Convert.ToString(dr["NumeroTramite"]),
                        OrdenId=dr["OrdenId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["OrdenId"]),
                        VentaId=dr["VentaId"] == DBNull.Value ? 0 : Convert.ToInt32(dr["VentaId"]),
                        NumeroResolucion=Convert.ToString(dr["NumeroResolucion"]), FechaResolucion=Convert.ToDateTime(dr["FechaResolucion"]),
                        Capital=Convert.ToDecimal(dr["Capital"]), TotalConIntereses=Convert.ToDecimal(dr["TotalConIntereses"]),
                        CompensacionSri=Convert.ToDecimal(dr["CompensacionSri"]), NetoSri=Convert.ToDecimal(dr["NetoSri"]),
                        FormaPago=Convert.ToString(dr["FormaPago"]), NumeroNotaCredito=Convert.ToString(dr["NumeroNotaCredito"]),
                        Cliente=Convert.ToString(dr["Cliente"]), Identificacion=Convert.ToString(dr["Identificacion"])
                    };
                    foreach (string columna in new[] { "FechaOperativa", "CapitalOperativo", "TotalOperativo", "CompensacionOperativa", "NetoOperativo" })
                        if (dr[columna] == DBNull.Value)
                            throw new InvalidOperationException("El seguimiento contiene importes o fechas incompletos. Solicite revisión manual.");
                    var operativa = new ResolucionFinanciera
                    {
                        TramiteId=tramiteId, OrdenId=dr["OrdenOperativa"] == DBNull.Value ? 0 : Convert.ToInt32(dr["OrdenOperativa"]),
                        VentaId=dr["VentaOperativa"] == DBNull.Value ? 0 : Convert.ToInt32(dr["VentaOperativa"]),
                        NumeroResolucion=Convert.ToString(dr["NumeroOperativo"]), FechaResolucion=Convert.ToDateTime(dr["FechaOperativa"]),
                        Capital=Convert.ToDecimal(dr["CapitalOperativo"]), TotalConIntereses=Convert.ToDecimal(dr["TotalOperativo"]),
                        CompensacionSri=Convert.ToDecimal(dr["CompensacionOperativa"]), NetoSri=Convert.ToDecimal(dr["NetoOperativo"]),
                        FormaPago=Convert.ToString(dr["FormaOperativa"]), NumeroNotaCredito=Convert.ToString(dr["NotaOperativa"])
                    };
                    ValidarCoincidenciaFinanciera(financiera, operativa);
                    ValidarMontosResolucion(financiera.Capital, financiera.TotalConIntereses, financiera.CompensacionSri, financiera.NetoSri);
                    ValidarFormaPago(financiera.FormaPago, financiera.NumeroNotaCredito);
                    if (dr.Read()) throw new InvalidOperationException("Hay más de una instantánea para el trámite. Solicite revisión manual.");
                    return financiera;
                }
            }
        }

        /// <summary>
        /// Valida las reglas matemáticas y de consistencia tributaria de los montos de la resolución (T-5.1 a T-5.4).
        /// </summary>
        public static decimal ValidarMontosResolucion(decimal capital, decimal totalConIntereses, decimal compensacion, decimal netoRemanente)
        {
            // T-5.1: Capital negativo bloqueado
            if (capital < 0)
            {
                throw new InvalidOperationException("El valor de capital aprobado no puede ser negativo.");
            }

            // T-5.2: Total < Capital bloqueado con mensaje explícito documentado
            if (totalConIntereses < capital)
            {
                throw new InvalidOperationException("El valor total con intereses no puede ser inferior al capital aprobado.");
            }

            // T-5.3: Compensación negativa o superior al total bloqueada con mensaje explícito
            if (compensacion < 0)
            {
                throw new InvalidOperationException("El valor de deuda compensada no puede ser negativo.");
            }

            if (compensacion > totalConIntereses)
            {
                throw new InvalidOperationException("La deuda compensada no puede superar el total liquidado por el SRI.");
            }

            if (netoRemanente < 0)
            {
                throw new InvalidOperationException("El valor neto devuelto no puede ser negativo.");
            }

            foreach (decimal monto in new[] { capital, totalConIntereses, compensacion, netoRemanente })
                LeerMontoResolucion(monto.ToString(CultureInfo.InvariantCulture));

            // T-5.4: Retorna el interés implícito calculado con exactitud (Total - Capital)
            return totalConIntereses - capital;
        }

        /// <summary>
        /// Valida la forma de pago y la obligatoriedad del número de nota de crédito (T-5.5).
        /// </summary>
        public static string ValidarFormaPago(string formaPago, string numeroNotaCredito)
        {
            formaPago = NormalizarFormaPago(formaPago);

            if (formaPago == "NOTA DE CREDITO")
            {
                numeroNotaCredito = (numeroNotaCredito ?? string.Empty).Trim();
                if (numeroNotaCredito.Length < 3)
                {
                    throw new InvalidOperationException("Debe ingresar un número de nota de crédito válido (mínimo 3 caracteres).");
                }
                if (numeroNotaCredito.Length > 100)
                    throw new InvalidOperationException("El número de nota de crédito admite hasta 100 caracteres.");
            }

            return formaPago;
        }

        private static string NormalizarFormaPago(string formaPago)
        {
            formaPago = (formaPago ?? string.Empty).Trim().ToUpperInvariant();
            if (formaPago == "NOTA_CREDITO" || formaPago == "NOTA CREDITO")
                formaPago = "NOTA DE CREDITO";
            if (Array.IndexOf(FormasPagoPermitidas, formaPago) < 0)
                throw new InvalidOperationException("Forma de pago no admitida: " + formaPago);
            return formaPago;
        }

        public static void ActualizarFormaPagoProvisional(int sec, string formaPago, int usuario)
        {
            if (sec <= 0 || usuario <= 0)
                throw new InvalidOperationException("Trámite o usuario no válido.");
            formaPago = NormalizarFormaPago(formaPago);
            DevolucionDocumentalService.VerificarPermisoValidacion(usuario);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    ExigirResolucionEditable(cn, tx, sec);
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET formaPago=@formaPago,formaPagoManual=1,fechaActualizacion=GETDATE()
WHERE sec=@sec AND activo=1 AND estadoCrm<>'FINALIZADO' AND ISNULL(resolucionValidada,0)=0;
IF @@ROWCOUNT <> 1
    THROW 51106, 'El trámite está cerrado o su resolución ya está validada. Actualice la forma de pago desde Resolución Definitiva SRI.', 1;
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@sec,'FORMA_PAGO',@mensaje);", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sec", sec);
                        cmd.Parameters.AddWithValue("@formaPago", formaPago);
                        cmd.Parameters.AddWithValue("@mensaje", "Forma de pago provisional actualizada por usuario " + usuario + " a " + formaPago + ".");
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// Registra la resolución definitiva SRI en GTSEGUIMIENTOTRAMITES y realiza la transición a CONTESTACION (T-5.6 a T-5.8).
        /// </summary>
        public static void RegistrarResolucionDefinitiva(
            int sec,
            string numeroRes,
            DateTime fechaRes,
            decimal capital,
            decimal totalConIntereses,
            decimal compensacion,
            decimal netoRemanente,
            string formaPago,
            string numeroNotaCredito,
            int usuario)
        {
            if (sec <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");
            if (usuario <= 0)
                throw new InvalidOperationException("Usuario no válido para registrar la resolución.");

            numeroRes = (numeroRes ?? string.Empty).Trim();
            if (numeroRes.Length < 3 || numeroRes.Length > 100)
                throw new InvalidOperationException("Ingrese el número de resolución / contestación SRI (entre 3 y 100 caracteres).");

            if (fechaRes < new DateTime(1753,1,1) || fechaRes > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de resolución válida.");

            // Validaciones de montos y forma de pago
            decimal interes = ValidarMontosResolucion(capital, totalConIntereses, compensacion, netoRemanente);
            formaPago = ValidarFormaPago(formaPago, numeroNotaCredito);

            decimal netoCalculado = totalConIntereses - compensacion;
            string ajusteNota = string.Empty;
            if (netoRemanente != netoCalculado)
            {
                ajusteNota = string.Format(" [Diferencia de neto SRI informado: {0:C2} vs calculado: {1:C2}]", netoRemanente, netoCalculado);
            }

            string mensajeLog = string.Format(
                "Resolución definitiva registrada manualmente por usuario {10}. Res: {0}, Fecha: {1:yyyy-MM-dd}, Capital: {2:C2}, Total: {3:C2}, Interés: {4:C2}, Compensación: {5:C2}, Neto SRI: {6:C2}, FormaPago: {7}{8}{9}",
                numeroRes,
                fechaRes,
                capital,
                totalConIntereses,
                interes,
                compensacion,
                netoRemanente,
                formaPago,
                formaPago == "NOTA DE CREDITO" ? " (NC: " + (numeroNotaCredito ?? "").Trim() + ")" : string.Empty,
                ajusteNota,
                usuario);

            // Seguimiento es atendido por los mismos perfiles de Análisis y Administración.
            DevolucionDocumentalService.VerificarPermisoValidacion(usuario);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    ExigirEstructuraFinanciera(cn, tx);
                    ExigirResolucionEditable(cn, tx, sec);

                    using (var cmd = new SqlCommand(@"
SET NOCOUNT ON;
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroContestacion = @numeroRes,
    fechaContestacion = @fechaRes,
    valorAprobado = @capital,
    valorAprobadoIntereses = @totalConIntereses,
    valorDeudaCompensada = @compensacion,
    valorDevolucionCompensada = @netoRemanente,
    formaPago = @formaPago,
    numeroNotaCredito = CASE WHEN @formaPago = 'NOTA DE CREDITO' THEN @numeroNotaCredito ELSE NULL END,
    fechaResolucionFirme = @fechaRes,
    formaPagoManual = 1,
    resolucionValidada = 1,
    estadoCrm = 'CONTESTACION',
    estadoSri = 'CONTESTACION',
    fechaActualizacion = GETDATE()
WHERE sec = @sec AND activo = 1 AND ISNULL(estadoCrm, '') <> 'FINALIZADO'
  AND ISNULL(resolucionValidada, 0) = 0
  AND NOT EXISTS
  (
      SELECT 1
      FROM dbo.AnalisisOportunidadTramite oportunidad
      JOIN dbo.GTORDENESDEVOLUCIONES orden ON orden.VentaId = oportunidad.VentaId
      LEFT JOIN dbo.GTOrdenDevolucionGestion gestion ON gestion.OrdenId = orden.Id
      WHERE oportunidad.Id = GTSEGUIMIENTOTRAMITES.idOportunidad
        AND (orden.Estado IN ('CANCELAR', 'FINALIZADO')
             OR (gestion.OrdenId IS NOT NULL AND gestion.Etapa NOT IN ('EN_SEGUIMIENTO','EN_NEGOCIACION')))
  );

IF @@ROWCOUNT <> 1
    THROW 51105, 'El trámite no existe, no está activo o la orden no está en Seguimiento.', 1;

INSERT INTO dbo.GTResolucionFinancieraValidada
 (TramiteId,OrdenId,VentaId,NumeroResolucion,FechaResolucion,Capital,TotalConIntereses,
  CompensacionSri,NetoSri,FormaPago,NumeroNotaCredito,UsuarioValido)
SELECT g.sec,orden.Id,o.VentaId,@numeroRes,@fechaRes,@capital,@totalConIntereses,
 @compensacion,@netoRemanente,@formaPago,CASE WHEN @formaPago='NOTA DE CREDITO' THEN @numeroNotaCredito ELSE NULL END,@usuario
FROM dbo.GTSEGUIMIENTOTRAMITES g
LEFT JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
OUTER APPLY (SELECT TOP 1 Id FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=o.VentaId ORDER BY Id DESC) orden
WHERE g.sec=@sec;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje)
VALUES (@sec, 'RESOLUCION_MANUAL', @mensajeLog);", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@sec", sec);
                        cmd.Parameters.AddWithValue("@usuario", usuario);
                        cmd.Parameters.AddWithValue("@numeroRes", numeroRes);
                        cmd.Parameters.AddWithValue("@fechaRes", fechaRes);
                        cmd.Parameters.AddWithValue("@capital", capital);
                        cmd.Parameters.AddWithValue("@totalConIntereses", totalConIntereses);
                        cmd.Parameters.AddWithValue("@compensacion", compensacion);
                        cmd.Parameters.AddWithValue("@netoRemanente", netoRemanente);
                        cmd.Parameters.AddWithValue("@formaPago", formaPago);
                        cmd.Parameters.AddWithValue("@numeroNotaCredito", (numeroNotaCredito ?? string.Empty).Trim());
                        cmd.Parameters.AddWithValue("@mensajeLog", mensajeLog.Length > 1400 ? mensajeLog.Substring(0, 1400) : mensajeLog);

                        cmd.ExecuteNonQuery();
                    }

                    using (var ruta = new SqlCommand("EXEC dbo.GTResolverRutaReclamo @SeguimientoId=@sec,@UsuarioId=@usuario;", cn, tx))
                    {
                        ruta.Parameters.AddWithValue("@sec", sec);
                        ruta.Parameters.AddWithValue("@usuario", usuario);
                        ruta.ExecuteNonQuery();
                    }
                    // Dispose revierte la transacción si falla el UPDATE o la bitácora.
                    tx.Commit();
                }
            }
        }
    }
}
