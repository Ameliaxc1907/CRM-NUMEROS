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
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    [Serializable]
    public sealed class ServicioDesgloseConceptoDto
    {
        public int IdConcepto { get; set; }
        public int Orden { get; set; }
        public string TipoConcepto { get; set; }
        public string DescripcionInterna { get; set; }
        public string DescripcionComercial { get; set; }
        public decimal Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
        public bool Activo { get; set; }
        public bool EsCobrable { get; set; }
        public bool VisibleCliente { get; set; }
        public bool EsCostoInterno { get; set; }
    }

    [Serializable]
    public sealed class ServicioDesgloseAsociadoDto
    {
        public int IdAsociado { get; set; }
        public int Orden { get; set; }
        public int IdServicio { get; set; }
        public string CodigoCatalogo { get; set; }
        public string OrigenServicio { get; set; }
        public string CategoriaAuxiliar { get; set; }
        public string DescripcionServicio { get; set; }
        public string DescripcionDetalle { get; set; }
        public string ObservacionInterna { get; set; }
        public string LineaServicio { get; set; }
        public decimal PrecioAplicado { get; set; }
        public bool TieneTarifaSistema { get; set; }
        public bool Activo { get; set; }
    }

    public sealed class ServicioAsociadoCatalogoDto
    {
        public int IdServicio { get; set; }
        public string CodigoCatalogo { get; set; }
        public string OrigenServicio { get; set; }
        public string Categoria { get; set; }
        public string Descripcion { get; set; }
        public string Linea { get; set; }
        public bool TieneTarifa { get; set; }
        public decimal PrecioSugerido { get; set; }
    }

    [Serializable]
    public sealed class ServicioDesgloseCabeceraDto
    {
        public int IdCabecera { get; set; }
        public int IdClienteServicio { get; set; }
        public int? CotizacionOrigenCabeceraId { get; set; }
        public int IdServicio { get; set; }
        public string NombreServicio { get; set; }
        public string LineaServicio { get; set; }
        public decimal PrecioPrincipal { get; set; }
        public decimal TotalServiciosAsociados { get; set; }
        public decimal TotalAdicionalesCobrables { get; set; }
        public decimal TotalCostosInternos { get; set; }
        public decimal TotalServicio { get; set; }
        public string DescripcionComercialServicio { get; set; }
        public string AlcanceServicio { get; set; }
        public string ActividadesIncluidas { get; set; }
        public string ObservacionesComerciales { get; set; }
        public int? DocumentoAtencionId { get; set; }
        public int VersionDocumento { get; set; }
        public List<ServicioDesgloseAsociadoDto> ServiciosAsociados { get; set; }
        public List<ServicioDesgloseConceptoDto> Conceptos { get; set; }
    }

    public sealed class ServicioDesgloseDocumentoGuardadoDto
    {
        public int AtencionId { get; set; }
        public int Version { get; set; }
        public string ArchivoNombre { get; set; }
        public string ArchivoRuta { get; set; }
        public string HashSha256 { get; set; }
        public int TamanoBytes { get; set; }
    }

    public static class ServicioDesgloseService
    {
        public const int IdAsesoriaTributaria = 54;
        public const int IdAsesoriaMunicipal = 71;
        public const int IdAsesoriaLaboral = 77;
        public const int IdAsesoriaContable = 90;
        public const int IdContratosLegal = 119;

        private static readonly HashSet<int> ServiciosAutorizadosIds = new HashSet<int>
        {
            IdAsesoriaTributaria,
            IdAsesoriaMunicipal,
            IdAsesoriaLaboral,
            IdAsesoriaContable,
            IdContratosLegal
        };

        private static readonly HashSet<int> ServiciosConAsociadosIds = new HashSet<int>
        {
            IdAsesoriaTributaria,
            IdAsesoriaMunicipal,
            IdAsesoriaLaboral,
            IdAsesoriaContable
        };

        private static readonly Dictionary<string, decimal> TarifasFijasCatalogo = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            { "AVISO DE ENTRADA IESS", 10m },
            { "AVISO DE SALIDA IESS", 10m },
            { "BAJA DE OBLIGACIONES MUNICIPALES", 30m },
            { "CONFIGURACION SISTEMA", 7m },
            { "ELABORACION ACTA FINIQUITO", 30m },
            { "ELABORACION DE CONTRATO TRABAJO", 40m },
            { "GENERACION COMPROBANTES PAGO IESS MIN TRAB SRI", 5m },
            { "GENERACION PATENTE ANUAL", 15m },
            { "IGUALACION PATENTE DESDE 3 ANOS", 12m },
            { "LEGALIZACION ACTA DE FINIQUITO", 10m },
            { "LEGALIZACION CONTRATO TRABAJO", 10m },
            { "LICENCIA LUAE", 30m },
            { "NOMINA PAQUETE BASICO", 20m },
            { "NOMINA PAQUETE IDEAL", 30m },
            { "NOMINA PAQUETE PREMIUM", 50m },
            { "OBTENCION CLAVE MUNICIPIO", 30m },
            { "OBTENCION CLAVE MUNICIPIO RUC SUSPENDIDO", 40m },
            { "PROYECCION DE GASTOS", 8m },
            { "REPROCESO FIRMAS", 10m },
            { "REPROCESO GENERAL", 3m },
            { "SOLICITUD DE PRESCRIPCION", 60m },
            { "COPIAS A BLANCO Y NEGRO", 0.25m },
            { "COPIAS A COLOR", 0.50m },
            { "IMPRESIONES", 0.50m }
        };

        public static bool EsServicioConServiciosAsociados(int idServicio)
        {
            return ServiciosConAsociadosIds.Contains(idServicio);
        }

        private static string Cadena
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static bool EsServicioAplicable(int idServicio)
        {
            if (!ServiciosAutorizadosIds.Contains(idServicio))
                return false;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT COUNT(1)
                    FROM dbo.GTSERVICIOS s
                    LEFT JOIN dbo.GTSERVICIOSLINEA l ON l.idLinea = s.linea
                    WHERE s.idServicio = @id
                      AND ISNULL(s.general, 0) = 1
                      AND ISNULL(l.estado, 1) = 1", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idServicio;
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        public static bool EsServicioAplicableRapido(int idServicio)
        {
            return ServiciosAutorizadosIds.Contains(idServicio);
        }

        public static bool TablasInstaladas(SqlConnection cn = null, SqlTransaction tx = null)
        {
            bool cerrar = cn == null;
            if (cn == null)
            {
                cn = new SqlConnection(Cadena);
                cn.Open();
            }
            try
            {
                using (var cmd = new SqlCommand(@"
                    SELECT CASE WHEN OBJECT_ID('dbo.GTServicioDesgloseCabecera', 'U') IS NOT NULL
                                 AND OBJECT_ID('dbo.GTServicioDesgloseConcepto', 'U') IS NOT NULL
                                THEN 1 ELSE 0 END", cn, tx))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            finally
            {
                if (cerrar)
                    cn.Dispose();
            }
        }

        public static bool TablaAsociadosInstalada(SqlConnection cn = null, SqlTransaction tx = null)
        {
            bool cerrar = cn == null;
            if (cn == null)
            {
                cn = new SqlConnection(Cadena);
                cn.Open();
            }
            try
            {
                using (var cmd = new SqlCommand(@"
                    SELECT CASE WHEN OBJECT_ID('dbo.GTServicioDesgloseServicioAsociado', 'U') IS NOT NULL
                                THEN 1 ELSE 0 END", cn, tx))
                {
                    return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
                }
            }
            finally
            {
                if (cerrar)
                    cn.Dispose();
            }
        }

        public static List<ServicioAsociadoCatalogoDto> ObtenerServiciosAsociadosDisponibles(int idServicioPrincipal, int idCliente)
        {
            var resultado = new List<ServicioAsociadoCatalogoDto>();
            if (!EsServicioConServiciosAsociados(idServicioPrincipal))
                return resultado;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                string lineaPrincipal = null;
                using (var cmdLin = new SqlCommand("SELECT linea FROM dbo.GTSERVICIOS WHERE idServicio = @id", cn))
                {
                    cmdLin.Parameters.Add("@id", SqlDbType.Int).Value = idServicioPrincipal;
                    lineaPrincipal = Convert.ToString(cmdLin.ExecuteScalar() ?? string.Empty).Trim();
                }

                if (string.IsNullOrWhiteSpace(lineaPrincipal)
                    || lineaPrincipal.ToUpperInvariant().Contains("LEGAL"))
                    return resultado;

                bool esSociedad = false;
                if (idCliente > 0)
                {
                    using (var cmdCli = new SqlCommand("SELECT tipo_cliente FROM dbo.CLIENTES WHERE codCliente = @cli", cn))
                    {
                        cmdCli.Parameters.Add("@cli", SqlDbType.Int).Value = idCliente;
                        string tipoCli = Convert.ToString(cmdCli.ExecuteScalar() ?? string.Empty).Trim();
                        esSociedad = tipoCli == "2";
                    }
                }

                if (idServicioPrincipal == IdAsesoriaTributaria
                    || idServicioPrincipal == IdAsesoriaMunicipal
                    || idServicioPrincipal == IdAsesoriaLaboral)
                {
                    return ServicioAsociadoCatalogoData.ObtenerLista(idServicioPrincipal, norm =>
                    {
                        decimal t;
                        return ResolverTarifaCatalogo(norm, esSociedad, out t) ? (decimal?)t : null;
                    });
                }

                using (var cmd = new SqlCommand(@"
                    SELECT s.idServicio, s.descripcion, s.linea
                    FROM dbo.GTSERVICIOS s
                    LEFT JOIN dbo.GTSERVICIOSLINEA l ON l.idLinea = s.linea
                    WHERE s.idServicio <> @idPrincipal
                      AND UPPER(LTRIM(RTRIM(ISNULL(s.linea, '')))) = UPPER(LTRIM(RTRIM(@linea)))
                      AND ISNULL(s.general, 0) = 1
                      AND ISNULL(l.estado, 1) = 1
                    ORDER BY s.descripcion", cn))
                {
                    cmd.Parameters.Add("@idPrincipal", SqlDbType.Int).Value = idServicioPrincipal;
                    cmd.Parameters.Add("@linea", SqlDbType.VarChar, 50).Value = lineaPrincipal;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string desc = Convert.ToString(rd["descripcion"] ?? string.Empty).Trim();
                            string norm = NormalizarSinAcentos(desc);
                            if (norm == "PAQUETE DE FACTURACION" || norm == "FIRMA ELECTRONICA")
                                continue;

                            decimal tarifa;
                            bool tieneTarifa = ResolverTarifaCatalogo(norm, esSociedad, out tarifa);
                            resultado.Add(new ServicioAsociadoCatalogoDto
                            {
                                IdServicio = Convert.ToInt32(rd["idServicio"]),
                                CodigoCatalogo = string.Empty,
                                OrigenServicio = "GTSERVICIOS",
                                Categoria = "Contabilidad",
                                Descripcion = desc,
                                Linea = Convert.ToString(rd["linea"] ?? string.Empty).Trim(),
                                TieneTarifa = tieneTarifa,
                                PrecioSugerido = tieneTarifa ? tarifa : 0m
                            });
                        }
                    }
                }
            }

            return resultado;
        }

        private static bool ResolverTarifaCatalogo(string nombreNormalizado, bool esSociedad, out decimal tarifa)
        {
            if (TarifasFijasCatalogo.TryGetValue(nombreNormalizado, out tarifa))
            {
                if (nombreNormalizado.Contains("PATENTE") && nombreNormalizado == "GENERACION PATENTE ANUAL" && esSociedad)
                    tarifa = 50m;
                return true;
            }
            if (nombreNormalizado.Contains("PATENTE"))
            {
                tarifa = esSociedad ? 50m : 15m;
                return true;
            }
            tarifa = 0m;
            return false;
        }

        public static string ValidarServiciosAsociados(ServicioDesgloseCabeceraDto dto)
        {
            if (dto == null || !EsServicioConServiciosAsociados(dto.IdServicio) || dto.ServiciosAsociados == null)
                return null;

            foreach (var s in dto.ServiciosAsociados)
            {
                if (s != null && s.Activo)
                {
                    if (string.IsNullOrWhiteSpace(s.DescripcionServicio))
                        return "Todo servicio asociado o personalizado debe tener un nombre válido.";
                    if (s.PrecioAplicado <= 0m)
                        return "El servicio asociado \"" + s.DescripcionServicio + "\" no tiene un precio válido. Ingrese manualmente el valor correspondiente para continuar.";
                }
            }
            return null;
        }

        public static ServicioDesgloseCabeceraDto DeserializarYRecalcular(string json, int idServicio, decimal precioPrincipalFallback)
        {
            var dto = new ServicioDesgloseCabeceraDto
            {
                IdServicio = idServicio,
                PrecioPrincipal = Redondear(Math.Max(0m, precioPrincipalFallback)),
                Conceptos = new List<ServicioDesgloseConceptoDto>()
            };

            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    var serializer = new JavaScriptSerializer { MaxJsonLength = 2097152 };
                    var parsed = serializer.Deserialize<ServicioDesgloseCabeceraDto>(json);
                    if (parsed != null)
                    {
                        dto.IdCabecera = parsed.IdCabecera;
                        dto.IdClienteServicio = parsed.IdClienteServicio;
                        dto.CotizacionOrigenCabeceraId = parsed.CotizacionOrigenCabeceraId;
                        dto.NombreServicio = parsed.NombreServicio;
                        dto.LineaServicio = parsed.LineaServicio;
                        dto.PrecioPrincipal = parsed.PrecioPrincipal >= 0m ? Redondear(parsed.PrecioPrincipal) : Redondear(Math.Max(0m, precioPrincipalFallback));
                        dto.DescripcionComercialServicio = LimpiarTexto(parsed.DescripcionComercialServicio, 300);
                        dto.AlcanceServicio = LimpiarTexto(parsed.AlcanceServicio, 4000);
                        dto.ActividadesIncluidas = LimpiarTexto(parsed.ActividadesIncluidas, 4000);
                        dto.ObservacionesComerciales = LimpiarTexto(parsed.ObservacionesComerciales, 4000);
                        dto.DocumentoAtencionId = parsed.DocumentoAtencionId;
                        dto.VersionDocumento = parsed.VersionDocumento;
                        dto.ServiciosAsociados = parsed.ServiciosAsociados ?? new List<ServicioDesgloseAsociadoDto>();
                        dto.Conceptos = parsed.Conceptos ?? new List<ServicioDesgloseConceptoDto>();
                    }
                }
                catch
                {
                    dto.Conceptos = new List<ServicioDesgloseConceptoDto>();
                }
            }

            Recalcular(dto);
            return dto;
        }

        public static string Serializar(ServicioDesgloseCabeceraDto dto)
        {
            if (dto == null)
                return "{}";
            Recalcular(dto);
            return new JavaScriptSerializer { MaxJsonLength = 2097152 }.Serialize(dto);
        }

        public static void Recalcular(ServicioDesgloseCabeceraDto dto)
        {
            if (dto == null)
                throw new ArgumentNullException(nameof(dto));

            dto.PrecioPrincipal = Redondear(Math.Max(0m, dto.PrecioPrincipal));
            if (dto.ServiciosAsociados == null)
                dto.ServiciosAsociados = new List<ServicioDesgloseAsociadoDto>();
            if (dto.Conceptos == null)
                dto.Conceptos = new List<ServicioDesgloseConceptoDto>();

            bool esAsesoriaAsociados = EsServicioConServiciosAsociados(dto.IdServicio);
            decimal totalAsociados = 0m;
            var asociadosLimpios = new List<ServicioDesgloseAsociadoDto>();
            if (esAsesoriaAsociados)
            {
                int ordenAsoc = 1;
                foreach (var sa in dto.ServiciosAsociados)
                {
                    if (sa == null || (sa.IdServicio <= 0 && string.IsNullOrWhiteSpace(sa.CodigoCatalogo) && string.IsNullOrWhiteSpace(sa.DescripcionServicio))) continue;
                    decimal precioAsoc = sa.PrecioAplicado < 0m ? 0m : Redondear(sa.PrecioAplicado);
                    string origen = string.IsNullOrWhiteSpace(sa.OrigenServicio)
                        ? (sa.IdServicio > 0 ? "GTSERVICIOS" : "CATALOGO_INTERNO")
                        : LimpiarTexto(sa.OrigenServicio, 30).ToUpperInvariant();
                    var itemAsoc = new ServicioDesgloseAsociadoDto
                    {
                        IdAsociado = sa.IdAsociado,
                        Orden = ordenAsoc++,
                        IdServicio = sa.IdServicio,
                        CodigoCatalogo = LimpiarTexto(sa.CodigoCatalogo, 40),
                        OrigenServicio = origen,
                        CategoriaAuxiliar = LimpiarTexto(sa.CategoriaAuxiliar, 60),
                        DescripcionServicio = LimpiarTexto(sa.DescripcionServicio, 350) ?? string.Empty,
                        DescripcionDetalle = LimpiarTexto(sa.DescripcionDetalle, 500),
                        ObservacionInterna = LimpiarTexto(sa.ObservacionInterna, 500),
                        LineaServicio = LimpiarTexto(sa.LineaServicio, 50) ?? string.Empty,
                        PrecioAplicado = precioAsoc,
                        TieneTarifaSistema = sa.TieneTarifaSistema,
                        Activo = sa.Activo
                    };
                    if (itemAsoc.Activo)
                        totalAsociados += itemAsoc.PrecioAplicado;
                    asociadosLimpios.Add(itemAsoc);
                }
            }
            dto.ServiciosAsociados = asociadosLimpios;
            dto.TotalServiciosAsociados = Redondear(totalAsociados);

            decimal totalAdicionalesCobrables = 0m;
            decimal totalCostosInternos = 0m;
            int orden = 1;
            var limpios = new List<ServicioDesgloseConceptoDto>();

            foreach (var c in dto.Conceptos)
            {
                if (c == null) continue;
                string descInt = LimpiarTexto(c.DescripcionInterna, 250);
                string descCom = LimpiarTexto(c.DescripcionComercial, 250);
                if (string.IsNullOrWhiteSpace(descInt) && string.IsNullOrWhiteSpace(descCom))
                    continue;

                if (string.IsNullOrWhiteSpace(descInt))
                    descInt = descCom;

                string tipoNorm = string.IsNullOrWhiteSpace(c.TipoConcepto) ? "ADICIONAL" : LimpiarTexto(c.TipoConcepto, 60).ToUpperInvariant();
                bool esTiempoProfesional = tipoNorm == "TIEMPO";
                decimal cantidad = (esAsesoriaAsociados && !esTiempoProfesional) ? 1m : (c.Cantidad < 0m ? 0m : Redondear(c.Cantidad));
                decimal precioUnit = c.PrecioUnitario < 0m ? 0m : Redondear(c.PrecioUnitario);
                decimal subtotal = Redondear(cantidad * precioUnit);

                var item = new ServicioDesgloseConceptoDto
                {
                    IdConcepto = c.IdConcepto,
                    Orden = orden++,
                    TipoConcepto = tipoNorm,
                    DescripcionInterna = descInt,
                    DescripcionComercial = string.IsNullOrWhiteSpace(descCom) ? descInt : descCom,
                    Cantidad = cantidad,
                    PrecioUnitario = precioUnit,
                    Subtotal = subtotal,
                    Activo = c.Activo,
                    EsCobrable = c.EsCobrable,
                    VisibleCliente = c.EsCostoInterno && !c.EsCobrable ? false : c.VisibleCliente,
                    EsCostoInterno = c.EsCostoInterno
                };

                if (item.Activo)
                {
                    if (item.EsCostoInterno && !item.EsCobrable)
                        totalCostosInternos += item.Subtotal;
                    else if (item.EsCobrable)
                        totalAdicionalesCobrables += item.Subtotal;
                }

                limpios.Add(item);
            }

            dto.Conceptos = limpios;
            dto.TotalAdicionalesCobrables = Redondear(totalAdicionalesCobrables);
            dto.TotalCostosInternos = Redondear(totalCostosInternos);
            dto.TotalServicio = Redondear(dto.PrecioPrincipal + dto.TotalServiciosAsociados + dto.TotalAdicionalesCobrables);
        }

        public static ServicioDesgloseCabeceraDto CargarPorClienteServicio(int idClienteServicio)
        {
            if (idClienteServicio <= 0)
                return null;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                if (!TablasInstaladas(cn))
                    return null;

                ServicioDesgloseCabeceraDto cabecera = null;
                using (var cmd = new SqlCommand(@"
                    SELECT c.IdCabecera, c.IdClienteServicio, c.CotizacionOrigenCabeceraId, c.IdServicio,
                           s.descripcion AS NombreServicio, s.linea AS LineaServicio,
                           c.PrecioPrincipal, c.TotalAdicionalesCobrables, c.TotalCostosInternos, c.TotalServicio,
                           c.DescripcionComercialServicio, c.AlcanceServicio, c.ActividadesIncluidas,
                           c.ObservacionesComerciales, c.DocumentoAtencionId, c.VersionDocumento
                    FROM dbo.GTServicioDesgloseCabecera c
                    INNER JOIN dbo.GTSERVICIOS s ON s.idServicio = c.IdServicio
                    WHERE c.IdClienteServicio = @sec", cn))
                {
                    cmd.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            cabecera = new ServicioDesgloseCabeceraDto
                            {
                                IdCabecera = Convert.ToInt32(rd["IdCabecera"]),
                                IdClienteServicio = Convert.ToInt32(rd["IdClienteServicio"]),
                                CotizacionOrigenCabeceraId = rd["CotizacionOrigenCabeceraId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CotizacionOrigenCabeceraId"]),
                                IdServicio = Convert.ToInt32(rd["IdServicio"]),
                                NombreServicio = Convert.ToString(rd["NombreServicio"]),
                                LineaServicio = Convert.ToString(rd["LineaServicio"]),
                                PrecioPrincipal = Convert.ToDecimal(rd["PrecioPrincipal"]),
                                TotalAdicionalesCobrables = Convert.ToDecimal(rd["TotalAdicionalesCobrables"]),
                                TotalCostosInternos = Convert.ToDecimal(rd["TotalCostosInternos"]),
                                TotalServicio = Convert.ToDecimal(rd["TotalServicio"]),
                                DescripcionComercialServicio = Convert.ToString(rd["DescripcionComercialServicio"]),
                                AlcanceServicio = Convert.ToString(rd["AlcanceServicio"]),
                                ActividadesIncluidas = Convert.ToString(rd["ActividadesIncluidas"]),
                                ObservacionesComerciales = Convert.ToString(rd["ObservacionesComerciales"]),
                                DocumentoAtencionId = rd["DocumentoAtencionId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["DocumentoAtencionId"]),
                                VersionDocumento = Convert.ToInt32(rd["VersionDocumento"]),
                                ServiciosAsociados = new List<ServicioDesgloseAsociadoDto>(),
                                Conceptos = new List<ServicioDesgloseConceptoDto>()
                            };
                        }
                    }
                }

                if (cabecera == null)
                    return null;

                using (var cmdC = new SqlCommand(@"
                    SELECT IdConcepto, Orden, TipoConcepto, DescripcionInterna, DescripcionComercial,
                           Cantidad, PrecioUnitario, Subtotal, Activo, EsCobrable, VisibleCliente, EsCostoInterno
                    FROM dbo.GTServicioDesgloseConcepto
                    WHERE IdCabecera = @idCab
                    ORDER BY Orden, IdConcepto", cn))
                {
                    cmdC.Parameters.Add("@idCab", SqlDbType.Int).Value = cabecera.IdCabecera;
                    using (var rd = cmdC.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            cabecera.Conceptos.Add(new ServicioDesgloseConceptoDto
                            {
                                IdConcepto = Convert.ToInt32(rd["IdConcepto"]),
                                Orden = Convert.ToInt32(rd["Orden"]),
                                TipoConcepto = Convert.ToString(rd["TipoConcepto"]),
                                DescripcionInterna = Convert.ToString(rd["DescripcionInterna"]),
                                DescripcionComercial = Convert.ToString(rd["DescripcionComercial"]),
                                Cantidad = Convert.ToDecimal(rd["Cantidad"]),
                                PrecioUnitario = Convert.ToDecimal(rd["PrecioUnitario"]),
                                Subtotal = Convert.ToDecimal(rd["Subtotal"]),
                                Activo = Convert.ToBoolean(rd["Activo"]),
                                EsCobrable = Convert.ToBoolean(rd["EsCobrable"]),
                                VisibleCliente = Convert.ToBoolean(rd["VisibleCliente"]),
                                EsCostoInterno = Convert.ToBoolean(rd["EsCostoInterno"])
                            });
                        }
                    }
                }

                if (TablaAsociadosInstalada(cn))
                {
                    bool tieneColsExt = ColumnasExtendidasAsociadosInstaladas(cn);
                    string sqlAsoc = tieneColsExt
                        ? @"SELECT IdAsociado, Orden, ISNULL(IdServicio, 0) AS IdServicio, CodigoCatalogo, OrigenServicio, CategoriaAuxiliar,
                                   DescripcionServicio, DescripcionDetalle, ObservacionInterna, LineaServicio, PrecioAplicado, TieneTarifaSistema, Activo
                            FROM dbo.GTServicioDesgloseServicioAsociado
                            WHERE IdCabecera = @idCab
                            ORDER BY Orden, IdAsociado"
                        : @"SELECT IdAsociado, Orden, ISNULL(IdServicio, 0) AS IdServicio, DescripcionServicio, LineaServicio,
                                   PrecioAplicado, TieneTarifaSistema, Activo
                            FROM dbo.GTServicioDesgloseServicioAsociado
                            WHERE IdCabecera = @idCab
                            ORDER BY Orden, IdAsociado";
                    using (var cmdA = new SqlCommand(sqlAsoc, cn))
                    {
                        cmdA.Parameters.Add("@idCab", SqlDbType.Int).Value = cabecera.IdCabecera;
                        using (var rd = cmdA.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                var itemA = new ServicioDesgloseAsociadoDto
                                {
                                    IdAsociado = Convert.ToInt32(rd["IdAsociado"]),
                                    Orden = Convert.ToInt32(rd["Orden"]),
                                    IdServicio = Convert.ToInt32(rd["IdServicio"]),
                                    DescripcionServicio = Convert.ToString(rd["DescripcionServicio"]),
                                    LineaServicio = Convert.ToString(rd["LineaServicio"]),
                                    PrecioAplicado = Convert.ToDecimal(rd["PrecioAplicado"]),
                                    TieneTarifaSistema = Convert.ToBoolean(rd["TieneTarifaSistema"]),
                                    Activo = Convert.ToBoolean(rd["Activo"])
                                };
                                if (tieneColsExt)
                                {
                                    itemA.CodigoCatalogo = rd["CodigoCatalogo"] == DBNull.Value ? null : Convert.ToString(rd["CodigoCatalogo"]);
                                    itemA.OrigenServicio = rd["OrigenServicio"] == DBNull.Value ? "CATALOGO_INTERNO" : Convert.ToString(rd["OrigenServicio"]);
                                    itemA.CategoriaAuxiliar = rd["CategoriaAuxiliar"] == DBNull.Value ? null : Convert.ToString(rd["CategoriaAuxiliar"]);
                                    itemA.DescripcionDetalle = rd["DescripcionDetalle"] == DBNull.Value ? null : Convert.ToString(rd["DescripcionDetalle"]);
                                    itemA.ObservacionInterna = rd["ObservacionInterna"] == DBNull.Value ? null : Convert.ToString(rd["ObservacionInterna"]);
                                }
                                cabecera.ServiciosAsociados.Add(itemA);
                            }
                        }
                    }
                }

                Recalcular(cabecera);
                return cabecera;
            }
        }

        public static void GuardarEnTransaccion(
            SqlConnection cn,
            SqlTransaction tx,
            int idClienteServicio,
            int idServicio,
            ServicioDesgloseCabeceraDto dto,
            int usuarioId,
            int? cotizacionOrigenId = null)
        {
            if (idClienteServicio <= 0 || dto == null || !EsServicioAplicableRapido(idServicio))
                return;

            if (!TablasInstaladas(cn, tx))
                return;

            dto.IdClienteServicio = idClienteServicio;
            dto.IdServicio = idServicio;
            Recalcular(dto);

            int? origenCabeceraId = dto.CotizacionOrigenCabeceraId;
            if (!origenCabeceraId.HasValue && cotizacionOrigenId.HasValue && cotizacionOrigenId.Value > 0)
            {
                using (var cmdOri = new SqlCommand(
                    "SELECT IdCabecera FROM dbo.GTServicioDesgloseCabecera WHERE IdClienteServicio = @cotId", cn, tx))
                {
                    cmdOri.Parameters.Add("@cotId", SqlDbType.Int).Value = cotizacionOrigenId.Value;
                    object res = cmdOri.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        origenCabeceraId = Convert.ToInt32(res);
                }
            }

            int idCabecera = 0;
            using (var cmdFind = new SqlCommand(
                "SELECT IdCabecera FROM dbo.GTServicioDesgloseCabecera WHERE IdClienteServicio = @sec", cn, tx))
            {
                cmdFind.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                object existing = cmdFind.ExecuteScalar();
                if (existing != null && existing != DBNull.Value)
                    idCabecera = Convert.ToInt32(existing);
            }

            if (idCabecera == 0)
            {
                using (var cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.GTServicioDesgloseCabecera
                        (IdClienteServicio, CotizacionOrigenCabeceraId, IdServicio, PrecioPrincipal,
                         TotalAdicionalesCobrables, TotalCostosInternos, TotalServicio,
                         DescripcionComercialServicio, AlcanceServicio, ActividadesIncluidas, ObservacionesComerciales,
                         UsuarioRegistro, FechaRegistro, UsuarioActualizacion, FechaActualizacion)
                    VALUES
                        (@sec, @origenCab, @idServicio, @precioPrincipal,
                         @totalAdic, @totalInt, @totalServ,
                         @descCom, @alcance, @actividades, @obs,
                         @usuario, GETDATE(), @usuario, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                {
                    AgregarParametrosCabecera(cmdIns, idClienteServicio, origenCabeceraId, idServicio, dto, usuarioId);
                    idCabecera = Convert.ToInt32(cmdIns.ExecuteScalar());
                }
            }
            else
            {
                using (var cmdUpd = new SqlCommand(@"
                    UPDATE dbo.GTServicioDesgloseCabecera
                    SET IdServicio = @idServicio,
                        CotizacionOrigenCabeceraId = COALESCE(CotizacionOrigenCabeceraId, @origenCab),
                        PrecioPrincipal = @precioPrincipal,
                        TotalAdicionalesCobrables = @totalAdic,
                        TotalCostosInternos = @totalInt,
                        TotalServicio = @totalServ,
                        DescripcionComercialServicio = @descCom,
                        AlcanceServicio = @alcance,
                        ActividadesIncluidas = @actividades,
                        ObservacionesComerciales = @obs,
                        UsuarioActualizacion = @usuario,
                        FechaActualizacion = GETDATE()
                    WHERE IdCabecera = @idCab", cn, tx))
                {
                    cmdUpd.Parameters.Add("@idCab", SqlDbType.Int).Value = idCabecera;
                    AgregarParametrosCabecera(cmdUpd, idClienteServicio, origenCabeceraId, idServicio, dto, usuarioId);
                    cmdUpd.ExecuteNonQuery();
                }

                using (var cmdDel = new SqlCommand("DELETE FROM dbo.GTServicioDesgloseConcepto WHERE IdCabecera = @idCab", cn, tx))
                {
                    cmdDel.Parameters.Add("@idCab", SqlDbType.Int).Value = idCabecera;
                    cmdDel.ExecuteNonQuery();
                }
            }

            foreach (var c in dto.Conceptos)
            {
                using (var cmdDet = new SqlCommand(@"
                    INSERT INTO dbo.GTServicioDesgloseConcepto
                        (IdCabecera, Orden, TipoConcepto, DescripcionInterna, DescripcionComercial,
                         Cantidad, PrecioUnitario, Subtotal, Activo, EsCobrable, VisibleCliente, EsCostoInterno)
                    VALUES
                        (@idCab, @orden, @tipo, @descInt, @descCom,
                         @cant, @precio, @subtotal, @activo, @cobrable, @visible, @interno)", cn, tx))
                {
                    cmdDet.Parameters.Add("@idCab", SqlDbType.Int).Value = idCabecera;
                    cmdDet.Parameters.Add("@orden", SqlDbType.Int).Value = c.Orden;
                    cmdDet.Parameters.Add("@tipo", SqlDbType.NVarChar, 60).Value = c.TipoConcepto ?? "ADICIONAL";
                    cmdDet.Parameters.Add("@descInt", SqlDbType.NVarChar, 250).Value = c.DescripcionInterna ?? string.Empty;
                    cmdDet.Parameters.Add("@descCom", SqlDbType.NVarChar, 250).Value = (object)c.DescripcionComercial ?? DBNull.Value;
                    cmdDet.Parameters.Add("@cant", SqlDbType.Decimal).Value = c.Cantidad;
                    cmdDet.Parameters.Add("@precio", SqlDbType.Decimal).Value = c.PrecioUnitario;
                    cmdDet.Parameters.Add("@subtotal", SqlDbType.Decimal).Value = c.Subtotal;
                    cmdDet.Parameters.Add("@activo", SqlDbType.Bit).Value = c.Activo;
                    cmdDet.Parameters.Add("@cobrable", SqlDbType.Bit).Value = c.EsCobrable;
                    cmdDet.Parameters.Add("@visible", SqlDbType.Bit).Value = c.VisibleCliente;
                    cmdDet.Parameters.Add("@interno", SqlDbType.Bit).Value = c.EsCostoInterno;
                    cmdDet.ExecuteNonQuery();
                }
            }

            dto.IdCabecera = idCabecera;

            if (TablaAsociadosInstalada(cn, tx))
            {
                bool tieneColsExt = ColumnasExtendidasAsociadosInstaladas(cn, tx);
                using (var cmdDelAsoc = new SqlCommand("DELETE FROM dbo.GTServicioDesgloseServicioAsociado WHERE IdCabecera = @idCab", cn, tx))
                {
                    cmdDelAsoc.Parameters.Add("@idCab", SqlDbType.Int).Value = idCabecera;
                    cmdDelAsoc.ExecuteNonQuery();
                }

                foreach (var sa in dto.ServiciosAsociados)
                {
                    if (!tieneColsExt && sa.IdServicio <= 0)
                        continue;

                    string sqlIns = tieneColsExt
                        ? @"INSERT INTO dbo.GTServicioDesgloseServicioAsociado
                                (IdCabecera, Orden, IdServicio, CodigoCatalogo, OrigenServicio, CategoriaAuxiliar,
                                 DescripcionServicio, DescripcionDetalle, ObservacionInterna, LineaServicio, PrecioAplicado, TieneTarifaSistema, Activo)
                            VALUES
                                (@idCab, @orden, @idServ, @codigo, @origen, @cat, @desc, @det, @obs, @linea, @precio, @tieneTarifa, @activo)"
                        : @"INSERT INTO dbo.GTServicioDesgloseServicioAsociado
                                (IdCabecera, Orden, IdServicio, DescripcionServicio, LineaServicio, PrecioAplicado, TieneTarifaSistema, Activo)
                            VALUES
                                (@idCab, @orden, @idServ, @desc, @linea, @precio, @tieneTarifa, @activo)";

                    using (var cmdAsoc = new SqlCommand(sqlIns, cn, tx))
                    {
                        cmdAsoc.Parameters.Add("@idCab", SqlDbType.Int).Value = idCabecera;
                        cmdAsoc.Parameters.Add("@orden", SqlDbType.Int).Value = sa.Orden;
                        cmdAsoc.Parameters.Add("@idServ", SqlDbType.Int).Value = sa.IdServicio > 0 ? (object)sa.IdServicio : DBNull.Value;
                        cmdAsoc.Parameters.Add("@desc", SqlDbType.NVarChar, 350).Value = sa.DescripcionServicio ?? string.Empty;
                        cmdAsoc.Parameters.Add("@linea", SqlDbType.NVarChar, 50).Value = sa.LineaServicio ?? string.Empty;
                        cmdAsoc.Parameters.Add("@precio", SqlDbType.Decimal).Value = sa.PrecioAplicado;
                        cmdAsoc.Parameters.Add("@tieneTarifa", SqlDbType.Bit).Value = sa.TieneTarifaSistema;
                        cmdAsoc.Parameters.Add("@activo", SqlDbType.Bit).Value = sa.Activo;
                        if (tieneColsExt)
                        {
                            cmdAsoc.Parameters.Add("@codigo", SqlDbType.NVarChar, 40).Value = (object)sa.CodigoCatalogo ?? DBNull.Value;
                            cmdAsoc.Parameters.Add("@origen", SqlDbType.NVarChar, 30).Value = sa.OrigenServicio ?? "CATALOGO_INTERNO";
                            cmdAsoc.Parameters.Add("@cat", SqlDbType.NVarChar, 60).Value = (object)sa.CategoriaAuxiliar ?? DBNull.Value;
                            cmdAsoc.Parameters.Add("@det", SqlDbType.NVarChar, 500).Value = (object)sa.DescripcionDetalle ?? DBNull.Value;
                            cmdAsoc.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = (object)sa.ObservacionInterna ?? DBNull.Value;
                        }
                        cmdAsoc.ExecuteNonQuery();
                    }
                }
            }
        }

        public static void Guardar(
            int idClienteServicio,
            int idServicio,
            ServicioDesgloseCabeceraDto dto,
            int usuarioId,
            int? cotizacionOrigenId = null)
        {
            if (idClienteServicio <= 0 || dto == null || !EsServicioAplicableRapido(idServicio))
                return;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                if (!TablasInstaladas(cn))
                    return;
                using (var tx = cn.BeginTransaction())
                {
                    GuardarEnTransaccion(cn, tx, idClienteServicio, idServicio, dto, usuarioId, cotizacionOrigenId);
                    tx.Commit();
                }
            }
        }

        public static ServicioDesgloseDocumentoGuardadoDto GuardarDocumentoEnCliente360(
            int idClienteServicio,
            int clienteId,
            int usuarioId,
            string tipoRegistro,
            string numeroDocumento,
            string servicioNombre,
            byte[] pdfBytes)
        {
            if (idClienteServicio <= 0)
                throw new InvalidOperationException("Primero guarde la cotización o venta antes de almacenar el documento en Cliente 360.");
            if (clienteId <= 0)
                throw new InvalidOperationException("Seleccione un cliente válido.");
            if (pdfBytes == null || pdfBytes.Length == 0)
                throw new InvalidOperationException("El documento PDF generado está vacío.");

            string hashSha256 = CalcularSha256Hex(pdfBytes);
            string nombreSeguro = LimpiarNombreArchivo((string.IsNullOrWhiteSpace(numeroDocumento) ? "PROP_" + idClienteServicio : numeroDocumento) + "_" + servicioNombre);
            int version = 1;
            int? atencionExistenteId = null;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                bool tieneTablasDesglose = TablasInstaladas(cn);

                using (var tx = cn.BeginTransaction())
                {
                    if (tieneTablasDesglose)
                    {
                        using (var cmdCab = new SqlCommand(@"
                            SELECT DocumentoAtencionId, VersionDocumento
                            FROM dbo.GTServicioDesgloseCabecera WITH (HOLDLOCK)
                            WHERE IdClienteServicio = @sec", cn, tx))
                        {
                            cmdCab.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                            using (var rd = cmdCab.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    if (rd["DocumentoAtencionId"] != DBNull.Value)
                                        atencionExistenteId = Convert.ToInt32(rd["DocumentoAtencionId"]);
                                    version = Convert.ToInt32(rd["VersionDocumento"]) + 1;
                                }
                            }
                        }
                    }

                    using (var cmdFind = new SqlCommand(atencionExistenteId.HasValue
                        ? @"SELECT TOP (1) Id, ArchivoNombre, ArchivoRuta, ArchivoTamanoBytes, ISNULL(Comentario, N'') AS Comentario
                            FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                            WHERE Id = @attId AND ClienteId = @cli"
                        : @"SELECT TOP (1) Id, ArchivoNombre, ArchivoRuta, ArchivoTamanoBytes, ISNULL(Comentario, N'') AS Comentario
                            FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                            WHERE ClienteId = @cli
                              AND TipoAtencion = N'Desglose interno de servicio'
                              AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @sec) + N'.', Comentario) > 0
                            ORDER BY Id DESC", cn, tx))
                    {
                        if (atencionExistenteId.HasValue)
                            cmdFind.Parameters.Add("@attId", SqlDbType.Int).Value = atencionExistenteId.Value;
                        cmdFind.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        cmdFind.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                        using (var rdFind = cmdFind.ExecuteReader())
                        {
                            if (rdFind.Read())
                            {
                                atencionExistenteId = Convert.ToInt32(rdFind["Id"]);
                                string comExistente = Convert.ToString(rdFind["Comentario"]);
                                string rutaExistente = Convert.ToString(rdFind["ArchivoRuta"]);
                                string fisicaExistente = string.IsNullOrWhiteSpace(rutaExistente) ? null : HostingEnvironment.MapPath(rutaExistente);
                                if (comExistente.EndsWith("SHA256: " + hashSha256, StringComparison.OrdinalIgnoreCase)
                                    && !string.IsNullOrWhiteSpace(rutaExistente)
                                    && rutaExistente.Replace('\\', '/').StartsWith("~/Uploads/Xperticia360/", StringComparison.OrdinalIgnoreCase)
                                    && !string.IsNullOrWhiteSpace(fisicaExistente)
                                    && File.Exists(fisicaExistente))
                                {
                                    return new ServicioDesgloseDocumentoGuardadoDto
                                    {
                                        AtencionId = atencionExistenteId.Value,
                                        Version = Math.Max(1, version - 1),
                                        ArchivoNombre = Convert.ToString(rdFind["ArchivoNombre"]),
                                        ArchivoRuta = rutaExistente,
                                        HashSha256 = hashSha256,
                                        TamanoBytes = rdFind["ArchivoTamanoBytes"] == DBNull.Value ? pdfBytes.Length : Convert.ToInt32(rdFind["ArchivoTamanoBytes"])
                                    };
                                }
                            }
                        }
                    }

                    string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "DesgloseInterno_{0}_v{1}.pdf", nombreSeguro, version);
                    string rutaVirtual = string.Format(CultureInfo.InvariantCulture, "~/Uploads/Xperticia360/DesglosesInternos/{0}/{1}", clienteId, nombreArchivo);
                    string rutaFisica = HostingEnvironment.MapPath(rutaVirtual);
                    if (string.IsNullOrWhiteSpace(rutaFisica))
                        throw new InvalidOperationException("No se pudo resolver la ruta de almacenamiento documental.");

                    string dir = Path.GetDirectoryName(rutaFisica);
                    if (!Directory.Exists(dir))
                        Directory.CreateDirectory(dir);
                    File.WriteAllBytes(rutaFisica, pdfBytes);

                    string comentario = string.Format(
                        CultureInfo.InvariantCulture,
                        "Desglose interno de servicio generado automáticamente ({0} #{1}, {2}) · Venta #{3}. · Versión: v{4} · SHA256: {5}",
                        string.IsNullOrWhiteSpace(tipoRegistro) ? "REGISTRO" : tipoRegistro.Trim().ToUpperInvariant(),
                        string.IsNullOrWhiteSpace(numeroDocumento) ? idClienteServicio.ToString(CultureInfo.InvariantCulture) : numeroDocumento.Trim(),
                        servicioNombre,
                        idClienteServicio,
                        version,
                        hashSha256);

                    if (comentario.Length > 2000)
                        comentario = comentario.Substring(0, 1920) + " · SHA256: " + hashSha256;

                    int atencionId;
                    if (atencionExistenteId.HasValue && atencionExistenteId.Value > 0)
                    {
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Xperticia360Atencion
                            SET UsuarioId = @usr,
                                FechaAtencion = GETDATE(),
                                Estado = N'RESUELTO',
                                Comentario = @com,
                                ArchivoNombre = @nom,
                                ArchivoRuta = @ruta,
                                ArchivoTipo = N'application/pdf',
                                ArchivoTamanoBytes = @tam
                            WHERE Id = @id", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = atencionExistenteId.Value;
                            cmdUpd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                            cmdUpd.Parameters.Add("@com", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmdUpd.Parameters.Add("@nom", SqlDbType.NVarChar, 260).Value = nombreArchivo;
                            cmdUpd.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdUpd.Parameters.Add("@tam", SqlDbType.Int).Value = pdfBytes.Length;
                            cmdUpd.ExecuteNonQuery();
                            atencionId = atencionExistenteId.Value;
                        }
                    }
                    else
                    {
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@cli, @usr, GETDATE(), N'Desglose interno de servicio', N'RESUELTO', @com, @nom, @ruta, N'application/pdf', @tam);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdIns.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                            cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                            cmdIns.Parameters.Add("@com", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmdIns.Parameters.Add("@nom", SqlDbType.NVarChar, 260).Value = nombreArchivo;
                            cmdIns.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdIns.Parameters.Add("@tam", SqlDbType.Int).Value = pdfBytes.Length;
                            atencionId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }
                    }

                    if (tieneTablasDesglose)
                    {
                        using (var cmdUpdCab = new SqlCommand(@"
                            UPDATE dbo.GTServicioDesgloseCabecera
                            SET DocumentoAtencionId = @attId,
                                VersionDocumento = @ver,
                                UsuarioActualizacion = @usr,
                                FechaActualizacion = GETDATE()
                            WHERE IdClienteServicio = @sec", cn, tx))
                        {
                            cmdUpdCab.Parameters.Add("@attId", SqlDbType.Int).Value = atencionId;
                            cmdUpdCab.Parameters.Add("@ver", SqlDbType.Int).Value = version;
                            cmdUpdCab.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                            cmdUpdCab.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                            cmdUpdCab.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();

                    return new ServicioDesgloseDocumentoGuardadoDto
                    {
                        AtencionId = atencionId,
                        Version = version,
                        ArchivoNombre = nombreArchivo,
                        ArchivoRuta = rutaVirtual,
                        HashSha256 = hashSha256,
                        TamanoBytes = pdfBytes.Length
                    };
                }
            }
        }

        public static ServicioDesgloseDocumentoGuardadoDto GenerarYGuardarFichaInternaAutomatica(
            int idClienteServicio,
            int usuarioId,
            string logoPathFisico = null)
        {
            if (idClienteServicio <= 0)
                return null;

            ServicioDesgloseCabeceraDto desglose = CargarPorClienteServicio(idClienteServicio);
            if (desglose == null || !EsServicioAplicableRapido(desglose.IdServicio))
                return null;

            int clienteId = 0;
            string clienteNombre = string.Empty;
            string clienteIdentificacion = string.Empty;
            string numeroProceso = string.Empty;
            string estado = string.Empty;
            string estadoEliminado = string.Empty;
            decimal descuentoPct = 0m;
            decimal cargoExtra = 0m;
            decimal porcentajeIva = 0m;
            decimal valorIva = 0m;
            decimal totalFinal = 0m;
            decimal recargoLegal = 0m;
            DateTime fechaEmision = DateTime.Today;

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT v.idCliente, ISNULL(c.nombreRazonSocial, N'') AS ClienteNombre,
                           ISNULL(c.numeroIdentificacion, N'') AS ClienteIdNum,
                           ISNULL(v.proceso, N'') AS Proceso,
                           ISNULL(v.estado, N'') AS Estado,
                           ISNULL(v.estadoEliminado, N'NO') AS EstadoEliminado,
                           ISNULL(v.rebaja, N'0') AS Rebaja,
                           ISNULL(v.cargoExtra, 0) AS CargoExtra,
                           ISNULL(v.porcentajeIva, 0) AS PorcentajeIva,
                           ISNULL(v.iva, 0) AS ValorIva,
                           ISNULL(v.total, 0) AS Total,
                           ISNULL(v.FechaVenta, GETDATE()) AS FechaVenta
                    FROM dbo.GTCLIENTESSERVICIOS v
                    LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.idCliente
                    WHERE v.sec = @sec", cn))
                {
                    cmd.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;
                        clienteId = rd["idCliente"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idCliente"]);
                        clienteNombre = Convert.ToString(rd["ClienteNombre"]);
                        clienteIdentificacion = Convert.ToString(rd["ClienteIdNum"]);
                        numeroProceso = Convert.ToString(rd["Proceso"]);
                        estado = Convert.ToString(rd["Estado"]).Trim().ToUpperInvariant();
                        estadoEliminado = Convert.ToString(rd["EstadoEliminado"]).Trim().ToUpperInvariant();
                        decimal.TryParse(Convert.ToString(rd["Rebaja"]).Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out descuentoPct);
                        cargoExtra = Convert.ToDecimal(rd["CargoExtra"]);
                        porcentajeIva = Convert.ToDecimal(rd["PorcentajeIva"]);
                        valorIva = Convert.ToDecimal(rd["ValorIva"]);
                        totalFinal = Convert.ToDecimal(rd["Total"]);
                        fechaEmision = Convert.ToDateTime(rd["FechaVenta"]);
                    }
                }

                if (clienteId <= 0 || estado == "COTIZACION" || estado == "ELIMINADO" || estadoEliminado == "SI")
                    return null;

                if (desglose.LineaServicio != null && desglose.LineaServicio.ToUpperInvariant().Contains("LEGAL"))
                {
                    using (var cmdLeg = new SqlCommand(@"
                        SELECT TOP (1) RecargoPorcentaje
                        FROM dbo.GTCLIENTESSERVICIOSLEGAL
                        WHERE IdClienteServicio = @sec", cn))
                    {
                        cmdLeg.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
                        object pctObj = cmdLeg.ExecuteScalar();
                        if (pctObj != null && pctObj != DBNull.Value)
                        {
                            decimal pct = Convert.ToDecimal(pctObj);
                            if (pct > 0m)
                            {
                                decimal baseTotal = decimal.Round(totalFinal / (1m + pct / 100m), 2, MidpointRounding.AwayFromZero);
                                recargoLegal = decimal.Round(totalFinal - baseTotal, 2, MidpointRounding.AwayFromZero);
                            }
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(logoPathFisico))
                logoPathFisico = HostingEnvironment.MapPath("~/imagenes/numeros-logo.png");

            byte[] pdfBytes = ServicioDesglosePdfService.GenerarPdf(new ServicioDesgloseDocumentoInput
            {
                EmpresaEmisora = "NÚMEROS ONE",
                TipoRegistro = "VENTA",
                NumeroDocumento = string.IsNullOrWhiteSpace(numeroProceso) ? idClienteServicio.ToString(CultureInfo.InvariantCulture) : numeroProceso,
                IdClienteServicio = idClienteServicio,
                FechaEmision = fechaEmision,
                ClienteNombre = clienteNombre,
                ClienteIdentificacion = clienteIdentificacion,
                ServicioNombre = desglose.NombreServicio,
                LineaServicio = desglose.LineaServicio,
                DescuentoPorcentaje = descuentoPct,
                CargoExtra = cargoExtra,
                PorcentajeIva = porcentajeIva,
                ValorIva = valorIva,
                RecargoLegal = recargoLegal,
                TotalFinal = totalFinal,
                LogoPathFisico = logoPathFisico,
                EsDocumentoInterno = true,
                Desglose = desglose
            });

            return GuardarDocumentoEnCliente360(
                idClienteServicio,
                clienteId,
                usuarioId,
                "VENTA",
                string.IsNullOrWhiteSpace(numeroProceso) ? idClienteServicio.ToString(CultureInfo.InvariantCulture) : numeroProceso,
                desglose.NombreServicio,
                pdfBytes);
        }

        private static void AgregarParametrosCabecera(
            SqlCommand cmd,
            int idClienteServicio,
            int? origenCabeceraId,
            int idServicio,
            ServicioDesgloseCabeceraDto dto,
            int usuarioId)
        {
            cmd.Parameters.Add("@sec", SqlDbType.Int).Value = idClienteServicio;
            cmd.Parameters.Add("@origenCab", SqlDbType.Int).Value = (object)origenCabeceraId ?? DBNull.Value;
            cmd.Parameters.Add("@idServicio", SqlDbType.Int).Value = idServicio;
            cmd.Parameters.Add("@precioPrincipal", SqlDbType.Decimal).Value = dto.PrecioPrincipal;
            cmd.Parameters.Add("@totalAdic", SqlDbType.Decimal).Value = dto.TotalAdicionalesCobrables;
            cmd.Parameters.Add("@totalInt", SqlDbType.Decimal).Value = dto.TotalCostosInternos;
            cmd.Parameters.Add("@totalServ", SqlDbType.Decimal).Value = dto.TotalServicio;
            cmd.Parameters.Add("@descCom", SqlDbType.NVarChar, 300).Value = (object)dto.DescripcionComercialServicio ?? DBNull.Value;
            cmd.Parameters.Add("@alcance", SqlDbType.NVarChar, -1).Value = (object)dto.AlcanceServicio ?? DBNull.Value;
            cmd.Parameters.Add("@actividades", SqlDbType.NVarChar, -1).Value = (object)dto.ActividadesIncluidas ?? DBNull.Value;
            cmd.Parameters.Add("@obs", SqlDbType.NVarChar, -1).Value = (object)dto.ObservacionesComerciales ?? DBNull.Value;
            cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
        }

        private static decimal Redondear(decimal valor)
        {
            return decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
        }

        private static bool ColumnasExtendidasAsociadosInstaladas(SqlConnection cn, SqlTransaction tx = null)
        {
            using (var cmd = new SqlCommand(@"
                SELECT CASE WHEN COL_LENGTH('dbo.GTServicioDesgloseServicioAsociado', 'OrigenServicio') IS NOT NULL
                            THEN 1 ELSE 0 END", cn, tx))
            {
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        private static string NormalizarSinAcentos(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return string.Empty;
            string norm = texto.Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(norm.Length);
            foreach (char ch in norm)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static string LimpiarTexto(string valor, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;
            string t = valor.Trim();
            return t.Length > maxLen ? t.Substring(0, maxLen) : t;
        }

        private static string LimpiarNombreArchivo(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return "Servicio";
            var sb = new StringBuilder();
            foreach (char ch in valor.Trim())
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')
                    sb.Append(ch);
                else if (ch == ' ')
                    sb.Append('_');
            }
            string res = sb.ToString();
            return res.Length > 45 ? res.Substring(0, 45) : (res.Length == 0 ? "Servicio" : res);
        }

        private static string CalcularSha256Hex(byte[] data)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(data);
                var sb = new StringBuilder(64);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
