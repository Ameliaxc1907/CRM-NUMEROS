using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using PIC = DocumentFormat.OpenXml.Drawing.Pictures;

namespace AspxMvc.GestionTributaria
{
    public sealed class PropuestaComercialDatosDto
    {
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public string Proceso { get; set; }
        public string ServicioNombre { get; set; }
        public bool EsEmpresa { get; set; }
        public bool ObligadoContabilidad { get; set; }
        public string RazonSocial { get; set; }
        public string Identificacion { get; set; }
        public string RepresentanteLegal { get; set; }
        public string ContactoNombre { get; set; }
        public string NombreDestinatario { get; set; }
        public string SaludoDestinatario { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string Direccion { get; set; }
        public string PeriodoFiscal { get; set; }
        public decimal ValorAproximadoComercial { get; set; }
        public decimal ValorRecuperableEstimado { get; set; }
        public decimal PorcentajeTarifa { get; set; }
        public decimal PorcentajeIva { get; set; }
        public decimal HonorariosEstimadosBase { get; set; }
        public decimal HonorariosEstimadosIva { get; set; }
        public decimal HonorariosEstimadosTotal { get; set; }
        public string ObservacionesPreanalisis { get; set; }
        public string EtapaActual { get; set; }
        public string DepartamentoActual { get; set; }
        public string EstadoOrden { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public DateTime FechaVigencia { get; set; }
        public bool TieneFirmaImagenAutorizada { get; set; }
        public string EstadoFirmaInstitucional { get; set; }
        public int Version { get; set; }
    }

    public sealed class PropuestaComercialAlmacenadaDto
    {
        public int AtencionId { get; set; }
        public int ClienteId { get; set; }
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ServicioId { get; set; }
        public string ClienteNombre { get; set; }
        public string ServicioNombre { get; set; }
        public string ArchivoNombre { get; set; }
        public string ArchivoRuta { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public DateTime FechaVigencia { get; set; }
        public int Version { get; set; }
        public string HashSha256 { get; set; }
        public int TamanoBytes { get; set; }
        public string EstadoFirmaInstitucional { get; set; }
        public string MotorPdf { get; set; }
        public int UsuarioId { get; set; }
        public bool ArchivoConfirmadoEnDisco { get; set; }
        public bool YaExistiaSinDuplicar { get; set; }
    }

    public sealed class PropuestaGeneradaResultado
    {
        public byte[] PdfBytes { get; set; }
        public string MotorPdf { get; set; }
        public string HashSha256 { get; set; }
        public PropuestaComercialDatosDto Datos { get; set; }
    }

    public static class PropuestaComercialRetencionIvaService
    {
        public const string TipoAtencionPropuesta = "Propuesta comercial";
        public const string PlantillaRelativa = "~/baseFormato/Plantilla_Propuesta_Credito_Tributario_IVA.docx";
        public const string FirmaAutorizadaRelativa = "~/baseFormato/Firma_Juan_Pablo_Toledo.png";
        public const string CarpetaCliente360Virtual = "~/Uploads/Xperticia360";
        public const decimal TarifaProfesionalPorcentaje = 7m;
        public const int DiasVigenciaCalendario = 30;
        public const string ResponsableInstitucionalNombre = "Juan Pablo Toledo";
        public const string ResponsableInstitucionalCargo = "Gerente de Análisis Tributario";
        public const string ResponsableInstitucionalEmpresa = "Números Asesoría Legal y Tributaria";

        private static readonly object WordLock = new object();

        private static string CadenaConexion
        {
            get
            {
                var cfg = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (cfg == null || string.IsNullOrWhiteSpace(cfg.ConnectionString))
                    throw new InvalidOperationException("No se encontró la cadena de conexión DB_9AE444_facturacionAvConnectionString.");
                return cfg.ConnectionString;
            }
        }

        public static bool EsServicioAplicable(int servicioId)
        {
            return OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId);
        }

        public static DateTime ObtenerFechaLocalEcuador()
        {
            return AutorizacionNegociacionPdfService.ObtenerFechaLocalEcuador();
        }

        public static string ResolverRutaPlantilla()
        {
            string ruta = HostingEnvironment.MapPath(PlantillaRelativa);
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baseFormato", "Plantilla_Propuesta_Credito_Tributario_IVA.docx");
            if (!File.Exists(ruta))
                throw new FileNotFoundException("No se encontró la plantilla institucional Credito Tributario IVA.docx en baseFormato.", ruta);
            return ruta;
        }

        public static string ResolverRutaFirmaAutorizada()
        {
            string ruta = HostingEnvironment.MapPath(FirmaAutorizadaRelativa);
            if (string.IsNullOrWhiteSpace(ruta))
                ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baseFormato", "Firma_Juan_Pablo_Toledo.png");
            return File.Exists(ruta) ? ruta : null;
        }

        public static PropuestaComercialDatosDto ObtenerDatosPropuesta(int ventaId, int usuarioId)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de solicitud no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (usuarioId > 0)
                {
                    int perfil;
                    using (var cmdPerfil = new SqlCommand("SELECT ISNULL(tipoUsuario, 0) FROM dbo.Usuario WHERE usu_secuencial = @u AND usu_estado = 'A'", cn))
                    {
                        cmdPerfil.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        object val = cmdPerfil.ExecuteScalar();
                        if (val == null || val == DBNull.Value)
                            throw new InvalidOperationException("El usuario autenticado no está activo.");
                        perfil = Convert.ToInt32(val);
                    }
                    bool autorizado = perfil == 1 || perfil == 7 || perfil == 13
                        || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COMERCIAL")
                        || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS");
                    if (!autorizado)
                        throw new InvalidOperationException("No tiene permisos para generar o consultar propuestas comerciales.");
                }

                const string sql = @"
                    SELECT TOP 1
                        V.sec AS VentaId,
                        O.Id AS OrdenId,
                        V.idCliente AS ClienteId,
                        V.idServicio AS ServicioId,
                        ISNULL(V.proceso, '') AS Proceso,
                        ISNULL(S.descripcion, '') AS ServicioNombre,
                        ISNULL(C.nombreRazonSocial, '') AS RazonSocial,
                        ISNULL(C.numeroIdentificacion, '') AS Identificacion,
                        ISNULL(C.representante, '') AS RepresentanteLegal,
                        ISNULL(C.contactoEmpresa, '') AS ContactoEmpresa,
                        COALESCE(NULLIF(LTRIM(RTRIM(C.celular)), ''), NULLIF(LTRIM(RTRIM(C.telefonoConvencional)), ''), NULLIF(LTRIM(RTRIM(C.telefonoOfi)), ''), '') AS Telefono,
                        COALESCE(NULLIF(LTRIM(RTRIM(C.correo)), ''), NULLIF(LTRIM(RTRIM(C.emailOfi)), ''), '') AS Correo,
                        COALESCE(NULLIF(LTRIM(RTRIM(C.direccion)), ''), NULLIF(LTRIM(RTRIM(C.direccionOfi)), ''), '') AS Direccion,
                        ISNULL(C.oblgConta, '') AS ObligadoConta,
                        V.ObligadoContabilidadIva AS ObligadoContabilidadVenta,
                        ISNULL(V.valorReclamo, 0) AS ValorAproximadoComercial,
                        ISNULL(O.ValorRecuperable, 0) AS ValorRecuperable,
                        ISNULL(V.porcentajeIva, 15) AS PorcentajeIva,
                        O.FechaDesde,
                        O.FechaHasta,
                        ISNULL(V.anio, '') AS Anio,
                        ISNULL(V.mes, '') AS Mes,
                        ISNULL(V.anioHasta, '') AS AnioHasta,
                        ISNULL(V.mesHasta, '') AS MesHasta,
                        ISNULL(O.Estado, '') AS EstadoOrden,
                        ISNULL(G.Etapa, '') AS EtapaActual,
                        ISNULL(G.Departamento, '') AS DepartamentoActual,
                        ISNULL(G.Observaciones, '') AS ObservacionesPreanalisis
                    FROM dbo.GTCLIENTESSERVICIOS V
                    INNER JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                    INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                    INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                    LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                    WHERE V.sec = @ventaId
                      AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                      AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION');";

                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            throw new InvalidOperationException("No existe una solicitud de preanálisis activa para la venta #" + ventaId + ".");

                        int servicioId = Convert.ToInt32(rd["ServicioId"]);
                        if (!EsServicioAplicable(servicioId))
                            throw new InvalidOperationException("La generación automática de propuesta aplica únicamente a los servicios 66 (Empresas) y 67 (Personas Naturales).");

                        string estadoOrden = Convert.ToString(rd["EstadoOrden"]).Trim().ToUpperInvariant();
                        string etapaActual = Convert.ToString(rd["EtapaActual"]).Trim().ToUpperInvariant();
                        string deptoActual = Convert.ToString(rd["DepartamentoActual"]).Trim().ToUpperInvariant();
                        if (estadoOrden == "CANCELAR")
                            throw new InvalidOperationException("No se puede generar propuesta para una solicitud cancelada.");

                        decimal valorRecuperable = Convert.ToDecimal(rd["ValorRecuperable"]);
                        if (valorRecuperable <= 0m)
                            throw new InvalidOperationException("Análisis aún no ha registrado un valor recuperable estimado mayor a cero. Complete el preanálisis antes de generar la propuesta.");

                        string razonSocial = Convert.ToString(rd["RazonSocial"]).Trim();
                        string identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                        if (string.IsNullOrWhiteSpace(razonSocial))
                            throw new InvalidOperationException("El cliente no tiene razón social o nombres completos registrados.");
                        if (string.IsNullOrWhiteSpace(identificacion))
                            throw new InvalidOperationException("El cliente no tiene RUC o número de identificación registrado.");

                        bool esEmpresa = servicioId == OrdenesDevolucionesService.ServicioRetencionIvaEmpresasId;
                        string repLegal = Convert.ToString(rd["RepresentanteLegal"]).Trim();
                        string contactoEmp = Convert.ToString(rd["ContactoEmpresa"]).Trim();
                        string destinatario = esEmpresa
                            ? (!string.IsNullOrWhiteSpace(contactoEmp) ? contactoEmp : (!string.IsNullOrWhiteSpace(repLegal) ? repLegal : razonSocial))
                            : razonSocial;

                        string saludo = ConstruirSaludo(esEmpresa, destinatario, razonSocial);
                        string oblgRaw = Convert.ToString(rd["ObligadoConta"]).Trim().ToUpperInvariant();
                        bool? oblgVenta = rd["ObligadoContabilidadVenta"] == DBNull.Value
                            ? (bool?)null
                            : Convert.ToBoolean(rd["ObligadoContabilidadVenta"]);
                        bool obligadoConta = ResolverObligadoContabilidad(esEmpresa, oblgVenta, oblgRaw);

                        int ordenIdVal = Convert.ToInt32(rd["OrdenId"]);
                        string periodoFiscal = ValidarYConstruirPeriodoFiscal(
                            ventaId,
                            ordenIdVal,
                            rd["FechaDesde"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaDesde"]),
                            rd["FechaHasta"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaHasta"]),
                            Convert.ToString(rd["Anio"]), Convert.ToString(rd["Mes"]),
                            Convert.ToString(rd["AnioHasta"]), Convert.ToString(rd["MesHasta"]));

                        decimal valorAprox = Convert.ToDecimal(rd["ValorAproximadoComercial"]);
                        var estadoTarifa = CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(ventaId, valorRecuperable);
                        if (estadoTarifa.TieneSolicitudPendiente)
                            throw new InvalidOperationException("Existe una solicitud de cambio de tarifa pendiente de autorización. No se puede generar ni actualizar la propuesta hasta que sea resuelta.");
                        if (estadoTarifa.TieneContrapropuestaPendiente)
                            throw new InvalidOperationException("Existe una contrapropuesta de tarifa pendiente de respuesta del cliente. Registre primero la decisión del cliente antes de emitir la propuesta definitiva.");
                        if (estadoTarifa.EstaCerradaSinVenta)
                            throw new InvalidOperationException("La oportunidad fue cerrada sin venta por no aceptación de la tarifa. No es posible generar una propuesta comercial.");
                        decimal porcentajeTarifa = estadoTarifa.TarifaAplicable > 0m
                            ? estadoTarifa.TarifaAplicable
                            : GTVENTAS.CalcularTasaIvaRetencionPorMonto(valorRecuperable);
                        if (porcentajeTarifa <= 0m || porcentajeTarifa > 100m)
                            throw new InvalidOperationException(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "No se pudo determinar una tarifa de IVA aplicable en la tabla de tarifas vigente para el valor recuperable confirmado (USD {0:N2}). Verifique el rango autorizado antes de generar la propuesta.",
                                valorRecuperable));

                        decimal ivaPct = Convert.ToDecimal(rd["PorcentajeIva"]);
                        if (ivaPct <= 0m) ivaPct = 15m;
                        decimal honBase = decimal.Round(valorRecuperable * (porcentajeTarifa / 100m), 2, MidpointRounding.AwayFromZero);
                        decimal honIva = decimal.Round(honBase * (ivaPct / 100m), 2, MidpointRounding.AwayFromZero);
                        decimal honTotal = decimal.Round(honBase + honIva, 2, MidpointRounding.AwayFromZero);

                        DateTime fechaEcuador = ObtenerFechaLocalEcuador();
                        string rutaFirma = ResolverRutaFirmaAutorizada();
                        bool tieneFirmaImg = !string.IsNullOrEmpty(rutaFirma);

                        return new PropuestaComercialDatosDto
                        {
                            VentaId = Convert.ToInt32(rd["VentaId"]),
                            OrdenId = Convert.ToInt32(rd["OrdenId"]),
                            ClienteId = Convert.ToInt32(rd["ClienteId"]),
                            ServicioId = servicioId,
                            Proceso = Convert.ToString(rd["Proceso"]).Trim(),
                            ServicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim(),
                            EsEmpresa = esEmpresa,
                            ObligadoContabilidad = obligadoConta,
                            RazonSocial = razonSocial,
                            Identificacion = identificacion,
                            RepresentanteLegal = repLegal,
                            ContactoNombre = contactoEmp,
                            NombreDestinatario = destinatario,
                            SaludoDestinatario = saludo,
                            Telefono = Convert.ToString(rd["Telefono"]).Trim(),
                            Correo = Convert.ToString(rd["Correo"]).Trim(),
                            Direccion = Convert.ToString(rd["Direccion"]).Trim(),
                            PeriodoFiscal = periodoFiscal,
                            ValorAproximadoComercial = decimal.Round(valorAprox, 2, MidpointRounding.AwayFromZero),
                            ValorRecuperableEstimado = decimal.Round(valorRecuperable, 2, MidpointRounding.AwayFromZero),
                            PorcentajeTarifa = porcentajeTarifa,
                            PorcentajeIva = ivaPct,
                            HonorariosEstimadosBase = honBase,
                            HonorariosEstimadosIva = honIva,
                            HonorariosEstimadosTotal = honTotal,
                            ObservacionesPreanalisis = LimpiarObservacionParaPropuesta(Convert.ToString(rd["ObservacionesPreanalisis"])),
                            EstadoOrden = estadoOrden,
                            EtapaActual = etapaActual,
                            DepartamentoActual = deptoActual,
                            FechaGeneracion = fechaEcuador,
                            FechaVigencia = fechaEcuador.Date.AddDays(DiasVigenciaCalendario),
                            TieneFirmaImagenAutorizada = tieneFirmaImg,
                            EstadoFirmaInstitucional = tieneFirmaImg
                                ? "Firma institucional gráfica autorizada (" + ResponsableInstitucionalNombre + ")"
                                : "Suscripción institucional en texto (" + ResponsableInstitucionalNombre + " — pendiente imagen/certificado autorizado)",
                            Version = 1
                        };
                    }
                }
            }
        }

