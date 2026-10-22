using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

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

            // T-5.4: Retorna el interés implícito calculado con exactitud (Total - Capital)
            return totalConIntereses - capital;
        }

        /// <summary>
        /// Valida la forma de pago y la obligatoriedad del número de nota de crédito (T-5.5).
        /// </summary>
        public static string ValidarFormaPago(string formaPago, string numeroNotaCredito)
        {
            formaPago = (formaPago ?? string.Empty).Trim().ToUpperInvariant();
            if (formaPago == "NOTA_CREDITO" || formaPago == "NOTA CREDITO")
                formaPago = "NOTA DE CREDITO";

            if (Array.IndexOf(FormasPagoPermitidas, formaPago) < 0)
            {
                throw new InvalidOperationException("Forma de pago no admitida: " + formaPago);
            }

            if (formaPago == "NOTA DE CREDITO")
            {
                numeroNotaCredito = (numeroNotaCredito ?? string.Empty).Trim();
                if (numeroNotaCredito.Length < 3)
                {
                    throw new InvalidOperationException("Debe ingresar un número de nota de crédito válido (mínimo 3 caracteres).");
                }
            }

            return formaPago;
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

            numeroRes = (numeroRes ?? string.Empty).Trim();
            if (numeroRes.Length < 3 || numeroRes.Length > 100)
                throw new InvalidOperationException("Ingrese el número de resolución / contestación SRI (entre 3 y 100 caracteres).");

            if (fechaRes == DateTime.MinValue || fechaRes > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de resolución válida.");

            // Validaciones de montos y forma de pago
            decimal interes = ValidarMontosResolucion(capital, totalConIntereses, compensacion, netoRemanente);
            formaPago = ValidarFormaPago(formaPago, numeroNotaCredito);

            decimal netoCalculado = totalConIntereses - compensacion;
            string ajusteNota = string.Empty;
            if (netoRemanente != netoCalculado)
            {
                ajusteNota = string.Format(" [Ajuste justificado de neto SRI: {0:C2} vs calculado: {1:C2}]", netoRemanente, netoCalculado);
            }

            string mensajeLog = string.Format(
                "Resolución definitiva registrada manualmente. Res: {0}, Fecha: {1:yyyy-MM-dd}, Capital: {2:C2}, Total: {3:C2}, Interés: {4:C2}, Compensación: {5:C2}, Neto SRI: {6:C2}, FormaPago: {7}{8}{9}",
                numeroRes,
                fechaRes,
                capital,
                totalConIntereses,
                interes,
                compensacion,
                netoRemanente,
                formaPago,
                formaPago == "NOTA DE CREDITO" ? " (NC: " + (numeroNotaCredito ?? "").Trim() + ")" : string.Empty,
                ajusteNota);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        using (var cmd = new SqlCommand(@"
UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET nroContestacion = @numeroRes,
    fechaContestacion = @fechaRes,
    valorAprobado = @capital,
    valorAprobadoIntereses = @totalConIntereses,
    valorDeudaCompensada = @compensacion,
    valorDevolucionCompensada = @netoRemanente,
    formaPago = @formaPago,
    numeroNotaCredito = CASE WHEN @formaPago = 'NOTA DE CREDITO' THEN @numeroNotaCredito ELSE numeroNotaCredito END,
    fechaResolucionFirme = @fechaRes,
    formaPagoManual = 1,
    resolucionValidada = 1,
    estadoCrm = 'CONTESTACION',
    estadoSri = 'CONTESTACION',
    fechaActualizacion = GETDATE()
WHERE sec = @sec AND activo = 1;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje, fechaCreacion)
VALUES (@sec, 'RESOLUCION_MANUAL', @mensajeLog, GETDATE());", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@sec", sec);
                            cmd.Parameters.AddWithValue("@numeroRes", numeroRes);
                            cmd.Parameters.AddWithValue("@fechaRes", fechaRes);
                            cmd.Parameters.AddWithValue("@capital", capital);
                            cmd.Parameters.AddWithValue("@totalConIntereses", totalConIntereses);
                            cmd.Parameters.AddWithValue("@compensacion", compensacion);
                            cmd.Parameters.AddWithValue("@netoRemanente", netoRemanente);
                            cmd.Parameters.AddWithValue("@formaPago", formaPago);
                            cmd.Parameters.AddWithValue("@numeroNotaCredito", (object)(numeroNotaCredito ?? string.Empty).Trim());
                            cmd.Parameters.AddWithValue("@mensajeLog", mensajeLog.Length > 1400 ? mensajeLog.Substring(0, 1400) : mensajeLog);

                            int filas = cmd.ExecuteNonQuery();
                            if (filas == 0)
                            {
                                throw new InvalidOperationException("El trámite no fue encontrado o no está activo.");
                            }
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
