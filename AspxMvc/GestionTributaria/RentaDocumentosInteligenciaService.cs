using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class AnalisisDocInteligenteDto
    {
        public int Id { get; set; }
        public int DocumentoContableId { get; set; }
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int AnioFiscal { get; set; }
        public string CodigoTipoEsperado { get; set; }
        public string TipoDetectado { get; set; }
        public string FormatoReal { get; set; }
        public string EstadoLectura { get; set; }
        public string EstadoValidacion { get; set; }
        public decimal ConfianzaLectura { get; set; }
        public string RazonSocialDetectada { get; set; }
        public string RucDetectado { get; set; }
        public int? EjercicioDetectado { get; set; }
        public string CuentaContable { get; set; }
        public int TotalRegistros { get; set; }
        public decimal? MontoPrincipal { get; set; }
        public decimal? TotalActivos { get; set; }
        public decimal? TotalPasivos { get; set; }
        public decimal? TotalPatrimonio { get; set; }
        public decimal? Ingresos { get; set; }
        public decimal? Costos { get; set; }
        public decimal? Gastos { get; set; }
        public decimal? Utilidad { get; set; }
        public List<string> ValidacionesEjecutadas { get; set; } = new List<string>();
        public List<string> Alertas { get; set; } = new List<string>();
        public string ErroresLectura { get; set; }
        public List<RegistroContableRentaDto> RegistrosExtraidos { get; set; } = new List<RegistroContableRentaDto>();
        public DateTime FechaAnalisis { get; set; }
    }

    public sealed class FilaConciliacionDocDto
    {
        public int AnioFiscal { get; set; }
        public string Comparacion { get; set; }
        public string DocumentosInvolucrados { get; set; }
        public decimal? ValorDoc1 { get; set; }
        public decimal? ValorDoc2 { get; set; }
        public decimal DiferenciaAbsoluta { get; set; }
        public decimal? PorcentajeDiferencia { get; set; }
        public string Estado { get; set; } // CONCILIADO, CON_DIFERENCIA, PENDIENTE
        public string ComprobantesAfectados { get; set; }
        public string PosibleExplicacion { get; set; }
        public string AccionRecomendada { get; set; }
    }

    public static class RentaDocumentosInteligenciaService
    {
        public const string ValOk = "VALIDADO_AUTOMATICAMENTE";
        public const string ValDiferencias = "CON_DIFERENCIAS";
        public const string ValSinDatos = "SIN_DATOS_SUFICIENTES";
        public const string ValOtroContribuyente = "NO_CORRESPONDE_CONTRIBUYENTE";
        public const string ValOtroEjercicio = "NO_CORRESPONDE_EJERCICIO";
        public const string ValPendienteRevision = "PENDIENTE_REVISION";

        public static bool TablaAnalisisExiste()
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaEmpresaDocAnalisis', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            }
        }

        public static AnalisisDocInteligenteDto AnalizarDocumento(
            int ordenId,
            int ventaId,
            int anioFiscalEsperado,
            string codigoTipoEsperado,
            string nombreArchivo,
            byte[] bytes,
            string rucContribuyenteEsperado,
            string razonSocialEsperada,
            string raizAplicacion = null)
        {
            var lectura = DocumentoLecturaUniversalService.Leer(nombreArchivo, bytes, raizAplicacion);
            var res = new AnalisisDocInteligenteDto
            {
                OrdenId = ordenId,
                VentaId = ventaId,
                AnioFiscal = anioFiscalEsperado,
                CodigoTipoEsperado = codigoTipoEsperado,
                FormatoReal = lectura.FormatoReal,
                EstadoLectura = lectura.EstadoLectura,
                ConfianzaLectura = lectura.ConfianzaLectura,
                ErroresLectura = string.Join(" ", lectura.Errores),
                FechaAnalisis = DateTime.UtcNow
            };
            res.Alertas.AddRange(lectura.Advertencias);
            res.ValidacionesEjecutadas.Add("Nivel A (Técnico): formato " + lectura.FormatoReal + ", lectura " + lectura.EstadoLectura + ".");

            if (lectura.EstadoLectura == DocumentoLecturaUniversalService.LecturaVacio ||
                lectura.EstadoLectura == DocumentoLecturaUniversalService.LecturaCorrupto ||
                lectura.EstadoLectura == DocumentoLecturaUniversalService.LecturaNoLegible)
            {
                res.EstadoValidacion = ValSinDatos;
                res.Alertas.Add(string.IsNullOrEmpty(res.ErroresLectura) ? "No se pudo leer el contenido del archivo." : res.ErroresLectura);
                return res;
            }

            if (lectura.EstadoLectura == DocumentoLecturaUniversalService.LecturaRevisionHumana)
            {
                res.EstadoValidacion = ValPendienteRevision;
                return res;
            }

            // Nivel B: Identificación documental y metadatos
            string textoFull = ConstruirTextoCompleto(lectura);
            res.TipoDetectado = DetectarTipoDocumento(textoFull, lectura.HojasExcel, codigoTipoEsperado);
            ExtraerMetadatosGenerales(textoFull, lectura.HojasExcel, res);
            res.ValidacionesEjecutadas.Add("Nivel B (Identificación): tipo detectado " + res.TipoDetectado + ".");

            if (!string.Equals(res.TipoDetectado, codigoTipoEsperado, StringComparison.OrdinalIgnoreCase) &&
                res.TipoDetectado != "DESCONOCIDO")
            {
                res.Alertas.Add("El contenido parece corresponder a '" + res.TipoDetectado + "' pero fue cargado en '" + codigoTipoEsperado + "'.");
            }

            // Validar contribuyente (RUC / Razón social)
            bool rucDistinto = !string.IsNullOrEmpty(res.RucDetectado) &&
                               !string.IsNullOrEmpty(rucContribuyenteEsperado) &&
                               NormalizarDigitos(res.RucDetectado) != NormalizarDigitos(rucContribuyenteEsperado);
            if (rucDistinto)
            {
                res.EstadoValidacion = ValOtroContribuyente;
                res.Alertas.Add("El RUC detectado en el documento (" + res.RucDetectado + ") no coincide con el contribuyente (" + rucContribuyenteEsperado + ").");
            }
            else if (!string.IsNullOrEmpty(res.RazonSocialDetectada) && !string.IsNullOrEmpty(razonSocialEsperada) &&
                     !CoincideRazonSocial(res.RazonSocialDetectada, razonSocialEsperada))
            {
                res.Alertas.Add("La razón social detectada (" + res.RazonSocialDetectada + ") difiere parcialmente de '" + razonSocialEsperada + "'. Verificar identidad.");
            }

            // Validar ejercicio fiscal
            if (anioFiscalEsperado > 0 && res.EjercicioDetectado.HasValue && res.EjercicioDetectado.Value != anioFiscalEsperado)
            {
                if (string.IsNullOrEmpty(res.EstadoValidacion)) res.EstadoValidacion = ValOtroEjercicio;
                res.Alertas.Add("El ejercicio fiscal detectado (" + res.EjercicioDetectado.Value + ") no corresponde al ejercicio solicitado (" + anioFiscalEsperado + ").");
            }

            // Extracción especializada por tipo
            string tipoParaParsear = res.TipoDetectado != "DESCONOCIDO" ? res.TipoDetectado : codigoTipoEsperado;
            if (tipoParaParsear == "MAYOR_RETENCIONES_IR" || tipoParaParsear == "MAYOR_CREDITO_ANT" || tipoParaParsear == "MAYOR_ISD")
            {
                ExtraerMayorContable(lectura, anioFiscalEsperado, codigoTipoEsperado, res);
            }
            else if (tipoParaParsear == "COMPROBANTES_RETENCION" || tipoParaParsear == "COMPROBANTES_ISD")
            {
                ExtraerDetalleComprobantes(lectura, anioFiscalEsperado, codigoTipoEsperado, res);
            }
            else if (tipoParaParsear == "ESTADO_SITUACION")
            {
                ExtraerBalanceGeneral(lectura, res);
            }
            else if (tipoParaParsear == "ESTADO_RESULTADOS")
            {
                ExtraerEstadoResultados(lectura, res);
            }
            else if (tipoParaParsear == "ASIENTO_COMPENSACION")
            {
                ExtraerAsientoCompensacion(lectura, anioFiscalEsperado, codigoTipoEsperado, res);
            }
            else if (tipoParaParsear == "PLAN_CUENTAS")
            {
                ExtraerPlanCuentas(lectura, anioFiscalEsperado, codigoTipoEsperado, res);
            }

            res.TotalRegistros = res.RegistrosExtraidos.Count;
            if (string.IsNullOrEmpty(res.EstadoValidacion))
            {
                if (res.Alertas.Count > 0)
                    res.EstadoValidacion = ValDiferencias;
                else if (res.TotalRegistros == 0 && !res.MontoPrincipal.HasValue && !res.TotalActivos.HasValue && !res.Ingresos.HasValue)
                    res.EstadoValidacion = ValSinDatos;
                else
                    res.EstadoValidacion = ValOk;
            }

            return res;
        }

        public static void GuardarAnalisis(AnalisisDocInteligenteDto a)
        {
            if (a == null || a.DocumentoContableId <= 0 || !TablaAnalisisExiste()) return;

            var resumenObj = new
            {
                a.ValidacionesEjecutadas,
                MuestraRegistros = a.RegistrosExtraidos.Take(25).Select(r => new
                {
                    r.CuentaCodigo,
                    r.CuentaNombre,
                    Fecha = r.FechaMovimiento.HasValue ? r.FechaMovimiento.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "",
                    r.NumeroComprobante,
                    r.IdentificacionEmisor,
                    r.Debito,
                    r.Credito,
                    r.Saldo
                }).ToList()
            };

            string resJson = JsonConvert.SerializeObject(resumenObj);
            string alertJson = JsonConvert.SerializeObject(a.Alertas ?? new List<string>());

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM dbo.GTRentaEmpresaDocAnalisis WHERE DocumentoContableId = @did)
                        UPDATE dbo.GTRentaEmpresaDocAnalisis
                        SET TipoDetectado = @td, FormatoReal = @fr, EstadoLectura = @el, EstadoValidacion = @ev,
                            ConfianzaLectura = @conf, RazonSocialDetectada = @rs, RucDetectado = @ruc,
                            EjercicioDetectado = @ej, CuentaContable = @cta, TotalRegistros = @tr,
                            MontoPrincipal = @mp, TotalActivos = @act, TotalPasivos = @pas, TotalPatrimonio = @pat,
                            Ingresos = @ing, Costos = @cos, Gastos = @gas, Utilidad = @uti,
                            ResumenExtraccionJson = @rj, AlertasJson = @aj, ErroresLectura = @err, FechaAnalisis = SYSUTCDATETIME()
                        WHERE DocumentoContableId = @did;
                    ELSE
                        INSERT INTO dbo.GTRentaEmpresaDocAnalisis
                        (DocumentoContableId, OrdenId, VentaId, AnioFiscal, CodigoTipoEsperado, TipoDetectado, FormatoReal,
                         EstadoLectura, EstadoValidacion, ConfianzaLectura, RazonSocialDetectada, RucDetectado,
                         EjercicioDetectado, CuentaContable, TotalRegistros, MontoPrincipal, TotalActivos, TotalPasivos,
                         TotalPatrimonio, Ingresos, Costos, Gastos, Utilidad, ResumenExtraccionJson, AlertasJson, ErroresLectura)
                        VALUES
                        (@did, @oi, @vi, @anio, @cte, @td, @fr, @el, @ev, @conf, @rs, @ruc, @ej, @cta, @tr, @mp,
                         @act, @pas, @pat, @ing, @cos, @gas, @uti, @rj, @aj, @err);", cn))
                {
                    cmd.Parameters.Add("@did", SqlDbType.Int).Value = a.DocumentoContableId;
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = a.OrdenId;
                    cmd.Parameters.Add("@vi", SqlDbType.Int).Value = a.VentaId;
                    cmd.Parameters.Add("@anio", SqlDbType.Int).Value = a.AnioFiscal;
                    cmd.Parameters.Add("@cte", SqlDbType.NVarChar, 40).Value = a.CodigoTipoEsperado ?? string.Empty;
                    cmd.Parameters.Add("@td", SqlDbType.NVarChar, 60).Value = (object)Recortar(a.TipoDetectado, 60) ?? DBNull.Value;
                    cmd.Parameters.Add("@fr", SqlDbType.NVarChar, 20).Value = (object)Recortar(a.FormatoReal, 20) ?? DBNull.Value;
                    cmd.Parameters.Add("@el", SqlDbType.VarChar, 35).Value = a.EstadoLectura ?? DocumentoLecturaUniversalService.LecturaNoLegible;
                    cmd.Parameters.Add("@ev", SqlDbType.VarChar, 40).Value = a.EstadoValidacion ?? ValPendienteRevision;
                    var pConf = cmd.Parameters.Add("@conf", SqlDbType.Decimal); pConf.Precision = 5; pConf.Scale = 2; pConf.Value = a.ConfianzaLectura;
                    cmd.Parameters.Add("@rs", SqlDbType.NVarChar, 250).Value = (object)Recortar(a.RazonSocialDetectada, 250) ?? DBNull.Value;
                    cmd.Parameters.Add("@ruc", SqlDbType.NVarChar, 20).Value = (object)Recortar(a.RucDetectado, 20) ?? DBNull.Value;
                    cmd.Parameters.Add("@ej", SqlDbType.Int).Value = a.EjercicioDetectado.HasValue ? (object)a.EjercicioDetectado.Value : DBNull.Value;
                    cmd.Parameters.Add("@cta", SqlDbType.NVarChar, 250).Value = (object)Recortar(a.CuentaContable, 250) ?? DBNull.Value;
                    cmd.Parameters.Add("@tr", SqlDbType.Int).Value = a.TotalRegistros;
                    AddDec(cmd, "@mp", a.MontoPrincipal);
                    AddDec(cmd, "@act", a.TotalActivos);
                    AddDec(cmd, "@pas", a.TotalPasivos);
                    AddDec(cmd, "@pat", a.TotalPatrimonio);
                    AddDec(cmd, "@ing", a.Ingresos);
                    AddDec(cmd, "@cos", a.Costos);
                    AddDec(cmd, "@gas", a.Gastos);
                    AddDec(cmd, "@uti", a.Utilidad);
                    cmd.Parameters.Add("@rj", SqlDbType.NVarChar, -1).Value = (object)resJson ?? DBNull.Value;
                    cmd.Parameters.Add("@aj", SqlDbType.NVarChar, -1).Value = (object)alertJson ?? DBNull.Value;
                    cmd.Parameters.Add("@err", SqlDbType.NVarChar, 1000).Value = (object)Recortar(a.ErroresLectura, 1000) ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static Dictionary<int, AnalisisDocInteligenteDto> ListarAnalisisActivosPorOrden(int ordenId)
        {
            var dict = new Dictionary<int, AnalisisDocInteligenteDto>();
            if (ordenId <= 0 || !TablaAnalisisExiste()) return dict;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT a.Id, a.DocumentoContableId, a.OrdenId, a.VentaId, a.AnioFiscal, a.CodigoTipoEsperado,
                           a.TipoDetectado, a.FormatoReal, a.EstadoLectura, a.EstadoValidacion, a.ConfianzaLectura,
                           a.RazonSocialDetectada, a.RucDetectado, a.EjercicioDetectado, a.CuentaContable, a.TotalRegistros,
                           a.MontoPrincipal, a.TotalActivos, a.TotalPasivos, a.TotalPatrimonio,
                           a.Ingresos, a.Costos, a.Gastos, a.Utilidad, a.ResumenExtraccionJson, a.AlertasJson,
                           a.ErroresLectura, a.FechaAnalisis
                    FROM dbo.GTRentaEmpresaDocAnalisis a WITH (NOLOCK)
                    INNER JOIN dbo.GTRentaEmpresaDocContable d WITH (NOLOCK) ON d.Id = a.DocumentoContableId
                    WHERE a.OrdenId = @oi AND d.EsActivo = 1", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var dto = new AnalisisDocInteligenteDto
                            {
                                Id = rd.GetInt32(0),
                                DocumentoContableId = rd.GetInt32(1),
                                OrdenId = rd.GetInt32(2),
                                VentaId = rd.GetInt32(3),
                                AnioFiscal = rd.GetInt32(4),
                                CodigoTipoEsperado = rd.GetString(5),
                                TipoDetectado = rd.IsDBNull(6) ? string.Empty : rd.GetString(6),
                                FormatoReal = rd.IsDBNull(7) ? string.Empty : rd.GetString(7),
                                EstadoLectura = rd.GetString(8),
                                EstadoValidacion = rd.GetString(9),
                                ConfianzaLectura = rd.GetDecimal(10),
                                RazonSocialDetectada = rd.IsDBNull(11) ? string.Empty : rd.GetString(11),
                                RucDetectado = rd.IsDBNull(12) ? string.Empty : rd.GetString(12),
                                EjercicioDetectado = rd.IsDBNull(13) ? (int?)null : rd.GetInt32(13),
                                CuentaContable = rd.IsDBNull(14) ? string.Empty : rd.GetString(14),
                                TotalRegistros = rd.GetInt32(15),
                                MontoPrincipal = rd.IsDBNull(16) ? (decimal?)null : rd.GetDecimal(16),
                                TotalActivos = rd.IsDBNull(17) ? (decimal?)null : rd.GetDecimal(17),
                                TotalPasivos = rd.IsDBNull(18) ? (decimal?)null : rd.GetDecimal(18),
                                TotalPatrimonio = rd.IsDBNull(19) ? (decimal?)null : rd.GetDecimal(19),
                                Ingresos = rd.IsDBNull(20) ? (decimal?)null : rd.GetDecimal(20),
                                Costos = rd.IsDBNull(21) ? (decimal?)null : rd.GetDecimal(21),
                                Gastos = rd.IsDBNull(22) ? (decimal?)null : rd.GetDecimal(22),
                                Utilidad = rd.IsDBNull(23) ? (decimal?)null : rd.GetDecimal(23),
                                ErroresLectura = rd.IsDBNull(26) ? string.Empty : rd.GetString(26),
                                FechaAnalisis = rd.GetDateTime(27)
                            };
                            string rj = rd.IsDBNull(24) ? string.Empty : rd.GetString(24);
                            string aj = rd.IsDBNull(25) ? string.Empty : rd.GetString(25);
                            if (!string.IsNullOrEmpty(aj))
                            {
                                try { dto.Alertas = JsonConvert.DeserializeObject<List<string>>(aj) ?? new List<string>(); } catch { }
                            }
                            if (!string.IsNullOrEmpty(rj))
                            {
                                try
                                {
                                    dynamic obj = JsonConvert.DeserializeObject(rj);
                                    if (obj != null && obj.ValidacionesEjecutadas != null)
                                        dto.ValidacionesEjecutadas = obj.ValidacionesEjecutadas.ToObject<List<string>>();
                                }
                                catch { }
                            }
                            dict[dto.DocumentoContableId] = dto;
                        }
                    }
                }
            }
            return dict;
        }

        public static List<FilaConciliacionDocDto> ConstruirMatrizConciliacion(
            MatrizAnalisisRentaDto matriz,
            List<DocContableRentaDto> docs,
            List<RegistroContableRentaDto> registros,
            Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc)
        {
            var filas = new List<FilaConciliacionDocDto>();
            if (matriz == null) return filas;

            var docPlan = docs.FirstOrDefault(d => d.CodigoTipo == "PLAN_CUENTAS");
            var regsPlan = registros.Where(r => r.CodigoTipo == "PLAN_CUENTAS").ToList();

            foreach (int anio in matriz.Periodos)
            {
                matriz.ResumenPorAnio.TryGetValue(anio, out var resF101);
                decimal f101Ret = resF101 != null ? resF101.RetencionesDeclarado : 0m;
                decimal f101CredAnt = resF101 != null ? resF101.CreditoAniosAntDeclarado : 0m;

                var docMayorIr = docs.FirstOrDefault(d => d.CodigoTipo == "MAYOR_RETENCIONES_IR" && d.AnioFiscal == anio);
                var docDetalleIr = docs.FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anio);
                var docMayorCred = docs.FirstOrDefault(d => d.CodigoTipo == "MAYOR_CREDITO_ANT" && d.AnioFiscal == anio);
                var docBalance = docs.FirstOrDefault(d => d.CodigoTipo == "ESTADO_SITUACION" && d.AnioFiscal == anio);
                var docEeff = docs.FirstOrDefault(d => d.CodigoTipo == "ESTADO_RESULTADOS" && d.AnioFiscal == anio);
                var docAsiento = docs.FirstOrDefault(d => d.CodigoTipo == "ASIENTO_COMPENSACION" && d.AnioFiscal == anio);

                decimal? valMayorIr = ObtenerMontoDoc(docMayorIr, analisisPorDoc);
                decimal? valDetalleIr = ObtenerMontoDoc(docDetalleIr, analisisPorDoc);
                decimal? valMayorCred = ObtenerMontoDoc(docMayorCred, analisisPorDoc);

                // 1. F101 vs Mayor IR
                filas.Add(CrearFila(anio, "F101 (cas. 857) vs. Mayor IR", "F101 SRI / Mayor Retenciones IR",
                    resF101 != null ? (decimal?)f101Ret : null, valMayorIr,
                    "Retenciones declaradas frente al mayor contable.",
                    "Revisar registros contables no declarados o comprobantes omitidos."));

                // 2. Mayor IR vs Detalle Excel (detecta USD 0.21 y USD 2.83 y diferencias por autorización)
                var regsMayor = registros.Where(r => r.AnioFiscal == anio && r.CodigoTipo == "MAYOR_RETENCIONES_IR").ToList();
                var regsDetalle = registros.Where(r => r.AnioFiscal == anio && r.CodigoTipo == "COMPROBANTES_RETENCION").ToList();
                string compsAfectados = DetectarComprobantesDiferentes(regsMayor, regsDetalle);
                filas.Add(CrearFila(anio, "Mayor IR vs. Detalle Comprobantes", "Mayor Retenciones IR / Detalle SRI",
                    valMayorIr, valDetalleIr,
                    string.IsNullOrEmpty(compsAfectados)
                        ? "Diferencia entre total contable del mayor y comprobantes detallados."
                        : "Diferencias detectadas por comprobante/autorización.",
                    "Conciliar comprobantes pendientes o ajustes de centavos.",
                    compsAfectados));

                // 3. F101 vs Crédito tributario anterior
                filas.Add(CrearFila(anio, "F101 (cas. 861) vs. Mayor Crédito Anterior", "F101 SRI / Mayor Crédito Anterior",
                    resF101 != null ? (decimal?)f101CredAnt : null, valMayorCred,
                    "Saldo de crédito tributario arrastrado declarado vs. mayor contable.",
                    "Verificar arrastre y compensaciones de ejercicios previos."));

                // 4. Balance General vs Estado de Resultados
                AnalisisDocInteligenteDto anaBal = docBalance != null && analisisPorDoc.TryGetValue(docBalance.Id, out var ab) ? ab : null;
                AnalisisDocInteligenteDto anaRes = docEeff != null && analisisPorDoc.TryGetValue(docEeff.Id, out var ar) ? ar : null;
                decimal? actBal = anaBal != null ? anaBal.TotalActivos : (docBalance != null ? docBalance.MontoSustentado : null);
                decimal? pasPatBal = (anaBal != null && anaBal.TotalPasivos.HasValue && anaBal.TotalPatrimonio.HasValue)
                    ? (decimal?)(anaBal.TotalPasivos.Value + anaBal.TotalPatrimonio.Value)
                    : null;
                if (docBalance != null && docEeff == null)
                {
                    filas.Add(new FilaConciliacionDocDto
                    {
                        AnioFiscal = anio,
                        Comparacion = "Balance General vs. Estado de Resultados",
                        DocumentosInvolucrados = "Estado de Situación Financiera / Estado de Resultados",
                        ValorDoc1 = actBal,
                        ValorDoc2 = null,
                        DiferenciaAbsoluta = 0m,
                        Estado = "PENDIENTE",
                        PosibleExplicacion = "El Balance General está cargado pero no se ha proporcionado el Estado de Resultados independiente.",
                        AccionRecomendada = "Solicitar o cargar el Estado de Resultados del ejercicio " + anio + "."
                    });
                }
                else
                {
                    filas.Add(CrearFila(anio, "Balance General (Activos vs Pasivo+Patrimonio)", "Estado de Situación / Estado de Resultados",
                        actBal, pasPatBal ?? (anaRes != null ? anaRes.Utilidad : null),
                        "Ecuación contable y coherencia con resultado del ejercicio.",
                        "Verificar cuadre de patrimonio y utilidad del período."));
                }

                // 5. Asientos de compensación vs Mayores
                decimal? valAsiento = ObtenerMontoDoc(docAsiento, analisisPorDoc);
                filas.Add(CrearFila(anio, "Asientos de Compensación vs. Mayores", "Asientos Compensación / Mayores",
                    valAsiento, valMayorCred,
                    "Comparación entre asientos de compensación y crédito tributario.",
                    "Confirmar asientos contables de compensación aplicados."));

                // 6. Mayores vs Plan de Cuentas
                if (docMayorIr != null)
                {
                    AnalisisDocInteligenteDto anaMay = analisisPorDoc.TryGetValue(docMayorIr.Id, out var am) ? am : null;
                    string ctaMayor = anaMay != null ? (anaMay.CuentaContable ?? string.Empty) : string.Empty;
                    string codCta = ExtraerCodigoCuenta(ctaMayor);
                    bool existeEnPlan = !string.IsNullOrEmpty(codCta) && regsPlan.Any(p => string.Equals(p.CuentaCodigo, codCta, StringComparison.OrdinalIgnoreCase));
                    filas.Add(new FilaConciliacionDocDto
                    {
                        AnioFiscal = anio,
                        Comparacion = "Mayores vs. Plan de Cuentas",
                        DocumentosInvolucrados = docPlan != null ? "Mayor IR / Plan de Cuentas" : "Mayor IR (sin Plan de Cuentas)",
                        Estado = docPlan == null ? "PENDIENTE" : (existeEnPlan ? "CONCILIADO" : "CON_DIFERENCIA"),
                        ComprobantesAfectados = string.IsNullOrEmpty(ctaMayor) ? "N/D" : ctaMayor,
                        PosibleExplicacion = docPlan == null
                            ? "Falta cargar el Plan de Cuentas para verificar correspondencia."
                            : (existeEnPlan ? "Cuenta contable verificada en el Plan de Cuentas." : "La cuenta del mayor (" + codCta + ") no coincide con el Plan de Cuentas."),
                        AccionRecomendada = docPlan == null ? "Cargar Plan de Cuentas." : (existeEnPlan ? "Ninguna." : "Revisar código contable.")
                    });
                }
            }

            return filas;
        }

        private static string DetectarComprobantesDiferentes(List<RegistroContableRentaDto> regsMayor, List<RegistroContableRentaDto> regsDetalle)
        {
            if (regsMayor.Count == 0 || regsDetalle.Count == 0) return string.Empty;
            var porAutMayor = regsMayor
                .Where(r => !string.IsNullOrEmpty(r.NumeroComprobante))
                .GroupBy(r => NormalizarClaveComp(r.NumeroComprobante))
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Debito > 0 ? x.Debito : x.Saldo));

            var porAutDetalle = regsDetalle
                .Where(r => !string.IsNullOrEmpty(r.NumeroComprobante))
                .GroupBy(r => NormalizarClaveComp(r.NumeroComprobante))
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Saldo));

            var diffs = new List<string>();
            foreach (var kv in porAutDetalle)
            {
                decimal mVal = porAutMayor.TryGetValue(kv.Key, out decimal mv) ? mv : 0m;
                if (Math.Abs(kv.Value - mVal) > 0.005m)
                    diffs.Add(kv.Key + " (Det=" + kv.Value.ToString("N2", CultureInfo.InvariantCulture) + " vs May=" + mVal.ToString("N2", CultureInfo.InvariantCulture) + ")");
            }
            return string.Join("; ", diffs.Take(5));
        }

        private static string NormalizarClaveComp(string s)
        {
            string d = NormalizarDigitos(s);
            if (d.Length > 9) d = d.Substring(d.Length - 9);
            return d.TrimStart('0');
        }

        private static FilaConciliacionDocDto CrearFila(
            int anio, string comp, string docsInv, decimal? v1, decimal? v2,
            string explicacion, string accion, string compsAfectados = "")
        {
            if (!v1.HasValue || !v2.HasValue)
            {
                return new FilaConciliacionDocDto
                {
                    AnioFiscal = anio,
                    Comparacion = comp,
                    DocumentosInvolucrados = docsInv,
                    ValorDoc1 = v1,
                    ValorDoc2 = v2,
                    DiferenciaAbsoluta = 0m,
                    Estado = "PENDIENTE",
                    ComprobantesAfectados = compsAfectados,
                    PosibleExplicacion = "Falta uno de los documentos o datos para completar la conciliación.",
                    AccionRecomendada = accion
                };
            }

            decimal diff = decimal.Round(Math.Abs(v1.Value - v2.Value), 2);
            decimal? pct = v1.Value != 0m ? (decimal?)decimal.Round((diff / Math.Abs(v1.Value)) * 100m, 2) : null;
            bool ok = diff <= 0.01m;
            return new FilaConciliacionDocDto
            {
                AnioFiscal = anio,
                Comparacion = comp,
                DocumentosInvolucrados = docsInv,
                ValorDoc1 = v1,
                ValorDoc2 = v2,
                DiferenciaAbsoluta = diff,
                PorcentajeDiferencia = pct,
                Estado = ok ? "CONCILIADO" : "CON_DIFERENCIA",
                ComprobantesAfectados = compsAfectados,
                PosibleExplicacion = ok ? "Valores conciliados dentro de tolerancia." : explicacion,
                AccionRecomendada = ok ? "Ninguna." : accion
            };
        }

        private static decimal? ObtenerMontoDoc(DocContableRentaDto doc, Dictionary<int, AnalisisDocInteligenteDto> analisisPorDoc)
        {
            if (doc == null) return null;
            if (analisisPorDoc != null && analisisPorDoc.TryGetValue(doc.Id, out var a) && a.MontoPrincipal.HasValue)
                return a.MontoPrincipal.Value;
            return doc.MontoSustentado;
        }

        private static string ConstruirTextoCompleto(ResultadoLecturaUniversalDto l)
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(l.TextoPlano)) sb.AppendLine(l.TextoPlano);
            foreach (var h in l.HojasExcel)
            {
                sb.AppendLine("HOJA: " + h.Nombre);
                for (int r = 0; r < Math.Min(h.Filas.Count, 30); r++)
                    sb.AppendLine(string.Join(" ", h.Filas[r].Select(x => Convert.ToString(x ?? string.Empty, CultureInfo.InvariantCulture))));
            }
            return sb.ToString();
        }

        private static string DetectarTipoDocumento(string texto, List<HojaExcelLeida> hojas, string fallback)
        {
            string u = NormalizarTexto(texto);
            if (u.Contains("DETALLE DE COMPROBANTES DE RETENCION") ||
                (u.Contains("NUMERO DE COMPROBANTE") && u.Contains("BASE IMPONIBLE") && u.Contains("VALOR RETENIDO")))
                return "COMPROBANTES_RETENCION";
            if ((u.Contains("MAYORIZACION") || u.Contains("LIBRO MAYOR") || u.Contains("NO. DE CUENTA")) &&
                (u.Contains("CREDITO TRIBUTARIO") && u.Contains("ANOS ANTERIORES")))
                return "MAYOR_CREDITO_ANT";
            if ((u.Contains("MAYORIZACION") || u.Contains("LIBRO MAYOR") || u.Contains("NO. DE CUENTA")) &&
                (u.Contains("RETENCION") || u.Contains("DEBITO") && u.Contains("CREDITO")))
                return "MAYOR_RETENCIONES_IR";
            if (u.Contains("ESTADO DE SITUACION FINANCIERA") || u.Contains("BALANCE GENERAL") ||
                (u.Contains("TOTAL ACTIVOS") && (u.Contains("TOTAL PASIVOS") || u.Contains("PATRIMONIO"))))
                return "ESTADO_SITUACION";
            if (u.Contains("ESTADO DE RESULTADOS") || (u.Contains("INGRESOS") && u.Contains("COSTOS") && u.Contains("GASTOS")))
                return "ESTADO_RESULTADOS";
            if (u.Contains("PLAN DE CUENTAS") || u.Contains("CATALOGO DE CUENTAS"))
                return "PLAN_CUENTAS";
            if (u.Contains("ASIENTO") && u.Contains("COMPENSACION"))
                return "ASIENTO_COMPENSACION";
            if (u.Contains("CERTIFICACION BANCARIA") || u.Contains("CUENTA CORRIENTE") || u.Contains("CUENTA DE AHORROS"))
                return "CERT_BANCARIA";
            if (u.Contains("NOMBRAMIENTO") && u.Contains("REPRESENTANTE LEGAL"))
                return "NOMBRAMIENTO_REP_LEGAL";
            if (u.Contains("PODER") && u.Contains("NOTARIA"))
                return "PODER_REPRESENTACION";
            if (u.Contains("CARTA EXPLICATIVA") || (u.Contains("EXPLICATIVA") && u.Contains("CREDITO")))
                return "CARTA_EXPLICATIVA_CREDITO";

            // Detectar Plan de Cuentas por códigos jerárquicos en Excel
            if (hojas != null && hojas.Count > 0)
            {
                int jerarquicos = 0;
                foreach (var r in hojas[0].Filas.Take(40))
                {
                    string c0 = r.Count > 0 ? Convert.ToString(r[0] ?? "").Trim() : "";
                    if (Regex.IsMatch(c0, @"^\d+(\.\d+){2,}$")) jerarquicos++;
                }
                if (jerarquicos >= 5) return "PLAN_CUENTAS";
            }

            return "DESCONOCIDO";
        }

        private static void ExtraerMetadatosGenerales(string texto, List<HojaExcelLeida> hojas, AnalisisDocInteligenteDto res)
        {
            var mEmp = Regex.Match(texto, @"(?:EMPRESA|RAZ[ÓO]N SOCIAL|CONTRIBUYENTE)\s*[:\-]\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            if (mEmp.Success) res.RazonSocialDetectada = mEmp.Groups[1].Value.Trim();

            var mRuc = Regex.Match(texto, @"(?:R\.?U\.?C\.?|N[ÚU]MERO DE IDENTIFICACI[ÓO]N)\s*[:\-]?\s*(\d{13})(?!\d)", RegexOptions.IgnoreCase);
            if (mRuc.Success) res.RucDetectado = mRuc.Groups[1].Value;

            var mPer = Regex.Match(texto, @"PERIODO\s*[:\-]?\s*Desde\s*\d{2}/\d{2}/(20\d{2})\s*hasta\s*\d{2}/\d{2}/(20\d{2})", RegexOptions.IgnoreCase);
            if (mPer.Success && int.TryParse(mPer.Groups[2].Value, out int yPer))
                res.EjercicioDetectado = yPer;
            else
            {
                var mEj = Regex.Match(texto, @"(?:EJERCICIO FISCAL(?:\s+SUJETO A RECLAMO)?|AL\s+31\s+DE\s+DICIEMBRE\s+DE)\s*[:\-]?\s*(20\d{2})\b", RegexOptions.IgnoreCase);
                if (mEj.Success && int.TryParse(mEj.Groups[1].Value, out int yEj))
                    res.EjercicioDetectado = yEj;
            }

            var mCta = Regex.Match(texto, @"No\.?\s*de\s*Cuenta\s*[:\-]\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            var mDesc = Regex.Match(texto, @"Descripci[óo]n\s*[:\-]\s*([^\r\n]+)", RegexOptions.IgnoreCase);
            if (mCta.Success)
                res.CuentaContable = (mCta.Groups[1].Value.Trim() + (mDesc.Success ? " - " + mDesc.Groups[1].Value.Trim() : "")).Trim();
        }

        private static void ExtraerMayorContable(ResultadoLecturaUniversalDto lectura, int anioFiscal, string codigoTipo, AnalisisDocInteligenteDto res)
        {
            if (lectura.HojasExcel.Count == 0) return;
            var hoja = lectura.HojasExcel[0];
            int idxHeader = -1;
            int cFecha = -1, cComp = -1, cRef = -1, cDet1 = -1, cDet2 = -1, cDeb = -1, cCred = -1, cSal = -1;

            for (int r = 0; r < Math.Min(hoja.Filas.Count, 30); r++)
            {
                var row = hoja.Filas[r];
                int hits = 0;
                for (int c = 0; c < row.Count; c++)
                {
                    string h = NormalizarTexto(Convert.ToString(row[c] ?? ""));
                    if (h.Contains("FECHA")) { cFecha = c; hits++; }
                    else if (h.Contains("COMPROB")) { cComp = c; hits++; }
                    else if (h.Contains("REFERENCIA")) { cRef = c; hits++; }
                    else if (h.Contains("DETALLE1")) { cDet1 = c; }
                    else if (h.Contains("DETALLE2")) { cDet2 = c; }
                    else if (h.Contains("DEBITO") || h.Contains("CARGO")) { cDeb = c; hits++; }
                    else if (h.Contains("CREDITO") || h.Contains("ABONO")) { cCred = c; hits++; }
                    else if (h.Contains("SALDO")) { cSal = c; hits++; }
                }
                if (hits >= 3) { idxHeader = r; break; }
            }

            if (idxHeader < 0)
            {
                res.Alertas.Add("No se encontró fila de encabezados estándar de libro mayor (Fecha, Comprobante, Débito, Crédito, Saldo).");
                return;
            }

            decimal totalDeb = 0m, totalCred = 0m, ultimoSal = 0m;
            var aniosVistos = new Dictionary<int, int>();

            for (int r = idxHeader + 1; r < hoja.Filas.Count; r++)
            {
                var row = hoja.Filas[r];
                string rowText = string.Join(" ", row.Select(x => Convert.ToString(x ?? "")));
                string uRow = NormalizarTexto(rowText);
                if (string.IsNullOrWhiteSpace(uRow)) continue;
                if (uRow.Contains("SALDO ANTERIOR") || uRow.Contains("SUMAN") || uRow.StartsWith("TOTAL")) continue;

                DateTime? fec = cFecha >= 0 && cFecha < row.Count ? ParseFecha(row[cFecha]) : null;
                if (fec.HasValue)
                    aniosVistos[fec.Value.Year] = aniosVistos.TryGetValue(fec.Value.Year, out int cnt) ? cnt + 1 : 1;

                decimal deb = cDeb >= 0 && cDeb < row.Count ? ParseDec(row[cDeb]) : 0m;
                decimal cred = cCred >= 0 && cCred < row.Count ? ParseDec(row[cCred]) : 0m;
                decimal sal = cSal >= 0 && cSal < row.Count ? ParseDec(row[cSal]) : 0m;
                if (deb == 0m && cred == 0m && sal == 0m) continue;

                string comp = cComp >= 0 && cComp < row.Count ? Convert.ToString(row[cComp] ?? "").Trim() : "";
                string refr = cRef >= 0 && cRef < row.Count ? Convert.ToString(row[cRef] ?? "").Trim() : "";
                string d1 = cDet1 >= 0 && cDet1 < row.Count ? Convert.ToString(row[cDet1] ?? "").Trim() : "";
                string d2 = cDet2 >= 0 && cDet2 < row.Count ? Convert.ToString(row[cDet2] ?? "").Trim() : "";

                string rucAg = "";
                string claveDigits = NormalizarDigitos(d2);
                if (claveDigits.Length == 49) rucAg = claveDigits.Substring(10, 13);

                totalDeb += deb;
                totalCred += cred;
                ultimoSal = sal;

                res.RegistrosExtraidos.Add(new RegistroContableRentaDto
                {
                    AnioFiscal = anioFiscal,
                    CodigoTipo = codigoTipo,
                    CuentaCodigo = ExtraerCodigoCuenta(res.CuentaContable),
                    CuentaNombre = res.CuentaContable ?? "",
                    FechaMovimiento = fec,
                    NumeroComprobante = !string.IsNullOrEmpty(refr) ? refr : comp,
                    IdentificacionEmisor = rucAg,
                    Descripcion = (d1 + " " + d2).Trim(),
                    Debito = decimal.Round(deb, 2),
                    Credito = decimal.Round(cred, 2),
                    Saldo = decimal.Round(sal, 2)
                });
            }

            if (!res.EjercicioDetectado.HasValue && aniosVistos.Count > 0)
            {
                int anioDom = aniosVistos.OrderByDescending(k => k.Value).First().Key;
                res.EjercicioDetectado = anioDom;
                if (anioFiscal > 0 && anioDom != anioFiscal)
                {
                    res.EstadoValidacion = ValOtroEjercicio;
                    res.Alertas.Add("Las fechas del mayor corresponden al año " + anioDom + " y no al ejercicio " + anioFiscal + ".");
                }
            }

            res.MontoPrincipal = decimal.Round(totalDeb > 0m ? totalDeb : ultimoSal, 2);
            res.ValidacionesEjecutadas.Add("Mayor leído: " + res.RegistrosExtraidos.Count + " movimientos, Débito total $" + totalDeb.ToString("N2", CultureInfo.InvariantCulture) + ".");
        }

        private static void ExtraerDetalleComprobantes(ResultadoLecturaUniversalDto lectura, int anioFiscal, string codigoTipo, AnalisisDocInteligenteDto res)
        {
            if (lectura.HojasExcel.Count == 0) return;
            var hoja = lectura.HojasExcel[0];
            int idxHeader = -1;
            int cComp = 0, cAut = 1, cFec = 2, cRuc = 3, cBase = 4, cPct = 5, cVal = 6;

            for (int r = 0; r < Math.Min(hoja.Filas.Count, 20); r++)
            {
                var row = hoja.Filas[r];
                int hits = 0;
                for (int c = 0; c < row.Count; c++)
                {
                    string h = NormalizarTexto(Convert.ToString(row[c] ?? ""));
                    if (h.Contains("COMPROBANTE")) { cComp = c; hits++; }
                    else if (h.Contains("AUTORIZACION")) { cAut = c; hits++; }
                    else if (h.Contains("FECHA")) { cFec = c; hits++; }
                    else if (h.Contains("RUC")) { cRuc = c; hits++; }
                    else if (h.Contains("BASE IMPONIBLE")) { cBase = c; hits++; }
                    else if (h.Contains("RETENCION") && h.Contains("%")) { cPct = c; hits++; }
                    else if (h.Contains("VALOR RETENIDO")) { cVal = c; hits++; }
                }
                if (hits >= 4) { idxHeader = r; break; }
            }

            if (idxHeader < 0)
            {
                res.Alertas.Add("No se encontraron las 7 columnas oficiales del detalle de retenciones.");
                return;
            }

            decimal sumRet = 0m;
            var exactos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int dupReales = 0;

            for (int r = idxHeader + 1; r < hoja.Filas.Count; r++)
            {
                var row = hoja.Filas[r];
                string comp = cComp < row.Count ? Convert.ToString(row[cComp] ?? "").Trim() : "";
                string aut = cAut < row.Count ? Convert.ToString(row[cAut] ?? "").Trim() : "";
                string uComp = NormalizarTexto(comp);
                if (string.IsNullOrEmpty(comp) || uComp.Contains("TOTAL") || uComp.Contains("JUSTIFICACION")) continue;

                DateTime? fec = cFec < row.Count ? ParseFecha(row[cFec]) : null;
                string rucAg = cRuc < row.Count ? NormalizarDigitos(Convert.ToString(row[cRuc] ?? "")) : "";
                decimal baseImp = cBase < row.Count ? ParseDec(row[cBase]) : 0m;
                decimal pct = cPct < row.Count ? ParseDec(row[cPct]) : 0m;
                decimal valRet = cVal < row.Count ? ParseDec(row[cVal]) : 0m;
                if (valRet == 0m && baseImp == 0m) continue;

                // No marcar como duplicado múltiples líneas del mismo comprobante con diferente % o base
                string keyExacta = NormalizarDigitos(comp) + "|" + NormalizarDigitos(aut) + "|" + baseImp.ToString("F2", CultureInfo.InvariantCulture) + "|" + pct.ToString("F4", CultureInfo.InvariantCulture) + "|" + valRet.ToString("F2", CultureInfo.InvariantCulture);
                if (!exactos.Add(keyExacta)) dupReales++;

                sumRet += valRet;
                res.RegistrosExtraidos.Add(new RegistroContableRentaDto
                {
                    AnioFiscal = anioFiscal,
                    CodigoTipo = codigoTipo,
                    FechaMovimiento = fec,
                    NumeroComprobante = comp,
                    IdentificacionEmisor = rucAg,
                    Descripcion = string.IsNullOrEmpty(aut) ? "Físico" : aut,
                    Debito = decimal.Round(baseImp, 2),
                    Credito = decimal.Round(pct, 4),
                    Saldo = decimal.Round(valRet, 2)
                });
            }

            if (dupReales > 0)
                res.Alertas.Add("Se detectaron " + dupReales + " línea(s) duplicada(s) exacta(s) en el detalle.");
            res.MontoPrincipal = decimal.Round(sumRet, 2);
            res.ValidacionesEjecutadas.Add("Detalle SRI leído: " + res.RegistrosExtraidos.Count + " líneas, Total retenido $" + sumRet.ToString("N2", CultureInfo.InvariantCulture) + ".");
        }

        private static void ExtraerBalanceGeneral(ResultadoLecturaUniversalDto lectura, AnalisisDocInteligenteDto res)
        {
            string txt = ConstruirTextoCompleto(lectura);
            res.TotalActivos = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DE\s+)?ACTIVOS?)\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.TotalPasivos = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DE\s+)?PASIVOS?)\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.TotalPatrimonio = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DEL\s+)?PATRIMONIO(?:\s+NETO)?)\s*[:\-]?\s*\$?\s*([\d.,]+)");

            if (res.TotalActivos.HasValue) res.MontoPrincipal = res.TotalActivos.Value;

            if (res.TotalActivos.HasValue && res.TotalPasivos.HasValue && res.TotalPatrimonio.HasValue)
            {
                decimal diff = Math.Abs(res.TotalActivos.Value - (res.TotalPasivos.Value + res.TotalPatrimonio.Value));
                if (diff > 0.05m)
                    res.Alertas.Add("La ecuación contable no cuadra: Activos ($" + res.TotalActivos.Value.ToString("N2") + ") != Pasivos + Patrimonio ($" + (res.TotalPasivos.Value + res.TotalPatrimonio.Value).ToString("N2") + ").");
                else
                    res.ValidacionesEjecutadas.Add("Ecuación contable verificada (Activos = Pasivos + Patrimonio).");
            }
            else
            {
                res.Alertas.Add("No se pudieron identificar los tres totales del Balance (Activos, Pasivos, Patrimonio).");
            }
        }

        private static void ExtraerEstadoResultados(ResultadoLecturaUniversalDto lectura, AnalisisDocInteligenteDto res)
        {
            string txt = ConstruirTextoCompleto(lectura);
            res.Ingresos = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DE\s+)?INGRESOS)\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.Costos = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DE\s+)?COSTOS)\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.Gastos = BuscarTotalEtiqueta(txt, @"(?:TOTAL\s+(?:DE\s+)?GASTOS)\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.Utilidad = BuscarTotalEtiqueta(txt, @"(?:UTILIDAD|P[ÉE]RDIDA)(?:\s+NETA|\s+DEL\s+EJERCICIO)?\s*[:\-]?\s*\$?\s*([\d.,]+)");
            res.MontoPrincipal = res.Utilidad ?? res.Ingresos;
            res.ValidacionesEjecutadas.Add("Estado de Resultados leído (Ingresos, Costos, Gastos, Utilidad).");
        }

        private static void ExtraerAsientoCompensacion(ResultadoLecturaUniversalDto lectura, int anioFiscal, string codigoTipo, AnalisisDocInteligenteDto res)
        {
            if (lectura.HojasExcel.Count == 0) return;
            var hoja = lectura.HojasExcel[0];
            decimal sumD = 0m, sumC = 0m;
            foreach (var row in hoja.Filas.Skip(1))
            {
                if (row.Count < 4) continue;
                decimal d = ParseDec(row[row.Count - 2]);
                decimal c = ParseDec(row[row.Count - 1]);
                if (d == 0m && c == 0m) continue;
                sumD += d; sumC += c;
                res.RegistrosExtraidos.Add(new RegistroContableRentaDto
                {
                    AnioFiscal = anioFiscal,
                    CodigoTipo = codigoTipo,
                    CuentaCodigo = Convert.ToString(row[0] ?? "").Trim(),
                    CuentaNombre = Convert.ToString(row[1] ?? "").Trim(),
                    Debito = decimal.Round(d, 2),
                    Credito = decimal.Round(c, 2),
                    Saldo = decimal.Round(d - c, 2)
                });
            }
            if (res.RegistrosExtraidos.Count > 0 && Math.Abs(sumD - sumC) > 0.05m)
                res.Alertas.Add("El asiento de compensación no está cuadrado (Débitos $" + sumD.ToString("N2") + " vs Créditos $" + sumC.ToString("N2") + ").");
            res.MontoPrincipal = decimal.Round(sumD, 2);
        }

        private static void ExtraerPlanCuentas(ResultadoLecturaUniversalDto lectura, int anioFiscal, string codigoTipo, AnalisisDocInteligenteDto res)
        {
            if (lectura.HojasExcel.Count == 0) return;
            foreach (var hoja in lectura.HojasExcel)
            {
                foreach (var row in hoja.Filas)
                {
                    if (row.Count < 2) continue;
                    string cod = Convert.ToString(row[0] ?? "").Trim();
                    string nom = Convert.ToString(row[1] ?? "").Trim();
                    if (!Regex.IsMatch(cod, @"^\d+(\.\d+)*$")) continue;
                    res.RegistrosExtraidos.Add(new RegistroContableRentaDto
                    {
                        AnioFiscal = anioFiscal,
                        CodigoTipo = codigoTipo,
                        CuentaCodigo = cod.Length > 50 ? cod.Substring(0, 50) : cod,
                        CuentaNombre = nom.Length > 200 ? nom.Substring(0, 200) : nom,
                        Descripcion = nom
                    });
                }
            }
            res.ValidacionesEjecutadas.Add("Plan de cuentas leído: " + res.RegistrosExtraidos.Count + " cuentas catalogadas.");
        }

        private static decimal? BuscarTotalEtiqueta(string texto, string pattern)
        {
            var m = Regex.Match(texto, pattern, RegexOptions.IgnoreCase);
            if (!m.Success) return null;
            return ParseDec(m.Groups[1].Value);
        }

        private static DateTime? ParseFecha(object val)
        {
            if (val == null) return null;
            if (val is DateTime dt) return dt;
            string s = Convert.ToString(val, CultureInfo.InvariantCulture).Trim();
            if (DateTime.TryParseExact(s, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
                return parsed;
            if (DateTime.TryParse(s, out parsed)) return parsed;
            return null;
        }

        private static decimal ParseDec(object val)
        {
            if (val == null) return 0m;
            if (val is decimal d) return d;
            if (val is double db) return (decimal)db;
            if (val is int iv) return iv;
            string s = Convert.ToString(val, CultureInfo.InvariantCulture).Trim();
            if (string.IsNullOrEmpty(s)) return 0m;
            s = Regex.Replace(s, @"[^\d.,\-]", "");
            if (s.Contains(",") && s.Contains("."))
            {
                if (s.LastIndexOf(',') > s.LastIndexOf('.'))
                    s = s.Replace(".", "").Replace(",", ".");
                else
                    s = s.Replace(",", "");
            }
            else if (s.Contains(","))
            {
                var parts = s.Split(',');
                if (parts.Length == 2 && parts[1].Length <= 2) s = s.Replace(",", ".");
                else s = s.Replace(",", "");
            }
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal res) ? res : 0m;
        }

        private static bool CoincideRazonSocial(string detectada, string esperada)
        {
            var t1 = NormalizarTexto(detectada).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToList();
            var t2 = NormalizarTexto(esperada).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).ToList();
            if (t1.Count == 0 || t2.Count == 0) return true;
            int hits = t2.Count(w => t1.Contains(w));
            return hits >= Math.Max(1, t2.Count / 2);
        }

        private static string ExtraerCodigoCuenta(string cta)
        {
            if (string.IsNullOrWhiteSpace(cta)) return string.Empty;
            var m = Regex.Match(cta, @"\b(\d+(?:\.\d+)+)\b");
            return m.Success ? m.Groups[1].Value : string.Empty;
        }

        private static string NormalizarTexto(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            string norm = s.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char ch in norm)
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToUpperInvariant(ch));
            return sb.ToString();
        }

        private static string NormalizarDigitos(string s) => Regex.Replace(s ?? string.Empty, "[^0-9]", "");
        private static string Recortar(string s, int max) => string.IsNullOrEmpty(s) ? s : (s.Length <= max ? s : s.Substring(0, max));
        private static void AddDec(SqlCommand cmd, string name, decimal? val)
        {
            var p = cmd.Parameters.Add(name, SqlDbType.Decimal);
            p.Precision = 18;
            p.Scale = 2;
            p.Value = val.HasValue ? (object)val.Value : DBNull.Value;
        }
    }
}
