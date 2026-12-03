using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web.Hosting;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class RetencionFilaRevisionDto
    {
        public int Indice { get; set; }
        public string NumeroComprobante { get; set; }
        public string NumeroAutorizacion { get; set; }
        public DateTime FechaEmision { get; set; }
        public string RucAgente { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenido { get; set; }
        public string ObservacionValidacion { get; set; }
        public bool TieneInconsistencia { get; set; }
    }

    public sealed class ConfirmacionRetencionesEjercicioDto
    {
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public int AnioFiscal { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime FechaConfirmacionUtc { get; set; }
        public int CantidadComprobantes { get; set; }
        public decimal TotalBaseImponible { get; set; }
        public decimal TotalRetenciones { get; set; }
        public string HuellaComprobantes { get; set; }
        public List<string> RegistrosIds { get; set; } = new List<string>();
    }

    public sealed class EstadoRetencionesEjercicioDto
    {
        public int AnioFiscal { get; set; }
        public List<RetencionFilaRevisionDto> Comprobantes { get; set; } = new List<RetencionFilaRevisionDto>();
        public int CantidadComprobantes { get; set; }
        public decimal TotalBaseImponible { get; set; }
        public decimal TotalRetenciones { get; set; }
        public int InconsistenciasCount { get; set; }
        public List<string> Inconsistencias { get; set; } = new List<string>();
        public string HuellaActual { get; set; }
        public ConfirmacionRetencionesEjercicioDto Confirmacion { get; set; }
        public bool ConfirmacionVigente { get; set; }
        public bool RequiereActualizacion { get; set; }
        public DocContableRentaDto DocumentoExcel { get; set; }
        public string EstadoVisual { get; set; }
        public string BadgeCss { get; set; }
        public bool PuedeConfirmar { get { return CantidadComprobantes > 0 && InconsistenciasCount == 0; } }
        public bool PuedeGenerarExcel { get { return ConfirmacionVigente && InconsistenciasCount == 0 && (DocumentoExcel == null || DocumentoExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado); } }
    }

    public static class RentaRetencionesRevisionService
    {
        public const string EstadoPendienteExtraccion = "PENDIENTE DE EXTRACCIÓN";
        public const string EstadoDatosExtraidos = "DATOS EXTRAÍDOS";
        public const string EstadoPendienteConfirmacion = "PENDIENTE DE CONFIRMACIÓN";
        public const string EstadoConfirmadoAnalista = "CONFIRMADO POR ANALISTA";
        public const string EstadoExcelGenerado = "EXCEL GENERADO";
        public const string EstadoDocumentoEnRevision = "DOCUMENTO EN REVISIÓN";
        public const string EstadoDocumentoValidado = "DOCUMENTO VALIDADO";
        public const string EstadoRequiereActualizacion = "REQUIERE ACTUALIZACIÓN";

        public static EstadoRetencionesEjercicioDto ObtenerEstadoEjercicio(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int anioFiscal,
            List<DocContableRentaDto> docsExistentes = null,
            string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var extraidos = RentaDocumentosGeneracionService.ObtenerRetencionesRentaPorEjercicio(clienteId, ruc, anioFiscal, raiz)
                .OrderBy(r => r.FechaEmision)
                .ThenBy(r => r.NumeroComprobante)
                .ToList();

            var filas = new List<RetencionFilaRevisionDto>();
            var inconsistencias = new List<string>();
            var vistosAuth = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var vistosComp = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < extraidos.Count; i++)
            {
                var r = extraidos[i];
                var obs = new List<string>();
                if (string.IsNullOrWhiteSpace(r.NumeroComprobante)) obs.Add("Sin N.° comprobante");
                if (string.IsNullOrWhiteSpace(r.NumeroAutorizacion)) obs.Add("Sin N.° autorización");
                if (r.FechaEmision == DateTime.MinValue || r.FechaEmision.Year != anioFiscal) obs.Add("Fecha fuera de ejercicio");
                if (string.IsNullOrWhiteSpace(r.RucAgente)) obs.Add("Sin RUC agente");
                if (r.ValorRetenido <= 0m) obs.Add("Valor retenido <= 0");
                if (r.BaseImponible < 0m) obs.Add("Base imponible negativa");
                if (!string.IsNullOrWhiteSpace(r.NumeroAutorizacion) && !vistosAuth.Add(r.NumeroAutorizacion.Trim()))
                    obs.Add("Autorización duplicada");
                string kComp = (r.RucAgente ?? "").Trim() + "|" + (r.NumeroComprobante ?? "").Trim();
                if (!string.IsNullOrWhiteSpace(r.NumeroComprobante) && !vistosComp.Add(kComp))
                    obs.Add("Comprobante duplicado");

                bool inc = obs.Count > 0;
                if (inc)
                    inconsistencias.Add(string.Format(CultureInfo.InvariantCulture, "Reg. #{0} ({1}): {2}", i + 1, r.NumeroComprobante ?? "S/N", string.Join("; ", obs)));

                filas.Add(new RetencionFilaRevisionDto
                {
                    Indice = i + 1,
                    NumeroComprobante = r.NumeroComprobante ?? string.Empty,
                    NumeroAutorizacion = r.NumeroAutorizacion ?? string.Empty,
                    FechaEmision = r.FechaEmision,
                    RucAgente = r.RucAgente ?? string.Empty,
                    BaseImponible = r.BaseImponible,
                    PorcentajeRetencion = r.PorcentajeRetencion,
                    ValorRetenido = r.ValorRetenido,
                    ObservacionValidacion = inc ? string.Join("; ", obs) : "OK",
                    TieneInconsistencia = inc
                });
            }

            string huella = CalcularHuella(filas);
            var conf = LeerConfirmacion(ordenId, anioFiscal, raiz);
            bool confVigente = conf != null && string.Equals(conf.HuellaComprobantes, huella, StringComparison.OrdinalIgnoreCase) && inconsistencias.Count == 0;
            bool reqAct = conf != null && !string.Equals(conf.HuellaComprobantes, huella, StringComparison.OrdinalIgnoreCase);

            var docs = docsExistentes ?? RentaEmpresasFlujoService.ListarDocumentosContables(ordenId);
            var docExcel = docs.FirstOrDefault(d => d.CodigoTipo == "COMPROBANTES_RETENCION" && d.AnioFiscal == anioFiscal && !string.IsNullOrEmpty(d.RutaArchivo));

            string estVisual;
            string badgeCss;
            if (reqAct)
            {
                estVisual = EstadoRequiereActualizacion;
                badgeCss = "ref-badge-err";
            }
            else if (docExcel != null && docExcel.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado)
            {
                estVisual = EstadoDocumentoValidado;
                badgeCss = "ref-badge-ok";
            }
            else if (docExcel != null && docExcel.EstadoRevision == RentaEmpresasFlujoService.EstadoEnRevision)
            {
                estVisual = EstadoDocumentoEnRevision;
                badgeCss = "h4-badge-rev";
            }
            else if (docExcel != null && confVigente)
            {
                estVisual = EstadoExcelGenerado;
                badgeCss = "ref-badge-ok";
            }
            else if (confVigente)
            {
                estVisual = EstadoConfirmadoAnalista;
                badgeCss = "ref-badge-ok";
            }
            else if (filas.Count > 0)
            {
                estVisual = EstadoPendienteConfirmacion;
                badgeCss = "h4-badge-load";
            }
            else
            {
                estVisual = TieneMarcaExtraccion(ordenId, anioFiscal, raiz) ? EstadoDatosExtraidos : EstadoPendienteExtraccion;
                badgeCss = "ref-badge-warn";
            }

            return new EstadoRetencionesEjercicioDto
            {
                AnioFiscal = anioFiscal,
                Comprobantes = filas,
                CantidadComprobantes = filas.Count,
                TotalBaseImponible = decimal.Round(filas.Sum(x => x.BaseImponible), 2),
                TotalRetenciones = decimal.Round(filas.Sum(x => x.ValorRetenido), 2),
                InconsistenciasCount = inconsistencias.Count,
                Inconsistencias = inconsistencias,
                HuellaActual = huella,
                Confirmacion = conf,
                ConfirmacionVigente = confVigente,
                RequiereActualizacion = reqAct,
                DocumentoExcel = docExcel,
                EstadoVisual = estVisual,
                BadgeCss = badgeCss
            };
        }

        public static void RegistrarConsultaExtraccion(int ordenId, int anioFiscal, string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string p = Path.Combine(CarpetaRetenciones(ordenId, raiz), "extraccion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".flag");
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), Encoding.UTF8);
        }

        public static ConfirmacionRetencionesEjercicioDto ConfirmarRetencionesEjercicio(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ctx == null) throw new InvalidOperationException("Contexto de orden no válido.");
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz);
            if (estado.CantidadComprobantes == 0)
                throw new InvalidOperationException("No existen comprobantes de retención IR extraídos para confirmar en el ejercicio " + anioFiscal + ".");
            if (estado.InconsistenciasCount > 0)
                throw new InvalidOperationException("Existen " + estado.InconsistenciasCount + " inconsistencias en los comprobantes del ejercicio " + anioFiscal + ". Corrija o depure la fuente antes de confirmar.");

            var conf = new ConfirmacionRetencionesEjercicioDto
            {
                OrdenId = ctx.OrdenId,
                VentaId = ctx.VentaId,
                ClienteId = ctx.ClienteId,
                ServicioId = ctx.ServicioId,
                AnioFiscal = anioFiscal,
                UsuarioId = usuarioId,
                UsuarioNombre = usuarioNombre ?? string.Empty,
                FechaConfirmacionUtc = DateTime.UtcNow,
                CantidadComprobantes = estado.CantidadComprobantes,
                TotalBaseImponible = estado.TotalBaseImponible,
                TotalRetenciones = estado.TotalRetenciones,
                HuellaComprobantes = estado.HuellaActual,
                RegistrosIds = estado.Comprobantes
                    .Select(c => string.IsNullOrWhiteSpace(c.NumeroAutorizacion) ? c.RucAgente + "|" + c.NumeroComprobante : c.NumeroAutorizacion)
                    .ToList()
            };

            string p = RutaConfirmacion(ctx.OrdenId, anioFiscal, raiz);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, JsonConvert.SerializeObject(conf, Formatting.Indented), Encoding.UTF8);
            return conf;
        }

        public static int GenerarExcelConfirmadoEjercicio(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            decimal? valorDeclarado857,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ctx == null) throw new InvalidOperationException("Contexto de orden no válido.");
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var estado = ObtenerEstadoEjercicio(ctx.OrdenId, ctx.VentaId, ctx.ClienteId, ctx.Ruc, anioFiscal, null, raiz);
            if (estado.RequiereActualizacion)
                throw new InvalidOperationException("Los comprobantes del ejercicio " + anioFiscal + " cambiaron después de la confirmación. Confirme nuevamente antes de generar el Excel.");
            if (!estado.ConfirmacionVigente)
                throw new InvalidOperationException("Debe confirmar las retenciones del ejercicio " + anioFiscal + " antes de generar el archivo Excel.");

            return RentaDocumentosGeneracionService.GenerarYGuardarDetalleRetencionesExcel(
                ctx, anioFiscal, valorDeclarado857, usuarioId, usuarioNombre, raiz);
        }

        public static ConfirmacionRetencionesEjercicioDto ObtenerConfirmacionVigente(
            int ordenId,
            int ventaId,
            int clienteId,
            string ruc,
            int anioFiscal,
            string raizAplicacion = null)
        {
            var est = ObtenerEstadoEjercicio(ordenId, ventaId, clienteId, ruc, anioFiscal, null, raizAplicacion);
            return est.ConfirmacionVigente ? est.Confirmacion : null;
        }

        private static ConfirmacionRetencionesEjercicioDto LeerConfirmacion(int ordenId, int anioFiscal, string raiz)
        {
            string p = RutaConfirmacion(ordenId, anioFiscal, raiz);
            if (!File.Exists(p)) return null;
            try { return JsonConvert.DeserializeObject<ConfirmacionRetencionesEjercicioDto>(File.ReadAllText(p, Encoding.UTF8)); }
            catch { return null; }
        }

        private static bool TieneMarcaExtraccion(int ordenId, int anioFiscal, string raiz)
        {
            string p = Path.Combine(CarpetaRetenciones(ordenId, raiz), "extraccion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".flag");
            return File.Exists(p);
        }

        private static string CarpetaRetenciones(int ordenId, string raiz)
        {
            return Path.Combine(raiz, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "RETENCIONES");
        }

        private static string RutaConfirmacion(int ordenId, int anioFiscal, string raiz)
        {
            return Path.Combine(CarpetaRetenciones(ordenId, raiz), "confirmacion_" + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".json");
        }

        private static string CalcularHuella(List<RetencionFilaRevisionDto> filas)
        {
            var sb = new StringBuilder();
            foreach (var f in filas)
            {
                sb.Append(f.NumeroComprobante).Append('|')
                  .Append(f.NumeroAutorizacion).Append('|')
                  .Append(f.FechaEmision.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.RucAgente).Append('|')
                  .Append(f.BaseImponible.ToString("0.00", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.PorcentajeRetencion.ToString("0.00", CultureInfo.InvariantCulture)).Append('|')
                  .Append(f.ValorRetenido.ToString("0.00", CultureInfo.InvariantCulture)).Append('\n');
            }
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