        public static PropuestaComercialAlmacenadaDto ObtenerUltimaPropuestaAlmacenada(int ventaId)
        {
            if (ventaId <= 0) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return BuscarPropuestaEnCliente360(cn, null, ventaId);
            }
        }

        public static bool TienePropuestaAlmacenadaEnCliente360(int ventaId)
        {
            var prop = ObtenerUltimaPropuestaAlmacenada(ventaId);
            return prop != null && prop.AtencionId > 0 && prop.ArchivoConfirmadoEnDisco;
        }

        public static PropuestaGeneradaResultado GenerarVistaPreviaPdf(int ventaId, int usuarioId)
        {
            var datos = ObtenerDatosPropuesta(ventaId, usuarioId);
            var previa = ObtenerUltimaPropuestaAlmacenada(ventaId);
            datos.Version = previa == null ? 1 : previa.Version + 1;
            return GenerarPdfDesdeDatos(datos);
        }

        public static PropuestaComercialAlmacenadaDto GenerarYAlmacenarEnCliente360(int ventaId, int usuarioId, bool forzarNuevaVersion = false)
        {
            var datos = ObtenerDatosPropuesta(ventaId, usuarioId);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    var existente = BuscarPropuestaEnCliente360(cn, tx, ventaId);
                    if (existente != null && existente.ArchivoConfirmadoEnDisco && !forzarNuevaVersion)
                    {
                        tx.Commit();
                        existente.YaExistiaSinDuplicar = true;
                        return existente;
                    }

                    datos.Version = existente == null ? 1 : existente.Version + 1;
                    var generada = GenerarPdfDesdeDatos(datos);

                    string carpetaFisica = HostingEnvironment.MapPath(CarpetaCliente360Virtual);
                    if (string.IsNullOrWhiteSpace(carpetaFisica))
                        carpetaFisica = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360");
                    if (!Directory.Exists(carpetaFisica))
                        Directory.CreateDirectory(carpetaFisica);

                    string nombreVisible = ConstruirNombreArchivo(datos);
                    string nombreFisico = Guid.NewGuid().ToString("N") + ".pdf";
                    string rutaFisica = Path.Combine(carpetaFisica, nombreFisico);
                    string rutaVirtual = CarpetaCliente360Virtual + "/" + nombreFisico;
                    bool escrito = false;

                    try
                    {
                        File.WriteAllBytes(rutaFisica, generada.PdfBytes);
                        escrito = true;

                        if (!File.Exists(rutaFisica) || new FileInfo(rutaFisica).Length != generada.PdfBytes.Length)
                            throw new IOException("No se pudo confirmar la escritura íntegra del PDF en el almacenamiento de Cliente 360.");

                        string comentario = ConstruirComentarioCliente360(datos, generada.HashSha256, generada.MotorPdf);
                        int atencionId;

                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NULL
                                THROW 50001, 'La tabla Xperticia360Atencion de Cliente 360 no está disponible.', 1;

                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@clienteId, @usuarioId, GETDATE(), @tipo, N'RESUELTO', @comentario, @archivoNombre, @archivoRuta, N'application/pdf', @tamano);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = datos.ClienteId;
                            cmd.Parameters.Add("@usuarioId", SqlDbType.Int).Value = Math.Max(0, usuarioId);
                            cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionPropuesta;
                            cmd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmd.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 260).Value = nombreVisible;
                            cmd.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmd.Parameters.Add("@tamano", SqlDbType.Int).Value = generada.PdfBytes.Length;
                            atencionId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (atencionId <= 0)
                            throw new InvalidOperationException("Cliente 360 no confirmó el registro documental de la propuesta.");

                        if (datos.OrdenId > 0)
                        {
                            using (var cmdHist = new SqlCommand(@"
                                IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
                                BEGIN
                                    INSERT INTO dbo.GTOrdenDevolucionHistorial
                                        (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId, Fecha)
                                    VALUES
                                        (@ordenId, @etapa, @depto, NULL, @recuperable, NULL, @obs, @evidencia, @usuarioId, GETDATE());
                                END;", cn, tx))
                            {
                                string etapaHist = string.IsNullOrWhiteSpace(datos.EtapaActual) ? "PENDIENTE_ACEPTACION" : datos.EtapaActual;
                                string deptoHist = string.IsNullOrWhiteSpace(datos.DepartamentoActual) ? "COMERCIAL" : datos.DepartamentoActual;
                                if (etapaHist.Length > 25) etapaHist = etapaHist.Substring(0, 25);
                                if (deptoHist.Length > 20) deptoHist = deptoHist.Substring(0, 20);
                                string obsHist = string.Format("Propuesta comercial v{0} generada y almacenada en Cliente 360 (Registro #{1}, Vigencia hasta {2:dd/MM/yyyy}).",
                                    datos.Version, atencionId, datos.FechaVigencia);
                                cmdHist.Parameters.Add("@ordenId", SqlDbType.Int).Value = datos.OrdenId;
                                cmdHist.Parameters.Add("@etapa", SqlDbType.VarChar, 25).Value = etapaHist;
                                cmdHist.Parameters.Add("@depto", SqlDbType.VarChar, 20).Value = deptoHist;
                                cmdHist.Parameters.Add("@recuperable", SqlDbType.Decimal).Value = datos.ValorRecuperableEstimado;
                                cmdHist.Parameters.Add("@obs", SqlDbType.NVarChar, 2000).Value = obsHist;
                                cmdHist.Parameters.Add("@evidencia", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                                cmdHist.Parameters.Add("@usuarioId", SqlDbType.Int).Value = Math.Max(0, usuarioId);
                                cmdHist.ExecuteNonQuery();
                            }
                        }

                        tx.Commit();

                        return new PropuestaComercialAlmacenadaDto
                        {
                            AtencionId = atencionId,
                            ClienteId = datos.ClienteId,
                            VentaId = datos.VentaId,
                            OrdenId = datos.OrdenId,
                            ServicioId = datos.ServicioId,
                            ClienteNombre = datos.RazonSocial,
                            ServicioNombre = datos.ServicioNombre,
                            ArchivoNombre = nombreVisible,
                            ArchivoRuta = rutaVirtual,
                            FechaGeneracion = datos.FechaGeneracion,
                            FechaVigencia = datos.FechaVigencia,
                            Version = datos.Version,
                            HashSha256 = generada.HashSha256,
                            TamanoBytes = generada.PdfBytes.Length,
                            EstadoFirmaInstitucional = datos.EstadoFirmaInstitucional,
                            MotorPdf = generada.MotorPdf,
                            UsuarioId = usuarioId,
                            ArchivoConfirmadoEnDisco = true,
                            YaExistiaSinDuplicar = false
                        };
                    }
                    catch
                    {
                        if (escrito && File.Exists(rutaFisica))
                        {
                            try { File.Delete(rutaFisica); } catch { }
                        }
                        throw;
                    }
                }
            }
        }

        public static byte[] LeerArchivoAlmacenado(int atencionId, int ventaId, int usuarioId, out string nombreArchivo)
        {
            if (atencionId <= 0 || ventaId <= 0 || usuarioId <= 0)
                throw new InvalidOperationException("Solicitud de descarga de propuesta no válida.");

            var datos = ObtenerDatosPropuesta(ventaId, usuarioId);
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT TOP 1 ArchivoNombre, ArchivoRuta
                    FROM dbo.Xperticia360Atencion
                    WHERE Id = @id
                      AND ClienteId = @clienteId
                      AND TipoAtencion = @tipo
                      AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @ventaId) + N'.', Comentario) > 0;", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencionId;
                    cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = datos.ClienteId;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionPropuesta;
                    cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            throw new InvalidOperationException("La propuesta solicitada no existe en Cliente 360 o no corresponde a esta solicitud.");
                        nombreArchivo = Convert.ToString(rd["ArchivoNombre"]);
                        string rutaVirtual = Convert.ToString(rd["ArchivoRuta"]);
                        string rutaFisica = ResolverRutaFisicaCliente360(rutaVirtual);
                        if (string.IsNullOrEmpty(rutaFisica) || !File.Exists(rutaFisica))
                            throw new FileNotFoundException("El archivo PDF de la propuesta no está disponible físicamente en Cliente 360.");
                        return File.ReadAllBytes(rutaFisica);
                    }
                }
            }
        }

        public static PropuestaGeneradaResultado GenerarPdfDesdeDatos(PropuestaComercialDatosDto datos)
        {
            if (datos == null) throw new ArgumentNullException("datos");
            byte[] docxBytes = GenerarDocxDesdePlantilla(datos);

            string motorPdf;
            byte[] pdfBytes = ConvertirDocxAPdfConFallback(docxBytes, datos, out motorPdf);
            ValidarIntegridadPdf(pdfBytes);

            return new PropuestaGeneradaResultado
            {
                PdfBytes = pdfBytes,
                MotorPdf = motorPdf,
                HashSha256 = CalcularSha256(pdfBytes),
                Datos = datos
            };
        }

        public static byte[] GenerarDocxDesdePlantilla(PropuestaComercialDatosDto datos)
        {
            string plantillaPath = ResolverRutaPlantilla();
            byte[] templateBytes = File.ReadAllBytes(plantillaPath);

            using (var ms = new MemoryStream())
            {
                ms.Write(templateBytes, 0, templateBytes.Length);
                ms.Position = 0;

                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    var culturaEs = new CultureInfo("es-EC");
                    string fechaFormateada = string.Format(culturaEs, "Quito, D.M., {0} de {1} {2}",
                        datos.FechaGeneracion.Day,
                        culturaEs.TextInfo.ToTitleCase(datos.FechaGeneracion.ToString("MMMM", culturaEs)),
                        datos.FechaGeneracion.Year);

                    string nombrePrincipal = datos.RazonSocial;
                    bool tieneContactoDistinto = datos.EsEmpresa
                        && !string.IsNullOrWhiteSpace(datos.NombreDestinatario)
                        && !string.Equals(datos.NombreDestinatario.Trim(), datos.RazonSocial.Trim(), StringComparison.OrdinalIgnoreCase);
                    string tratamientoDestinatario = (datos.EsEmpresa && !tieneContactoDistinto) ? "Señores" : "Señor(a)";
                    string lineaDestinatarioPrincipal = tieneContactoDistinto ? datos.NombreDestinatario.Trim() : nombrePrincipal;
                    string lineaIdentificacion = tieneContactoDistinto
                        ? (datos.RazonSocial + " — RUC: " + datos.Identificacion)
                        : (datos.EsEmpresa
                            ? ("RUC: " + datos.Identificacion)
                            : ("C.I. / RUC: " + datos.Identificacion));

                    var parrafos = body.Descendants<Paragraph>().ToList();
                    Paragraph parrafoDespuesIntro = null;
                    Paragraph parrafoFirmaNombre = null;
                    var parrafosAEliminar = new List<Paragraph>();

                    foreach (var p in parrafos)
                    {
                        string texto = ObtenerTextoParrafoDirecto(p);
                        if (string.IsNullOrWhiteSpace(texto)) continue;

                        if (texto.IndexOf("INNOVAMED DEL ECUADOR S.A.", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (texto.Trim().Equals("INNOVAMED DEL ECUADOR S.A.", StringComparison.OrdinalIgnoreCase))
                            {
                                bool esPortada = p.Ancestors<DocumentFormat.OpenXml.Wordprocessing.TextBoxContent>().Any()
                                    || p.Ancestors<DocumentFormat.OpenXml.Vml.TextBox>().Any();
                                ReemplazarTextoParrafoConservandoFormato(p, esPortada ? nombrePrincipal : lineaIdentificacion);
                            }
                            else
                            {
                                string nuevo = Regex.Replace(texto, @"INNOVAMED DEL ECUADOR S\.A\.?", nombrePrincipal, RegexOptions.IgnoreCase);
                                ReemplazarTextoParrafoConservandoFormato(p, nuevo);
                            }
                            continue;
                        }

                        if (texto.IndexOf("26 de Octubre 2026", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            ReemplazarTextoParrafoConservandoFormato(p, fechaFormateada);
                            continue;
                        }

                        if (texto.Trim().Equals("Ingeniero", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarTextoParrafoConservandoFormato(p, tratamientoDestinatario);
                            continue;
                        }

                        if (texto.Trim().Equals("Alejandro Hernández", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarTextoParrafoConservandoFormato(p, lineaDestinatarioPrincipal);
                            continue;
                        }

                        if (texto.Trim().StartsWith("Estimado Alejandro", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarTextoParrafoConservandoFormato(p, datos.SaludoDestinatario);
                            continue;
                        }

                        if (texto.IndexOf("Nuestros servicios profesionales permitirán que", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string textoIntro = datos.ObligadoContabilidad
                                ? string.Format("Nuestros servicios profesionales permitirán que {0} reciba asesoría para la verificación y análisis del arrastre del crédito tributario de IVA en retenciones, levantamiento de base de información y revisión de mayores contables referentes al proceso de devolución ({1}).",
                                    nombrePrincipal, datos.ServicioNombre)
                                : string.Format("Nuestros servicios profesionales permitirán que {0} reciba asesoría para la verificación y análisis del crédito tributario de IVA en retenciones, levantamiento de base de información y revisión de declaraciones y comprobantes de retención referentes al proceso de devolución ({1}).",
                                    nombrePrincipal, datos.ServicioNombre);
                            ReemplazarTextoParrafoConservandoFormato(p, textoIntro);
                            parrafoDespuesIntro = p;
                            continue;
                        }

                        if (!datos.EsEmpresa && texto.IndexOf("la empresa fortalece su control tributario y contable", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string adaptado = Regex.Replace(texto, "la empresa fortalece su control tributario y contable",
                                datos.ObligadoContabilidad ? "el contribuyente fortalece su control tributario y contable" : "el contribuyente fortalece su control tributario",
                                RegexOptions.IgnoreCase);
                            ReemplazarTextoParrafoConservandoFormato(p, adaptado);
                            continue;
                        }

                        if (!datos.EsEmpresa && texto.IndexOf("Nombramiento vigente del representante legal", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            parrafosAEliminar.Add(p);
                            continue;
                        }

                        if (texto.IndexOf("Declaraciones de IVA por el periodo", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string nuevo = Regex.Replace(texto, @"\(por definir\)", datos.PeriodoFiscal, RegexOptions.IgnoreCase);
                            ReemplazarTextoParrafoConservandoFormato(p, nuevo);
                            continue;
                        }

                        if (texto.IndexOf("Libros Mayores", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (!datos.ObligadoContabilidad)
                            {
                                parrafosAEliminar.Add(p);
                            }
                            else
                            {
                                string nuevo = Regex.Replace(texto, @"desde\s+por el periodo\s+\(por definir\)", "por el período " + datos.PeriodoFiscal, RegexOptions.IgnoreCase);
                                nuevo = Regex.Replace(nuevo, @"\(por definir\)", datos.PeriodoFiscal, RegexOptions.IgnoreCase);
                                nuevo = Regex.Replace(nuevo, @"Innovamed del Ecuador S\.A\.?", nombrePrincipal, RegexOptions.IgnoreCase);
                                ReemplazarTextoParrafoConservandoFormato(p, nuevo);
                            }
                            continue;
                        }

                        if (texto.IndexOf("Innovamed", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string nuevo = Regex.Replace(texto, @"Innovamed del Ecuador S\.A\.?", nombrePrincipal, RegexOptions.IgnoreCase);
                            ReemplazarTextoParrafoConservandoFormato(p, nuevo);
                            continue;
                        }

                        if (texto.IndexOf("La tarifa aplicada para la devolución de IVA en Retenciones", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            string tarifaTxt = FormatearPorcentajeTarifa(datos.PorcentajeTarifa);
                            string nuevo = Regex.Replace(texto, @"será\s+del\s+[0-9]+(?:[.,][0-9]+)?\s*%", "será del " + tarifaTxt + "%", RegexOptions.IgnoreCase);
                            ReemplazarTextoParrafoConservandoFormato(p, nuevo);
                            continue;
                        }

                        if (texto.Trim().Equals(ResponsableInstitucionalNombre, StringComparison.OrdinalIgnoreCase))
                        {
                            parrafoFirmaNombre = p;
                        }
                    }

                    foreach (var pDel in parrafosAEliminar)
                    {
                        if (pDel.Parent != null) pDel.Remove();
                    }

                    if (parrafoDespuesIntro != null && parrafoDespuesIntro.Parent != null)
                    {
                        InsertarBloquePreanalisis(parrafoDespuesIntro, datos);
                    }

                    string rutaFirma = ResolverRutaFirmaAutorizada();
                    if (parrafoFirmaNombre != null && !string.IsNullOrEmpty(rutaFirma) && parrafoFirmaNombre.Parent != null)
                    {
                        InsertarImagenFirmaAutorizada(doc.MainDocumentPart, parrafoFirmaNombre, rutaFirma);
                    }

                    doc.MainDocumentPart.Document.Save();
                }

                return ms.ToArray();
            }
        }

        private static void InsertarBloquePreanalisis(Paragraph referencia, PropuestaComercialDatosDto datos)
        {
            var culturaUsd = CultureInfo.GetCultureInfo("es-EC");
            var elementos = new List<Paragraph>();

            elementos.Add(CrearParrafoCorporativo("RESUMEN DEL PREANÁLISIS Y ALCANCE DE LA PROPUESTA:", true, "075985", 22, 160, 80));
            elementos.Add(CrearParrafoCorporativo(
                string.Format("• Servicio solicitado: {0} (Código {1}).", datos.ServicioNombre, datos.ServicioId),
                false, "1F2937", 20, 20, 40));
            elementos.Add(CrearParrafoCorporativo(
                string.Format("• Contribuyente: {0} · Identificación / RUC: {1}.", datos.RazonSocial, datos.Identificacion),
                false, "1F2937", 20, 20, 40));
            elementos.Add(CrearParrafoCorporativo(
                string.Format("• Período fiscal analizado: {0}.", datos.PeriodoFiscal),
                false, "1F2937", 20, 20, 40));

            if (datos.ValorAproximadoComercial > 0m)
            {
                elementos.Add(CrearParrafoCorporativo(
                    string.Format(culturaUsd, "• Valor aproximado inicial indicado por Comercial (referencia histórica): USD {0:N2}.", datos.ValorAproximadoComercial),
                    false, "4B5563", 20, 20, 40));
            }

            elementos.Add(CrearParrafoCorporativo(
                string.Format(culturaUsd, "• Valor recuperable estimado (confirmado en preanálisis por el Área de Análisis): USD {0:N2}. Este valor corresponde a una estimación técnica previa y NO constituye un valor aprobado definitivo; el monto definitivo será el aprobado mediante resolución del Servicio de Rentas Internas (SRI).",
                    datos.ValorRecuperableEstimado),
                true, "0F172A", 20, 20, 40));

            string tarifaPctTxt = FormatearPorcentajeTarifa(datos.PorcentajeTarifa);
            elementos.Add(CrearParrafoCorporativo(
                string.Format(culturaUsd, "• Tarifa profesional aplicable (según rango de valor recuperable confirmado): {0} % más IVA ({1:0.##} %).",
                    tarifaPctTxt, datos.PorcentajeIva),
                true, "075985", 20, 20, 40));

            elementos.Add(CrearParrafoCorporativo(
                string.Format(culturaUsd, "• Estimación referencial de honorarios ({0} % más IVA {1:0.##} % sobre el valor recuperable estimado): USD {2:N2} + IVA USD {3:N2} = USD {4:N2}. Esta cifra es únicamente referencial y no genera obligación definitiva; la tarifa del {0} % más IVA se calculará exclusivamente sobre el valor aprobado mediante resolución del SRI.",
                    tarifaPctTxt, datos.PorcentajeIva, datos.HonorariosEstimadosBase, datos.HonorariosEstimadosIva, datos.HonorariosEstimadosTotal),
                false, "374151", 19, 20, 40));

            if (!string.IsNullOrWhiteSpace(datos.ObservacionesPreanalisis))
            {
                elementos.Add(CrearParrafoCorporativo(
                    "• Observaciones relevantes del preanálisis: " + datos.ObservacionesPreanalisis,
                    false, "374151", 19, 20, 40));
            }

            elementos.Add(CrearParrafoCorporativo(
                string.Format("• Fecha de emisión: {0:dd/MM/yyyy} · Vigencia de la oferta: {1} días calendario (hasta el {2:dd/MM/yyyy}).",
                    datos.FechaGeneracion, DiasVigenciaCalendario, datos.FechaVigencia),
                false, "374151", 19, 20, 120));

            OpenXmlElement cursor = referencia;
            foreach (var p in elementos)
            {
                cursor.InsertAfterSelf(p);
                cursor = p;
            }
        }

        private static Paragraph CrearParrafoCorporativo(string texto, bool negrita, string hexColor, int halfPointSize, int beforeTwips, int afterTwips)
        {
            var rPr = new RunProperties(
                new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri", ComplexScript = "Calibri" },
                new Color { Val = hexColor },
                new FontSize { Val = halfPointSize.ToString(CultureInfo.InvariantCulture) }
            );
            if (negrita) rPr.Append(new Bold());

            var run = new Run(rPr, new Text(texto) { Space = SpaceProcessingModeValues.Preserve });
            var pPr = new ParagraphProperties(
                new SpacingBetweenLines { Before = beforeTwips.ToString(CultureInfo.InvariantCulture), After = afterTwips.ToString(CultureInfo.InvariantCulture), Line = "250", LineRule = LineSpacingRuleValues.Auto },
                new Justification { Val = JustificationValues.Both }
            );
            return new Paragraph(pPr, run);
        }

        private static void InsertarImagenFirmaAutorizada(MainDocumentPart mainPart, Paragraph parrafoFirmaNombre, string rutaImagen)
        {
            ImagePart imgPart = mainPart.AddImagePart(ImagePartType.Png);
            using (var fs = File.OpenRead(rutaImagen))
                imgPart.FeedData(fs);
            string relId = mainPart.GetIdOfPart(imgPart);

            const long cx = 1800000L; // ~5 cm
            const long cy = 620000L;  // ~1.7 cm
            var drawing = new Drawing(
                new DW.Inline(
                    new DW.Extent { Cx = cx, Cy = cy },
                    new DW.EffectExtent { LeftEdge = 0L, TopEdge = 0L, RightEdge = 0L, BottomEdge = 0L },
                    new DW.DocProperties { Id = 9901U, Name = "FirmaInstitucionalAutorizada" },
                    new DW.NonVisualGraphicFrameDrawingProperties(new A.GraphicFrameLocks { NoChangeAspect = true }),
                    new A.Graphic(
                        new A.GraphicData(
                            new PIC.Picture(
                                new PIC.NonVisualPictureProperties(
                                    new PIC.NonVisualDrawingProperties { Id = 9902U, Name = Path.GetFileName(rutaImagen) },
                                    new PIC.NonVisualPictureDrawingProperties()),
                                new PIC.BlipFill(
                                    new A.Blip { Embed = relId },
                                    new A.Stretch(new A.FillRectangle())),
                                new PIC.ShapeProperties(
                                    new A.Transform2D(new A.Offset { X = 0L, Y = 0L }, new A.Extents { Cx = cx, Cy = cy }),
                                    new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }))
                        ) { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })
                ) { DistanceFromTop = 0U, DistanceFromBottom = 0U, DistanceFromLeft = 0U, DistanceFromRight = 0U });

            var pImg = new Paragraph(
                new ParagraphProperties(new Justification { Val = JustificationValues.Center }, new SpacingBetweenLines { Before = "120", After = "40" }),
                new Run(drawing));
            parrafoFirmaNombre.InsertBeforeSelf(pImg);
        }

        private static bool EsRunSoloTexto(Run r)
        {
            return !r.Descendants<Drawing>().Any()
                && !r.Descendants<Picture>().Any()
                && !r.Descendants<AlternateContent>().Any()
                && !r.Descendants<DocumentFormat.OpenXml.Wordprocessing.TextBoxContent>().Any()
                && !r.Descendants<DocumentFormat.OpenXml.Vml.TextBox>().Any();
        }

        private static string ObtenerTextoParrafoDirecto(Paragraph p)
        {
            return string.Concat(
                p.Elements<Run>()
                    .Where(EsRunSoloTexto)
                    .SelectMany(r => r.Elements<Text>())
                    .Select(t => t.Text));
        }

        private static void ReemplazarTextoParrafoConservandoFormato(Paragraph p, string nuevoTexto)
        {
            var runsTexto = p.Elements<Run>().Where(EsRunSoloTexto).ToList();
            if (runsTexto.Count == 0)
            {
                p.AppendChild(new Run(new Text(nuevoTexto) { Space = SpaceProcessingModeValues.Preserve }));
                return;
            }

            Run primerRun = runsTexto[0];
            RunProperties rPrClonado = primerRun.RunProperties == null ? null : (RunProperties)primerRun.RunProperties.CloneNode(true);
            foreach (var r in runsTexto)
            {
                r.Remove();
            }

            var nuevoRun = new Run();
            if (rPrClonado != null) nuevoRun.AppendChild(rPrClonado);
            nuevoRun.AppendChild(new Text(nuevoTexto) { Space = SpaceProcessingModeValues.Preserve });
            p.AppendChild(nuevoRun);
        }

        private static byte[] ConvertirDocxAPdfConFallback(byte[] docxBytes, PropuestaComercialDatosDto datos, out string motorPdf)
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "CrmNumerosPropuestas");
            if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
            string baseName = "prop_" + Guid.NewGuid().ToString("N");
            string tempDocx = Path.Combine(tempDir, baseName + ".docx");
            string tempPdf = Path.Combine(tempDir, baseName + ".pdf");

            try
            {
                File.WriteAllBytes(tempDocx, docxBytes);
                if (IntentarExportarConWordCom(tempDocx, tempPdf) && File.Exists(tempPdf) && new FileInfo(tempPdf).Length > 1024)
                {
                    motorPdf = "DOCX_PLANTILLA_WORD_PDF";
                    return File.ReadAllBytes(tempPdf);
                }
            }
            catch
            {
            }
            finally
            {
                try { if (File.Exists(tempDocx)) File.Delete(tempDocx); } catch { }
                try { if (File.Exists(tempPdf)) File.Delete(tempPdf); } catch { }
            }

            motorPdf = "PDF_RESPALDO_CORPORATIVO";
            return GenerarPdfRespaldoNativo(datos);
        }

        private static bool IntentarExportarConWordCom(string docxPath, string pdfPath)
        {
            Type wordType = Type.GetTypeFromProgID("Word.Application");
            if (wordType == null) return false;

            lock (WordLock)
            {
                object wordApp = null;
                object documents = null;
                object doc = null;
                try
                {
                    wordApp = Activator.CreateInstance(wordType);
                    wordType.InvokeMember("Visible", BindingFlags.SetProperty, null, wordApp, new object[] { false });
                    wordType.InvokeMember("DisplayAlerts", BindingFlags.SetProperty, null, wordApp, new object[] { 0 });
                    documents = wordType.InvokeMember("Documents", BindingFlags.GetProperty, null, wordApp, null);
                    doc = documents.GetType().InvokeMember("Open", BindingFlags.InvokeMethod, null, documents,
                        new object[] { docxPath, false, true });
                    doc.GetType().InvokeMember("ExportAsFixedFormat", BindingFlags.InvokeMethod, null, doc,
                        new object[] { pdfPath, 17 });
                    doc.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, doc, new object[] { false });
                    doc = null;
                    wordType.InvokeMember("Quit", BindingFlags.InvokeMethod, null, wordApp, new object[] { false });
                    wordApp = null;
                    return File.Exists(pdfPath);
                }
                catch
                {
                    return false;
                }
                finally
                {
                    if (doc != null)
                    {
                        try { doc.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, doc, new object[] { false }); } catch { }
                        try { Marshal.ReleaseComObject(doc); } catch { }
                    }
                    if (documents != null)
                    {
                        try { Marshal.ReleaseComObject(documents); } catch { }
                    }
                    if (wordApp != null)
                    {
                        try { wordType.InvokeMember("Quit", BindingFlags.InvokeMethod, null, wordApp, new object[] { false }); } catch { }
                        try { Marshal.ReleaseComObject(wordApp); } catch { }
                    }
                }
            }
        }

        private static byte[] GenerarPdfRespaldoNativo(PropuestaComercialDatosDto datos)
        {
            var culturaEs = new CultureInfo("es-EC");
            var lineas = new List<Tuple<string, bool, float>>();
            Action<string, bool, float> add = (txt, bold, size) => lineas.Add(Tuple.Create(txt ?? string.Empty, bold, size));

            add("PROPUESTA COMERCIAL — DEVOLUCIÓN DE IVA EN RETENCIONES", true, 13f);
            add("NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA", true, 11f);
            add(string.Format(culturaEs, "Quito, D.M., {0} de {1} {2}",
                datos.FechaGeneracion.Day,
                culturaEs.TextInfo.ToTitleCase(datos.FechaGeneracion.ToString("MMMM", culturaEs)),
                datos.FechaGeneracion.Year), false, 10f);
            add("", false, 6f);
            add("Señor(a)", false, 10f);
            add(datos.NombreDestinatario, true, 10.5f);
            add(datos.EsEmpresa ? (datos.RazonSocial + " — RUC: " + datos.Identificacion) : ("Identificación / RUC: " + datos.Identificacion), false, 10f);
            add("Presente", false, 10f);
            add("", false, 6f);
            add(datos.SaludoDestinatario, false, 10f);
            add("Muchas gracias por la confianza depositada en NUMEROS ASESORIA LEGAL Y TRIBUTARIA. A continuación, detallo la propuesta correspondiente a la solicitud de devolución de IVA en retenciones.", false, 10f);
            add("", false, 6f);
            add("RESUMEN DEL PREANÁLISIS:", true, 10.5f);
            add("• Servicio: " + datos.ServicioNombre + " (Código " + datos.ServicioId + ")", false, 9.5f);
            add("• Período fiscal analizado: " + datos.PeriodoFiscal, false, 9.5f);
            if (datos.ValorAproximadoComercial > 0m)
                add(string.Format(culturaEs, "• Valor aproximado inicial indicado por Comercial (referencia): USD {0:N2}", datos.ValorAproximadoComercial), false, 9.5f);
            add(string.Format(culturaEs, "• Valor recuperable estimado (Preanálisis - Análisis): USD {0:N2} (estimación sujeta a resolución del SRI)", datos.ValorRecuperableEstimado), true, 9.5f);
            add(string.Format(culturaEs, "• Estimación referencial de honorarios (7 % + IVA {0:0.##}%): USD {1:N2} + IVA USD {2:N2} = USD {3:N2} (no constituye obligación definitiva)",
                datos.PorcentajeIva, datos.HonorariosEstimadosBase, datos.HonorariosEstimadosIva, datos.HonorariosEstimadosTotal), false, 9.5f);
            if (!string.IsNullOrWhiteSpace(datos.ObservacionesPreanalisis))
                add("• Observaciones del preanálisis: " + datos.ObservacionesPreanalisis, false, 9.5f);
            add("", false, 6f);
            add("TIEMPOS ESTIMADOS (DÍAS HÁBILES):", true, 10.5f);
            add("• Entrega de información requerida (Cliente): 10 días hábiles", false, 9.5f);
            add("• Recopilación, análisis y levantamiento de información (Números Asesores): 20 días hábiles", false, 9.5f);
            add("• Término de prueba, requerimiento o resolución (SRI): 120 días hábiles", false, 9.5f);
            add("• Emisión de Nota de Crédito Desmaterializada (SRI): 20 días hábiles", false, 9.5f);
            add("• Negociación o canje de nota de crédito (Números Asesores - opcional): 7 a 15 días hábiles (tasa según condiciones de mercado)", false, 9.5f);
            add("", false, 6f);
            add("REQUERIMIENTOS DE INFORMACIÓN:", true, 10.5f);
            add("• Cédula de ciudadanía y papeleta de votación (si aplica).", false, 9.5f);
            if (datos.EsEmpresa)
                add("• Nombramiento vigente del representante legal.", false, 9.5f);
            add("• Declaraciones de IVA por el período " + datos.PeriodoFiscal + ".", false, 9.5f);
            if (datos.EsEmpresa || datos.ObligadoContabilidad)
                add("• Libros Mayores contables de IVA en retenciones, crédito tributario, IVA compras e IVA ventas por el período " + datos.PeriodoFiscal + ".", false, 9.5f);
            add("• Todos los comprobantes de retención de IVA físicos y/o electrónicos correspondientes.", false, 9.5f);
            add("", false, 6f);
            add("VIGENCIA DE LA OFERTA:", true, 10.5f);
            add(string.Format("Esta propuesta tiene una validez de 30 (treinta) días calendario (hasta el {0:dd/MM/yyyy}). Una vez transcurrido este período, los precios y condiciones pueden variar.", datos.FechaVigencia), false, 9.5f);
            add("", false, 6f);
            add("TARIFA Y CONDICIONES DE PAGO:", true, 10.5f);
            add(string.Format(
                "La tarifa aplicada para la devolución de IVA en Retenciones será del {0}%, más IVA sobre el valor aprobado mediante resolución, sin considerar los descuentos correspondientes por impuestos, deudas u obligaciones, ya sean vencidas o futuras del cliente. La comisión será cancelada una vez que la Nota de Crédito sea emitida por el Sistema del Servicio de Rentas Internas, a través de transferencia, cheque u otra forma de pago legalmente permitida. En caso de que el cliente solicite la negociación de la Nota de Crédito con nosotros, el pago por los servicios se realizará una vez que dicha negociación haya concluido.",
                FormatearPorcentajeTarifa(datos.PorcentajeTarifa)), false, 9.5f);
            add("", false, 14f);
            add(ResponsableInstitucionalNombre, true, 10.5f);
            add(ResponsableInstitucionalCargo, false, 10f);
            add(ResponsableInstitucionalEmpresa, false, 10f);

            return ConstruirPdfSimpleMultipage(lineas);
        }

        private static byte[] ConstruirPdfSimpleMultipage(List<Tuple<string, bool, float>> bloques)
        {
            Encoding win1252 = Encoding.GetEncoding(1252);
            var paginas = new List<StringBuilder>();
            var paginaActual = new StringBuilder();
            float y = 760f;
            const float margenIzq = 54f;
            const float margenInf = 60f;
            const int maxChars = 90;

            Action nuevaPagina = () =>
            {
                if (paginaActual.Length > 0) paginas.Add(paginaActual);
                paginaActual = new StringBuilder();
                y = 760f;
            };

            foreach (var b in bloques)
            {
                if (string.IsNullOrEmpty(b.Item1))
                {
                    y -= b.Item3;
                    if (y < margenInf) nuevaPagina();
                    continue;
                }

                string font = b.Item2 ? "/F2" : "/F1";
                float size = b.Item3;
                float step = size + 4f;
                foreach (string linea in EnvolverTexto(b.Item1, maxChars))
                {
                    if (y < margenInf) nuevaPagina();
                    paginaActual.AppendFormat(CultureInfo.InvariantCulture,
                        "BT {0} {1:0.##} Tf {2:0.##} {3:0.##} Td ({4}) Tj ET\n",
                        font, size, margenIzq, y, EscaparPdfTexto(linea));
                    y -= step;
                }
            }
            if (paginaActual.Length > 0) paginas.Add(paginaActual);

            using (var ms = new MemoryStream())
            {
                Action<string> write = s =>
                {
                    byte[] bytes = win1252.GetBytes(s);
                    ms.Write(bytes, 0, bytes.Length);
                };

                var offsets = new List<long> { 0L };
                write("%PDF-1.4\n");

                int totalPaginas = paginas.Count;
                int objCatalog = 1;
                int objPages = 2;
                int objFont1 = 3;
                int objFont2 = 4;
                int primerObjPagina = 5;

                // 1: Catalog
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Catalog /Pages {1} 0 R >>\nendobj\n", objCatalog, objPages));

                // 2: Pages
                var kids = new List<string>();
                for (int i = 0; i < totalPaginas; i++)
                    kids.Add((primerObjPagina + (i * 2)) + " 0 R");
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Pages /Kids [{1}] /Count {2} >>\nendobj\n",
                    objPages, string.Join(" ", kids), totalPaginas));

                // 3 & 4: Fonts
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n", objFont1));
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n", objFont2));

                for (int i = 0; i < totalPaginas; i++)
                {
                    int objPage = primerObjPagina + (i * 2);
                    int objContent = objPage + 1;
                    byte[] streamBytes = win1252.GetBytes(paginas[i].ToString());

                    offsets.Add(ms.Position);
                    write(string.Format("{0} 0 obj\n<< /Type /Page /Parent {1} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {2} 0 R /F2 {3} 0 R >> >> /Contents {4} 0 R >>\nendobj\n",
                        objPage, objPages, objFont1, objFont2, objContent));

                    offsets.Add(ms.Position);
                    write(string.Format("{0} 0 obj\n<< /Length {1} >>\nstream\n", objContent, streamBytes.Length));
                    ms.Write(streamBytes, 0, streamBytes.Length);
                    write("\nendstream\nendobj\n");
                }

                long xrefPos = ms.Position;
                write(string.Format("xref\n0 {0}\n0000000000 65535 f \n", offsets.Count));
                for (int i = 1; i < offsets.Count; i++)
                    write(string.Format("{0:D10} 00000 n \n", offsets[i]));

                write(string.Format("trailer\n<< /Size {0} /Root {1} 0 R >>\nstartxref\n{2}\n%%EOF\n",
                    offsets.Count, objCatalog, xrefPos));

                return ms.ToArray();
            }
        }

        private static IEnumerable<string> EnvolverTexto(string texto, int maxChars)
        {
            var palabras = texto.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var actual = new StringBuilder();
            foreach (string p in palabras)
            {
                if (actual.Length > 0 && actual.Length + 1 + p.Length > maxChars)
                {
                    yield return actual.ToString();
                    actual.Clear();
                }
                if (actual.Length > 0) actual.Append(' ');
                actual.Append(p);
            }
            if (actual.Length > 0) yield return actual.ToString();
        }

        private static string EscaparPdfTexto(string s)
        {
            return (s ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static void ValidarIntegridadPdf(byte[] pdfBytes)
        {
            if (pdfBytes == null || pdfBytes.Length < 128)
                throw new InvalidOperationException("El archivo PDF generado está vacío o incompleto.");
            string head = Encoding.ASCII.GetString(pdfBytes, 0, 5);
            if (!head.StartsWith("%PDF-", StringComparison.Ordinal))
                throw new InvalidOperationException("El archivo generado no tiene una cabecera PDF válida.");
            int tailLen = Math.Min(pdfBytes.Length, 1024);
            string tail = Encoding.ASCII.GetString(pdfBytes, pdfBytes.Length - tailLen, tailLen);
            if (tail.IndexOf("%%EOF", StringComparison.Ordinal) < 0)
                throw new InvalidOperationException("El archivo PDF generado no tiene cierre %%EOF válido.");
        }

        private static PropuestaComercialAlmacenadaDto BuscarPropuestaEnCliente360(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            const string sql = @"
                IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NULL
                    RETURN;
                SELECT TOP 1
                    A.Id AS AtencionId,
                    A.ClienteId,
                    A.UsuarioId,
                    A.FechaAtencion,
                    A.ArchivoNombre,
                    A.ArchivoRuta,
                    ISNULL(A.ArchivoTamanoBytes, 0) AS TamanoBytes,
                    ISNULL(A.Comentario, N'') AS Comentario,
                    ISNULL(C.nombreRazonSocial, N'') AS ClienteNombre,
                    V.idServicio AS ServicioId,
                    ISNULL(S.descripcion, N'') AS ServicioNombre,
                    ISNULL(O.Id, 0) AS OrdenId
                FROM dbo.Xperticia360Atencion A WITH (HOLDLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @ventaId AND V.idCliente = A.ClienteId
                INNER JOIN dbo.CLIENTES C ON C.codCliente = A.ClienteId
                INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                WHERE A.TipoAtencion = @tipo
                  AND A.Estado = N'RESUELTO'
                  AND NULLIF(LTRIM(RTRIM(A.ArchivoRuta)), N'') IS NOT NULL
                  AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @ventaId) + N'.', A.Comentario) > 0
                ORDER BY A.Id DESC;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionPropuesta;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    string rutaVirtual = Convert.ToString(rd["ArchivoRuta"]);
                    string rutaFisica = ResolverRutaFisicaCliente360(rutaVirtual);
                    string comentario = Convert.ToString(rd["Comentario"]);
                    DateTime fechaGen = Convert.ToDateTime(rd["FechaAtencion"]);

                    return new PropuestaComercialAlmacenadaDto
                    {
                        AtencionId = Convert.ToInt32(rd["AtencionId"]),
                        ClienteId = Convert.ToInt32(rd["ClienteId"]),
                        VentaId = ventaId,
                        OrdenId = Convert.ToInt32(rd["OrdenId"]),
                        ServicioId = Convert.ToInt32(rd["ServicioId"]),
                        ClienteNombre = Convert.ToString(rd["ClienteNombre"]).Trim(),
                        ServicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim(),
                        ArchivoNombre = Convert.ToString(rd["ArchivoNombre"]).Trim(),
                        ArchivoRuta = rutaVirtual,
                        FechaGeneracion = fechaGen,
                        FechaVigencia = fechaGen.Date.AddDays(DiasVigenciaCalendario),
                        Version = ExtraerVersionComentario(comentario),
                        HashSha256 = ExtraerCampoComentario(comentario, "SHA256"),
                        EstadoFirmaInstitucional = ExtraerCampoComentario(comentario, "Firma"),
                        MotorPdf = ExtraerCampoComentario(comentario, "Motor"),
                        TamanoBytes = Convert.ToInt32(rd["TamanoBytes"]),
                        UsuarioId = Convert.ToInt32(rd["UsuarioId"]),
                        ArchivoConfirmadoEnDisco = !string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)
                    };
                }
            }
        }

        private static string ResolverRutaFisicaCliente360(string rutaVirtual)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual)) return null;
            string limpia = rutaVirtual.Trim();
            string fisica = HostingEnvironment.MapPath(limpia);
            if (!string.IsNullOrWhiteSpace(fisica)) return fisica;
            string nombre = Path.GetFileName(limpia.Replace('/', Path.DirectorySeparatorChar));
            return string.IsNullOrWhiteSpace(nombre)
                ? null
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360", nombre);
        }

        private static string ConstruirSaludo(bool esEmpresa, string destinatario, string razonSocial)
        {
            if (esEmpresa && string.Equals(destinatario, razonSocial, StringComparison.OrdinalIgnoreCase))
                return "Estimados señores:";
            string primerNombre = (destinatario ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return string.IsNullOrWhiteSpace(primerNombre) ? "Estimado(a) cliente:" : "Estimado(a) " + primerNombre + ":";
        }

        internal static bool ResolverObligadoContabilidad(bool esEmpresa, bool? obligadoVenta, string oblgClienteRaw)
        {
            if (obligadoVenta.HasValue)
                return obligadoVenta.Value;
            string raw = (oblgClienteRaw ?? string.Empty).Trim().ToUpperInvariant();
            if (raw == "SI" || raw == "SÍ" || raw == "S" || raw == "TRUE" || raw == "1")
                return true;
            if (raw == "NO" || raw == "N" || raw == "FALSE" || raw == "0")
                return false;
            return esEmpresa;
        }

        private static int ParsearMesFiscal(string valor)
        {
            string s = (valor ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(s)) return 0;
            int num;
            if (int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out num))
                return (num >= 1 && num <= 12) ? num : 0;

            s = s.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
            switch (s)
            {
                case "ENERO": case "ENE": return 1;
                case "FEBRERO": case "FEB": return 2;
                case "MARZO": case "MAR": return 3;
                case "ABRIL": case "ABR": return 4;
                case "MAYO": case "MAY": return 5;
                case "JUNIO": case "JUN": return 6;
                case "JULIO": case "JUL": return 7;
                case "AGOSTO": case "AGO": return 8;
                case "SEPTIEMBRE": case "SETIEMBRE": case "SEP": case "SET": return 9;
                case "OCTUBRE": case "OCT": return 10;
                case "NOVIEMBRE": case "NOV": return 11;
                case "DICIEMBRE": case "DIC": return 12;
                default: return 0;
            }
        }

        private static string NombreMesFiscal(int mes)
        {
            switch (mes)
            {
                case 1: return "ENERO";
                case 2: return "FEBRERO";
                case 3: return "MARZO";
                case 4: return "ABRIL";
                case 5: return "MAYO";
                case 6: return "JUNIO";
                case 7: return "JULIO";
                case 8: return "AGOSTO";
                case 9: return "SEPTIEMBRE";
                case 10: return "OCTUBRE";
                case 11: return "NOVIEMBRE";
                case 12: return "DICIEMBRE";
                default: return string.Empty;
            }
        }

        internal static string ValidarYConstruirPeriodoFiscal(
            int ventaId, int ordenId,
            DateTime? ordenDesde, DateTime? ordenHasta,
            string ventaAnio, string ventaMes, string ventaAnioHasta, string ventaMesHasta)
        {
            int aIni = 0, aFin = 0;
            int mIni = ParsearMesFiscal(ventaMes);
            int mFin = ParsearMesFiscal(ventaMesHasta);
            bool ventaValida = int.TryParse((ventaAnio ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out aIni)
                && aIni >= 2000 && aIni <= 2100
                && int.TryParse((ventaAnioHasta ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out aFin)
                && aFin >= 2000 && aFin <= 2100
                && mIni >= 1 && mIni <= 12
                && mFin >= 1 && mFin <= 12;

            if (!ventaValida)
                throw new InvalidOperationException(string.Format(
                    "No se puede generar la propuesta: la solicitud/venta (GTCLIENTESSERVICIOS #{0}) no tiene un período fiscal completo y válido (anio='{1}', mes='{2}', anioHasta='{3}', mesHasta='{4}').",
                    ventaId, (ventaAnio ?? "").Trim(), (ventaMes ?? "").Trim(), (ventaAnioHasta ?? "").Trim(), (ventaMesHasta ?? "").Trim()));

            if (aIni > aFin || (aIni == aFin && mIni > mFin))
                throw new InvalidOperationException(string.Format(
                    "No se puede generar la propuesta: el período inicial ({0} {1}) es posterior al período final ({2} {3}) en GTCLIENTESSERVICIOS #{4}.",
                    NombreMesFiscal(mIni), aIni, NombreMesFiscal(mFin), aFin, ventaId));

            string periodoVenta = string.Format(CultureInfo.InvariantCulture, "{0} {1} A {2} {3}",
                NombreMesFiscal(mIni), aIni, NombreMesFiscal(mFin), aFin);

            if (!ordenDesde.HasValue || !ordenHasta.HasValue || ordenDesde.Value.Year <= 1900 || ordenHasta.Value.Year <= 1900)
                throw new InvalidOperationException(string.Format(
                    "No se puede generar la propuesta: la orden (GTORDENESDEVOLUCIONES #{0}) no tiene FechaDesde/FechaHasta definidas (solicitud GTCLIENTESSERVICIOS #{1} registra {2}).",
                    ordenId, ventaId, periodoVenta));

            if (ordenDesde.Value.Date > ordenHasta.Value.Date)
                throw new InvalidOperationException(string.Format(
                    "No se puede generar la propuesta: la orden (GTORDENESDEVOLUCIONES #{0}) tiene un rango cronológico inválido ({1:yyyy-MM-dd} a {2:yyyy-MM-dd}).",
                    ordenId, ordenDesde.Value, ordenHasta.Value));

            string periodoOrden = string.Format(CultureInfo.InvariantCulture, "{0} {1} A {2} {3}",
                NombreMesFiscal(ordenDesde.Value.Month), ordenDesde.Value.Year,
                NombreMesFiscal(ordenHasta.Value.Month), ordenHasta.Value.Year);

            if (ordenDesde.Value.Year != aIni || ordenDesde.Value.Month != mIni
                || ordenHasta.Value.Year != aFin || ordenHasta.Value.Month != mFin)
            {
                throw new InvalidOperationException(string.Format(
                    "Inconsistencia en el período fiscal: la solicitud/venta (GTCLIENTESSERVICIOS #{0}) registra {1}, mientras que la orden (GTORDENESDEVOLUCIONES #{2}) registra {3}. Corrija la discrepancia mediante el procedimiento autorizado antes de generar la propuesta.",
                    ventaId, periodoVenta, ordenId, periodoOrden));
            }

            return periodoVenta;
        }

        private static string LimpiarObservacionParaPropuesta(string obs)
        {
            string limpia = (obs ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(limpia)) return string.Empty;
            if (limpia.Length > 450) limpia = limpia.Substring(0, 447) + "...";
            return limpia;
        }

        private static string ConstruirNombreArchivo(PropuestaComercialDatosDto datos)
        {
            string idLimpio = Regex.Replace(datos.Identificacion ?? "CLIENTE", @"[^0-9A-Za-z_-]", "");
            if (string.IsNullOrWhiteSpace(idLimpio)) idLimpio = "CLIENTE";
            return string.Format("Propuesta_IVA_Retenciones_{0}_S{1}_v{2}.pdf", idLimpio, datos.ServicioId, datos.Version);
        }

        private static string FormatearPorcentajeTarifa(decimal porcentaje)
        {
            return porcentaje.ToString("0.##", CultureInfo.GetCultureInfo("es-EC"));
        }

        private static string ConstruirComentarioCliente360(PropuestaComercialDatosDto datos, string sha256, string motorPdf)
        {
            string texto = string.Format(CultureInfo.InvariantCulture,
                "Propuesta comercial generada automáticamente. Venta #{0}. Orden #{1}. Servicio #{2} ({3}). Período: {4}. Valor recuperable estimado: USD {5:N2}. Tarifa: {6}% + IVA sobre valor aprobado SRI. Vigencia: 30 días ({7:dd/MM/yyyy}). Versión: v{8}. Firma: {9}. Motor: {10}. SHA256: {11}",
                datos.VentaId, datos.OrdenId, datos.ServicioId, datos.ServicioNombre, datos.PeriodoFiscal,
                datos.ValorRecuperableEstimado, FormatearPorcentajeTarifa(datos.PorcentajeTarifa), datos.FechaVigencia, datos.Version,
                datos.EstadoFirmaInstitucional, motorPdf, sha256);
            return texto.Length > 2000 ? texto.Substring(0, 2000) : texto;
        }

        private static int ExtraerVersionComentario(string comentario)
        {
            var m = Regex.Match(comentario ?? string.Empty, @"Versión:\s*v(\d+)", RegexOptions.IgnoreCase);
            int ver;
            return m.Success && int.TryParse(m.Groups[1].Value, out ver) && ver > 0 ? ver : 1;
        }

        private static string ExtraerCampoComentario(string comentario, string campo)
        {
            var m = Regex.Match(comentario ?? string.Empty, Regex.Escape(campo) + @":\s*([^.\r\n]+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Trim() : string.Empty;
        }

        private static string CalcularSha256(byte[] contenido)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(contenido);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
