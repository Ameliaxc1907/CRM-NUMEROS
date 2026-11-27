using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    public static class ComunicacionResolucionSriService
    {
        internal const string OrigenAviso = "SRI_RESOLUCION";

        private const string EstadoSql = @"
SELECT r.*, c.FechaEmision, c.Informe, c.FechaInforme,
       CASE WHEN c.AsesorResultadoId=r.VendedorId THEN c.FechaAvisoResultado END AS FechaAvisoResultado,
       CASE WHEN c.AsesorInformeId=r.VendedorId THEN c.FechaAvisoInforme END AS FechaAvisoInforme,
       c.FechaAvisoCliente,
       COALESCE(r.Compensacion, c.CompensacionAnterior) AS CompensacionConfirmada,
       COALESCE(r.Neto, c.NetoAnterior) AS NetoConfirmado
FROM dbo.GTResolucionesSriEmpresas r
LEFT JOIN dbo.GTComunicacionResolucionSri c ON c.VentaId=r.VentaId AND c.Numero=r.Numero ";

        private static DateTime AhoraEcuador { get { return DateTime.UtcNow.AddHours(-5); } }

        public static bool PuedeGestionar(int usuario)
        {
            using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
            using (var cmd = new SqlCommand("SELECT tipoUsuario FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A';", cn))
            {
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cn.Open();
                var perfil = cmd.ExecuteScalar();
                return perfil != null && perfil != DBNull.Value
                    && DevolucionDocumentalService.EsPerfilAutorizadoValidacion(Convert.ToInt32(perfil));
            }
        }

        public static DataTable Listar(int usuario, bool gestionar, string buscar, int? venta, int pagina)
        {
            using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
            using (var cmd = new SqlCommand(EstadoSql + @"
WHERE (@gestionar=1 OR r.VendedorId=@usuario)
  AND (@venta IS NULL OR r.VentaId=@venta)
  AND (@buscar=N'' OR r.Cliente LIKE @patron OR r.Numero LIKE @patron OR r.Tramite LIKE @patron)
ORDER BY CASE WHEN c.FechaAvisoResultado IS NULL OR c.FechaEmision IS NULL OR r.VendedorId IS NULL
    OR c.AsesorResultadoId<>r.VendedorId
    OR (r.Solicitado IS NOT NULL AND (r.Capital<r.Solicitado OR COALESCE(r.Neto,c.NetoAnterior)<r.Solicitado)
        AND (c.FechaAvisoInforme IS NULL OR c.AsesorInformeId<>r.VendedorId))
    OR COALESCE(r.Neto,c.NetoAnterior) IS NULL THEN 0 ELSE 1 END,
    r.VentaId DESC, r.Numero
OFFSET @offset ROWS FETCH NEXT 26 ROWS ONLY;", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cmd.Parameters.Add("@gestionar", SqlDbType.Bit).Value = gestionar;
                cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)venta ?? DBNull.Value;
                cmd.Parameters.Add("@buscar", SqlDbType.NVarChar, 150).Value = buscar;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 152).Value = "%" + buscar + "%";
                cmd.Parameters.Add("@offset", SqlDbType.Int).Value = pagina * 25;
                var tabla = new DataTable();
                da.Fill(tabla);
                AgregarEstado(tabla);
                return tabla;
            }
        }

        public static DataRow Cargar(int usuario, bool gestionar, int venta, string numero, bool conPlazo = true)
        {
            using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
            using (var cmd = new SqlCommand(EstadoSql + @"
WHERE r.VentaId=@venta AND r.Numero=@numero AND (@gestionar=1 OR r.VendedorId=@usuario);", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                ParametrosClave(cmd, venta, numero);
                cmd.Parameters.Add("@gestionar", SqlDbType.Bit).Value = gestionar;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                var tabla = new DataTable();
                da.Fill(tabla);
                if (tabla.Rows.Count == 0)
                    throw new InvalidOperationException("La resolución no está disponible para su usuario.");
                if (conPlazo) AgregarEstado(tabla);
                return tabla.Rows[0];
            }
        }

        private static void AgregarEstado(DataTable tabla)
        {
            tabla.Columns.Add("Vence", typeof(DateTime));
            tabla.Columns.Add("EstadoPlazo", typeof(string));
            tabla.Columns.Add("EstadoInforme", typeof(string));
            var fechas = new List<DateTime>();
            foreach (DataRow fila in tabla.Rows)
                if (!fila.IsNull("FechaEmision")) fechas.Add((DateTime)fila["FechaEmision"]);
            fechas.Sort();

            var feriados = new HashSet<DateTime>();
            bool calendarioDisponible = true;
            if (fechas.Count > 0)
            {
                try
                {
                    string cadena = ConfigurationManager.ConnectionStrings["CalendarioLegalConnectionString"]?.ConnectionString
                        ?? Legal.Calendario.CadenaConexionLegal;
                    using (var cn = new SqlConnection(cadena))
                    using (var cmd = new SqlCommand(@"SELECT FechaFeriado FROM dbo.Legal_FeriadosPais
WHERE CodigoPais='EC' AND Activo=1 AND FechaFeriado>@desde;", cn))
                    {
                        cmd.Parameters.Add("@desde", SqlDbType.Date).Value = fechas[0];
                        cn.Open();
                        using (var reader = cmd.ExecuteReader())
                            while (reader.Read()) feriados.Add(reader.GetDateTime(0).Date);
                    }
                }
                catch (SqlException ex)
                {
                    calendarioDisponible = false;
                    Trace.TraceWarning("No se pudo consultar el calendario jurídico para resoluciones SRI. SQL {0}.", ex.Number);
                }
            }

            foreach (DataRow fila in tabla.Rows)
            {
                bool? requiere = RequiereInforme(fila);
                fila["EstadoInforme"] = !fila.IsNull("FechaAvisoInforme") ? "Compartido"
                    : !fila.IsNull("FechaInforme") ? "Emitido, envío pendiente"
                    : requiere == true ? "Pendiente" : requiere == false ? "No requerido" : "Por determinar";

                if (fila.IsNull("FechaEmision"))
                {
                    fila["EstadoPlazo"] = "Falta fecha de emisión";
                    continue;
                }
                if (!calendarioDisponible)
                {
                    fila["EstadoPlazo"] = "Calendario de feriados no disponible";
                    continue;
                }

                DateTime vence = FechaLimite((DateTime)fila["FechaEmision"], feriados);
                fila["Vence"] = vence;
                bool completo = !fila.IsNull("FechaAvisoResultado") &&
                    (requiere == false || (!fila.IsNull("FechaInforme") && !fila.IsNull("FechaAvisoInforme")));
                bool tarde = FechaPosterior(fila, "FechaAvisoResultado", vence) ||
                    FechaPosterior(fila, "FechaInforme", vence) || FechaPosterior(fila, "FechaAvisoInforme", vence);
                fila["EstadoPlazo"] = completo ? (tarde ? "Cumplido fuera de plazo" : "Cumplido en plazo")
                    : AhoraEcuador.Date > vence ? "Vencido" : "Pendiente";
            }
        }

        public static DateTime FechaLimite(DateTime fechaEmision, ISet<DateTime> feriados)
        {
            DateTime fecha = fechaEmision.Date;
            for (int dias = 0; dias < 3;)
            {
                fecha = fecha.AddDays(1);
                if (fecha.DayOfWeek != DayOfWeek.Saturday && fecha.DayOfWeek != DayOfWeek.Sunday && !feriados.Contains(fecha))
                    dias++;
            }
            return fecha;
        }

        public static DateTime? LeerFechaEmision(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            DateTime emision;
            if (!DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out emision)
                || emision.Date > AhoraEcuador.Date || emision.Year < 1900)
                throw new InvalidOperationException("Ingrese la fecha de emisión que consta en la resolución.");
            return emision.Date;
        }

        public static void ExigirFechaEmision(int id, bool flujoAnterior, string numero, DateTime? emision)
        {
            if (emision.HasValue || string.IsNullOrWhiteSpace(numero)) return;
            using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
            using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.GTResolucionesSriEmpresas',N'V') IS NULL RETURN;
SELECT 1 FROM dbo.GTVentasDevolucionEmpresas v
WHERE v.VentaId=CASE WHEN @anterior=1 THEN @id ELSE
    (SELECT o.VentaId FROM dbo.GTSEGUIMIENTOTRAMITES g
     JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad WHERE g.sec=@id) END
AND NOT EXISTS (SELECT 1 FROM dbo.GTComunicacionResolucionSri c WHERE c.VentaId=v.VentaId
                AND c.Numero=@numero AND c.FechaEmision IS NOT NULL);", cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@anterior", SqlDbType.Bit).Value = flujoAnterior;
                cmd.Parameters.Add("@numero", SqlDbType.NVarChar, 150).Value = numero.Trim();
                cn.Open();
                if (cmd.ExecuteScalar() != null)
                    throw new InvalidOperationException("Ingrese la fecha de emisión que consta en la resolución.");
            }
        }

        private static bool FechaPosterior(DataRow fila, string campo, DateTime vence)
        {
            return !fila.IsNull(campo) && ((DateTime)fila[campo]).Date > vence;
        }

        public static bool? RequiereInforme(decimal? solicitado, decimal? capital, decimal? neto)
        {
            if (!solicitado.HasValue) return null;
            if (capital < solicitado || neto < solicitado) return true;
            return capital.HasValue && neto.HasValue ? (bool?)false : null;
        }

        private static bool? RequiereInforme(DataRow fila)
        {
            return (bool)fila["Confirmada"]
                ? RequiereInforme(fila.Field<decimal?>("Solicitado"), fila.Field<decimal?>("Capital"), fila.Field<decimal?>("NetoConfirmado"))
                : null;
        }

        public static void NotificarRegistro(int tramite, bool flujoAnterior, int usuario, DateTime? emision = null)
        {
            try
            {
                int venta;
                string numero;
                using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
                using (var cmd = new SqlCommand(@"
IF OBJECT_ID(N'dbo.GTResolucionesSriEmpresas',N'V') IS NULL RETURN;
SELECT VentaId, Numero FROM dbo.GTResolucionesSriEmpresas
WHERE TramiteId=@tramite AND FlujoAnterior=@anterior AND Confirmada=1;", cn))
                {
                    cmd.Parameters.Add("@tramite", SqlDbType.Int).Value = tramite;
                    cmd.Parameters.Add("@anterior", SqlDbType.Bit).Value = flujoAnterior;
                    cn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) return;
                        venta = reader.GetInt32(0);
                        numero = reader.GetString(1);
                    }
                }
                Actualizar(venta, numero, usuario, "aviso", emision, null, null, null, true);
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                Trace.TraceWarning("Aviso de resolución SRI pendiente para trámite {0}: {1}", tramite, ex.GetType().Name);
            }
        }

        public static void Gestionar(int venta, string numero, int usuario, string accion,
            DateTime? emision, decimal? compensacion, decimal? neto, string motivos)
        {
            if (accion != "cliente" && accion != "datos" && accion != "informe" && accion != "aviso")
                throw new InvalidOperationException("Acción no válida.");
            if (accion != "cliente" && !PuedeGestionar(usuario))
                throw new InvalidOperationException("Su perfil no puede gestionar resoluciones.");
            Actualizar(venta, numero, usuario, accion, emision, compensacion, neto, motivos, false);
        }

        private static void Actualizar(int venta, string numero, int usuario, string accion,
            DateTime? emision, decimal? compensacion, decimal? neto, string motivos, bool automatico)
        {
            if (emision.HasValue && (emision.Value.Date > AhoraEcuador.Date || emision.Value.Year < 1900))
                throw new InvalidOperationException("Ingrese la fecha de emisión que consta en la resolución.");
            if (accion == "cliente")
            {
                ActualizarEstado(venta, numero, usuario, accion);
                return;
            }

            // La fecha y el informe deben quedar registrados aunque la mensajería falle.
            if (accion == "datos" || accion == "informe" || (automatico && emision.HasValue))
                ActualizarEstado(venta, numero, usuario, automatico ? "datos" : accion,
                    emision, compensacion, neto, motivos, automatico);

            ActualizarEstado(venta, numero, usuario, "aviso");
        }

        private static void ActualizarEstado(int venta, string numero, int usuario, string accion,
            DateTime? emision = null, decimal? compensacion = null, decimal? neto = null, string motivos = null, bool soloFechaNueva = false)
        {
            using (var cn = new SqlConnection(ResolucionDefinitivaService.CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    // Serializa los avisos y la emisión de informes por resolución.
                    using (var cmd = new SqlCommand(@"
IF EXISTS (SELECT 1 FROM dbo.GTResolucionesSriEmpresas WHERE VentaId=@venta AND Numero=@numero)
   AND NOT EXISTS (SELECT 1 FROM dbo.GTComunicacionResolucionSri WITH (UPDLOCK,HOLDLOCK)
                   WHERE VentaId=@venta AND Numero=@numero)
    INSERT dbo.GTComunicacionResolucionSri(VentaId,Numero) VALUES(@venta,@numero);", cn, tx))
                    {
                        ParametrosClave(cmd, venta, numero);
                        cmd.ExecuteNonQuery();
                    }

                    DataRow fila;
                    using (var cmd = new SqlCommand(EstadoSql + " WHERE r.VentaId=@venta AND r.Numero=@numero;", cn, tx))
                    using (var da = new SqlDataAdapter(cmd))
                    {
                        ParametrosClave(cmd, venta, numero);
                        var datos = new DataTable();
                        da.Fill(datos);
                        if (datos.Rows.Count == 0) throw new InvalidOperationException("La resolución ya no está disponible.");
                        fila = datos.Rows[0];
                    }

                    DateTime ahora = AhoraEcuador;
                    if (accion == "datos" && (!soloFechaNueva || fila.IsNull("FechaEmision")))
                    {
                        if (!emision.HasValue) throw new InvalidOperationException("Ingrese la fecha de emisión.");
                        if (!fila.IsNull("FechaInforme"))
                            throw new InvalidOperationException("Ya se emitió el informe de esta resolución.");
                        if ((compensacion.HasValue || neto.HasValue) && !(bool)fila["FlujoAnterior"])
                            throw new InvalidOperationException("Valide los importes en Seguimiento de trámites.");
                        if (compensacion.HasValue != neto.HasValue)
                            throw new InvalidOperationException("Ingrese la compensación y el neto, incluso si uno de ellos es cero.");
                        if (neto.HasValue)
                        {
                            decimal capital = fila.Field<decimal?>("Capital") ?? 0;
                            decimal total = fila.Field<decimal?>("Total") ?? Math.Max(capital, neto.Value + compensacion.Value);
                            ResolucionDefinitivaService.ValidarMontosResolucion(capital, total, compensacion.Value, neto.Value);
                        }
                        using (var cmd = new SqlCommand(@"
UPDATE dbo.GTComunicacionResolucionSri
SET FechaEmision=@emision, CompensacionAnterior=COALESCE(@compensacion,CompensacionAnterior),
    NetoAnterior=COALESCE(@neto,NetoAnterior)
WHERE VentaId=@venta AND Numero=@numero;", cn, tx))
                        {
                            ParametrosClave(cmd, venta, numero);
                            cmd.Parameters.Add("@emision", SqlDbType.Date).Value = emision.Value.Date;
                            AgregarMonto(cmd, "@compensacion", compensacion);
                            AgregarMonto(cmd, "@neto", neto);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else if (accion == "cliente")
                    {
                        bool? requiere = RequiereInforme(fila);
                        if (usuario <= 0 || fila.Field<int?>("VendedorId") != usuario || !(bool)fila["Confirmada"] || fila.IsNull("FechaAvisoResultado")
                            || (requiere != false && fila.IsNull("FechaAvisoInforme")))
                            throw new InvalidOperationException("El vendedor asignado puede registrar el contacto cuando tenga el resultado y el informe requerido.");
                        using (var cmd = new SqlCommand(@"
UPDATE dbo.GTComunicacionResolucionSri SET FechaAvisoCliente=@ahora, AsesorClienteId=@usuario
WHERE VentaId=@venta AND Numero=@numero AND FechaAvisoCliente IS NULL;", cn, tx))
                        {
                            ParametrosClave(cmd, venta, numero);
                            AgregarMarcaTemporal(cmd, ahora);
                            cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else if (accion == "informe")
                    {
                        EmitirInforme(cn, tx, fila, usuario, ahora, motivos);
                    }
                    else if (accion == "aviso" && (bool)fila["Confirmada"] && !fila.IsNull("Capital") && !fila.IsNull("VendedorId"))
                    {
                        int vendedor = (int)fila["VendedorId"];
                        if (fila.IsNull("FechaAvisoResultado"))
                            Enviar(cn, tx, fila, usuario, vendedor, ahora, false);
                        if (fila.IsNull("FechaAvisoInforme") && !fila.IsNull("Informe"))
                            Enviar(cn, tx, fila, usuario, vendedor, ahora, true);
                    }
                    tx.Commit();
                }
            }
        }

        private static void EmitirInforme(SqlConnection cn, SqlTransaction tx, DataRow fila, int usuario, DateTime ahora, string motivos)
        {
            if (!fila.IsNull("Informe")) return;
            if (RequiereInforme(fila) != true || fila.IsNull("FechaEmision") || fila.IsNull("Capital") || fila.IsNull("NetoConfirmado"))
                throw new InvalidOperationException("Confirme los valores de la resolución y la fecha de emisión antes de emitir el informe.");
            motivos = (motivos ?? "").Trim();
            if (motivos.Length == 0 || motivos.Length > 6000)
                throw new InvalidOperationException("Detalle los motivos de la diferencia que constan en la resolución (máximo 6000 caracteres).");
            string informe = "Informe de diferencias de devolución SRI" + Environment.NewLine + Resumen(fila)
                + Environment.NewLine + "Motivos según la resolución" + Environment.NewLine + motivos;
            using (var cmd = new SqlCommand(@"
UPDATE dbo.GTComunicacionResolucionSri SET Informe=@informe, FechaInforme=@ahora, AutorInforme=@usuario
WHERE VentaId=@venta AND Numero=@numero;", cn, tx))
            {
                ParametrosClave(cmd, (int)fila["VentaId"], (string)fila["Numero"]);
                cmd.Parameters.Add("@informe", SqlDbType.NVarChar, -1).Value = informe;
                AgregarMarcaTemporal(cmd, ahora);
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cmd.ExecuteNonQuery();
            }
        }

        private static void Enviar(SqlConnection cn, SqlTransaction tx, DataRow fila, int usuario, int vendedor, DateTime ahora, bool informe)
        {
            string registro = informe
                ? "MensajeInformeId=@id, FechaAvisoInforme=@ahora, AsesorInformeId=@vendedor"
                : "MensajeResultadoId=@id, FechaAvisoResultado=@ahora, AsesorResultadoId=@vendedor";
            using (var cmd = new SqlCommand(@"
DECLARE @remitente int = (SELECT TOP (1) usu_secuencial FROM dbo.Usuario
 WHERE usu_estado='A' ORDER BY CASE WHEN usu_secuencial=@usuario THEN 0 WHEN tipoUsuario=1 THEN 1 ELSE 2 END, usu_secuencial);
IF @remitente IS NULL RETURN;
INSERT dbo.Mensajes(RemitenteID,DestinatarioID,Mensaje,FechaEnvio,Leido,origen,estado,idServicio)
VALUES(@remitente,@vendedor,@texto,@ahora,0,@origen,@estado,@venta);
DECLARE @id int = SCOPE_IDENTITY();
UPDATE dbo.GTComunicacionResolucionSri SET " + registro + " WHERE VentaId=@venta AND Numero=@numero;", cn, tx))
            {
                ParametrosClave(cmd, (int)fila["VentaId"], (string)fila["Numero"]);
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cmd.Parameters.Add("@vendedor", SqlDbType.Int).Value = vendedor;
                AgregarMarcaTemporal(cmd, ahora);
                cmd.Parameters.Add("@origen", SqlDbType.VarChar, 50).Value = OrigenAviso;
                cmd.Parameters.Add("@estado", SqlDbType.VarChar, 50).Value = informe ? "INFORME" : "RESULTADO";
                cmd.Parameters.Add("@texto", SqlDbType.NVarChar, 150).Value = informe
                    ? "El informe de diferencias de una devolución SRI está disponible para consultar y descargar."
                    : "El resultado de una devolución SRI está disponible para consultar e informar al cliente.";
                cmd.ExecuteNonQuery();
            }
        }

        private static string Resumen(DataRow fila)
        {
            decimal? solicitado = fila.Field<decimal?>("Solicitado");
            decimal? capital = fila.Field<decimal?>("Capital");
            decimal? total = fila.Field<decimal?>("Total");
            decimal? compensacion = fila.Field<decimal?>("CompensacionConfirmada");
            decimal? neto = fila.Field<decimal?>("NetoConfirmado");
            return string.Join(Environment.NewLine,
                "Empresa: " + fila["Cliente"],
                "Servicio: " + fila["Servicio"],
                "Trámite: " + fila["Tramite"] + " | Venta: " + fila["VentaId"],
                "Resolución: " + fila["Numero"] + " | Emisión: " +
                    (fila.IsNull("FechaEmision") ? "Por confirmar" : ((DateTime)fila["FechaEmision"]).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
                "Valor solicitado: " + Monto(solicitado),
                "Capital reconocido: " + Monto(capital),
                "Capital no reconocido: " + Monto(solicitado.HasValue && capital.HasValue ? (decimal?)Math.Max(0m, solicitado.Value - capital.Value) : null),
                "Intereses reconocidos: " + Monto(total - capital),
                "Compensación de deudas: " + Monto(compensacion),
                "Neto a devolver según SRI: " + Monto(neto),
                "Diferencia entre solicitado y neto: " + Monto(solicitado - neto));
        }

        private static string Monto(decimal? valor)
        {
            return valor.HasValue ? "USD " + valor.Value.ToString("N2", CultureInfo.GetCultureInfo("es-EC")) : "Por confirmar";
        }

        private static void ParametrosClave(SqlCommand cmd, int venta, string numero)
        {
            cmd.Parameters.Add("@venta", SqlDbType.Int).Value = venta;
            cmd.Parameters.Add("@numero", SqlDbType.NVarChar, 150).Value = numero;
        }

        private static void AgregarMonto(SqlCommand cmd, string nombre, decimal? valor)
        {
            var parametro = cmd.Parameters.Add(nombre, SqlDbType.Decimal);
            parametro.Precision = 18;
            parametro.Scale = 2;
            parametro.Value = (object)valor ?? DBNull.Value;
        }

        private static void AgregarMarcaTemporal(SqlCommand cmd, DateTime fecha)
        {
            var parametro = cmd.Parameters.Add("@ahora", SqlDbType.DateTime2);
            parametro.Scale = 7;
            parametro.Value = fecha;
        }
    }
}
