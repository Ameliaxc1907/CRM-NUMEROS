using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Hosting;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace AspxMvc.GestionTributaria
{
    public sealed class InformeDiagnosticoModeloDto
    {
        public string OrigenTipo { get; set; }
        public int OrigenId { get; set; }
        public string RazonSocial { get; set; }
        public string Ruc { get; set; }
        public string Servicio { get; set; }
        public int ServicioId { get; set; }
        public string AnalistaNombre { get; set; }
        public DateTime FechaInforme { get; set; }
        public MatrizAnalisisRentaDto Matriz { get; set; }
        public bool TieneCuadro2 { get; set; }
        public List<FilaMatrizRentaDto> FilasCuadro1 { get; private set; }
        public List<FilaMatrizRentaDto> FilasCuadro2 { get; private set; }
        public List<string> ObservacionesNarrativas { get; private set; }
        public string TextoObservaciones { get; set; }
        public string TextoConclusiones { get; set; }
        public string TextoIva { get; set; }
        public string PeriodoIva { get; set; }
        public decimal? ValorIva { get; set; }
        public decimal? ValorRecuperableFinal { get; set; }
        public List<Tuple<string, string>> FilasResumen { get; private set; }

        public InformeDiagnosticoModeloDto()
        {
            FilasCuadro1 = new List<FilaMatrizRentaDto>();
            FilasCuadro2 = new List<FilaMatrizRentaDto>();
            ObservacionesNarrativas = new List<string>();
            FilasResumen = new List<Tuple<string, string>>();
            FechaInforme = DateTime.Now;
            ServicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
        }
    }

    public sealed class InformeDiagnosticoAlmacenadoDto
    {
        public int Id { get; set; }
        public string OrigenTipo { get; set; }
        public int OrigenId { get; set; }
        public int Version { get; set; }
        public string Estado { get; set; }
        public bool TieneCuadro2 { get; set; }
        public string TextoObservaciones { get; set; }
        public string TextoConclusiones { get; set; }
        public string TextoIva { get; set; }
        public string PeriodoIva { get; set; }
        public decimal? ValorIva { get; set; }
        public decimal? ValorRecuperableFinal { get; set; }
        public string NombreArchivo { get; set; }
        public string HashSha256 { get; set; }
        public byte[] Contenido { get; set; }
        public string OrigenArchivo { get; set; }
        public bool EsActivo { get; set; }
        public string UsuarioGeneraNombre { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public string UsuarioModificaNombre { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public DateTime? FechaEnvioComercial { get; set; }
    }

    /// <summary>
    /// Generación, edición, versionado y trazabilidad del Informe de Diagnóstico en Word (.docx)
    /// para Reclamo de Renta Empresas (servicio 68) utilizando DocumentFormat.OpenXml.
    /// </summary>
    public static class RentaInformeDiagnosticoWordService
    {
        public const string PlantillaRelativa = "~/baseFormato/1. MODELO INFORME DIAGNOSTICO1.docx";
        public const string EstadoBorrador = "BORRADOR";
        public const string EstadoEnviadoComercial = "ENVIADO_COMERCIAL";

        private static readonly string[] CasillerosCuadro1Base = { "849", "850", "854", "857", "861", "866", "870" };
        private static readonly string[] CasillerosCuadro1NaturalesBase = { "832", "828", "839", "063", "845", "846", "850", "851", "856", "869" };

        public static string ResolverRutaPlantilla()
        {
            string ruta = HostingEnvironment.MapPath(PlantillaRelativa);
            if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
                return ruta;
            string alt = Path.Combine(AppDomain.CurrentDomain.BaseDirectory ?? string.Empty, "baseFormato", "1. MODELO INFORME DIAGNOSTICO1.docx");
            if (File.Exists(alt)) return alt;
            string cwd = Path.Combine(Directory.GetCurrentDirectory() ?? string.Empty, "baseFormato", "1. MODELO INFORME DIAGNOSTICO1.docx");
            return File.Exists(cwd) ? cwd : null;
        }

        public static bool TablaExiste()
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                return TablaExiste(cn, null);
            }
        }

        private static bool TablaExiste(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaInformeDiagnostico', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }

        public static InformeDiagnosticoModeloDto ConstruirModeloDesdeAnalisis(
            string origenTipo,
            int origenId,
            string ruc,
            string razonSocial,
            string analistaNombre,
            List<int> periodos,
            decimal? valorRecuperableAprobado = null,
            int servicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
        {
            bool esNaturales = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId;
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(origenTipo, origenId, periodos, servicioId);
            var modelo = new InformeDiagnosticoModeloDto
            {
                OrigenTipo = origenTipo,
                OrigenId = origenId,
                Ruc = (ruc ?? string.Empty).Trim(),
                RazonSocial = string.IsNullOrWhiteSpace(razonSocial) ? "Contribuyente" : razonSocial.Trim(),
                ServicioId = esNaturales ? OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId : OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId,
                Servicio = esNaturales ? "RECLAMO DE RENTA NATURALES" : "RECLAMO DE RENTA EMPRESAS",
                AnalistaNombre = string.IsNullOrWhiteSpace(analistaNombre) ? "Analista" : analistaNombre.Trim(),
                Matriz = matriz
            };

            string[] baseCuadro1 = esNaturales ? CasillerosCuadro1NaturalesBase : CasillerosCuadro1Base;
            // Cuadro No. 1: filas de Declaración SRI (original extraída, sin ajustes)
            foreach (var f in matriz.Filas)
            {
                bool esBase = baseCuadro1.Contains(f.Casillero);
                bool tieneDato = f.PorAnio.Values.Any(c => c != null && ((c.ValorDeclarado.HasValue && c.ValorDeclarado.Value != 0m) || c.RequiereRevision));
                if (esBase || tieneDato)
                    modelo.FilasCuadro1.Add(f);
            }

            // Detectar diferencias / ajustes reales para Cuadro No. 2
            var inv = CultureInfo.InvariantCulture;
            var diferenciasNarrativas = new List<string>();
            var observacionesManuales = new List<string>();

            foreach (var f in matriz.Filas)
            {
                bool filaConAjuste = f.PorAnio.Values.Any(c => c != null && (c.FueModificado || !string.IsNullOrWhiteSpace(c.Observacion)));
                if (filaConAjuste)
                    modelo.FilasCuadro2.Add(f);

                foreach (int anio in matriz.Periodos)
                {
                    if (!f.PorAnio.TryGetValue(anio, out var c) || c == null) continue;
                    if (c.FueModificado)
                    {
                        decimal dec = c.ValorDeclarado ?? 0m;
                        decimal aj = c.ValorAjustado ?? dec;
                        decimal dif = aj - dec;
                        diferenciasNarrativas.Add(string.Format(inv,
                            "Luego de revisar las declaraciones presentadas se pudo observar que, en el año {0}, se registró en el casillero {1} ({2}) el valor de $ {3:N2}; sin embargo, conforme al análisis documental corresponde el valor de $ {4:N2}, identificándose una diferencia de $ {5:N2}.",
                            anio, f.Casillero, f.Descripcion, dec, aj, dif));
                    }
                    if (!string.IsNullOrWhiteSpace(c.Observacion))
                    {
                        observacionesManuales.Add(string.Format(inv,
                            "Año {0} - Casillero {1}: {2}", anio, f.Casillero, c.Observacion.Trim()));
                    }
                }
            }

            // Verificar consistencia de arrastre entre ejercicios (casillero 861 en F101, 850 en F102/102A vs saldo a favor del año N-1)
            string casArrastre = esNaturales ? "850" : "861";
            for (int i = 1; i < matriz.Periodos.Count; i++)
            {
                int anioAnt = matriz.Periodos[i - 1];
                int anioAct = matriz.Periodos[i];
                if (!matriz.ResumenPorAnio.TryGetValue(anioAnt, out var resAnt)) continue;
                var filaArrastre = matriz.Filas.FirstOrDefault(x => x.Casillero == casArrastre);
                if (filaArrastre != null && filaArrastre.PorAnio.TryGetValue(anioAct, out var cArr) && cArr != null && cArr.ValorDeclarado.HasValue)
                {
                    decimal declArr = cArr.ValorDeclarado.Value;
                    decimal saldoAnt = resAnt.SaldoFavorDeclarado;
                    if (saldoAnt > 0m && declArr != saldoAnt)
                    {
                        decimal difArrastre = saldoAnt - declArr;
                        diferenciasNarrativas.Add(string.Format(inv,
                            "En el año {0}, se registró en el casillero {1} (crédito tributario de años anteriores) el valor de $ {2:N2}, sin embargo, el saldo a favor del año {3} corresponde a $ {4:N2}, existiendo una diferencia de $ {5:N2} pendiente de verificar.",
                            anioAct, casArrastre, declArr, anioAnt, saldoAnt, difArrastre));
                        if (!modelo.FilasCuadro2.Contains(filaArrastre))
                            modelo.FilasCuadro2.Add(filaArrastre);
                    }
                }
            }

            modelo.TieneCuadro2 = modelo.FilasCuadro2.Count > 0;
            modelo.ObservacionesNarrativas.AddRange(diferenciasNarrativas);
            modelo.ObservacionesNarrativas.AddRange(observacionesManuales);
            modelo.TextoObservaciones = modelo.ObservacionesNarrativas.Count > 0
                ? string.Join(Environment.NewLine + Environment.NewLine, modelo.ObservacionesNarrativas)
                : string.Empty;

            // Sección 3: Resumen del análisis (valores finales del último ejercicio analizado)
            int? ultimoAnio = matriz.Periodos.Count > 0 ? (int?)matriz.Periodos.Last() : null;
            decimal ValorFinal(string cas, out bool identificado)
            {
                identificado = false;
                if (!ultimoAnio.HasValue) return 0m;
                var f = matriz.Filas.FirstOrDefault(x => x.Casillero == cas);
                if (f == null || !f.PorAnio.TryGetValue(ultimoAnio.Value, out var c) || c == null) return 0m;
                if (c.ValorAjustado.HasValue) { identificado = true; return c.ValorAjustado.Value; }
                if (c.ValorDeclarado.HasValue) { identificado = true; return c.ValorDeclarado.Value; }
                return 0m;
            }

            bool idImp, idAnt, idCredAnt, idRet, idCredIsd, idRimpe, idSaldo;
            decimal impCausado = ValorFinal("850", out idImp);
            decimal antPagado = ValorFinal("851", out idAnt);
            decimal credAnt = ValorFinal("855", out idCredAnt);
            decimal ret = ValorFinal("857", out idRet);
            decimal credAniosAnt = ValorFinal("861", out var id861);
            decimal credIsd = ValorFinal("862", out idCredIsd) + ValorFinal("863", out var id863);
            decimal rimpe = ValorFinal("063", out idRimpe);

            decimal saldoFinalCalc = 0m;
            if (ultimoAnio.HasValue && matriz.ResumenPorAnio.TryGetValue(ultimoAnio.Value, out var resUlt))
            {
                saldoFinalCalc = resUlt.SaldoFavorCalculado > 0m ? resUlt.SaldoFavorCalculado : resUlt.SaldoFavorDeclarado;
                idSaldo = true;
            }
            else
            {
                idSaldo = false;
            }

            decimal valorRecFinal = valorRecuperableAprobado.HasValue && valorRecuperableAprobado.Value > 0m
                ? valorRecuperableAprobado.Value
                : saldoFinalCalc;
            modelo.ValorRecuperableFinal = valorRecFinal > 0m ? (decimal?)valorRecFinal : null;

            string Fmt(decimal val, bool ok) { return ok ? "$ " + val.ToString("N2", inv) : "Pendiente / No aplica"; }

            if (esNaturales)
            {
                decimal baseImp = ValorFinal("832", out var idBase);
                decimal impCausadoNat = ValorFinal("839", out var idImpNat);
                decimal antNat = ValorFinal("840", out var idAntNat) + ValorFinal("843", out var idCredAntF102);
                decimal retFteNat = ValorFinal("845", out var idRetFte);
                decimal retDepNat = ValorFinal("846", out var idRetDep);
                decimal otrosCredNat = ValorFinal("847", out var id847) + ValorFinal("848", out var id848) + ValorFinal("852", out var id852);
                decimal credAniosNat = ValorFinal("850", out var id850Nat);
                decimal isdNat = ValorFinal("851", out var id851Nat);
                decimal subSaldoNat = ValorFinal("856", out var id856Nat);

                modelo.FilasResumen.Add(Tuple.Create("Base imponible gravada (832)", Fmt(baseImp, idBase)));
                modelo.FilasResumen.Add(Tuple.Create("Impuesto a la Renta causado (839)", Fmt(impCausadoNat, idImpNat)));
                modelo.FilasResumen.Add(Tuple.Create("Anticipo pagado / Crédito anticipo", Fmt(antNat, idAntNat || idCredAntF102)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Retenciones en la fuente del ejercicio (845)", Fmt(retFteNat, idRetFte)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Retenciones en relación de dependencia (846)", Fmt(retDepNat, idRetDep)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Otros créditos y exoneraciones (847/848/852)", Fmt(otrosCredNat, id847 || id848 || id852)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Crédito tributario años anteriores (850)", Fmt(credAniosNat, id850Nat)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Crédito tributario por ISD (851)", Fmt(isdNat, id851Nat)));
                modelo.FilasResumen.Add(Tuple.Create("Subtotal saldo a favor (856)", Fmt(subSaldoNat > 0m ? subSaldoNat : saldoFinalCalc, id856Nat || idSaldo)));
                modelo.FilasResumen.Add(Tuple.Create("Saldo a favor del contribuyente (869)", Fmt(saldoFinalCalc, idSaldo)));
            }
            else
            {
                modelo.FilasResumen.Add(Tuple.Create("Impuesto causado", Fmt(impCausado, idImp)));
                modelo.FilasResumen.Add(Tuple.Create("Anticipo pagado", Fmt(antPagado, idAnt)));
                modelo.FilasResumen.Add(Tuple.Create("Crédito tributario por anticipo", Fmt(credAnt, idCredAnt)));
                modelo.FilasResumen.Add(Tuple.Create("(-) Retenciones de Impuesto a la Renta", Fmt(ret, idRet)));
                modelo.FilasResumen.Add(Tuple.Create("Crédito tributario años anteriores", Fmt(credAniosAnt, id861)));
                modelo.FilasResumen.Add(Tuple.Create("Valor no compensado Impuesto a la Renta", Fmt(Math.Max(0m, impCausado - ret - credAniosAnt), idImp || idRet)));
                modelo.FilasResumen.Add(Tuple.Create("Crédito tributario Impuesto a la Renta", Fmt(saldoFinalCalc, idSaldo)));
                modelo.FilasResumen.Add(Tuple.Create("Crédito tributario ISD", Fmt(credIsd, idCredIsd || id863)));
                modelo.FilasResumen.Add(Tuple.Create("Impuesto a la Renta RIMPE", Fmt(rimpe, idRimpe)));
                modelo.FilasResumen.Add(Tuple.Create("Saldo a favor acumulado", Fmt(saldoFinalCalc, idSaldo)));
            }

            // Conclusiones y recomendaciones coherentes con los resultados reales
            var conclusiones = new List<string>();
            if (matriz.Periodos.Count > 1)
            {
                conclusiones.Add(string.Format(inv,
                    "1. De la revisión de los ejercicios fiscales {0}, se analiza la evolución del crédito tributario de Impuesto a la Renta; se recomienda verificar las fechas de presentación y prescripción de los saldos a favor originados en períodos anteriores.",
                    string.Join(", ", matriz.Periodos)));
            }
            else if (ultimoAnio.HasValue)
            {
                conclusiones.Add(string.Format(inv,
                    "1. De la revisión del ejercicio fiscal {0}, se recomienda verificar la fecha de declaración y vigencia del saldo a favor reportado.",
                    ultimoAnio.Value));
            }

            if (modelo.TieneCuadro2)
            {
                conclusiones.Add(string.Format(inv,
                    "2. Considerando las diferencias y ajustes registrados en el análisis (Cuadro No. 2), el valor recuperable estimado asciende a $ {0:N2}, el cual podría variar tras la validación documental definitiva.",
                    valorRecFinal));
            }
            else if (valorRecFinal > 0m)
            {
                conclusiones.Add(string.Format(inv,
                    "2. Conforme a la declaración revisada sin ajustes pendientes, el valor recuperable estimado al SRI asciende a $ {0:N2}.",
                    valorRecFinal));
            }

            conclusiones.Add("3. Es importante señalar que la conciliación contable y los comprobantes de retención en la fuente pueden influir en el valor definitivo a solicitar ante el SRI.");
            modelo.TextoConclusiones = string.Join(Environment.NewLine, conclusiones);

            // Sección IVA: recuperar únicamente si existe fuente validada en el CRM
            CargarInfoIvaValidada(origenTipo, origenId, modelo);
            return modelo;
        }

        private static void CargarInfoIvaValidada(string origenTipo, int origenId, InformeDiagnosticoModeloDto modelo)
        {
            try
            {
                using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                {
                    cn.Open();
                    string ruc = (modelo.Ruc ?? string.Empty).Trim();
                    if (!string.IsNullOrEmpty(ruc))
                    {
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto', N'U') IS NOT NULL
                            BEGIN
                                SELECT TOP (1) s.Valor, s.PeriodoFinal
                                FROM dbo.PreanalisisIvaProspecto s WITH (NOLOCK)
                                LEFT JOIN dbo.GTSUPERINTENDENCIACLIENTES p ON s.EsClientePotencial=0 AND p.idClienteSuperintendencia=s.ProspectoId
                                WHERE s.Estado='FAVORABLE' AND s.Valor IS NOT NULL AND p.ruc = @ruc
                                ORDER BY s.FechaActualizacion DESC;
                            END", cn))
                        {
                            cmd.Parameters.Add("@ruc", SqlDbType.VarChar, 30).Value = ruc;
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (rd.Read() && !rd.IsDBNull(0))
                                {
                                    decimal val = rd.GetDecimal(0);
                                    DateTime? pFin = rd.IsDBNull(1) ? (DateTime?)null : rd.GetDateTime(1);
                                    string perTxt = pFin.HasValue ? pFin.Value.ToString("MMMM yyyy", CultureInfo.GetCultureInfo("es-EC")) : "último período revisado";
                                    modelo.ValorIva = val;
                                    modelo.PeriodoIva = perTxt;
                                    modelo.TextoIva = string.Format(CultureInfo.InvariantCulture,
                                        "Se ha revisado la última declaración enviada de {0}, y en la misma se ha podido establecer que, considerando las retenciones declaradas, el crédito tributario por retenciones de IVA es de $ {1:N2}.",
                                        perTxt, val);
                                    return;
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Si no hay tabla/dato validado, no inventar información de IVA
            }

            modelo.ValorIva = null;
            modelo.PeriodoIva = "Pendiente de información";
            modelo.TextoIva = "Pendiente de información: no se registra un análisis o declaración de IVA validada para este contribuyente en el módulo.";
        }

        public static InformeDiagnosticoAlmacenadoDto AsegurarPlantillaEnBorradorGenerado(
            InformeDiagnosticoAlmacenadoDto inf,
            string ruc,
            string razonSocial,
            List<int> periodos,
            int usuarioId,
            string usuarioNombre)
        {
            if (inf == null) return null;
            if (inf.Estado == EstadoBorrador
                && string.Equals(inf.OrigenArchivo, "GENERADO", StringComparison.OrdinalIgnoreCase)
                && EsDocumentoSinPlantillaOficial(inf.Contenido))
            {
                return GuardarEdicionYRegenerar(
                    inf.OrigenTipo, inf.OrigenId, ruc, razonSocial, periodos,
                    inf.TextoObservaciones, inf.TextoConclusiones, inf.TextoIva,
                    inf.ValorRecuperableFinal, usuarioId, usuarioNombre);
            }
            return inf;
        }

        public static bool EsDocumentoSinPlantillaOficial(byte[] docxBytes)
        {
            if (docxBytes == null || docxBytes.Length < 4 || docxBytes[0] != 0x50 || docxBytes[1] != 0x4B)
                return true;
            try
            {
                using (var ms = new MemoryStream(docxBytes, false))
                using (var doc = WordprocessingDocument.Open(ms, false))
                {
                    if (doc.MainDocumentPart == null || !doc.MainDocumentPart.HeaderParts.Any())
                        return true;
                    string txt = doc.MainDocumentPart.Document?.Body?.InnerText ?? string.Empty;
                    return txt.IndexOf("Elaborado por:", StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch
            {
                return true;
            }
        }

        public static byte[] GenerarDocxBytes(InformeDiagnosticoModeloDto modelo)
        {
            if (modelo == null) throw new ArgumentNullException(nameof(modelo));

            string rutaPlantilla = ResolverRutaPlantilla();
            if (string.IsNullOrEmpty(rutaPlantilla) || !File.Exists(rutaPlantilla))
                throw new FileNotFoundException(
                    "No se encontró la plantilla oficial '1. MODELO INFORME DIAGNOSTICO1.docx' en baseFormato/.",
                    PlantillaRelativa);

            byte[] baseBytes = File.ReadAllBytes(rutaPlantilla);
            using (var ms = new MemoryStream())
            {
                ms.Write(baseBytes, 0, baseBytes.Length);
                ms.Position = 0;
                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    AplicarDatosEnPlantilla(body, modelo);
                    doc.MainDocumentPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        private static void AplicarDatosEnPlantilla(Body body, InformeDiagnosticoModeloDto m)
        {
            var elementos = body.ChildElements.ToList();

            // 1. Razón Social (conservar formato exacto del modelo)
            var pRazon = elementos.OfType<Paragraph>().FirstOrDefault(p =>
                p.InnerText.Trim().StartsWith("Razón Social", StringComparison.OrdinalIgnoreCase));
            if (pRazon != null)
                ReemplazarRazonSocial(pRazon, m);

            // 2. Cuadro No. 1 (reemplazar la imagen de marcador por tabla nativa editable)
            var pC1Title = elementos.OfType<Paragraph>().FirstOrDefault(p =>
                NormalizarTexto(p.InnerText).StartsWith("CUADRO NO.1", StringComparison.OrdinalIgnoreCase) ||
                NormalizarTexto(p.InnerText).StartsWith("CUADRO NO. 1", StringComparison.OrdinalIgnoreCase));
            if (pC1Title != null)
            {
                ReemplazarTextoParrafoConservandoEstilo(pC1Title, "Cuadro No. 1");
                var pC1Img = body.Elements<Paragraph>()
                    .SkipWhile(p => p != pC1Title)
                    .Skip(1)
                    .FirstOrDefault(TieneContenidoGrafico);
                if (pC1Img != null)
                {
                    pC1Img.InsertBeforeSelf(ConstruirTablaCuadro1(m));
                    pC1Img.Remove();
                }
            }

            // 3. Sección 2. OBSERVACIONES + Cuadro No. 2 (omitir si no hay ajustes ni observaciones)
            var pSec2 = body.Elements<Paragraph>().FirstOrDefault(p =>
            {
                string t = NormalizarTexto(p.InnerText);
                return t.StartsWith("2.OBSERVACIONES", StringComparison.OrdinalIgnoreCase) ||
                       t.StartsWith("2. OBSERVACIONES", StringComparison.OrdinalIgnoreCase);
            });
            var pSec3 = body.Elements<Paragraph>().FirstOrDefault(p =>
                NormalizarTexto(p.InnerText).StartsWith("3. RESUMEN", StringComparison.OrdinalIgnoreCase));

            if (pSec2 != null && pSec3 != null)
            {
                var bloqueObs = ObtenerRangoInclusivoHasta(pSec2, pSec3);
                bool incluirObs = m.TieneCuadro2 || !string.IsNullOrWhiteSpace(m.TextoObservaciones);
                if (!incluirObs)
                {
                    foreach (var el in bloqueObs) el.Remove();
                }
                else
                {
                    ReemplazarTextoParrafoConservandoEstilo(pSec2, "2. OBSERVACIONES");

                    var pC2Title = bloqueObs.OfType<Paragraph>().FirstOrDefault(p =>
                        NormalizarTexto(p.InnerText).StartsWith("CUADRO NO.2", StringComparison.OrdinalIgnoreCase) ||
                        NormalizarTexto(p.InnerText).StartsWith("CUADRO NO. 2", StringComparison.OrdinalIgnoreCase));
                    var pC2Sub = bloqueObs.OfType<Paragraph>().FirstOrDefault(p =>
                        p.InnerText.IndexOf("valores que se cree debieron", StringComparison.OrdinalIgnoreCase) >= 0);
                    var pC2Img = bloqueObs.OfType<Paragraph>().FirstOrDefault(TieneContenidoGrafico);

                    int idxImg = pC2Img != null ? bloqueObs.IndexOf(pC2Img) : -1;
                    var pC2Spacer = (idxImg >= 0 && idxImg + 1 < bloqueObs.Count && string.IsNullOrWhiteSpace(bloqueObs[idxImg + 1].InnerText))
                        ? bloqueObs[idxImg + 1] as Paragraph
                        : null;

                    if (m.TieneCuadro2 && pC2Img != null)
                    {
                        if (pC2Title != null) ReemplazarTextoParrafoConservandoEstilo(pC2Title, "Cuadro No. 2");
                        pC2Img.InsertBeforeSelf(ConstruirTablaCuadro2(m));
                        pC2Img.Remove();
                    }
                    else
                    {
                        pC2Title?.Remove();
                        pC2Sub?.Remove();
                        pC2Img?.Remove();
                        pC2Spacer?.Remove();
                    }

                    // Párrafos narrativos de observaciones (clonar estilo exacto de p19)
                    var plantillasObs = bloqueObs.OfType<Paragraph>()
                        .Where(p => p.Parent != null && p != pSec2 && p != pC2Title && p != pC2Sub && p != pC2Spacer && !string.IsNullOrWhiteSpace(p.InnerText))
                        .ToList();
                    var refObs = plantillasObs.FirstOrDefault();
                    if (refObs != null)
                    {
                        var lineasObs = DividirLineasNoVacias(m.TextoObservaciones);
                        foreach (string parrafo in lineasObs)
                            refObs.InsertBeforeSelf(ClonarParrafoConTexto(refObs, parrafo, "120"));
                        foreach (var oldP in plantillasObs) oldP.Remove();
                    }
                }
            }

            // 4. Sección 3. RESUMEN DEL ANÁLISIS (siempre inicia en Página 2 mediante salto controlado)
            pSec3 = body.Elements<Paragraph>().FirstOrDefault(p =>
                NormalizarTexto(p.InnerText).StartsWith("3. RESUMEN", StringComparison.OrdinalIgnoreCase));
            var pSecConc = body.Elements<Paragraph>().FirstOrDefault(p =>
                NormalizarTexto(p.InnerText).StartsWith("3. CONCLUSIONES", StringComparison.OrdinalIgnoreCase));

            if (pSec3 != null)
            {
                ReemplazarTextoParrafoConservandoEstilo(pSec3, "3. RESUMEN DEL ANÁLISIS");
                AsegurarSaltoPaginaAntes(pSec3);

                if (pSecConc != null)
                {
                    var bloqueRes = ObtenerRangoEntre(pSec3, pSecConc);
                    var pResDupCuadro2 = bloqueRes.OfType<Paragraph>().FirstOrDefault(p =>
                        NormalizarTexto(p.InnerText).StartsWith("CUADRO NO.2", StringComparison.OrdinalIgnoreCase) ||
                        NormalizarTexto(p.InnerText).StartsWith("CUADRO NO. 2", StringComparison.OrdinalIgnoreCase));
                    pResDupCuadro2?.Remove();

                    var pResImg = bloqueRes.OfType<Paragraph>().FirstOrDefault(TieneContenidoGrafico);
                    if (pResImg != null)
                    {
                        pResImg.InsertBeforeSelf(ConstruirTablaResumen(m));
                        pResImg.Remove();
                    }
                }
            }

            // 5. Sección 3. CONCLUSIONES Y RECOMENDACIONES
            var pSecIva = body.Elements<Paragraph>().FirstOrDefault(p =>
                NormalizarTexto(p.InnerText).StartsWith("ANALISIS CREDITO TRIBUTARIO IVA", StringComparison.OrdinalIgnoreCase) ||
                NormalizarTexto(p.InnerText).StartsWith("ANÁLISIS CRÉDITO TRIBUTARIO IVA", StringComparison.OrdinalIgnoreCase));

            if (pSecConc != null && pSecIva != null)
            {
                var bloqueConc = ObtenerRangoEntre(pSecConc, pSecIva);
                var refConc = bloqueConc.OfType<Paragraph>().FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.InnerText))
                    ?? bloqueConc.OfType<Paragraph>().FirstOrDefault();
                if (refConc != null)
                {
                    var lineasConc = DividirLineasNoVacias(m.TextoConclusiones);
                    foreach (string linea in lineasConc)
                        refConc.InsertBeforeSelf(ClonarParrafoConTexto(refConc, linea, "140"));
                    foreach (var el in bloqueConc) el.Remove();
                }
            }

            // 6. ANÁLISIS CRÉDITO TRIBUTARIO IVA
            if (pSecIva != null)
            {
                ReemplazarTextoParrafoConservandoEstilo(pSecIva, "ANÁLISIS CRÉDITO TRIBUTARIO IVA");
                var pIvaBody = body.Elements<Paragraph>()
                    .SkipWhile(p => p != pSecIva)
                    .Skip(1)
                    .FirstOrDefault();
                string txtIva = string.IsNullOrWhiteSpace(m.TextoIva) ? "Pendiente de información." : m.TextoIva.Trim();
                if (pIvaBody != null)
                    ReemplazarTextoParrafoConservandoEstilo(pIvaBody, txtIva);
                else
                    pSecIva.InsertAfterSelf(CrearParrafo("Calibri", 22, false, "000000", JustificationValues.Both, txtIva, 120));
            }
        }

        private static string NormalizarTexto(string s)
        {
            return (s ?? string.Empty).Trim();
        }

        private static bool TieneContenidoGrafico(Paragraph p)
        {
            return p != null && (
                p.Descendants<Drawing>().Any() ||
                p.Descendants<Picture>().Any() ||
                p.Descendants<AlternateContent>().Any());
        }

        private static List<OpenXmlElement> ObtenerRangoInclusivoHasta(OpenXmlElement inicio, OpenXmlElement limiteExclusivo)
        {
            var res = new List<OpenXmlElement>();
            var cur = inicio;
            while (cur != null && cur != limiteExclusivo)
            {
                res.Add(cur);
                cur = cur.NextSibling();
            }
            return res;
        }

        private static List<OpenXmlElement> ObtenerRangoEntre(OpenXmlElement inicioExclusivo, OpenXmlElement limiteExclusivo)
        {
            var res = new List<OpenXmlElement>();
            var cur = inicioExclusivo?.NextSibling();
            while (cur != null && cur != limiteExclusivo)
            {
                res.Add(cur);
                cur = cur.NextSibling();
            }
            return res;
        }

        private static string[] DividirLineasNoVacias(string texto)
        {
            return string.IsNullOrWhiteSpace(texto)
                ? new string[0]
                : texto.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                       .Select(l => l.Trim())
                       .Where(l => !string.IsNullOrEmpty(l))
                       .ToArray();
        }

        private static void ReemplazarRazonSocial(Paragraph p, InformeDiagnosticoModeloDto m)
        {
            var runs = p.Elements<Run>().ToList();
            Run primerRun = runs.FirstOrDefault();
            for (int i = 1; i < runs.Count; i++) runs[i].Remove();

            if (primerRun == null)
            {
                primerRun = new Run(new RunProperties(new Bold()), new Text("Razón Social"));
                p.Append(primerRun);
            }

            string complemento = ": " + (m.RazonSocial ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(m.Ruc))
                complemento += "   |   RUC: " + m.Ruc.Trim();

            p.Append(new Run(new Text(complemento) { Space = SpaceProcessingModeValues.Preserve }));
        }

        private static void ReemplazarTextoParrafoConservandoEstilo(Paragraph p, string nuevoTexto)
        {
            var primerRun = p.Elements<Run>().FirstOrDefault();
            RunProperties rPr = primerRun?.RunProperties?.CloneNode(true) as RunProperties;
            foreach (var r in p.Elements<Run>().ToList()) r.Remove();

            var nuevoRun = new Run();
            if (rPr != null) nuevoRun.RunProperties = rPr;
            nuevoRun.Append(new Text(nuevoTexto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(nuevoRun);
        }

        private static Paragraph ClonarParrafoConTexto(Paragraph plantilla, string texto, string spacingAfterTwips)
        {
            var p = new Paragraph();
            var pPr = plantilla.ParagraphProperties?.CloneNode(true) as ParagraphProperties ?? new ParagraphProperties();
            pPr.RemoveAllChildren<PageBreakBefore>();
            if (!string.IsNullOrEmpty(spacingAfterTwips))
            {
                pPr.RemoveAllChildren<SpacingBetweenLines>();
                var sp = new SpacingBetweenLines { After = spacingAfterTwips, Line = "259", LineRule = LineSpacingRuleValues.Auto };
                var anchor = (OpenXmlElement)pPr.Elements<Indentation>().FirstOrDefault()
                    ?? (OpenXmlElement)pPr.Elements<Justification>().FirstOrDefault()
                    ?? (OpenXmlElement)pPr.Elements<ParagraphMarkRunProperties>().FirstOrDefault();
                if (anchor != null) pPr.InsertBefore(sp, anchor);
                else pPr.Append(sp);
            }
            p.Append(pPr);

            var rPr = plantilla.Elements<Run>().FirstOrDefault()?.RunProperties?.CloneNode(true) as RunProperties;
            var r = new Run();
            if (rPr != null) r.RunProperties = rPr;
            r.Append(new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });
            p.Append(r);
            return p;
        }

        private static void AsegurarSaltoPaginaAntes(Paragraph p)
        {
            if (p.ParagraphProperties == null)
                p.PrependChild(new ParagraphProperties());
            if (!p.ParagraphProperties.Elements<PageBreakBefore>().Any())
            {
                var pPr = p.ParagraphProperties;
                var afterStyle = pPr.Elements<ParagraphStyleId>().LastOrDefault();
                if (afterStyle != null) pPr.InsertAfter(new PageBreakBefore(), afterStyle);
                else pPr.PrependChild(new PageBreakBefore());
            }
        }

        private static Table ConstruirTablaCuadro1(InformeDiagnosticoModeloDto m)
        {
            var inv = CultureInfo.InvariantCulture;
            const int anchoTotal = 8504; // A4 (11906) - márgenes plantilla (1701 * 2)
            int nAnios = Math.Max(1, m.Matriz.Periodos.Count);
            int wCasilla = 880;
            int wAnioBase = nAnios <= 2 ? 1400 : (nAnios == 3 ? 1280 : Math.Max(980, (anchoTotal - 3200 - wCasilla) / nAnios));
            int wConcepto = anchoTotal - wCasilla - (wAnioBase * nAnios);
            if (wConcepto < 2600)
            {
                wConcepto = 2600;
                wAnioBase = (anchoTotal - wConcepto - wCasilla) / nAnios;
            }
            int[] anchos = new int[2 + nAnios];
            anchos[0] = wConcepto;
            anchos[1] = wCasilla;
            for (int i = 0; i < nAnios; i++)
                anchos[2 + i] = wAnioBase;
            anchos[anchos.Length - 1] += anchoTotal - anchos.Sum();

            var tabla = CrearTablaBase(anchoTotal, JustificationValues.Center, anchos);
            var hdr = new TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
            hdr.Append(
                CrearCelda("CONCEPTO", true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[0], 19),
                CrearCelda("CASILLA", true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[1], 19));
            for (int i = 0; i < m.Matriz.Periodos.Count; i++)
                hdr.Append(CrearCelda(m.Matriz.Periodos[i].ToString(inv), true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[2 + i], 19));
            tabla.Append(hdr);

            foreach (var f in m.FilasCuadro1)
            {
                string bg = BgFilaExcel(f.Casillero, m.ServicioId);
                bool bold = m.ServicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                    ? (f.Casillero == "856" || f.Casillero == "869")
                    : (f.Casillero == "866" || f.Casillero == "870");
                string bgEtiqueta = string.IsNullOrEmpty(bg) ? "D9D9D9" : bg;
                string bgValor = string.IsNullOrEmpty(bg) ? "FFFFFF" : bg;
                var tr = new TableRow(new TableRowProperties(new CantSplit()));
                tr.Append(
                    CrearCelda(f.Descripcion, bold, bgEtiqueta, "000000", JustificationValues.Left, anchos[0], 18),
                    CrearCelda(f.Casillero, bold, bgEtiqueta, "000000", JustificationValues.Center, anchos[1], 18));
                for (int i = 0; i < m.Matriz.Periodos.Count; i++)
                {
                    int anio = m.Matriz.Periodos[i];
                    f.PorAnio.TryGetValue(anio, out var c);
                    string valTxt = (c != null && c.ValorDeclarado.HasValue) ? c.ValorDeclarado.Value.ToString("N2", inv) : "-";
                    tr.Append(CrearCelda(valTxt, bold, bgValor, "000000", JustificationValues.Right, anchos[2 + i], 18));
                }
                tabla.Append(tr);
            }
            return tabla;
        }

        private static Table ConstruirTablaCuadro2(InformeDiagnosticoModeloDto m)
        {
            var inv = CultureInfo.InvariantCulture;
            const int anchoTotal = 8504;
            int nAnios = Math.Max(1, m.Matriz.Periodos.Count);
            int nColsVal = nAnios * 2;
            int wCasilla = 760;
            int wVal = Math.Min(1250, Math.Max(820, (anchoTotal - 2600 - wCasilla) / nColsVal));
            int wConcepto = anchoTotal - wCasilla - (wVal * nColsVal);
            if (wConcepto < 2300)
            {
                wConcepto = 2300;
                wVal = (anchoTotal - wConcepto - wCasilla) / nColsVal;
            }
            int[] anchos = new int[2 + nColsVal];
            anchos[0] = wConcepto;
            anchos[1] = wCasilla;
            for (int i = 0; i < nColsVal; i++) anchos[2 + i] = wVal;
            anchos[anchos.Length - 1] += anchoTotal - anchos.Sum();

            int fontPts = nAnios >= 3 ? 16 : 18;
            var tabla = CrearTablaBase(anchoTotal, JustificationValues.Center, anchos, 45);

            // Fila 1 de encabezado: años centrados sobre Declarado / Ajustado
            var hdrAnios = new TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
            var cEmpty1 = CrearCelda("", false, "FFFFFF", "000000", JustificationValues.Left, anchos[0], fontPts,
                bordes: new TableCellBorders(new TopBorder { Val = BorderValues.None }, new LeftBorder { Val = BorderValues.None }));
            var cEmpty2 = CrearCelda("", false, "FFFFFF", "000000", JustificationValues.Center, anchos[1], fontPts,
                bordes: new TableCellBorders(new TopBorder { Val = BorderValues.None }));
            hdrAnios.Append(cEmpty1, cEmpty2);
            for (int i = 0; i < m.Matriz.Periodos.Count; i++)
            {
                int wPar = anchos[2 + (i * 2)] + anchos[3 + (i * 2)];
                hdrAnios.Append(CrearCelda(m.Matriz.Periodos[i].ToString(inv), true, "D9E1F2", "000000", JustificationValues.Center, wPar, fontPts, GridSpanVal: 2));
            }
            tabla.Append(hdrAnios);

            // Fila 2 de encabezado: CONCEPTO | CASILLA | Declarado | Ajustado
            var hdrSub = new TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
            hdrSub.Append(
                CrearCelda("CONCEPTO", true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[0], fontPts),
                CrearCelda("CASILLA", true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[1], fontPts));
            for (int i = 0; i < m.Matriz.Periodos.Count; i++)
            {
                hdrSub.Append(CrearCelda("Declarado", true, "0099CC", "FFFFFF", JustificationValues.Center, anchos[2 + (i * 2)], fontPts));
                hdrSub.Append(CrearCelda("Ajustado", true, "027AA3", "FFFFFF", JustificationValues.Center, anchos[3 + (i * 2)], fontPts));
            }
            tabla.Append(hdrSub);

            foreach (var f in m.FilasCuadro2)
            {
                string bg = BgFilaExcel(f.Casillero, m.ServicioId);
                bool bold = m.ServicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                    ? (f.Casillero == "856" || f.Casillero == "869")
                    : (f.Casillero == "866" || f.Casillero == "870");
                string bgEtiqueta = string.IsNullOrEmpty(bg) ? "D9D9D9" : bg;
                string bgBase = string.IsNullOrEmpty(bg) ? "FFFFFF" : bg;
                var tr = new TableRow(new TableRowProperties(new CantSplit()));
                tr.Append(
                    CrearCelda(f.Descripcion, bold, bgEtiqueta, "000000", JustificationValues.Left, anchos[0], fontPts),
                    CrearCelda(f.Casillero, bold, bgEtiqueta, "000000", JustificationValues.Center, anchos[1], fontPts));
                for (int i = 0; i < m.Matriz.Periodos.Count; i++)
                {
                    int anio = m.Matriz.Periodos[i];
                    f.PorAnio.TryGetValue(anio, out var c);
                    string decTxt = (c != null && c.ValorDeclarado.HasValue) ? c.ValorDeclarado.Value.ToString("N2", inv) : "-";
                    decimal? aj = c != null ? (c.ValorAjustado ?? c.ValorDeclarado) : null;
                    string ajTxt = aj.HasValue ? aj.Value.ToString("N2", inv) : "-";
                    bool dif = c != null && (c.FueModificado || (c.ValorAjustado.HasValue && c.ValorAjustado.Value != (c.ValorDeclarado ?? 0m)));

                    tr.Append(CrearCelda(decTxt, bold, bgBase, "000000", JustificationValues.Right, anchos[2 + (i * 2)], fontPts));
                    tr.Append(CrearCelda(ajTxt, bold || dif, dif ? "FDE8E8" : bgBase, dif ? "C00000" : "000000", JustificationValues.Right, anchos[3 + (i * 2)], fontPts));
                }
                tabla.Append(tr);
            }
            return tabla;
        }

        private static Table ConstruirTablaResumen(InformeDiagnosticoModeloDto m)
        {
            const int anchoTotal = 5600;
            int[] anchos = { 3750, 1850 };
            var tabla = CrearTablaBase(anchoTotal, JustificationValues.Center, anchos, 65);

            // Bandas institucionales del cuadro de resumen (modelo oficial)
            var rCliente = new TableRow(new TableRowProperties(new CantSplit()));
            rCliente.Append(CrearCelda(m.RazonSocial, true, "0099CC", "FFFFFF", JustificationValues.Left, anchoTotal, 19, GridSpanVal: 2));
            tabla.Append(rCliente);

            string periodosTxt = m.Matriz.Periodos.Count > 0 ? string.Join("   ", m.Matriz.Periodos) : "-";
            var rPeriodos = new TableRow(new TableRowProperties(new CantSplit()));
            rPeriodos.Append(CrearCelda(periodosTxt, true, "B4C6E7", "000000", JustificationValues.Left, anchoTotal, 18, GridSpanVal: 2));
            tabla.Append(rPeriodos);

            var hdr = new TableRow(new TableRowProperties(new TableHeader(), new CantSplit()));
            hdr.Append(
                CrearCelda("ANÁLISIS DEL VALOR A FAVOR", true, "F2F2F2", "000000", JustificationValues.Left, anchos[0], 19),
                CrearCelda("VALORES", true, "F2F2F2", "000000", JustificationValues.Right, anchos[1], 19));
            tabla.Append(hdr);

            for (int i = 0; i < m.FilasResumen.Count; i++)
            {
                var item = m.FilasResumen[i];
                bool esUltimo = i == m.FilasResumen.Count - 1;
                string bg = esUltimo ? "0099CC" : (i % 2 == 1 ? "E9EDF4" : "FFFFFF");
                string fg = esUltimo ? "FFFFFF" : "000000";
                var tr = new TableRow(new TableRowProperties(new CantSplit()));
                tr.Append(
                    CrearCelda(item.Item1, esUltimo, bg, fg, JustificationValues.Left, anchos[0], 19),
                    CrearCelda(item.Item2, esUltimo, bg, fg, JustificationValues.Right, anchos[1], 19));
                tabla.Append(tr);
            }
            return tabla;
        }

        private static string BgFilaExcel(string casillero, int servicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
        {
            if (servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
            {
                if (casillero == "845" || casillero == "846" || casillero == "856") return "FFC000";
                if (casillero == "850") return "FFFF99";
                if (casillero == "869") return "92D050";
                return string.Empty;
            }
            if (casillero == "857" || casillero == "866") return "FFC000";
            if (casillero == "861") return "FFFF99";
            if (casillero == "870") return "92D050";
            return string.Empty;
        }

        private static Table CrearTablaBase(int anchoTwips, JustificationValues just, int[] anchosColumnas, int padH = 70)
        {
            var props = new TableProperties(
                new TableWidth { Width = anchoTwips.ToString(CultureInfo.InvariantCulture), Type = TableWidthUnitValues.Dxa },
                new TableJustification { Val = just == JustificationValues.Center ? TableRowAlignmentValues.Center : TableRowAlignmentValues.Left },
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 6, Color = "000000" },
                    new LeftBorder { Val = BorderValues.Single, Size = 6, Color = "000000" },
                    new BottomBorder { Val = BorderValues.Single, Size = 6, Color = "000000" },
                    new RightBorder { Val = BorderValues.Single, Size = 6, Color = "000000" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "000000" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "000000" }),
                new TableLayout { Type = TableLayoutValues.Fixed },
                new TableCellMarginDefault(
                    new TopMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                    new TableCellLeftMargin { Width = (short)padH, Type = TableWidthValues.Dxa },
                    new BottomMargin { Width = "50", Type = TableWidthUnitValues.Dxa },
                    new TableCellRightMargin { Width = (short)padH, Type = TableWidthValues.Dxa }));

            var grid = new TableGrid();
            foreach (int w in anchosColumnas)
                grid.Append(new GridColumn { Width = w.ToString(CultureInfo.InvariantCulture) });

            var tbl = new Table(props, grid);
            return tbl;
        }

        private static TableCell CrearCelda(
            string texto, bool bold, string bgHex, string colorHex, JustificationValues just, int anchoTwips,
            int halfPoints = 18, int? GridSpanVal = null, MergedCellValues? vMerge = null, TableCellBorders bordes = null)
        {
            var tcp = new TableCellProperties(
                new TableCellWidth { Width = anchoTwips.ToString(CultureInfo.InvariantCulture), Type = TableWidthUnitValues.Dxa });
            if (GridSpanVal.HasValue)
                tcp.Append(new GridSpan { Val = GridSpanVal.Value });
            if (vMerge.HasValue)
                tcp.Append(new VerticalMerge { Val = vMerge.Value });
            if (bordes != null)
                tcp.Append(bordes);
            if (!string.IsNullOrEmpty(bgHex))
                tcp.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = bgHex });
            tcp.Append(new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Center });

            return new TableCell(tcp, CrearParrafo("Calibri", halfPoints, bold, colorHex, just, texto, 0));
        }

        private static Paragraph CrearParrafo(string font, int halfPoints, bool bold, string colorHex, JustificationValues just, string texto, int spacingAfter)
        {
            var rPr = new RunProperties(new RunFonts { Ascii = font, HighAnsi = font });
            if (bold) rPr.Append(new Bold());
            rPr.Append(new Color { Val = colorHex });
            rPr.Append(new FontSize { Val = halfPoints.ToString(CultureInfo.InvariantCulture) });

            var pPr = new ParagraphProperties(
                new SpacingBetweenLines { After = spacingAfter.ToString(CultureInfo.InvariantCulture), Before = "0" },
                new Justification { Val = just });

            return new Paragraph(pPr, new Run(rPr, new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve }));
        }

        public static InformeDiagnosticoAlmacenadoDto GenerarYGuardarBorrador(
            string origenTipo,
            int origenId,
            string ruc,
            string razonSocial,
            List<int> periodos,
            decimal? valorRecuperableAprobado,
            int usuarioId,
            string usuarioNombre,
            int servicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
        {
            var modelo = ConstruirModeloDesdeAnalisis(origenTipo, origenId, ruc, razonSocial, usuarioNombre, periodos, valorRecuperableAprobado, servicioId);
            byte[] docx = GenerarDocxBytes(modelo);
            string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "Informe_Diagnostico_Renta_{0}_{1}.docx", origenTipo, origenId);
            return GuardarVersion(modelo, docx, nombreArchivo, "GENERADO", usuarioId, usuarioNombre);
        }

        public static InformeDiagnosticoAlmacenadoDto GuardarEdicionYRegenerar(
            string origenTipo,
            int origenId,
            string ruc,
            string razonSocial,
            List<int> periodos,
            string textoObservaciones,
            string textoConclusiones,
            string textoIva,
            decimal? valorRecuperableAprobado,
            int usuarioId,
            string usuarioNombre,
            int servicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
        {
            var modelo = ConstruirModeloDesdeAnalisis(origenTipo, origenId, ruc, razonSocial, usuarioNombre, periodos, valorRecuperableAprobado, servicioId);
            modelo.TextoObservaciones = textoObservaciones ?? string.Empty;
            modelo.TextoConclusiones = textoConclusiones ?? string.Empty;
            modelo.TextoIva = textoIva ?? string.Empty;

            byte[] docx = GenerarDocxBytes(modelo);
            string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "Informe_Diagnostico_Renta_{0}_{1}.docx", origenTipo, origenId);
            return GuardarVersion(modelo, docx, nombreArchivo, "GENERADO", usuarioId, usuarioNombre);
        }

        public static InformeDiagnosticoAlmacenadoDto GuardarWordEditadoExterno(
            string origenTipo,
            int origenId,
            byte[] bytesDocx,
            string nombreArchivo,
            int usuarioId,
            string usuarioNombre)
        {
            if (bytesDocx == null || bytesDocx.Length < 4 || bytesDocx[0] != 0x50 || bytesDocx[1] != 0x4B)
                throw new InvalidOperationException("El archivo cargado no corresponde a un documento Word (.docx) válido.");

            var activo = ObtenerInformeActivo(origenTipo, origenId);
            var modelo = new InformeDiagnosticoModeloDto
            {
                OrigenTipo = origenTipo,
                OrigenId = origenId,
                TieneCuadro2 = activo != null && activo.TieneCuadro2,
                TextoObservaciones = activo?.TextoObservaciones ?? string.Empty,
                TextoConclusiones = activo?.TextoConclusiones ?? string.Empty,
                TextoIva = activo?.TextoIva ?? string.Empty,
                PeriodoIva = activo?.PeriodoIva,
                ValorIva = activo?.ValorIva,
                ValorRecuperableFinal = activo?.ValorRecuperableFinal
            };
            return GuardarVersion(modelo, bytesDocx, Path.GetFileName(nombreArchivo ?? "Informe_Diagnostico.docx"), "SUBIDO_WORD", usuarioId, usuarioNombre);
        }

        private static InformeDiagnosticoAlmacenadoDto GuardarVersion(
            InformeDiagnosticoModeloDto modelo,
            byte[] docxBytes,
            string nombreArchivo,
            string origenArchivo,
            int usuarioId,
            string usuarioNombre)
        {
            string hash;
            using (var sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(docxBytes)).Replace("-", "");

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste(cn, null))
                    throw new InvalidOperationException("Falta ejecutar el script db/20261201_003_renta_informe_diagnostico.sql en SQL Server.");

                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int versionActual = 0;
                    string estadoActual = null;
                    int idActual = 0;
                    using (var cmdAct = new SqlCommand(@"
                        SELECT TOP (1) Id, Version, Estado FROM dbo.GTRentaInformeDiagnostico WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrigenTipo = @ot AND OrigenId = @oi AND EsActivo = 1", cn, tx))
                    {
                        cmdAct.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = modelo.OrigenTipo;
                        cmdAct.Parameters.Add("@oi", SqlDbType.Int).Value = modelo.OrigenId;
                        using (var rd = cmdAct.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                idActual = rd.GetInt32(0);
                                versionActual = rd.GetInt32(1);
                                estadoActual = rd.GetString(2);
                            }
                        }
                    }

                    // Si el informe activo está en BORRADOR, se actualiza esa versión; si ya fue ENVIADO_COMERCIAL, se crea nueva versión sin sobrescribir la enviada
                    if (idActual > 0 && estadoActual == EstadoBorrador)
                    {
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.GTRentaInformeDiagnostico
                            SET TieneCuadro2 = @c2, TextoObservaciones = @obs, TextoConclusiones = @conc,
                                TextoIva = @tiva, PeriodoIva = @piva, ValorIva = @viva, ValorRecuperableFinal = @vrec,
                                NombreArchivo = @nom, HashSha256 = @hash, Contenido = @cont, OrigenArchivo = @orig,
                                UsuarioModifica = @usr, UsuarioModificaNombre = @unom, FechaModificacion = SYSUTCDATETIME()
                            WHERE Id = @id", cn, tx))
                        {
                            ConfigurarParametrosInforme(cmdUpd, modelo, docxBytes, nombreArchivo, origenArchivo, usuarioId, usuarioNombre);
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = idActual;
                            cmdUpd.ExecuteNonQuery();
                        }
                        tx.Commit();
                        return ObtenerInformePorId(idActual);
                    }

                    if (idActual > 0)
                    {
                        using (var cmdDes = new SqlCommand("UPDATE dbo.GTRentaInformeDiagnostico SET EsActivo = 0 WHERE Id = @id", cn, tx))
                        {
                            cmdDes.Parameters.Add("@id", SqlDbType.Int).Value = idActual;
                            cmdDes.ExecuteNonQuery();
                        }
                    }

                    int nuevaVersion = versionActual + 1;
                    int nuevoId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTRentaInformeDiagnostico
                        (OrigenTipo, OrigenId, Version, Estado, TieneCuadro2, TextoObservaciones, TextoConclusiones,
                         TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal, NombreArchivo, HashSha256, Contenido,
                         OrigenArchivo, EsActivo, UsuarioGenera, UsuarioGeneraNombre)
                        OUTPUT inserted.Id
                        VALUES
                        (@ot, @oi, @ver, 'BORRADOR', @c2, @obs, @conc, @tiva, @piva, @viva, @vrec,
                         @nom, @hash, @cont, @orig, 1, @usr, @unom)", cn, tx))
                    {
                        cmdIns.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = modelo.OrigenTipo;
                        cmdIns.Parameters.Add("@oi", SqlDbType.Int).Value = modelo.OrigenId;
                        cmdIns.Parameters.Add("@ver", SqlDbType.Int).Value = nuevaVersion;
                        ConfigurarParametrosInforme(cmdIns, modelo, docxBytes, nombreArchivo, origenArchivo, usuarioId, usuarioNombre);
                        nuevoId = Convert.ToInt32(cmdIns.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    tx.Commit();
                    return ObtenerInformePorId(nuevoId);
                }
            }
        }

        public static void MarcarEnviadoComercial(int informeId, int usuarioId, string usuarioNombre)
        {
            if (informeId <= 0) return;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste(cn, null)) return;
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.GTRentaInformeDiagnostico
                    SET Estado = 'ENVIADO_COMERCIAL',
                        FechaEnvioComercial = ISNULL(FechaEnvioComercial, SYSUTCDATETIME()),
                        UsuarioModifica = @usr,
                        UsuarioModificaNombre = @unom,
                        FechaModificacion = SYSUTCDATETIME()
                    WHERE Id = @id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = informeId;
                    cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                    cmd.Parameters.Add("@unom", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static InformeDiagnosticoAlmacenadoDto ObtenerInformeFinalEnviado(string origenTipo, int origenId)
        {
            if (origenId <= 0) return null;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste(cn, null)) return null;
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) Id, OrigenTipo, OrigenId, Version, Estado, TieneCuadro2,
                           TextoObservaciones, TextoConclusiones, TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal,
                           NombreArchivo, HashSha256, Contenido, OrigenArchivo, EsActivo,
                           UsuarioGeneraNombre, FechaGeneracion, UsuarioModificaNombre, FechaModificacion, FechaEnvioComercial
                    FROM dbo.GTRentaInformeDiagnostico WITH (NOLOCK)
                    WHERE OrigenTipo = @ot AND OrigenId = @oi AND Estado = 'ENVIADO_COMERCIAL'
                    ORDER BY Version DESC", cn))
                {
                    cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    using (var rd = cmd.ExecuteReader())
                        return rd.Read() ? LeerDto(rd) : null;
                }
            }
        }

        public static InformeDiagnosticoAlmacenadoDto ObtenerInformeParaConsulta(string origenTipo, int origenId, bool soloLectura)
        {
            if (origenId <= 0) return null;
            if (soloLectura)
            {
                var enviado = ObtenerInformeFinalEnviado(origenTipo, origenId);
                if (enviado != null) return enviado;
            }
            return ObtenerInformeActivo(origenTipo, origenId);
        }

        public static void RegistrarEnCliente360PorOrden(int ordenId, int ventaId, int informeId, int usuarioId, string raiz = null)
        {
            if (ordenId <= 0 || ventaId <= 0 || informeId <= 0) return;
            var inf = ObtenerInformePorId(informeId);
            if (inf == null || inf.Contenido == null || inf.Contenido.Length == 0 || inf.Estado != EstadoEnviadoComercial)
                return;

            int clienteId = 0;
            int servicioId = OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
            string proceso = string.Empty;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmdCli = new SqlCommand(@"
                    SELECT TOP (1) V.idCliente, ISNULL(V.proceso, ''), ISNULL(V.idServicio, 68)
                    FROM dbo.GTORDENESDEVOLUCIONES O WITH (NOLOCK)
                    INNER JOIN dbo.GTCLIENTESSERVICIOS V WITH (NOLOCK) ON V.sec = O.VentaId
                    WHERE O.Id = @orden AND V.sec = @venta", cn))
                {
                    cmdCli.Parameters.Add("@orden", SqlDbType.Int).Value = ordenId;
                    cmdCli.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                    using (var rd = cmdCli.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            clienteId = rd.IsDBNull(0) ? 0 : rd.GetInt32(0);
                            proceso = rd.IsDBNull(1) ? string.Empty : rd.GetString(1).Trim();
                            servicioId = rd.IsDBNull(2) ? 68 : rd.GetInt32(2);
                        }
                    }
                }
            }
            if (clienteId <= 0) return;

            var periodos = ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId);
            GuardarEnXperticia360(clienteId, ventaId, ordenId, servicioId, proceso, periodos, inf, usuarioId, raiz);
        }

        public static void SincronizarInformePreanalisisEnCliente360(int preanalisisId, int ventaId, int ordenId, int usuarioId, string raiz = null)
        {
            if (preanalisisId <= 0 || ventaId <= 0 || ordenId <= 0) return;
            var inf = ObtenerInformeFinalEnviado(AnalisisDocumentalRentaService.OrigenPreanalisis, preanalisisId);
            if (inf == null || inf.Contenido == null || inf.Contenido.Length == 0)
                return;

            // Asociar trazabilidad también a la Orden generada sin duplicar si ya existe
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (TablaExiste(cn, null))
                {
                    using (var cmdLink = new SqlCommand(@"
                        IF NOT EXISTS (SELECT 1 FROM dbo.GTRentaInformeDiagnostico WITH (UPDLOCK, HOLDLOCK)
                                       WHERE OrigenTipo = 'ORDEN' AND OrigenId = @orden AND HashSha256 = @hash)
                        BEGIN
                            DECLARE @esAct bit = CASE WHEN EXISTS (SELECT 1 FROM dbo.GTRentaInformeDiagnostico WHERE OrigenTipo='ORDEN' AND OrigenId=@orden AND EsActivo=1) THEN 0 ELSE 1 END;
                            DECLARE @ver int = ISNULL((SELECT MAX(Version) FROM dbo.GTRentaInformeDiagnostico WHERE OrigenTipo='ORDEN' AND OrigenId=@orden), 0) + 1;
                            INSERT INTO dbo.GTRentaInformeDiagnostico
                            (OrigenTipo, OrigenId, Version, Estado, TieneCuadro2, TextoObservaciones, TextoConclusiones,
                             TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal, NombreArchivo, HashSha256, Contenido,
                             OrigenArchivo, EsActivo, UsuarioGenera, UsuarioGeneraNombre, FechaEnvioComercial)
                            SELECT 'ORDEN', @orden, @ver, 'ENVIADO_COMERCIAL', TieneCuadro2, TextoObservaciones, TextoConclusiones,
                                   TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal, NombreArchivo, HashSha256, Contenido,
                                   OrigenArchivo, @esAct, UsuarioGenera, UsuarioGeneraNombre, ISNULL(FechaEnvioComercial, SYSUTCDATETIME())
                            FROM dbo.GTRentaInformeDiagnostico WHERE Id = @srcId;
                        END", cn))
                    {
                        cmdLink.Parameters.Add("@orden", SqlDbType.Int).Value = ordenId;
                        cmdLink.Parameters.Add("@hash", SqlDbType.Char, 64).Value = inf.HashSha256;
                        cmdLink.Parameters.Add("@srcId", SqlDbType.Int).Value = inf.Id;
                        cmdLink.ExecuteNonQuery();
                    }
                }
            }

            var infOrden = ObtenerInformeFinalEnviado(AnalisisDocumentalRentaService.OrigenOrden, ordenId) ?? inf;
            RegistrarEnCliente360PorOrden(ordenId, ventaId, infOrden.Id, usuarioId, raiz);
        }

        private static void GuardarEnXperticia360(
            int clienteId,
            int ventaId,
            int ordenId,
            int servicioId,
            string proceso,
            List<int> periodos,
            InformeDiagnosticoAlmacenadoDto inf,
            int usuarioId,
            string raiz)
        {
            bool esNaturales = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId;
            string tipoAtencion = esNaturales
                ? "Informe de Diagnóstico — Reclamo de Renta Naturales"
                : "Informe de Diagnóstico — Reclamo de Renta Empresas";
            string srvEtiqueta = esNaturales ? "Reclamo de Renta Naturales (69)" : "Reclamo de Renta Empresas (68)";

            string hash = inf.HashSha256;
            if (string.IsNullOrEmpty(hash))
            {
                using (var sha = SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(inf.Contenido)).Replace("-", "");
            }

            string shortHash = hash.Length >= 12 ? hash.Substring(0, 12) : hash;
            string rutaRel = string.Format(CultureInfo.InvariantCulture,
                "~/Documentos/OrdenesDevoluciones/{0}/INFORME_RENTA/InformeDiagnostico_Orden_{0}_v{1}_{2}.docx",
                ordenId, inf.Version, shortHash);

            string fisica = Cliente360DocumentosService.ResolverRuta(rutaRel, raiz ?? Cliente360DocumentosService.RaizAplicacion);
            if (!File.Exists(fisica))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fisica));
                using (var fs = new FileStream(fisica, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    fs.Write(inf.Contenido, 0, inf.Contenido.Length);
            }

            string procLimpio = string.IsNullOrWhiteSpace(proceso) ? ("Orden_" + ordenId) : proceso.Trim();
            string nombreVisible = string.Format(CultureInfo.InvariantCulture, "Informe_Diagnostico_Renta_{0}_v{1}.docx", procLimpio, inf.Version);
            string analista = string.IsNullOrWhiteSpace(inf.UsuarioModificaNombre) ? inf.UsuarioGeneraNombre : inf.UsuarioModificaNombre;
            string comentario = string.Format(CultureInfo.InvariantCulture,
                "Servicio: {0}. Venta #{1}. Orden #{2}. Proceso: {3}. Ejercicios: {4}. Versión: v{5}. Analista: {6}. SHA256: {7}",
                srvEtiqueta, ventaId, ordenId, procLimpio,
                periodos != null && periodos.Count > 0 ? string.Join(", ", periodos) : "N/D",
                inf.Version, string.IsNullOrWhiteSpace(analista) ? "N/D" : analista, hash);

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK)
                                       WHERE ClienteId = @cliente AND ArchivoRuta = @ruta)
                        BEGIN
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@cliente, @usuario, GETDATE(), @tipoAtencion, 'FINALIZADO', @comentario, @nombre, @ruta, @tipo, @tamano);
                        END
                    END", cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId > 0 ? usuarioId : 1;
                    cmd.Parameters.Add("@tipoAtencion", SqlDbType.NVarChar, 200).Value = tipoAtencion;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId > 0 ? usuarioId : 1;
                    cmd.Parameters.Add("@comentario", SqlDbType.NVarChar, -1).Value = comentario;
                    cmd.Parameters.Add("@nombre", SqlDbType.NVarChar, 255).Value = nombreVisible;
                    cmd.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaRel;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 150).Value = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    cmd.Parameters.Add("@tamano", SqlDbType.BigInt).Value = (long)inf.Contenido.Length;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static InformeDiagnosticoAlmacenadoDto ObtenerInformeActivo(string origenTipo, int origenId)
        {
            if (origenId <= 0) return null;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste(cn, null)) return null;
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) Id, OrigenTipo, OrigenId, Version, Estado, TieneCuadro2,
                           TextoObservaciones, TextoConclusiones, TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal,
                           NombreArchivo, HashSha256, Contenido, OrigenArchivo, EsActivo,
                           UsuarioGeneraNombre, FechaGeneracion, UsuarioModificaNombre, FechaModificacion, FechaEnvioComercial
                    FROM dbo.GTRentaInformeDiagnostico WITH (NOLOCK)
                    WHERE OrigenTipo = @ot AND OrigenId = @oi AND EsActivo = 1", cn))
                {
                    cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    using (var rd = cmd.ExecuteReader())
                        return rd.Read() ? LeerDto(rd) : null;
                }
            }
        }

        public static List<InformeDiagnosticoAlmacenadoDto> ListarVersiones(string origenTipo, int origenId)
        {
            var lista = new List<InformeDiagnosticoAlmacenadoDto>();
            if (origenId <= 0) return lista;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste(cn, null)) return lista;
                using (var cmd = new SqlCommand(@"
                    SELECT Id, OrigenTipo, OrigenId, Version, Estado, TieneCuadro2,
                           TextoObservaciones, TextoConclusiones, TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal,
                           NombreArchivo, HashSha256, CAST(NULL AS varbinary(max)) AS Contenido, OrigenArchivo, EsActivo,
                           UsuarioGeneraNombre, FechaGeneracion, UsuarioModificaNombre, FechaModificacion, FechaEnvioComercial
                    FROM dbo.GTRentaInformeDiagnostico WITH (NOLOCK)
                    WHERE OrigenTipo = @ot AND OrigenId = @oi
                    ORDER BY Version DESC", cn))
                {
                    cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read()) lista.Add(LeerDto(rd));
                    }
                }
            }
            return lista;
        }

        private static InformeDiagnosticoAlmacenadoDto ObtenerInformePorId(int id)
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT Id, OrigenTipo, OrigenId, Version, Estado, TieneCuadro2,
                           TextoObservaciones, TextoConclusiones, TextoIva, PeriodoIva, ValorIva, ValorRecuperableFinal,
                           NombreArchivo, HashSha256, Contenido, OrigenArchivo, EsActivo,
                           UsuarioGeneraNombre, FechaGeneracion, UsuarioModificaNombre, FechaModificacion, FechaEnvioComercial
                    FROM dbo.GTRentaInformeDiagnostico WITH (NOLOCK) WHERE Id = @id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    using (var rd = cmd.ExecuteReader())
                        return rd.Read() ? LeerDto(rd) : null;
                }
            }
        }

        private static InformeDiagnosticoAlmacenadoDto LeerDto(SqlDataReader rd)
        {
            return new InformeDiagnosticoAlmacenadoDto
            {
                Id = rd.GetInt32(0),
                OrigenTipo = rd.GetString(1),
                OrigenId = rd.GetInt32(2),
                Version = rd.GetInt32(3),
                Estado = rd.GetString(4),
                TieneCuadro2 = rd.GetBoolean(5),
                TextoObservaciones = rd.IsDBNull(6) ? string.Empty : rd.GetString(6),
                TextoConclusiones = rd.IsDBNull(7) ? string.Empty : rd.GetString(7),
                TextoIva = rd.IsDBNull(8) ? string.Empty : rd.GetString(8),
                PeriodoIva = rd.IsDBNull(9) ? string.Empty : rd.GetString(9),
                ValorIva = rd.IsDBNull(10) ? (decimal?)null : rd.GetDecimal(10),
                ValorRecuperableFinal = rd.IsDBNull(11) ? (decimal?)null : rd.GetDecimal(11),
                NombreArchivo = rd.GetString(12),
                HashSha256 = rd.GetString(13),
                Contenido = rd.IsDBNull(14) ? null : (byte[])rd[14],
                OrigenArchivo = rd.GetString(15),
                EsActivo = rd.GetBoolean(16),
                UsuarioGeneraNombre = rd.IsDBNull(17) ? string.Empty : rd.GetString(17),
                FechaGeneracion = rd.GetDateTime(18),
                UsuarioModificaNombre = rd.IsDBNull(19) ? string.Empty : rd.GetString(19),
                FechaModificacion = rd.IsDBNull(20) ? (DateTime?)null : rd.GetDateTime(20),
                FechaEnvioComercial = rd.IsDBNull(21) ? (DateTime?)null : rd.GetDateTime(21)
            };
        }

        private static void ConfigurarParametrosInforme(
            SqlCommand cmd,
            InformeDiagnosticoModeloDto modelo,
            byte[] docxBytes,
            string nombreArchivo,
            string origenArchivo,
            int usuarioId,
            string usuarioNombre)
        {
            string hash;
            using (var sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(docxBytes)).Replace("-", "");

            cmd.Parameters.Add("@c2", SqlDbType.Bit).Value = modelo.TieneCuadro2;
            cmd.Parameters.Add("@obs", SqlDbType.NVarChar, -1).Value = (object)modelo.TextoObservaciones ?? DBNull.Value;
            cmd.Parameters.Add("@conc", SqlDbType.NVarChar, -1).Value = (object)modelo.TextoConclusiones ?? DBNull.Value;
            cmd.Parameters.Add("@tiva", SqlDbType.NVarChar, -1).Value = (object)modelo.TextoIva ?? DBNull.Value;
            cmd.Parameters.Add("@piva", SqlDbType.NVarChar, 100).Value = (object)modelo.PeriodoIva ?? DBNull.Value;
            var pViva = cmd.Parameters.Add("@viva", SqlDbType.Decimal); pViva.Precision = 18; pViva.Scale = 2; pViva.Value = (object)modelo.ValorIva ?? DBNull.Value;
            var pVrec = cmd.Parameters.Add("@vrec", SqlDbType.Decimal); pVrec.Precision = 18; pVrec.Scale = 2; pVrec.Value = (object)modelo.ValorRecuperableFinal ?? DBNull.Value;
            cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 255).Value = nombreArchivo;
            cmd.Parameters.Add("@hash", SqlDbType.Char, 64).Value = hash;
            cmd.Parameters.Add("@cont", SqlDbType.VarBinary, -1).Value = docxBytes;
            cmd.Parameters.Add("@orig", SqlDbType.VarChar, 20).Value = origenArchivo;
            cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
            cmd.Parameters.Add("@unom", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
        }
    }
}
