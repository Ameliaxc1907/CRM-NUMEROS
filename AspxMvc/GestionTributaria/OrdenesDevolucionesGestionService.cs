using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AspxMvc.GestionTributaria
{
    public static class OrdenesDevolucionesGestionService
    {
        internal const string Script = "db/20261008_001_flujo_ordenes_devoluciones.sql";
        // Los consumidores usan s como alias de la venta; solo afecta órdenes del nuevo flujo.
        internal const string OrdenGestionadaSql = @"EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O
            JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id WHERE O.VentaId=s.sec)";
        // ACEPTADA en Análisis deja la orden en Flujo hasta completar su análisis.
        private const string EtapaAnalisisEnFlujo = "ACEPTADA";
        internal const string VentaArrastreEnFlujoSql = @"(NOT EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O WHERE O.VentaId=V.sec)
            OR EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O
                LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id
                WHERE O.VentaId=V.sec AND O.Estado='PROCESAR'
                    AND ((V.idServicio IN (66,67) AND G.OrdenId IS NULL)
                        OR (G.Departamento='ANALISIS' AND G.Etapa='" + EtapaAnalisisEnFlujo + @"'
                            AND (V.idServicio IN (66,67) OR (V.idServicio IN (68,69)
                                AND G.Aceptacion='ACEPTADA'))))))";
        internal const string ServicioDevolucionLiquidacionSql = "(S.idServicio IN (68,69,97,98) OR UPPER(S.descripcion) LIKE '%RENTA%')";
        // V es la venta. Los reclamos con anticipo confirmado mantienen el cobro directo del saldo al avanzar desde Cobranza.
        internal const string CobroDevolucionHabilitadoSql = @"(V.idServicio NOT IN (60,61,66,67,68,69)
            OR (V.idServicio=60
                AND (EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O0
                        JOIN dbo.GTOrdenDevolucionGestion G0 ON G0.OrdenId=O0.Id
                        WHERE O0.VentaId=V.sec AND G0.Aceptacion='ACEPTADA')
                    OR EXISTS(SELECT 1 FROM dbo.AnalisisOportunidadTramite A0
                        JOIN dbo.GTSEGUIMIENTOTRAMITES T0 ON T0.idOportunidad=A0.Id
                        WHERE A0.VentaId=V.sec AND T0.resolucionValidada=1 AND T0.fechaAcreditacionFinal<=GETDATE())))
            OR (V.idServicio=61
                AND NOT EXISTS(SELECT 1 FROM dbo.GTCLIENTEGRUPOTERCERAEDAD C0 WHERE C0.ClienteId=V.idCliente AND C0.Grupo=1)
                AND (EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O1
                        JOIN dbo.GTOrdenDevolucionGestion G1 ON G1.OrdenId=O1.Id
                        WHERE O1.VentaId=V.sec AND G1.Aceptacion='ACEPTADA')
                    OR EXISTS(SELECT 1 FROM dbo.AnalisisOportunidadTramite A1
                        JOIN dbo.GTSEGUIMIENTOTRAMITES T1 ON T1.idOportunidad=A1.Id
                        WHERE A1.VentaId=V.sec AND T1.resolucionValidada=1 AND T1.fechaAcreditacionFinal<=GETDATE())))
            OR (V.idServicio IN (66,67,68,69)
                AND EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES OA
                    JOIN dbo.GTOrdenDevolucionGestion GA ON GA.OrdenId=OA.Id
                    WHERE OA.VentaId=V.sec AND GA.Departamento='COBRANZA' AND GA.Etapa='EN_COBRANZA' AND GA.Aceptacion='ACEPTADA'))
            OR (V.idServicio IN (66,67,68,69) AND LTRIM(RTRIM(V.condicionesPago))='2'
                AND ISNULL(V.NegociacionConNumeros,0)=0
                AND EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES OP
                    JOIN dbo.GTOrdenDevolucionGestion GP ON GP.OrdenId=OP.Id
                    WHERE OP.VentaId=V.sec AND OP.Estado='PROCESAR' AND GP.Aceptacion='ACEPTADA'
                        AND ((GP.Etapa='ACEPTADA' AND GP.Departamento='ANALISIS')
                            OR GP.Etapa IN ('ORDENES_ACEPTADAS','EN_SEGUIMIENTO')))
                AND EXISTS(SELECT 1 FROM dbo.CobranzaDocumento DP
                    JOIN dbo.CobranzaPago PP ON PP.IdDocumentoCartera=DP.IdDocumentoCartera AND PP.IdCliente=DP.IdCliente
                    WHERE DP.OrigenDocumento='GTCLIENTESSERVICIOS' AND DP.IdOrigen=V.sec AND DP.IdCliente=V.idCliente
                        AND PP.MontoPagado>0 AND PP.Estado NOT IN ('ANULADO','ELIMINADO')))
            OR (((V.idServicio=61 AND EXISTS(SELECT 1 FROM dbo.GTCLIENTEGRUPOTERCERAEDAD C1 WHERE C1.ClienteId=V.idCliente AND C1.Grupo=1))
                    OR (V.idServicio IN (66,67,68,69) AND ISNULL(V.NegociacionConNumeros,0)=0))
                AND EXISTS(SELECT 1 FROM dbo.AnalisisOportunidadTramite A
                    JOIN dbo.GTSEGUIMIENTOTRAMITES T ON T.idOportunidad=A.Id
                    WHERE A.VentaId=V.sec AND T.resolucionValidada=1 AND T.fechaAcreditacionFinal<=GETDATE())))";
        internal static bool RequiereCobroPrevio(int servicioId, int grupo)
        {
            return servicioId == 60 || (servicioId == 61 && grupo != 1);
        }
        public static bool EsCobroDirecto(int servicioId, bool? negociacion)
        {
            return servicioId == 60 || servicioId == 61 || negociacion == false;
        }

        internal static bool PagoOrdenCompleto(decimal total, decimal pagado, decimal? propuesto)
        {
            return total > 0m && pagado >= total && (!propuesto.HasValue || propuesto.Value == total);
        }

        internal const string Grupo2GestionadoSql = @"EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O2
            JOIN dbo.GTOrdenDevolucionGestion G2 ON G2.OrdenId=O2.Id
            LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD C2 ON C2.ClienteId=s.idCliente
            WHERE O2.VentaId=s.sec AND s.idServicio=61 AND ISNULL(C2.Grupo,2)=2)";
        private static string Cadena { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        public static bool EstructuraDisponible()
        {
            using (var conexion = new SqlConnection(Cadena))
            using (var comando = new SqlCommand(@"SELECT CASE WHEN OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL
                AND OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NOT NULL
                AND COL_LENGTH('dbo.GTORDENESDEVOLUCIONES','ValorRecuperable') IS NOT NULL
                AND COL_LENGTH('dbo.GTORDENESDEVOLUCIONES','ValorServicioPropuesto') IS NOT NULL THEN 1 ELSE 0 END", conexion))
            {
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar()) == 1;
            }
        }

        private static bool EsPerfilAdministrativo(int perfil)
        {
            return perfil == 1 || perfil == 7 || perfil == 13;
        }

        internal static bool PerfilDelArea(int perfil, string area)
        {
            if (EsPerfilAdministrativo(perfil)) return true;
            return area == "ANALISIS" ? perfil == 4 || perfil == 10
                : area == "COMERCIAL" ? perfil == 2 || perfil == 3
                : area == "SERVICIO_CLIENTE" ? perfil == 5 || perfil == 8
                : area == "COBRANZA" && perfil == 14;
        }

        internal static bool EsModuloAnalisis(string modulo)
        {
            return string.Equals(modulo, "ANALISIS", StringComparison.OrdinalIgnoreCase)
                || string.Equals(modulo, "ANÁLISIS", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool PuedeGestionarAnalisis(int perfil, int usuario, int? responsable)
        {
            return usuario > 0 && PerfilDelArea(perfil, "ANALISIS")
                && (perfil == 1 || perfil == 7 || perfil == 13
                    || responsable == usuario || responsable.GetValueOrDefault() == 0 || perfil == 4);
        }

        internal static bool PuedeGestionarDocumento(int perfil, int usuario, string area, int? responsable, bool tieneAsignacionFlujo)
        {
            if (usuario <= 0) return false;
            if (string.IsNullOrEmpty(area))
                return PerfilDelArea(perfil, "ANALISIS") || PerfilDelArea(perfil, "COMERCIAL") || PerfilDelArea(perfil, "ADMINISTRACION") || perfil == 1 || perfil == 7 || perfil == 13;
            if (!PerfilDelArea(perfil, area)) return false;
            if (area == "ANALISIS")
                return PuedeGestionarAnalisis(perfil, usuario, responsable);
            return tieneAsignacionFlujo;
        }

        internal static bool EstadoOrdenActivoParaDocumentos(string estado)
        {
            estado = (estado ?? string.Empty).Trim().ToUpperInvariant();
            return estado != "CANCELAR" && estado != "FINALIZADO";
        }

        internal static void ExigirAccesoDocumental(int ordenId, int usuario, bool requiereRenta, bool cargaObligatoriaRenta = false)
        {
            if (ordenId <= 0 || usuario <= 0)
                throw new InvalidOperationException("Orden o usuario no válido para gestionar el expediente.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var acceso = db.Database.SqlQuery<AccesoDocumental>(@"
SELECT O.Id AS OrdenId,O.VentaId,O.Estado,O.CreadoPor,G.Etapa,G.Departamento,G.Aceptacion,
       V.asignacionUsuario,S.idServicio AS ServicioId,S.descripcion AS Servicio
FROM dbo.GTORDENESDEVOLUCIONES O
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id
WHERE O.Id=@orden AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'') NOT IN ('ELIMINADO','COTIZACION')",
                    new SqlParameter("@orden", ordenId)).SingleOrDefault();
                int perfil = db.Usuario.Where(u => u.usu_secuencial == usuario && u.usu_estado == "A")
                    .Select(u => u.tipoUsuario).FirstOrDefault().GetValueOrDefault();
                string area = acceso == null ? string.Empty : (acceso.Departamento ?? string.Empty).Trim().ToUpperInvariant();
                bool asignacionFlujo = !string.IsNullOrEmpty(area) && area != "ANALISIS" && db.GTFLUJOESTADO.Any(f => f.idServicioFlujo == acceso.VentaId
                    && f.idReceptor == usuario && f.origen == "FLUJO" && f.estado == "PENDIENTE" && f.atendido != true);

                ValidarAccesoDocumental(acceso, usuario, perfil, requiereRenta, asignacionFlujo, cargaObligatoriaRenta);
            }
        }

        internal static void ValidarAccesoDocumental(AccesoDocumental acceso, int usuario, int perfil, bool requiereRenta, bool asignacionFlujo, bool cargaObligatoriaRenta = false)
        {
            if (acceso == null || !EstadoOrdenActivoParaDocumentos(acceso.Estado)
                || !OrdenesDevolucionesService.EsServicioDevolucionId(acceso.ServicioId))
                throw new InvalidOperationException("La orden de devolución no existe, no está activa o no pertenece al flujo de devoluciones.");
            if (requiereRenta && !OrdenesDevolucionesService.EsServicioRentaPorDescripcion(acceso.Servicio))
                throw new InvalidOperationException("El expediente solicitado solo corresponde a un Reclamo de Renta.");

            string area = (acceso.Departamento ?? string.Empty).Trim().ToUpperInvariant();
            if (!EtapaPermiteGestionDocumental(area, acceso.Etapa))
                throw new InvalidOperationException("La orden no está en una etapa habilitada para gestionar documentos.");

            if (cargaObligatoriaRenta && requiereRenta && usuario > 0 && EsPerfilAdministrativo(perfil)
                && (area == "COMERCIAL" || area == "SERVICIO_CLIENTE")
                && acceso.Estado == OrdenesDevolucionesService.EstadoPreanalisis
                && acceso.Etapa == "ACEPTADA" && acceso.Aceptacion == "ACEPTADA")
                return;

            // Al registrar la venta aún no existe gestión de bandeja: conserva el vínculo con su creador.
            bool otraOrdenInicial = string.IsNullOrEmpty(area) && acceso.CreadoPor != usuario
                && perfil != 1 && perfil != 7 && perfil != 13;
            if (otraOrdenInicial || !PuedeGestionarDocumento(perfil, usuario, area, acceso.asignacionUsuario, asignacionFlujo))
                throw new InvalidOperationException("El usuario no está autorizado para gestionar esta orden en su bandeja actual.");
        }

        internal static bool EtapaPermiteGestionDocumental(string area, string etapa)
        {
            if (string.IsNullOrEmpty(area) && string.IsNullOrEmpty(etapa)) return true;
            if (area == "ANALISIS") return etapa == "EN_ANALISIS" || etapa == "ORDENES_ACEPTADAS" || etapa == "PREANALISIS";
            if (area == "COBRANZA") return false;
            if (area == "COMERCIAL" || area == "SERVICIO_CLIENTE")
                return etapa == "PENDIENTE_ACEPTACION" || etapa == "RECHAZADA" || etapa == "ACEPTADA";
            return false;
        }

        internal static bool CumpleAnticipoCredito(bool terceraEdad, string condiciones, decimal total, decimal pagado)
        {
            string condicion = (condiciones ?? "").Trim();
            if (terceraEdad || (condicion != "2" && !string.Equals(condicion, "CREDITO", StringComparison.OrdinalIgnoreCase)))
                return true;
            return total > 0m && pagado > 0m && pagado >= decimal.Round(total * 0.50m, 2);
        }

        internal static decimal AnticipoAplicable(string servicio, int grupo, decimal anticipo)
        {
            return OrdenesDevolucionesService.EsTerceraEdad(servicio) && grupo == 2 ? 0m : anticipo;
        }

        internal static decimal CalcularSaldoPendiente(decimal total, decimal pagado)
        {
            return Math.Max(0m, total - pagado);
        }

        internal static decimal Importe(string texto, bool permiteCero)
        {
            decimal valor;
            string normalizado = (texto ?? "").Trim();
            if (normalizado.Contains(",") && normalizado.Contains("."))
            {
                // Solo elimina miles cuando la agrupacion es completa y el separador decimal es inequivoco.
                if (Regex.IsMatch(normalizado, @"\A[0-9]{1,3}(?:,[0-9]{3})+\.[0-9]{1,2}\z"))
                    normalizado = normalizado.Replace(",", "");
                else if (Regex.IsMatch(normalizado, @"\A[0-9]{1,3}(?:\.[0-9]{3})+,[0-9]{1,2}\z"))
                    normalizado = normalizado.Replace(".", "");
            }
            normalizado = normalizado.Replace(',', '.');
            if (!decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor)
                || valor < 0 || (!permiteCero && valor == 0) || valor > 9999999999999999.99m || decimal.Round(valor, 2) != valor)
                throw new InvalidOperationException("Ingrese un importe válido con hasta dos decimales.");
            return valor;
        }

        private static bool TieneTabla(string nombreTabla)
        {
            using (var cn = new SqlConnection(Cadena))
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(@obj,'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
            {
                cmd.Parameters.AddWithValue("@obj", nombreTabla);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        internal static DataTable Consultar(string bandeja, string area, int usuario, string filtro, int venta = 0,
            string filtroServicio = "", string filtroEtapa = "", string filtroPago = "")
        {
            int perfil = Perfil(usuario);
            if (!PerfilDelArea(perfil, area)) throw new InvalidOperationException("No tiene acceso a este departamento.");
            int servicioIdFiltro;
            int.TryParse((filtroServicio ?? string.Empty).Trim(), out servicioIdFiltro);
            string etapaFiltro = (filtroEtapa ?? string.Empty).Trim();
            string pagoFiltro = (filtroPago ?? string.Empty).Trim().ToUpperInvariant();
            string etapas = bandeja == "ANALISIS" ? "'EN_ANALISIS'"
                : bandeja == "ACEPTADAS" ? "'ORDENES_ACEPTADAS','EN_SEGUIMIENTO'"
                : bandeja == "COBRANZA" ? "'EN_COBRANZA'" : "'PENDIENTE_ACEPTACION','RECHAZADA','ACEPTADA'";
            string pagoValidacionSql = TieneTabla("dbo.CobranzaPagoValidacion")
                ? @"ISNULL((SELECT SUM(PV.MontoPagado) FROM dbo.CobranzaPagoValidacion PV
                    JOIN dbo.CobranzaDocumento D2 ON D2.IdDocumentoCartera=PV.IdDocumentoCartera
                    WHERE D2.OrigenDocumento='GTCLIENTESSERVICIOS' AND D2.IdOrigen=V.sec AND D2.IdCliente=V.idCliente
                        AND PV.IdCliente=V.idCliente AND PV.Estado='STAND_BY' AND ISNULL(PV.EsGlobal,0)=0),0)"
                : "CAST(0 AS decimal(18,2))";
            string sql = @"SELECT O.Id AS OrdenId,V.sec AS VentaId,V.idCliente AS ClienteId,V.proceso AS Proceso,C.nombreRazonSocial AS Cliente,ISNULL(C.numeroIdentificacion,'') AS ClienteIdentificacion,
                ISNULL(COALESCE(NULLIF(LTRIM(RTRIM(C.celular)), ''),
                    (SELECT TOP 1 NULLIF(LTRIM(RTRIM(T.descripcion)), '')
                       FROM GTTELEFONOSPARAM T
                      WHERE T.idCliente = C.codCliente AND T.estado = 'true' AND T.tipo = 'movil'
                      ORDER BY T.sec DESC),
                    NULLIF(LTRIM(RTRIM(C.telefonoConvencional)), ''),
                    NULLIF(LTRIM(RTRIM(C.telefonoOfi)), '')), '') AS Telefono,
                ISNULL(COALESCE(NULLIF(LTRIM(RTRIM(C.correo)), ''),
                    (SELECT TOP 1 NULLIF(LTRIM(RTRIM(E.descripcion)), '')
                       FROM GTEMAILPARAM E
                      WHERE E.idCliente = C.codCliente AND E.estado = 'true'
                      ORDER BY E.sec DESC),
                    NULLIF(LTRIM(RTRIM(C.emailOfi)), '')), '') AS Correo,
                S.idServicio AS ServicioId,S.descripcion AS Servicio,ISNULL(S.Tasa,0) AS ServicioTasa,
                CASE WHEN V.idServicio IN (66,67) AND (O.FechaDesde <= '1900-01-02' OR NULLIF(LTRIM(RTRIM(ISNULL(V.anio,''))),'') IS NULL OR NULLIF(LTRIM(RTRIM(ISNULL(V.mes,''))),'') IS NULL OR NULLIF(LTRIM(RTRIM(ISNULL(V.anioHasta,''))),'') IS NULL OR NULLIF(LTRIM(RTRIM(ISNULL(V.mesHasta,''))),'') IS NULL)
                    THEN 'Pendiente de ingreso (Preanálisis)'
                    ELSE CONVERT(varchar(10),O.FechaDesde,103)+' a '+CONVERT(varchar(10),O.FechaHasta,103) END AS Periodo,
                O.FechaDesde,O.FechaHasta,
                ISNULL(V.anio,'') AS AnioInicio,ISNULL(V.mes,'') AS MesInicio,ISNULL(V.anioHasta,'') AS AnioHasta,ISNULL(V.mesHasta,'') AS MesHasta,
                O.Estado AS EstadoOrden,O.ValorRecuperable,COALESCE(NULLIF(O.ValorRecuperable,0),NULLIF(V.valorReclamo,0),0) AS ValorSegunPreanalisis,
                O.ValorServicioPropuesto,G.Etapa,G.Aceptacion,G.Observaciones,G.Evidencia,G.FechaActualizacion,
                ISNULL(U.usu_nombre,'') AS Responsable,ISNULL(V.total,0) AS TotalVenta,ISNULL(V.valorReclamo,0) AS ValorSolicitado,
                ISNULL(V.TasaDevolucion,0) AS TasaDevolucion,ISNULL(V.valor,0) AS ValorBase,
                ISNULL(TRY_CAST(REPLACE(V.rebaja,',','.') AS decimal(18,2)),0) AS DescuentoPorcentaje,
                ISNULL(V.cargoExtra,0) AS CargoExtra,ISNULL(V.porcentajeIva,15) AS PorcentajeIva,ISNULL(V.iva,0) AS ValorIva,
                (SELECT TOP 1 seguimiento.sec FROM dbo.GTSEGUIMIENTOTRAMITES seguimiento
                    JOIN dbo.AnalisisOportunidadTramite oportunidad ON oportunidad.Id=seguimiento.idOportunidad
                    WHERE oportunidad.VentaId=V.sec AND seguimiento.activo=1 AND seguimiento.resolucionValidada=1
                    AND (seguimiento.estadoCrm='CONTESTACION' OR seguimiento.estadoSri='CONTESTACION')
                    ORDER BY seguimiento.sec DESC) AS TramiteLiquidacionId,
                ISNULL(V.EstadoPago,'PENDIENTE') AS EstadoPago,V.condicionesPago,ISNULL(CG.Grupo,2) AS Grupo,
                CASE WHEN " + Grupo2GestionadoSql.Replace("s.", "V.") + " OR " + ServicioDevolucionLiquidacionSql + @" THEN 0 ELSE ISNULL(V.anticipo,0) END
                    +ISNULL((SELECT SUM(P.pago) FROM dbo.GTPAGOSERVICIOS P WHERE P.idServicio=V.sec AND ISNULL(P.estado,'') NOT IN ('ANULADO','ELIMINADO')),0)
                    +ISNULL((SELECT SUM(P.MontoPagado) FROM dbo.CobranzaPago P JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera
                    WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=V.sec AND D.IdCliente=V.idCliente AND P.IdCliente=V.idCliente
                        AND P.Estado NOT IN ('ANULADO','ELIMINADO')),0) AS PagoRegistrado,
                " + pagoValidacionSql + @" AS PagoEnValidacion
                FROM dbo.GTOrdenDevolucionGestion G
                JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=G.OrdenId
                JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
                JOIN dbo.CLIENTES C ON C.codCliente=V.idCliente
                JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
                LEFT JOIN dbo.Usuario U ON U.usu_secuencial=G.UsuarioActualiza
                LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD CG ON CG.ClienteId=V.idCliente
                WHERE G.Departamento=@area AND G.Etapa IN (" + etapas + @") AND O.Estado NOT IN ('CANCELAR','FINALIZADO')
                AND NOT (@area='SERVICIO_CLIENTE' AND V.idServicio IN (66,67,68,69))
                AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'')<>'ELIMINADO'
                AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
                    OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')
                AND (@venta=0 OR V.sec=@venta)
                AND (@filtro='' OR C.nombreRazonSocial LIKE @patron OR V.proceso LIKE @patron
                    OR ISNULL(C.numeroIdentificacion,'') LIKE @patron
                    OR S.descripcion LIKE @patron
                    OR ISNULL(U.usu_nombre,'') LIKE @patron)
                AND (@filtroServicio=0 OR S.idServicio=@filtroServicio)
                AND (@filtroEtapa='' OR G.Etapa=@filtroEtapa)
                AND (@todo=1 OR (@area='ANALISIS' AND (ISNULL(V.asignacionUsuario,0)=@usuario
                        OR ISNULL(V.asignacionUsuario,0)=0 OR @perfil=4))
                    OR (@area<>'ANALISIS' AND EXISTS(SELECT 1 FROM GTFLUJOESTADO F
                        WHERE F.idServicioFlujo=V.sec AND F.idReceptor=@usuario AND F.origen='FLUJO'
                        AND F.estado='PENDIENTE' AND ISNULL(F.atendido,0)=0)))
                ORDER BY G.FechaActualizacion DESC,O.Id DESC";
            using (var conexion = new SqlConnection(Cadena))
            using (var comando = new SqlCommand(sql, conexion))
            using (var adaptador = new SqlDataAdapter(comando))
            {
                comando.Parameters.AddWithValue("@usuario", usuario);
                comando.Parameters.AddWithValue("@perfil", perfil);
                comando.Parameters.AddWithValue("@todo", perfil == 1 || perfil == 7 || perfil == 13);
                comando.Parameters.AddWithValue("@area", area);
                comando.Parameters.AddWithValue("@venta", venta);
                comando.Parameters.AddWithValue("@filtro", (filtro ?? "").Trim());
                comando.Parameters.AddWithValue("@patron", "%" + (filtro ?? "").Trim() + "%");
                comando.Parameters.AddWithValue("@filtroServicio", servicioIdFiltro);
                comando.Parameters.AddWithValue("@filtroEtapa", etapaFiltro);
                var tabla = new DataTable();
                adaptador.Fill(tabla);
                if (venta > 0 && bandeja == "DEVUELTAS" && tabla.Rows.Count == 1)
                {
                    DataRow fila = tabla.Rows[0];
                    decimal recuperable = fila.Field<decimal?>("ValorRecuperable").GetValueOrDefault();
                    int servicioId = Convert.ToInt32(fila["ServicioId"]);
                    if (OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                        && Convert.ToString(fila["EstadoOrden"]) == OrdenesDevolucionesService.EstadoPreanalisis
                        && recuperable > 0m && fila.Field<decimal?>("ValorServicioPropuesto").GetValueOrDefault() <= 0m)
                    {
                        using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            var servicio = db.GTSERVICIOS.Single(s => s.idServicio == servicioId);
                            fila["ValorServicioPropuesto"] = CalcularPropuestaReclamo(db, servicio, recuperable,
                                Convert.ToDecimal(fila["PorcentajeIva"])).Total;
                        }
                    }
                }
                tabla.Columns.Add("SaldoPendiente", typeof(decimal));
                tabla.Columns.Add("SaldoDisponiblePago", typeof(decimal));
                foreach (DataRow fila in tabla.Rows)
                {
                    decimal totalVenta = Convert.ToDecimal(fila["TotalVenta"]);
                    decimal pagado = Convert.ToDecimal(fila["PagoRegistrado"]);
                    decimal enValidacion = Convert.ToDecimal(fila["PagoEnValidacion"]);
                    fila["SaldoPendiente"] = CalcularSaldoPendiente(totalVenta, pagado);
                    fila["SaldoDisponiblePago"] = CalcularSaldoPendiente(totalVenta, pagado + enValidacion);
                    if (OrdenesDevolucionesService.EsTerceraEdad(Convert.ToString(fila["Servicio"])) && Convert.ToInt32(fila["Grupo"]) == 2)
                        fila["EstadoPago"] = totalVenta > 0 && pagado >= totalVenta ? "PAGADA" : "PENDIENTE";
                }
                if (!string.IsNullOrEmpty(pagoFiltro))
                {
                    for (int i = tabla.Rows.Count - 1; i >= 0; i--)
                    {
                        string actual = Convert.ToString(tabla.Rows[i]["EstadoPago"]).Trim().ToUpperInvariant();
                        if (actual != pagoFiltro)
                            tabla.Rows.RemoveAt(i);
                    }
                    tabla.AcceptChanges();
                }
                return tabla;
            }
        }

        internal static int Perfil(int usuario)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Usuario.Where(u => u.usu_secuencial == usuario && u.usu_estado == "A")
                    .Select(u => u.tipoUsuario).FirstOrDefault().GetValueOrDefault();
        }

        internal static DataTable Historial(int venta, string area, int usuario, string bandeja)
        {
            if (Consultar(bandeja, area, usuario, "", venta).Rows.Count != 1) throw new InvalidOperationException("La orden no está disponible en esta bandeja.");
            using (var cn = new SqlConnection(Cadena))
            using (var cmd = new SqlCommand(@"SELECT H.Fecha,U.usu_nombre AS Usuario,H.Etapa,H.Departamento,H.Aceptacion,H.ValorRecuperable,
                H.ValorServicioPropuesto,H.Observaciones,H.Evidencia FROM dbo.GTOrdenDevolucionHistorial H
                JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=H.OrdenId LEFT JOIN dbo.Usuario U ON U.usu_secuencial=H.UsuarioId
                WHERE O.VentaId=@venta ORDER BY H.Id DESC", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                var datos = new DataTable();
                da.Fill(datos);
                return datos;
            }
        }

        internal static void Gestionar(int ventaId, int usuario)
        {
            GestionarOrdenRegistrada(ventaId, usuario, false);
        }

        private static void GestionarOrdenRegistrada(int ventaId, int usuario, bool soloProcesar)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                if (ArrastreIvaRepository.EsServicioAutorizado(orden.ServicioId) && orden.Estado == OrdenesDevolucionesService.EstadoProcesar)
                    throw new InvalidOperationException("Complete los pasos 1 al 9 en Flujo y cierre el expediente antes de ingresar el trámite SRI.");
                string etapa = ResolverEtapaInicial(orden.Estado, venta.estadoProceso.GetValueOrDefault(), orden.Etapa, soloProcesar);
                bool aceptada = etapa == "ORDENES_ACEPTADAS";
                decimal? valorRecuperable = null;
                decimal? valorServicio = null;
                string observacion = aceptada ? "PROCESAR: habilitada para ingreso de número de trámite SRI y seguimiento." : "Orden enviada para preanálisis.";
                if (soloProcesar)
                {
                    PrepararOportunidad(db, venta, usuario);

                    decimal recuperable = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                        ? orden.ValorRecuperable.Value
                        : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                            ? venta.valorReclamo.Value
                            : (orden.ValorSaldoFavorEstimado ?? 0m));
                    decimal honorarios = (orden.ValorServicioPropuesto.HasValue && orden.ValorServicioPropuesto.Value > 0)
                        ? orden.ValorServicioPropuesto.Value
                        : (venta.total ?? 0m);

                    if (recuperable > 0m && (!venta.valorReclamo.HasValue || venta.valorReclamo.Value <= 0m))
                        venta.valorReclamo = recuperable;
                    if (honorarios > 0m && (!venta.total.HasValue || venta.total.Value <= 0m))
                        venta.total = honorarios;

                    valorRecuperable = recuperable > 0 ? (decimal?)recuperable : null;
                    valorServicio = honorarios > 0 ? (decimal?)honorarios : null;
                    observacion = "PROCESAR: continuar la ruta autorizada a Tr\u00e1mite SRI.";
                }
                Guardar(db, venta, orden, etapa, "ANALISIS", aceptada ? "ACEPTADA" : null,
                    valorRecuperable, valorServicio, observacion, null, usuario);
                tx.Commit();
            }
        }

        internal static void EnviarProcesarATramite(int ventaId, int usuario)
        {
            GestionarOrdenRegistrada(ventaId, usuario, true);
        }

        internal static void DirigirGrupo1DirectoAAceptadas(int ventaId, int usuario)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                if (venta == null) return;
                var orden = Cargar(db, ventaId);
                if (orden.ServicioId != OrdenesDevolucionesService.ServicioIvaTerceraEdadId)
                    return;
                bool esGrupo1OCredito = orden.Grupo == 1
                    || string.Equals((venta.condicionesPago ?? "").Trim(), "2", StringComparison.OrdinalIgnoreCase);
                if (!esGrupo1OCredito)
                    return;
                if (string.Equals(venta.estado, "COORDINADORC", StringComparison.OrdinalIgnoreCase))
                    return;
                if (orden.Etapa == "ORDENES_ACEPTADAS" || orden.Etapa == "EN_SEGUIMIENTO")
                    return;

                db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR',FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden",
                    new SqlParameter("@orden", orden.Id), new SqlParameter("@usuario", usuario));
                venta.estadoProceso = 6;
                venta.estado = "PROCESADO";
                PrepararOportunidad(db, venta, usuario);
                Guardar(db, venta, orden, "ORDENES_ACEPTADAS", "ANALISIS", "ACEPTADA",
                    null, null,
                    "Venta a crédito (Grupo 1): enviada directamente a Órdenes Aceptadas en Análisis. Pendiente determinar valor a recuperar y honorarios.",
                    null, usuario);
                tx.Commit();
            }
            Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes();
        }

        internal static string ResolverEtapaInicial(string estadoOrden, int estadoProceso, string etapaActual, bool soloProcesar)
        {
            if (estadoProceso != 2 && estadoProceso != 6)
                throw new InvalidOperationException("La orden ya no está en Análisis. Consulte su bandeja actual.");
            if (etapaActual != null)
                throw new InvalidOperationException("La orden ya fue gestionada. Revise su bandeja de destino.");
            if (soloProcesar && estadoOrden != OrdenesDevolucionesService.EstadoProcesar)
                throw new InvalidOperationException("La orden cambió de estado; debe estar en PROCESAR para enviarla a Trámite SRI.");
            if (estadoOrden == OrdenesDevolucionesService.EstadoProcesar) return "ORDENES_ACEPTADAS";
            if (estadoOrden == OrdenesDevolucionesService.EstadoPreanalisis) return "EN_ANALISIS";
            throw new InvalidOperationException("Solo se pueden gestionar órdenes en PREANALISIS o PROCESAR.");
        }

        internal static decimal BaseVentaConDescuento(decimal precio, decimal cantidad, decimal cargo, decimal descuento)
        {
            decimal subtotal = precio * cantidad + cargo;
            return decimal.Round(Math.Max(0m, subtotal - subtotal * descuento / 100m), 2);
        }

        internal sealed class DestinoPreanalisisInfo
        {
            public string Departamento { get; set; }
            public int ReceptorComercialId { get; set; }
            public string EtiquetaDestino { get; set; }
        }

        internal sealed class ResumenCalculoDevolucion
        {
            public decimal ValorRecuperable { get; set; }
            public decimal Tasa { get; set; }
            public decimal PrecioBase { get; set; }
            public decimal DescuentoPorcentaje { get; set; }
            public decimal CargoExtra { get; set; }
            public decimal BaseImponible { get; set; }
            public decimal PorcentajeIva { get; set; }
            public decimal ValorIva { get; set; }
            public decimal Total { get; set; }
        }

        internal sealed class DatosPagoClienteOrden
        {
            public decimal MontoPagado { get; set; }
            public decimal? PorcentajeAnticipo { get; set; }
            public DateTime FechaPago { get; set; }
            public string MetodoPago { get; set; }
            public string Referencia { get; set; }
            public string Observacion { get; set; }
            public string NombreArchivo { get; set; }
            public string RutaArchivo { get; set; }
            public string TipoArchivo { get; set; }
            public long TamanoBytes { get; set; }
        }

        internal static decimal CalcularAnticipoPorPorcentaje(decimal totalServicio, decimal porcentajeAnticipo, out decimal saldoRestante)
        {
            if (totalServicio <= 0m)
                throw new InvalidOperationException("El valor total de los honorarios del servicio debe ser mayor a cero.");
            if (porcentajeAnticipo <= 0m)
                throw new InvalidOperationException("El porcentaje del anticipo debe ser mayor que 0%.");
            if (porcentajeAnticipo > 100m)
                throw new InvalidOperationException("El porcentaje del anticipo no puede superar el 100%.");

            decimal totalRedondeado = Math.Round(totalServicio, 2, MidpointRounding.AwayFromZero);
            decimal anticipo = Math.Round(totalRedondeado * porcentajeAnticipo / 100m, 2, MidpointRounding.AwayFromZero);
            if (anticipo <= 0m)
                throw new InvalidOperationException("El importe calculado del anticipo debe ser mayor a USD 0.00.");
            if (anticipo > totalRedondeado)
                anticipo = totalRedondeado;

            saldoRestante = Math.Round(totalRedondeado - anticipo, 2, MidpointRounding.AwayFromZero);
            return anticipo;
        }

        private class TarifaCotizacion
        {
            public decimal Desde { get; set; }
            public decimal Hasta { get; set; }
            public decimal Renta { get; set; }
            public decimal Iva { get; set; }
        }

        private static readonly TarifaCotizacion[] TarifasCotizacion = new TarifaCotizacion[]
        {
            new TarifaCotizacion { Desde = 99m, Hasta = 15000m, Renta = 10m, Iva = 12m },
            new TarifaCotizacion { Desde = 15001m, Hasta = 40000m, Renta = 9m, Iva = 11m },
            new TarifaCotizacion { Desde = 40001m, Hasta = 70000m, Renta = 8m, Iva = 10m },
            new TarifaCotizacion { Desde = 70001m, Hasta = 100000m, Renta = 7m, Iva = 9m },
            new TarifaCotizacion { Desde = 100001m, Hasta = 200000m, Renta = 6m, Iva = 8.5m },
            new TarifaCotizacion { Desde = 200001m, Hasta = 250000m, Renta = 5m, Iva = 8m },
            new TarifaCotizacion { Desde = 250001m, Hasta = 300000m, Renta = 4m, Iva = 7.5m }
        };

        internal static decimal NormalizarTasaCotizacion(decimal tasa)
        {
            if (tasa > 0m && tasa <= 1m)
                return tasa * 100m;
            return tasa;
        }

        internal static decimal ObtenerTasaPorMonto(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTSERVICIOS servicio, decimal monto, bool esRenta)
        {
            decimal tasaServicio = NormalizarTasaCotizacion(servicio.Tasa.GetValueOrDefault());
            if (tasaServicio > 0m || monto <= 0m)
                return tasaServicio > 0m ? tasaServicio : 0m;

            try
            {
                var tarifa = db.GTTARIFAS.FirstOrDefault(rango => rango.desde <= monto && monto <= rango.hasta);
                if (tarifa != null)
                    return NormalizarTasaCotizacion((esRenta ? tarifa.rentaTarifa : tarifa.ivaTarifa).GetValueOrDefault());
            }
            catch (System.Data.Entity.Core.EntityException)
            {
                // Los rangos de respaldo se usan cuando el catálogo de tarifas no está disponible.
            }

            foreach (TarifaCotizacion tarifa in TarifasCotizacion)
            {
                if (tarifa.Desde <= monto && monto <= tarifa.Hasta)
                    return esRenta ? tarifa.Renta : tarifa.Iva;
            }
            return 0m;
        }

        internal static decimal ObtenerTasaReclamoRenta(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTSERVICIOS servicio, decimal monto)
        {
            bool usaTarifaRenta = !string.Equals((servicio.tipoIvaRenta ?? "").Trim(), "IVA", StringComparison.OrdinalIgnoreCase);
            decimal tasa = ObtenerTasaPorMonto(db, servicio, monto, usaTarifaRenta);
            return tasa > 0m ? decimal.Round(tasa, 2) : 10m;
        }

        private static ResumenCalculoDevolucion CalcularPropuestaReclamo(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTSERVICIOS servicio, decimal recuperable, decimal porcentajeIva)
        {
            return OrdenesDevolucionesService.EsServicioRetencionIvaId(servicio.idServicio)
                ? CalcularPropuestaRetencionIva(recuperable, porcentajeIva)
                : CalcularResumenDevolucion(recuperable, ObtenerTasaReclamoRenta(db, servicio, recuperable), 0m, 0m, porcentajeIva);
        }

        internal static ResumenCalculoDevolucion CalcularPropuestaRetencionIva(decimal recuperable, decimal porcentajeIva)
        {
            return CalcularResumenConRedondeo(recuperable, PropuestaComercialRetencionIvaService.TarifaProfesionalPorcentaje,
                0m, 0m, porcentajeIva > 0m ? porcentajeIva : 15m, MidpointRounding.AwayFromZero);
        }

        internal static ResumenCalculoDevolucion CalcularResumenDevolucion(decimal valorRecuperable, decimal tasa,
            decimal descuentoPorcentaje, decimal cargoExtra, decimal porcentajeIva)
        {
            return CalcularResumenConRedondeo(valorRecuperable, tasa, descuentoPorcentaje, cargoExtra, porcentajeIva, MidpointRounding.ToEven);
        }

        private static ResumenCalculoDevolucion CalcularResumenConRedondeo(decimal valorRecuperable, decimal tasa,
            decimal descuentoPorcentaje, decimal cargoExtra, decimal porcentajeIva, MidpointRounding redondeo)
        {
            if (valorRecuperable < 0m) throw new InvalidOperationException("El valor recuperable no puede ser negativo.");
            if (tasa < 0m || tasa > 100m) throw new InvalidOperationException("La tasa debe estar entre 0 y 100.");
            if (descuentoPorcentaje < 0m || descuentoPorcentaje > 100m) throw new InvalidOperationException("El descuento debe estar entre 0 y 100.");
            if (cargoExtra < 0m) throw new InvalidOperationException("El cargo extra no puede ser negativo.");
            if (porcentajeIva < 0m || porcentajeIva > 100m) throw new InvalidOperationException("El porcentaje de IVA no es válido.");

            decimal precioBase = decimal.Round(valorRecuperable * tasa / 100m, 2, redondeo);
            decimal subtotal = precioBase + cargoExtra;
            decimal descuento = decimal.Round(subtotal * descuentoPorcentaje / 100m, 2);
            decimal baseImponible = decimal.Round(Math.Max(0m, subtotal - descuento), 2);
            decimal valorIva = decimal.Round(baseImponible * porcentajeIva / 100m, 2, redondeo);
            decimal total = decimal.Round(baseImponible + valorIva, 2);
            return new ResumenCalculoDevolucion
            {
                ValorRecuperable = decimal.Round(valorRecuperable, 2),
                Tasa = decimal.Round(tasa, 2),
                PrecioBase = precioBase,
                DescuentoPorcentaje = decimal.Round(descuentoPorcentaje, 2),
                CargoExtra = decimal.Round(cargoExtra, 2),
                BaseImponible = baseImponible,
                PorcentajeIva = decimal.Round(porcentajeIva, 2),
                ValorIva = valorIva,
                Total = total
            };
        }

        internal static List<KeyValuePair<string, string>> ObtenerPorcentajesIvaActivos()
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.PORCENTAJEIVA
                    .Where(a => a.estadoTributario == "A")
                    .ToList()
                    .Select(a => new KeyValuePair<string, string>(
                        (Convert.ToString(a.Valor, CultureInfo.InvariantCulture) ?? "").Trim(),
                        (a.descripcion ?? "").Trim()))
                    .ToList();
            }
        }

        internal static List<KeyValuePair<string, string>> ObtenerColaboradoresTasa9(int usuarioActual)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Usuario
                    .Where(u => u.usu_estado == "A" && u.usu_secuencial != usuarioActual)
                    .OrderBy(u => u.usu_nombre)
                    .Select(u => new { u.usu_secuencial, u.usu_nombre })
                    .ToList()
                    .Select(u => new KeyValuePair<string, string>(u.usu_secuencial.ToString(CultureInfo.InvariantCulture), u.usu_nombre))
                    .ToList();
            }
        }

        private static bool EsTextoOficina(string nombre)
        {
            return string.Equals((nombre ?? string.Empty).Trim(), "OFICINA", StringComparison.OrdinalIgnoreCase);
        }

        internal static DestinoPreanalisisInfo ResolverDestinoPreanalisis(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId);
                if (venta == null) throw new InvalidOperationException("No se encontró la venta asociada a la orden.");
                return ResolverDestinoPreanalisis(db, venta);
            }
        }

        internal static DestinoPreanalisisInfo ResolverDestinoPreanalisis(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            if (venta == null) throw new InvalidOperationException("No existe la venta.");
            var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
            string motivoOficina = null;
            if (cliente != null && EsTextoOficina(cliente.vendedor))
            {
                motivoOficina = "Oficina";
            }
            else
            {
                int vendedorRef = venta.idVendedor1.GetValueOrDefault() > 0
                    ? venta.idVendedor1.Value
                    : (cliente != null ? cliente.idVendedor.GetValueOrDefault() : 0);

                if (vendedorRef <= 0)
                {
                    motivoOficina = "Sin vendedor asignado";
                }
                else
                {
                    var vendedorTabla = db.VENDEDOR.FirstOrDefault(v => v.sec == vendedorRef || v.idUsuario == vendedorRef);
                    if (vendedorTabla != null && EsTextoOficina(vendedorTabla.nombre))
                    {
                        motivoOficina = "Oficina";
                    }
                    else
                    {
                        int usuarioIdBuscar = vendedorTabla != null && vendedorTabla.idUsuario.GetValueOrDefault() > 0
                            ? vendedorTabla.idUsuario.Value : vendedorRef;
                        var usuarioVend = db.Usuario.FirstOrDefault(u => u.usu_secuencial == usuarioIdBuscar);
                        if (usuarioVend == null && usuarioIdBuscar != vendedorRef)
                            usuarioVend = db.Usuario.FirstOrDefault(u => u.usu_secuencial == vendedorRef);

                        if (usuarioVend != null && EsTextoOficina(usuarioVend.usu_nombre))
                        {
                            motivoOficina = "Oficina";
                        }
                        else if (usuarioVend != null
                            && string.Equals((usuarioVend.usu_estado ?? string.Empty).Trim(), "A", StringComparison.OrdinalIgnoreCase)
                            && (usuarioVend.tipoUsuario == 2 || usuarioVend.tipoUsuario == 3))
                        {
                            return new DestinoPreanalisisInfo
                            {
                                Departamento = "COMERCIAL",
                                ReceptorComercialId = usuarioVend.usu_secuencial,
                                EtiquetaDestino = "Comercial — Responsable: " + usuarioVend.usu_nombre
                            };
                        }
                        else
                        {
                            motivoOficina = "Vendedor inactivo o sin asignación comercial válida";
                        }
                    }
                }
            }

            // Excepción exclusiva Servicios 66, 67, 68 y 69: nunca pasan por Servicio al Cliente; siempre regresan a Comercial.
            if (OrdenesDevolucionesService.EsServicioReclamoId(venta.idServicio.GetValueOrDefault()))
            {
                Datos.Usuario responsableComercial = null;
                if (venta.idUser.GetValueOrDefault() > 0)
                {
                    int creadorId = venta.idUser.Value;
                    responsableComercial = db.Usuario.FirstOrDefault(u => u.usu_secuencial == creadorId
                        && u.usu_estado == "A" && (u.tipoUsuario == 2 || u.tipoUsuario == 3));
                }
                if (responsableComercial == null)
                {
                    responsableComercial = db.Usuario
                        .Where(u => u.usu_estado == "A" && u.tipoUsuario == 2)
                        .OrderBy(u => u.usu_secuencial)
                        .FirstOrDefault();
                }

                return new DestinoPreanalisisInfo
                {
                    Departamento = "COMERCIAL",
                    ReceptorComercialId = responsableComercial != null ? responsableComercial.usu_secuencial : 0,
                    EtiquetaDestino = responsableComercial != null
                        ? "Comercial — Responsable: " + responsableComercial.usu_nombre
                        : "Comercial"
                };
            }

            int ejecutivoId = cliente != null && cliente.idEjecutivoCuenta.GetValueOrDefault() > 0
                ? cliente.idEjecutivoCuenta.Value
                : venta.idEjecutivoCuenta.GetValueOrDefault();
            var ejecutivo = ejecutivoId > 0
                ? db.Usuario.FirstOrDefault(u => u.usu_secuencial == ejecutivoId
                    && u.usu_estado == "A" && (u.tipoUsuario == 5 || u.tipoUsuario == 8))
                : null;

            return new DestinoPreanalisisInfo
            {
                Departamento = "SERVICIO_CLIENTE",
                ReceptorComercialId = 0,
                EtiquetaDestino = ejecutivo != null
                    ? "Servicio al Cliente (" + motivoOficina + ") — Ejecutivo: " + ejecutivo.usu_nombre
                    : "Servicio al Cliente (" + motivoOficina + ")"
            };
        }

        private static string DescribirCambioValores(decimal? recAnterior, decimal recNuevo, decimal? honAnterior, decimal honNuevo)
        {
            var partes = new List<string>();
            if (recAnterior != recNuevo)
                partes.Add("Valor recuperable confirmado: USD " + recNuevo.ToString("N2") + ".");
            if (honAnterior != honNuevo)
                partes.Add("Honorarios del servicio: USD " + honNuevo.ToString("N2") + ".");
            return partes.Count == 0 ? string.Empty : " " + string.Join(" ", partes);
        }

        private static void ValidarNoEsGrupo1SinPreanalisis(Datos.GTCLIENTESSERVICIOS venta, Orden orden)
        {
            if (orden != null && orden.ServicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                && (orden.Grupo == 1
                    || string.Equals(orden.Estado, OrdenesDevolucionesService.EstadoProcesar, StringComparison.OrdinalIgnoreCase)
                    || (venta != null && string.Equals((venta.condicionesPago ?? "").Trim(), "2", StringComparison.OrdinalIgnoreCase))))
            {
                throw new InvalidOperationException("Los clientes antiguos de Tercera Edad (Grupo 1 / venta a crédito) no pasan por Preanálisis; se gestionan directamente en Órdenes Aceptadas / Análisis.");
            }
        }

        internal static string DescribirNombreMesFiscal(int mes)
        {
            if (mes < 1 || mes > 12) return string.Empty;
            return CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes).ToUpperInvariant();
        }

        internal static void ValidarYConstruirPeriodoRetencionIva(int servicioId, string anioInicio, string mesInicio, string anioHasta, string mesHasta,
            out int anioDesdeNum, out int mesDesdeNum, out int anioHastaNum, out int mesHastaNum, out DateTime fechaDesde, out DateTime fechaHasta)
        {
            if (!OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId))
                throw new InvalidOperationException("La validación de período fiscal por rango aplica únicamente a los servicios 66 y 67.");

            string a1 = (anioInicio ?? string.Empty).Trim();
            string m1 = (mesInicio ?? string.Empty).Trim();
            string a2 = (anioHasta ?? string.Empty).Trim();
            string m2 = (mesHasta ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(a1) || string.IsNullOrEmpty(m1) || string.IsNullOrEmpty(a2) || string.IsNullOrEmpty(m2))
                throw new InvalidOperationException("El período fiscal del preanálisis es obligatorio (año y mes inicial y final) antes de enviar a Análisis/Comercial.");

            if (!int.TryParse(a1, out anioDesdeNum) || anioDesdeNum < 2000 || anioDesdeNum > 2100)
                throw new InvalidOperationException("El año inicial del período fiscal no es válido.");
            if (!int.TryParse(a2, out anioHastaNum) || anioHastaNum < 2000 || anioHastaNum > 2100)
                throw new InvalidOperationException("El año final del período fiscal no es válido.");

            mesDesdeNum = OrdenesDevolucionesService.NumeroMes(m1);
            mesHastaNum = OrdenesDevolucionesService.NumeroMes(m2);
            if (mesDesdeNum < 1 || mesDesdeNum > 12 || mesHastaNum < 1 || mesHastaNum > 12)
                throw new InvalidOperationException("Seleccione meses válidos (Enero a Diciembre) para el período inicial y final.");

            fechaDesde = new DateTime(anioDesdeNum, mesDesdeNum, 1);
            fechaHasta = new DateTime(anioHastaNum, mesHastaNum, DateTime.DaysInMonth(anioHastaNum, mesHastaNum));
            if (fechaDesde > fechaHasta)
                throw new InvalidOperationException("El período fiscal inicial no puede ser posterior al período fiscal final.");
        }

        internal static void ValidarCoherenciaPeriodoYPeriodicidad(int servicioId, int? periodicidadId, DateTime fechaDesde, DateTime fechaHasta, out string detalleSemestre)
        {
            detalleSemestre = string.Empty;
            if (!OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId))
                return;

            if (fechaDesde.Year <= 1900 || fechaHasta.Year <= 1900 || fechaDesde > fechaHasta)
                throw new InvalidOperationException("El período fiscal registrado en el preanálisis no es válido.");

            int p = periodicidadId.GetValueOrDefault();
            if (p != 4 && p != 6 && p != 7)
                throw new InvalidOperationException("Seleccione una periodicidad permitida para la venta definitiva (Anual, Semestral u Ocasional).");

            int totalMeses = (fechaHasta.Year - fechaDesde.Year) * 12 + (fechaHasta.Month - fechaDesde.Month) + 1;
            string rangoTexto = string.Format("{0} {1} a {2} {3}",
                DescribirNombreMesFiscal(fechaDesde.Month), fechaDesde.Year,
                DescribirNombreMesFiscal(fechaHasta.Month), fechaHasta.Year);

            if (p == 7) // ANUAL
            {
                if (!(fechaDesde.Year == fechaHasta.Year && fechaDesde.Month == 1 && fechaHasta.Month == 12 && totalMeses == 12))
                    throw new InvalidOperationException("La periodicidad ANUAL es incompatible con el período fiscal registrado (" + rangoTexto + "). Para período anual debe corresponder de ENERO a DICIEMBRE del mismo año; seleccione SEMESTRAL u OCASIONAL según el rango.");
                detalleSemestre = "Período anual completo (ENERO a DICIEMBRE " + fechaDesde.Year + ")";
            }
            else if (p == 6) // SEMESTRAL
            {
                if (totalMeses != 6)
                    throw new InvalidOperationException("La periodicidad SEMESTRAL requiere exactamente seis meses consecutivos. El período fiscal del preanálisis (" + rangoTexto + ") comprende " + totalMeses + " meses; seleccione ANUAL u OCASIONAL según corresponda.");
                if (fechaDesde.Year == fechaHasta.Year && fechaDesde.Month == 1 && fechaHasta.Month == 6)
                    detalleSemestre = "1er Semestre (" + fechaDesde.Year + ": ENERO a JUNIO)";
                else if (fechaDesde.Year == fechaHasta.Year && fechaDesde.Month == 7 && fechaHasta.Month == 12)
                    detalleSemestre = "2do Semestre (" + fechaDesde.Year + ": JULIO a DICIEMBRE)";
                else
                    detalleSemestre = "Semestral · 6 meses consecutivos (" + rangoTexto + ")";
            }
            else
            {
                detalleSemestre = "Período ocasional (" + rangoTexto + ", " + totalMeses + (totalMeses == 1 ? " mes)" : " meses)");
            }
        }

        internal static void GuardarPreanalisis(int ventaId, decimal importe, string observacion, string evidencia, int usuario, string destino,
            string anioInicioPre = null, string mesInicioPre = null, string anioHastaPre = null, string mesHastaPre = null)
        {
            Importe(importe.ToString(CultureInfo.InvariantCulture), true);
            bool enviar = destino != null;
            if (enviar)
            {
                var destinoInfo = ResolverDestinoPreanalisis(ventaId);
                string mensaje = "Valor recuperable estimado: USD " + importe.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                    + ". " + (observacion ?? "").Trim();
                Transferir(ventaId, destinoInfo.Departamento, mensaje, usuario, (db, venta) =>
                {
                    Autorizar(db, venta, usuario, "ANALISIS");
                    var orden = Cargar(db, ventaId);
                    ValidarNoEsGrupo1SinPreanalisis(venta, orden);
                    ExigirEtapa(orden, "EN_ANALISIS");

                    string obsPeriodo = string.Empty;
                    if (OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId))
                    {
                        int a1, m1, a2, m2;
                        DateTime fDesde, fHasta;
                        ValidarYConstruirPeriodoRetencionIva(orden.ServicioId, anioInicioPre, mesInicioPre, anioHastaPre, mesHastaPre,
                            out a1, out m1, out a2, out m2, out fDesde, out fHasta);
                        venta.anio = a1.ToString(CultureInfo.InvariantCulture);
                        venta.mes = DescribirNombreMesFiscal(m1);
                        venta.anioHasta = a2.ToString(CultureInfo.InvariantCulture);
                        venta.mesHasta = DescribirNombreMesFiscal(m2);
                        orden.FechaDesde = fDesde;
                        orden.FechaHasta = fHasta;
                        db.Database.ExecuteSqlCommand(
                            "UPDATE dbo.GTORDENESDEVOLUCIONES SET FechaDesde=@desde,FechaHasta=@hasta,FechaActualizacion=GETDATE(),ActualizadoPor=@usr WHERE Id=@orden;",
                            new SqlParameter("@desde", fDesde.Date),
                            new SqlParameter("@hasta", fHasta.Date),
                            new SqlParameter("@usr", usuario),
                            new SqlParameter("@orden", orden.Id));
                        obsPeriodo = " · Período fiscal confirmado: " + venta.mes + " " + venta.anio + " a " + venta.mesHasta + " " + venta.anioHasta;
                    }

                    decimal? honorarios = null;
                    if (OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId))
                    {
                        var servicio = db.GTSERVICIOS.Single(s => s.idServicio == orden.ServicioId);
                        var propuesta = CalcularPropuestaReclamo(db, servicio, importe, venta.porcentajeIva ?? 15m);
                        honorarios = propuesta.Total;
                        venta.TasaDevolucion = propuesta.Tasa;
                        venta.porcentajeIva = propuesta.PorcentajeIva;
                    }
                    string obs = (observacion ?? "").Trim() + obsPeriodo + DescribirCambioValores(orden.ValorRecuperable, importe,
                        orden.ValorServicioPropuesto, honorarios ?? orden.ValorServicioPropuesto ?? 0m);
                    Guardar(db, venta, orden, "PENDIENTE_ACEPTACION", destinoInfo.Departamento, null, importe, honorarios, obs, evidencia, usuario);
                }, destinoInfo.ReceptorComercialId);
                return;
            }
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                ValidarNoEsGrupo1SinPreanalisis(venta, orden);
                ExigirEtapa(orden, "EN_ANALISIS");

                string obsPeriodo = string.Empty;
                if (OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId)
                    && (!string.IsNullOrWhiteSpace(anioInicioPre) || !string.IsNullOrWhiteSpace(mesInicioPre)
                        || !string.IsNullOrWhiteSpace(anioHastaPre) || !string.IsNullOrWhiteSpace(mesHastaPre)))
                {
                    int a1, m1, a2, m2;
                    DateTime fDesde, fHasta;
                    ValidarYConstruirPeriodoRetencionIva(orden.ServicioId, anioInicioPre, mesInicioPre, anioHastaPre, mesHastaPre,
                        out a1, out m1, out a2, out m2, out fDesde, out fHasta);
                    venta.anio = a1.ToString(CultureInfo.InvariantCulture);
                    venta.mes = DescribirNombreMesFiscal(m1);
                    venta.anioHasta = a2.ToString(CultureInfo.InvariantCulture);
                    venta.mesHasta = DescribirNombreMesFiscal(m2);
                    orden.FechaDesde = fDesde;
                    orden.FechaHasta = fHasta;
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.GTORDENESDEVOLUCIONES SET FechaDesde=@desde,FechaHasta=@hasta,FechaActualizacion=GETDATE(),ActualizadoPor=@usr WHERE Id=@orden;",
                        new SqlParameter("@desde", fDesde.Date),
                        new SqlParameter("@hasta", fHasta.Date),
                        new SqlParameter("@usr", usuario),
                        new SqlParameter("@orden", orden.Id));
                    obsPeriodo = " · Período fiscal guardado: " + venta.mes + " " + venta.anio + " a " + venta.mesHasta + " " + venta.anioHasta;
                }

                string obs = (observacion ?? "").Trim() + obsPeriodo + DescribirCambioValores(orden.ValorRecuperable, importe, orden.ValorServicioPropuesto, orden.ValorServicioPropuesto ?? 0m);
                Guardar(db, venta, orden, "EN_ANALISIS", "ANALISIS", null, importe, null, obs, evidencia, usuario);
                tx.Commit();
            }
        }

        internal static void GuardarPreanalisisConCalculo(int ventaId, decimal valorSolicitado, decimal valorRecuperable,
            decimal tasa, decimal descuentoPct, decimal cargoExtra, decimal ivaPct, int colaboradorTasa9Id,
            string observacion, string evidencia, int usuario, bool enviarADestino)
        {
            if (enviarADestino && valorRecuperable <= 0m)
                throw new InvalidOperationException("Ingrese un valor recuperable mayor a cero antes de enviar el preanálisis.");
            if (valorRecuperable < 0m)
                throw new InvalidOperationException("El valor recuperable no puede ser negativo.");
            if (valorSolicitado < 0m)
                throw new InvalidOperationException("El valor solicitado no puede ser negativo.");
            if (tasa != 10m && tasa != 9m)
                throw new InvalidOperationException("La tasa para este servicio debe ser 10% o 9% con autorización.");
            if (tasa == 9m && colaboradorTasa9Id <= 0)
            {
                using (var chk = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var ventaActual = chk.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId);
                    if (ventaActual == null || ventaActual.TasaDevolucion.GetValueOrDefault() != 9m)
                        throw new InvalidOperationException("Seleccione el colaborador que autoriza aplicar la tasa del 9%.");
                }
            }

            var resumen = CalcularResumenDevolucion(valorRecuperable, tasa, descuentoPct, cargoExtra, ivaPct);
            if (enviarADestino && resumen.Total <= 0m)
                throw new InvalidOperationException("El total de honorarios calculado debe ser mayor a cero.");

            Action<Datos.DB_9AE444_facturacionAvEntities, Datos.GTCLIENTESSERVICIOS, Orden, string, string> persistir = (db, venta, orden, etapaDestino, areaDestino) =>
            {
                ValidarNoEsGrupo1SinPreanalisis(venta, orden);
                if (!OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(orden.ServicioId))
                    throw new InvalidOperationException("Este cálculo aplica únicamente a los servicios 60 y 61.");
                decimal recPrev = orden.ValorRecuperable.GetValueOrDefault();
                decimal honPrev = orden.ValorServicioPropuesto.GetValueOrDefault();
                venta.valorReclamo = valorSolicitado > 0m ? valorSolicitado : resumen.ValorRecuperable;
                venta.TasaDevolucion = resumen.Tasa;
                venta.valor = resumen.PrecioBase;
                venta.rebaja = resumen.DescuentoPorcentaje.ToString(CultureInfo.InvariantCulture);
                venta.cargoExtra = resumen.CargoExtra;
                venta.porcentajeIva = resumen.PorcentajeIva;
                venta.iva = resumen.ValorIva;
                venta.total = resumen.Total;
                if (tasa == 9m && colaboradorTasa9Id > 0)
                {
                    string cliNombre = db.CLIENTES.Where(c => c.codCliente == venta.idCliente).Select(c => c.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    new Clases.sqlMetodos().mensaje(venta.sec,
                        "Solicitud de autorización para aplicar tasa del 9% en devolución de IVA. Cliente: " + cliNombre,
                        usuario, colaboradorTasa9Id, "PENDIENTE", "VENTAS");
                }
                string obs = (observacion ?? string.Empty).Trim() + DescribirCambioValores(recPrev > 0m ? (decimal?)recPrev : orden.ValorRecuperable, resumen.ValorRecuperable, honPrev > 0m ? (decimal?)honPrev : orden.ValorServicioPropuesto, resumen.Total);
                Guardar(db, venta, orden, etapaDestino, areaDestino, null, resumen.ValorRecuperable, resumen.Total, obs, evidencia, usuario);
            };

            if (enviarADestino)
            {
                var destinoInfo = ResolverDestinoPreanalisis(ventaId);
                string mensaje = "Preanálisis confirmado. Valor recuperable confirmado: USD " + resumen.ValorRecuperable.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                    + ". Honorarios del servicio: USD " + resumen.Total.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                    + ". " + (observacion ?? string.Empty).Trim();
                Transferir(ventaId, destinoInfo.Departamento, mensaje, usuario, (db, venta) =>
                {
                    var orden = Cargar(db, ventaId);
                    ExigirEtapa(orden, "EN_ANALISIS");
                    persistir(db, venta, orden, "PENDIENTE_ACEPTACION", destinoInfo.Departamento);
                }, destinoInfo.ReceptorComercialId);
                return;
            }

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                ExigirEtapa(orden, "EN_ANALISIS");
                persistir(db, venta, orden, "EN_ANALISIS", "ANALISIS");
                tx.Commit();
            }
        }

        internal static void GuardarCalculoAnalisis(int ventaId, decimal valorSolicitado, decimal valorRecuperable,
            decimal tasa, decimal descuentoPct, decimal cargoExtra, decimal ivaPct, int colaboradorTasa9Id,
            string observacion, string evidencia, int usuario)
        {
            if (valorRecuperable <= 0m)
                throw new InvalidOperationException("El valor recuperable debe ser mayor a cero.");
            if (valorSolicitado < 0m)
                throw new InvalidOperationException("El valor solicitado no puede ser negativo.");
            if (tasa != 10m && tasa != 9m)
                throw new InvalidOperationException("La tasa para este servicio debe ser 10% o 9% con autorización.");

            var resumen = CalcularResumenDevolucion(valorRecuperable, tasa, descuentoPct, cargoExtra, ivaPct);
            if (resumen.Total <= 0m)
                throw new InvalidOperationException("El total de honorarios calculado debe ser mayor a cero.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                ExigirEtapa(orden, "ORDENES_ACEPTADAS");
                if (!OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(orden.ServicioId))
                    throw new InvalidOperationException("Este cálculo en Análisis aplica a los servicios 60 y 61.");
                if (orden.ServicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId && orden.Grupo == 1 && PagoConfirmado(db, venta) > 0m)
                    throw new InvalidOperationException("La orden ya tiene pagos confirmados. No se pueden modificar los importes.");
                if (tasa == 9m && colaboradorTasa9Id <= 0 && venta.TasaDevolucion.GetValueOrDefault() != 9m)
                    throw new InvalidOperationException("Seleccione el colaborador que autoriza aplicar la tasa del 9%.");

                decimal? recPrev = orden.ValorRecuperable;
                decimal? honPrev = orden.ValorServicioPropuesto;
                venta.valorReclamo = valorSolicitado > 0m ? valorSolicitado : resumen.ValorRecuperable;
                venta.TasaDevolucion = resumen.Tasa;
                venta.valor = resumen.PrecioBase;
                venta.rebaja = resumen.DescuentoPorcentaje.ToString(CultureInfo.InvariantCulture);
                venta.cargoExtra = resumen.CargoExtra;
                venta.porcentajeIva = resumen.PorcentajeIva;
                venta.iva = resumen.ValorIva;
                venta.total = resumen.Total;

                if (tasa == 9m && colaboradorTasa9Id > 0)
                {
                    string cliNombre = db.CLIENTES.Where(c => c.codCliente == venta.idCliente).Select(c => c.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    new Clases.sqlMetodos().mensaje(venta.sec,
                        "Solicitud de autorización para aplicar tasa del 9% en devolución de IVA. Cliente: " + cliNombre,
                        usuario, colaboradorTasa9Id, "PENDIENTE", "VENTAS");
                }

                string obs = (string.IsNullOrWhiteSpace(observacion) ? "Valor a recuperar y honorarios determinados en Análisis." : observacion.Trim())
                    + DescribirCambioValores(recPrev, resumen.ValorRecuperable, honPrev, resumen.Total);
                Guardar(db, venta, orden, "ORDENES_ACEPTADAS", "ANALISIS", "ACEPTADA", resumen.ValorRecuperable, resumen.Total, obs, evidencia, usuario);

                db.Database.ExecuteSqlCommand(@"
                    UPDATE dbo.AnalisisOportunidadTramite
                       SET ValorSolicitado = @rec, Tasa = @tasa, FechaActualizacion = GETDATE()
                     WHERE VentaId = @venta;",
                    new SqlParameter("@rec", resumen.ValorRecuperable),
                    new SqlParameter("@tasa", resumen.Tasa),
                    new SqlParameter("@venta", ventaId));

                tx.Commit();
            }
        }

        internal static void SolicitarRecalculoPreanalisis(int ventaId, string motivo, int usuario, string area)
        {
            if (area != "COMERCIAL" && area != "SERVICIO_CLIENTE")
                throw new InvalidOperationException("Solo Comercial o Servicio al Cliente pueden solicitar recálculo.");
            motivo = (motivo ?? string.Empty).Trim();
            if (motivo.Length == 0 || motivo.Length > 500)
                throw new InvalidOperationException("Ingrese un motivo de recálculo de hasta 500 caracteres.");

            Transferir(ventaId, "ANALISIS", "Solicitud de recálculo desde " + (area == "COMERCIAL" ? "Comercial" : "Servicio al Cliente") + ": " + motivo, usuario, (db, venta) =>
            {
                Autorizar(db, venta, usuario, area);
                var orden = Cargar(db, ventaId);
                if (orden.ServicioId != OrdenesDevolucionesService.ServicioIvaTerceraEdadId || orden.Grupo != 2
                    || orden.Departamento != area || (orden.Etapa != "PENDIENTE_ACEPTACION" && orden.Etapa != "RECHAZADA"))
                    throw new InvalidOperationException("La orden no está disponible para solicitar recálculo.");
                venta.asignacionUsuario = orden.ResponsableAnalisisId;
                Guardar(db, venta, orden, "EN_ANALISIS", "ANALISIS", null, null, null, "Recálculo solicitado: " + motivo, null, usuario);
            });
        }

        internal static string Decidir(int ventaId, string decision, decimal importe, string observacion, string evidencia, int usuario, string area)
        {
            return DecidirConPago(ventaId, decision, importe, observacion, evidencia, usuario, area, null);
        }

        internal static string DecidirConPago(int ventaId, string decision, decimal importe, string observacion, string evidencia,
            int usuario, string area, DatosPagoClienteOrden pago)
        {
            if (decision != "ACEPTADA" && decision != "RECHAZADA" && decision != "PENDIENTE" && decision != "PENDIENTE_CONTACTO")
                throw new InvalidOperationException("Selecciona una respuesta válida del cliente antes de guardar.");
            if (area != "COMERCIAL" && area != "SERVICIO_CLIENTE") throw new InvalidOperationException("Esta decisiÃ³n corresponde a Comercial o Servicio al Cliente.");
            if (pago != null && decision != "ACEPTADA")
                throw new InvalidOperationException("Para registrar un pago del cliente, la respuesta debe ser ACEPTADA.");

            bool requiereArrastre;
            bool requiereCobroPrevio;
            bool esIvaEspecial;
            bool esReclamoEnPreanalisis;
            int ventaServicioId;
            decimal importeEfectivo = importe;
            using (var consulta = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = consulta.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == ventaId);
                Autorizar(consulta, venta, usuario, area);
                var orden = Cargar(consulta, ventaId);
                esIvaEspecial = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(orden.ServicioId);
                ventaServicioId = orden.ServicioId;
                esReclamoEnPreanalisis = OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId)
                    && orden.Estado == OrdenesDevolucionesService.EstadoPreanalisis;
                requiereArrastre = ArrastreIvaRepository.EsServicioAutorizado(orden.ServicioId);
                requiereCobroPrevio = RequiereCobroPrevio(orden.ServicioId, orden.Grupo);
                if (esIvaEspecial)
                {
                    importeEfectivo = orden.ValorServicioPropuesto ?? venta.total ?? 0m;
                    if (importeEfectivo <= 0m)
                        throw new InvalidOperationException("Los honorarios del servicio aún no están confirmados desde Preanálisis. Solicite recálculo a Análisis.");
                }
            }
            if (!esIvaEspecial && !esReclamoEnPreanalisis)
                Importe(importeEfectivo.ToString(CultureInfo.InvariantCulture), false);
            else if (esReclamoEnPreanalisis && importeEfectivo < 0m)
                Importe(importeEfectivo.ToString(CultureInfo.InvariantCulture), true);

            if (pago != null)
            {
                if (!requiereCobroPrevio)
                    throw new InvalidOperationException("Este servicio no admite cobro previo desde Comercial o Servicio al Cliente.");
                if (pago.MontoPagado <= 0m)
                    throw new InvalidOperationException("El monto transferido por el cliente debe ser mayor a cero.");
                if (string.IsNullOrWhiteSpace(pago.MetodoPago))
                    throw new InvalidOperationException("Seleccione el método de pago.");
                if (string.Equals(pago.MetodoPago.Trim(), "TRANSFERENCIA", StringComparison.OrdinalIgnoreCase)
                    && string.IsNullOrWhiteSpace(pago.RutaArchivo))
                    throw new InvalidOperationException("El archivo del comprobante (imagen) es obligatorio para pagos por transferencia.");
            }

            Action<Datos.DB_9AE444_facturacionAvEntities, Datos.GTCLIENTESSERVICIOS> guardarDecision = (db, venta) =>
            {
                Autorizar(db, venta, usuario, area);
                var orden = Cargar(db, ventaId);
                if (orden.Departamento != area || (orden.Etapa != "PENDIENTE_ACEPTACION" && orden.Etapa != "RECHAZADA" && orden.Etapa != "ACEPTADA"))
                    throw new InvalidOperationException("La orden ya no estÃ¡ disponible para registrar la respuesta del cliente.");
                decimal rec = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                    ? orden.ValorRecuperable.Value
                    : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                        ? venta.valorReclamo.Value
                        : (orden.ValorSaldoFavorEstimado ?? 0m));
                decimal honGuardar = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(orden.ServicioId)
                    ? (orden.ValorServicioPropuesto ?? venta.total ?? importeEfectivo)
                    : importeEfectivo;
                if (decision == "ACEPTADA" && orden.ServicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId && orden.Grupo == 2
                    && (rec <= 0m || honGuardar <= 0m || venta.total.GetValueOrDefault() != honGuardar))
                    throw new InvalidOperationException("Los importes del preanálisis están incompletos. Solicite un recálculo.");
                Guardar(db, venta, orden, decision, area, decision, rec > 0 ? (decimal?)rec : null, honGuardar, observacion, evidencia, usuario);
            };
            if (decision == "ACEPTADA")
            {
                if (requiereCobroPrevio)
                {
                    Transferir(ventaId, "COBRANZA", "Propuesta y valor a recuperar aceptados por el cliente. Gestión de cobro previo al paso 3 de Análisis. " + observacion, usuario, (db, venta) =>
                    {
                        guardarDecision(db, venta);
                        var orden = Cargar(db, ventaId);
                        decimal recuperable = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                            ? orden.ValorRecuperable.Value
                            : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                                ? venta.valorReclamo.Value
                                : (orden.ValorSaldoFavorEstimado ?? 0m));
                        decimal honorarios = OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(orden.ServicioId)
                            ? (orden.ValorServicioPropuesto ?? venta.total ?? importeEfectivo)
                            : (importeEfectivo > 0 ? importeEfectivo : (orden.ValorServicioPropuesto ?? venta.total ?? 0m));

                        if (recuperable > 0m && (!venta.valorReclamo.HasValue || venta.valorReclamo.Value <= 0m))
                            venta.valorReclamo = recuperable;
                        if (honorarios > 0m && (!venta.total.HasValue || venta.total.Value <= 0m))
                            venta.total = honorarios;

                        Guardar(db, venta, orden, "EN_COBRANZA", "COBRANZA", "ACEPTADA",
                            recuperable > 0 ? (decimal?)recuperable : null,
                            honorarios > 0 ? (decimal?)honorarios : null,
                            "Aceptación del cliente: enviada a Cobranza previo al paso 3 de Órdenes Devoluciones.", evidencia, usuario);
                        db.SaveChanges();
                        CrearCarterasAceptadas(db, ventaId, usuario);

                        if (pago != null)
                        {
                            int idDocumentoCartera = db.Database.SqlQuery<int>(@"
                                SELECT TOP 1 IdDocumentoCartera
                                FROM dbo.CobranzaDocumento WITH (UPDLOCK, HOLDLOCK)
                                WHERE OrigenDocumento = 'GTCLIENTESSERVICIOS'
                                  AND IdOrigen = @venta
                                  AND IdCliente = @cliente
                                ORDER BY IdDocumentoCartera DESC;",
                                new SqlParameter("@venta", ventaId),
                                new SqlParameter("@cliente", venta.idCliente.GetValueOrDefault())).FirstOrDefault();

                            if (idDocumentoCartera <= 0)
                                throw new InvalidOperationException("No se pudo localizar ni crear el documento de cartera en Cobranza para registrar el pago.");

                            db.Database.ExecuteSqlCommand(@"
                                UPDATE dbo.CobranzaDocumento
                                   SET Activo = CASE WHEN SaldoPendiente > 0 THEN 1 ELSE Activo END,
                                       FechaActualizacion = GETDATE(),
                                       UsuarioActualizacion = @usuario
                                 WHERE IdDocumentoCartera = @doc;",
                                new SqlParameter("@doc", idDocumentoCartera),
                                new SqlParameter("@usuario", usuario));

                            var cn = (SqlConnection)db.Database.Connection;
                            var sqlTx = (SqlTransaction)db.Database.CurrentTransaction.UnderlyingTransaction;
                            new Clases.CobranzaDataAccess().RegistrarPagoStandByEnTransaccion(cn, sqlTx, new Clases.CobranzaPagoInput
                            {
                                IdCliente = venta.idCliente.GetValueOrDefault(),
                                IdDocumentoCartera = idDocumentoCartera,
                                FechaPago = pago.FechaPago,
                                MontoPagado = pago.MontoPagado,
                                MetodoPago = pago.MetodoPago.Trim(),
                                Referencia = (pago.Referencia ?? string.Empty).Trim(),
                                Observacion = (pago.Observacion ?? string.Empty).Trim(),
                                UsuarioRegistro = usuario,
                                NombreArchivo = pago.NombreArchivo,
                                RutaArchivo = pago.RutaArchivo,
                                TipoArchivo = pago.TipoArchivo,
                                TamanoBytes = pago.TamanoBytes
                            });

                            string detallePago = "Pago registrado para validación en Cobranza (STAND_BY): $"
                                + pago.MontoPagado.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                                + " · Método: " + pago.MetodoPago.Trim()
                                + (string.IsNullOrWhiteSpace(pago.Referencia) ? string.Empty : " · Ref: " + pago.Referencia.Trim());
                            Guardar(db, venta, orden, "EN_COBRANZA", "COBRANZA", "ACEPTADA",
                                null, null, detallePago, null, usuario);
                        }
                    });
                    return "COBRANZA";
                }
                if (esReclamoEnPreanalisis)
                {
                    if (PropuestaComercialRetencionIvaService.EsServicioAplicable(ventaServicioId)
                        && !PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaId))
                        throw new InvalidOperationException("Debe generar y almacenar la propuesta comercial en Cliente 360 antes de registrar la aceptación del cliente.");

                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                        Autorizar(db, venta, usuario, area);
                        var orden = Cargar(db, ventaId);
                        if (orden.Departamento != area || (orden.Etapa != "PENDIENTE_ACEPTACION" && orden.Etapa != "RECHAZADA" && orden.Etapa != "ACEPTADA"))
                            throw new InvalidOperationException("La orden ya no está disponible para registrar la respuesta del cliente.");
                        if (OrdenesDevolucionesService.EsServicioRentaId(orden.ServicioId) && orden.ValorRecuperable.GetValueOrDefault() <= 0m)
                            throw new InvalidOperationException("Análisis debe registrar un valor recuperable mayor a cero para aceptar el reclamo.");
                        decimal rec = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                            ? orden.ValorRecuperable.Value
                            : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                                ? venta.valorReclamo.Value
                                : (orden.ValorSaldoFavorEstimado ?? 0m));
                        decimal? honPropuesto = importeEfectivo > 0m ? (decimal?)importeEfectivo : orden.ValorServicioPropuesto;
                        if (honPropuesto.GetValueOrDefault() <= 0m)
                            throw new InvalidOperationException("El total propuesto debe ser mayor a cero. Revise el valor recuperable con Análisis.");
                        string obsAceptada = string.IsNullOrWhiteSpace(observacion)
                            ? "Propuesta aceptada por el cliente. Habilitada para registro de venta definitiva en Venta Devoluciones."
                            : observacion;
                        Guardar(db, venta, orden, "ACEPTADA", area, "ACEPTADA",
                            rec > 0m ? (decimal?)rec : null, honPropuesto, obsAceptada, evidencia, usuario);
                        tx.Commit();
                    }
                    return area;
                }
                Transferir(ventaId, "ANALISIS", "Propuesta aceptada por el cliente. Continúe el análisis del servicio. " + observacion, usuario, (db, venta) =>
                {
                    guardarDecision(db, venta);
                    var orden = Cargar(db, ventaId);
                    db.Database.ExecuteSqlCommand("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR',FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden",
                        new SqlParameter("@orden", orden.Id), new SqlParameter("@usuario", usuario));
                    venta.asignacionUsuario = orden.ResponsableAnalisisId;
                    PrepararOportunidad(db, venta, usuario);

                    decimal recuperable = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                        ? orden.ValorRecuperable.Value
                        : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                            ? venta.valorReclamo.Value
                            : (orden.ValorSaldoFavorEstimado ?? 0m));
                    decimal honorarios = importeEfectivo > 0 ? importeEfectivo : (orden.ValorServicioPropuesto ?? venta.total ?? 0m);

                    if (recuperable > 0m && (!venta.valorReclamo.HasValue || venta.valorReclamo.Value <= 0m))
                        venta.valorReclamo = recuperable;
                    if (honorarios > 0m && (!venta.total.HasValue || venta.total.Value <= 0m))
                        venta.total = honorarios;

                    bool requiereFlujo = requiereArrastre || OrdenesDevolucionesService.EsReclamoRentaId(orden.ServicioId);
                    Guardar(db, venta, orden, requiereFlujo ? "ACEPTADA" : "ORDENES_ACEPTADAS", "ANALISIS", "ACEPTADA",
                        recuperable > 0 ? (decimal?)recuperable : null,
                        honorarios > 0 ? (decimal?)honorarios : null,
                        requiereArrastre ? "Aceptación del cliente: enviada a Flujo para análisis de arrastre (pasos 1 al 9)."
                            : (OrdenesDevolucionesService.EsReclamoRentaId(orden.ServicioId)
                                ? "Aceptación del cliente: enviada a Flujo para análisis de Renta."
                                : "Aceptación del cliente: enviada a Trámite SRI (Órdenes Aceptadas)."), evidencia, usuario);
                });
                return requiereArrastre || OrdenesDevolucionesService.EsReclamoRentaId(ventaServicioId) ? "FLUJO" : "ANALISIS";
            }
            if (decision == "PENDIENTE" || decision == "PENDIENTE_CONTACTO")
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                using (var tx = db.Database.BeginTransaction())
                {
                    var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                    Autorizar(db, venta, usuario, area);
                    var orden = Cargar(db, ventaId);
                    if (orden.Departamento != area || (orden.Etapa != "PENDIENTE_ACEPTACION" && orden.Etapa != "RECHAZADA" && orden.Etapa != "ACEPTADA"))
                        throw new InvalidOperationException("La orden ya no estÃ¡ disponible para registrar la respuesta del cliente.");
                    decimal rec = (orden.ValorRecuperable.HasValue && orden.ValorRecuperable.Value > 0)
                        ? orden.ValorRecuperable.Value
                        : ((venta.valorReclamo.HasValue && venta.valorReclamo.Value > 0)
                            ? venta.valorReclamo.Value
                            : (orden.ValorSaldoFavorEstimado ?? 0m));
                    decimal honPend = esIvaEspecial ? (orden.ValorServicioPropuesto ?? venta.total ?? importeEfectivo) : importeEfectivo;
                    Guardar(db, venta, orden, "PENDIENTE_ACEPTACION", area, "PENDIENTE", rec > 0 ? (decimal?)rec : null, honPend, observacion, evidencia, usuario);
                    tx.Commit();
                }
                return area;
            }
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                guardarDecision(db, venta);
                tx.Commit();
            }
            return area;
        }

        internal static void EnviarACobranza(int ventaId, int usuario, string area)
        {
            Transferir(ventaId, "COBRANZA", "Propuesta aceptada por el cliente. Gestión de cobro.", usuario, (db, venta) =>
            {
                var orden = Cargar(db, ventaId);
                ExigirEtapa(orden, "ACEPTADA");
                if (orden.Departamento != area || (area != "COMERCIAL" && area != "SERVICIO_CLIENTE"))
                    throw new InvalidOperationException("La orden corresponde a otro departamento.");
                if (!orden.ValorServicioPropuesto.HasValue || orden.ValorServicioPropuesto <= 0)
                    throw new InvalidOperationException("Defina el valor a cobrar antes de enviarla.");
                DevolucionLiquidacionService.ExigirVentaSinRetencion((SqlConnection)db.Database.Connection,
                    (SqlTransaction)db.Database.CurrentTransaction.UnderlyingTransaction, ventaId);
                Guardar(db, venta, orden, "EN_COBRANZA", "COBRANZA", "ACEPTADA", null, null, "Propuesta aceptada enviada a Cobranza.", null, usuario);
            });
        }

        /// <summary>
        /// EnvÃ­a la orden a AnÃ¡lisis previa validaciÃ³n de los requisitos del expediente documental (Fase 3).
        /// </summary>
        public static void EnviarAAnalisisConValidacion(int ventaId, int usuario, string area)
        {
            EnviarAAnalisis(ventaId, usuario, area);
        }

        private static void EnviarAAnalisis(int ventaId, int usuario, string area)
        {
            using (var chk = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ordenPreCheck = Cargar(chk, ventaId);
                if (OrdenesDevolucionesService.EsServicioReclamoId(ordenPreCheck.ServicioId))
                {
                    var estadoTarifaPre = CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(
                        chk, ordenPreCheck.ServicioId, ventaId, ordenPreCheck.ValorRecuperable ?? 0m);
                    if (estadoTarifaPre.TieneSolicitudPendiente)
                        throw new InvalidOperationException("Existe una solicitud de cambio de tarifa pendiente de autorización. No se puede enviar la orden a Análisis hasta que sea resuelta.");
                    if (estadoTarifaPre.TieneContrapropuestaPendiente)
                        throw new InvalidOperationException("Existe una contrapropuesta de tarifa pendiente de respuesta del cliente. No se puede enviar la orden a Análisis.");
                    if (estadoTarifaPre.EstaCerradaSinVenta)
                        throw new InvalidOperationException("La oportunidad fue cerrada sin venta por tarifa. No se puede enviar la orden a Análisis.");
                }
            }
            Transferir(ventaId, "ANALISIS", "Envío manual de orden autorizada a Análisis.", usuario, (db, venta) =>
            {
                var orden = Cargar(db, ventaId);
                if (OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId)
                    && orden.Estado == OrdenesDevolucionesService.EstadoPreanalisis)
                    throw new InvalidOperationException("Registre primero la venta definitiva en Venta Devoluciones (botón Gestionar) antes de enviar a Análisis.");
                bool desdeCobranza = orden.Etapa == "EN_COBRANZA" && area == "COBRANZA";
                bool desdeAceptacion = orden.Etapa == "ACEPTADA" && (area == "COMERCIAL" || area == "SERVICIO_CLIENTE");
                bool desdePreanalisis = (orden.Etapa == "EN_ANALISIS" || orden.Etapa == "PREANALISIS") && area == "ANALISIS";
                bool requiereArrastre = ArrastreIvaRepository.EsServicioAutorizado(orden.ServicioId);
                if (requiereArrastre && desdePreanalisis)
                    throw new InvalidOperationException("Envíe el preanálisis a Comercial o Servicio al Cliente y registre la aceptación del cliente antes de continuar a Flujo.");
                if ((!desdeCobranza && !desdeAceptacion && !desdePreanalisis) || orden.Departamento != area || (!desdePreanalisis && orden.Aceptacion != "ACEPTADA"))
                    throw new InvalidOperationException("La orden no está aceptada o no corresponde a este departamento.");
                if ((desdeCobranza || orden.ServicioId == 61) && RequiereCobroPrevio(orden.ServicioId, orden.Grupo))
                    ExigirPagoConfirmado(db, venta, orden);
                else if (desdeCobranza && OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId)
                    && PagoConfirmado(db, venta) <= 0m)
                    throw new InvalidOperationException("El anticipo debe estar verificado y asignado en Cobranza antes de enviar a Análisis.");
                PrepararOportunidad(db, venta, usuario);
                db.Database.ExecuteSqlCommand("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR',FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden",
                    new SqlParameter("@orden", orden.Id), new SqlParameter("@usuario", usuario));
                venta.asignacionUsuario = orden.ResponsableAnalisisId;
                bool requiereAnalisisRenta = OrdenesDevolucionesService.EsReclamoRentaId(orden.ServicioId)
                    && (!desdeCobranza || EsReclamoConAnticipo(orden.ServicioId, venta.condicionesPago));
                Guardar(db, venta, orden, requiereArrastre || requiereAnalisisRenta ? EtapaAnalisisEnFlujo : "ORDENES_ACEPTADAS",
                    "ANALISIS", "ACEPTADA", null, null,
                    requiereAnalisisRenta
                        ? (desdeCobranza
                            ? "Anticipo confirmado. Orden enviada a Flujo para análisis de Renta."
                            : "Orden sin anticipo enviada a Flujo para análisis de Renta.")
                        : requiereArrastre ? "Orden aceptada enviada a Flujo para análisis de arrastre." : "Envío manual a Órdenes Aceptadas.", null, usuario);
            });
        }

        private static bool EsReclamoConAnticipo(int servicioId, string condicionesPago)
        {
            return OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                && string.Equals((condicionesPago ?? string.Empty).Trim(), "2", StringComparison.Ordinal);
        }

        internal static bool AvanzarDesdeCobranzaSiPagada(int ventaId, int usuario)
        {
            if (ventaId <= 0) return false;
            int emisorId = usuario;
            bool esReclamoConAnticipo;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == ventaId);
                if (venta == null || venta.estadoProceso != 11)
                    return false;
                Orden orden;
                try { orden = Cargar(db, ventaId); }
                catch { return false; }
                if (orden.Departamento != "COBRANZA" || orden.Etapa != "EN_COBRANZA" || orden.Aceptacion != "ACEPTADA")
                    return false;
                esReclamoConAnticipo = EsReclamoConAnticipo(orden.ServicioId, venta.condicionesPago);
                if (esReclamoConAnticipo)
                {
                    if (PagoConfirmado(db, venta) <= 0m)
                        return false;
                }
                else
                {
                    if (venta.EstadoPago != "PAGADA")
                        return false;
                    if (!RequiereCobroPrevio(orden.ServicioId, orden.Grupo))
                        return false;
                    decimal pagado = PagoConfirmado(db, venta);
                    decimal objetivo = venta.total.GetValueOrDefault();
                    if (!PagoOrdenCompleto(objetivo, pagado + AnticipoAplicable(orden.Servicio, orden.Grupo, venta.anticipo.GetValueOrDefault()), orden.ValorServicioPropuesto))
                        return false;
                }

                bool emisorHabilitado = emisorId > 0 && db.Usuario.Any(u => u.usu_secuencial == emisorId && u.usu_estado == "A"
                    && (u.tipoUsuario == 1 || u.tipoUsuario == 7 || u.tipoUsuario == 13
                        || (u.tipoUsuario == 14 && db.GTFLUJOESTADO.Any(f => f.idServicioFlujo == ventaId
                            && f.origen == "FLUJO" && f.idReceptor == emisorId && f.estado == "PENDIENTE" && f.atendido != true))));
                if (!emisorHabilitado)
                {
                    emisorId = db.GTFLUJOESTADO.Where(f => f.idServicioFlujo == ventaId && f.origen == "FLUJO"
                            && f.estado == "PENDIENTE" && f.atendido != true)
                        .Join(db.Usuario.Where(u => u.usu_estado == "A" && u.tipoUsuario == 14),
                            f => f.idReceptor, u => u.usu_secuencial, (f, u) => u.usu_secuencial)
                        .FirstOrDefault();
                    if (emisorId <= 0)
                        emisorId = db.Usuario.Where(u => u.usu_estado == "A" && u.tipoUsuario == 1)
                            .Select(u => u.usu_secuencial).FirstOrDefault();
                }
                if (emisorId <= 0) return false;
            }

            string msgTransfer = esReclamoConAnticipo
                ? "Anticipo verificado y asignado en Cobranza. Orden habilitada en Análisis → Flujo."
                : "Pago confirmado en Cobranza. Orden habilitada en el paso 3 de Órdenes Devoluciones en Análisis.";
            Transferir(ventaId, "ANALISIS", msgTransfer, emisorId, (db, venta) =>
            {
                var orden = Cargar(db, ventaId);
                if (venta.estadoProceso != 11 || orden.Departamento != "COBRANZA"
                    || orden.Etapa != "EN_COBRANZA" || orden.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("La orden ya no está en Cobranza.");
                bool reclamoConAnticipo = EsReclamoConAnticipo(orden.ServicioId, venta.condicionesPago);
                if (reclamoConAnticipo)
                {
                    if (PagoConfirmado(db, venta) <= 0m)
                        throw new InvalidOperationException("El anticipo debe estar verificado y asignado en Cobranza antes de continuar.");
                }
                else
                {
                    ExigirPagoConfirmado(db, venta, orden);
                }
                PrepararOportunidad(db, venta, emisorId);
                db.Database.ExecuteSqlCommand("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR',FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden",
                    new SqlParameter("@orden", orden.Id), new SqlParameter("@usuario", emisorId));
                venta.asignacionUsuario = orden.ResponsableAnalisisId;
                string etapaDestino = reclamoConAnticipo ? EtapaAnalisisEnFlujo : "ORDENES_ACEPTADAS";
                Guardar(db, venta, orden, etapaDestino, "ANALISIS", "ACEPTADA", null, null, msgTransfer, null, emisorId);
            });
            return true;
        }

        internal static void GestionarAnalisisRenta(int ventaId, int usuario, bool finalizar)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                if (!OrdenesDevolucionesService.EsReclamoRentaId(orden.ServicioId)
                    || (venta.estadoProceso != 2 && venta.estadoProceso != 6)
                    || orden.Estado != OrdenesDevolucionesService.EstadoProcesar
                    || orden.Departamento != "ANALISIS" || orden.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("La orden no está habilitada para el análisis de Renta.");

                ExigirEtapa(orden, EtapaAnalisisEnFlujo);
                if (finalizar)
                {
                    bool conAnticipo = EsReclamoConAnticipo(orden.ServicioId, venta.condicionesPago);
                    if (conAnticipo)
                    {
                        Guardar(db, venta, orden, "ORDENES_ACEPTADAS", "ANALISIS", "ACEPTADA", null, null,
                            "Análisis de Renta con anticipo completado. Continúa al trámite SRI.", null, usuario);
                    }
                    else
                    {
                        Guardar(db, venta, orden, "PENDIENTE_ACEPTACION", "COMERCIAL", null,
                            orden.ValorRecuperable, orden.ValorServicioPropuesto,
                            "Análisis de Renta sin anticipo completado. Transferida a Comercial para gestión de cobro.", null, usuario);
                    }
                }
                transaccion.Commit();
            }
        }

        internal static void DevolverRentaEmpresasAComercial(int ventaId, string observacion, int usuario)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                throw new InvalidOperationException("Debe indicar el motivo o detalle para devolver la orden a Comercial.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                if (orden.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                    throw new InvalidOperationException("Solo aplica para Reclamo de Renta Empresas (servicio 68).");
                ExigirEtapa(orden, EtapaAnalisisEnFlujo);

                Guardar(db, venta, orden, "PENDIENTE_ACEPTACION", "COMERCIAL", null,
                    orden.ValorRecuperable, orden.ValorServicioPropuesto, observacion.Trim(), null, usuario);
                transaccion.Commit();
            }
        }

        internal static void DevolverRentaNaturalesAComercial(int ventaId, string observacion, int usuario)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                throw new InvalidOperationException("Debe indicar el motivo o detalle para devolver la orden a Comercial.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                if (orden.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                    throw new InvalidOperationException("Solo aplica para Reclamo de Renta Personas Naturales (servicio 69).");
                ExigirEtapa(orden, EtapaAnalisisEnFlujo);

                Guardar(db, venta, orden, "PENDIENTE_ACEPTACION", "COMERCIAL", null,
                    orden.ValorRecuperable, orden.ValorServicioPropuesto, observacion.Trim(), null, usuario);
                transaccion.Commit();
            }
        }

        internal static void ActualizarEtapaArrastre(Datos.DB_9AE444_facturacionAvEntities db, int ordenId, int usuario, bool cerrado)
        {
            int ventaId = db.Database.SqlQuery<int>("SELECT VentaId FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=@orden",
                new SqlParameter("@orden", ordenId)).Single();
            var datos = db.GTCLIENTESSERVICIOS.Where(v => v.sec == ventaId)
                .Select(v => new { v.sec, v.idServicio, v.asignacionUsuario, v.estadoProceso }).SingleOrDefault();
            if (datos == null || !ArrastreIvaRepository.EsServicioAutorizado(datos.idServicio.GetValueOrDefault()))
                throw new InvalidOperationException("La venta no corresponde a un análisis de arrastre de IVA.");
            var venta = new Datos.GTCLIENTESSERVICIOS { sec = datos.sec, asignacionUsuario = datos.asignacionUsuario };
            Autorizar(db, venta, usuario, "ANALISIS");
            var orden = Cargar(db, ventaId);
            if (datos.estadoProceso != 2 && datos.estadoProceso != 6)
                throw new InvalidOperationException("La venta ya no está en Análisis.");
            if (cerrado)
            {
                int disponible = db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS V WHERE V.sec=@venta AND " + VentaArrastreEnFlujoSql,
                    new SqlParameter("@venta", ventaId)).Single();
                if (disponible == 0)
                    throw new InvalidOperationException("La orden no está habilitada en Flujo para completar el análisis de arrastre.");
            }
            else
            {
                ExigirEtapa(orden, "ORDENES_ACEPTADAS");
                if (orden.Departamento != "ANALISIS" || orden.Estado != OrdenesDevolucionesService.EstadoProcesar)
                    throw new InvalidOperationException("La orden no corresponde a Análisis.");
            }
            Guardar(db, venta, orden, cerrado ? "ORDENES_ACEPTADAS" : "ACEPTADA", "ANALISIS", "ACEPTADA", null, null,
                cerrado ? "Análisis de arrastre finalizado: ingrese el número de trámite en la parte 3 de Órdenes Devoluciones."
                    : "Expediente reabierto: vuelve a Flujo para corregir el análisis de arrastre.", null, usuario);
        }

        #region Registro de Trámite SRI y Pase a Seguimiento (Fase 4 / C1-C3)

        /// <summary>
        /// Valida el formato y unicidad del número de trámite SRI para seguimiento activo (T-4.1, T-4.2).
        /// </summary>
        public static void ValidarNumeroTramite(string numeroTramite)
        {
            numeroTramite = (numeroTramite ?? string.Empty).Trim();
            if (numeroTramite.Length < 3 || numeroTramite.Length > 100)
            {
                throw new InvalidOperationException("Ingrese el número de trámite (entre 3 y 100 caracteres).");
            }

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int duplicados = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.GTSEGUIMIENTOTRAMITES WHERE tramiteNum = @num AND activo = 1",
                    new SqlParameter("@num", numeroTramite)).FirstOrDefault();

                if (duplicados > 0)
                {
                    throw new InvalidOperationException("El número de trámite ya está asociado a otro registro activo de Seguimiento.");
                }
            }
        }

        /// <summary>
        /// Valida la obligatoriedad, formato y tamaño del comprobante de presentación SRI (T-4.3, T-4.4).
        /// </summary>
        public static void ValidarComprobantePresentacionSri(string comprobanteNombre, byte[] comprobanteBytes)
        {
            if (comprobanteBytes == null || comprobanteBytes.Length == 0)
            {
                throw new InvalidOperationException("El comprobante de presentación al SRI es obligatorio.");
            }

            DevolucionDocumentalService.ValidarComprobanteSri(comprobanteNombre, comprobanteBytes);
        }

        /// <summary>
        /// Registra el trámite manual con comprobante obligatorio y realiza el pase a seguimiento (Fase 4 / C1-C3).
        /// </summary>
        public static void EnviarASeguimientoConComprobante(
            int ventaId,
            string numeroTramite,
            bool enLinea,
            byte[] comprobanteBytes,
            string comprobanteNombre,
            int usuario)
        {

            // 1. Validar que numeroTramite no esté vacío (3-100 caracteres) (T-4.1)
            // 2. Verificar que no exista un trámite activo con ese número en GTSEGUIMIENTOTRAMITES (T-4.2)
            ValidarNumeroTramite(numeroTramite);

            // 3. Validar que comprobanteBytes no sea nulo y cumpla con %PDF- y <= 5MB (T-4.3, T-4.4)
            ValidarComprobantePresentacionSri(comprobanteNombre, comprobanteBytes);

            // 4. Invocar al servicio documental para guardar el comprobante en GTExpedienteDevolucionDocumento como 'COMPROBANTE_SRI' (T-4.5)
            int ordenId = DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaId);
            if (ordenId <= 0)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var orden = Cargar(db, ventaId);
                    if (orden != null) ordenId = orden.Id;
                }
            }
            if (ordenId <= 0)
            {
                throw new InvalidOperationException("No se encontró una orden de devolución activa asociada a la venta.");
            }

            var comprobanteAnterior = DevolucionDocumentalService.ObtenerComprobanteSri(ordenId);
            int idComprobante = 0;
            DevolucionDocumentalService.ComprobanteSriSnapshot comprobanteNuevo = null;

            try
            {
                idComprobante = DevolucionDocumentalService.GuardarComprobanteSri(ordenId, comprobanteNombre, comprobanteBytes, usuario);
                comprobanteNuevo = DevolucionDocumentalService.ObtenerComprobanteSri(ordenId, idComprobante);
                if (comprobanteNuevo == null)
                    throw new InvalidOperationException("No se pudo confirmar el comprobante de presentación guardado.");

                // 5. Invocar al método original para insertar en GTSEGUIMIENTOTRAMITES y actualizar estados (T-4.6, T-4.7)
                EnviarASeguimiento(ventaId, numeroTramite.Trim(), enLinea, usuario);
            }
            catch (Exception ex)
            {
                if (idComprobante > 0 && comprobanteNuevo != null)
                {
                    try
                    {
                        DevolucionDocumentalService.RestaurarComprobanteSri(ordenId, comprobanteAnterior, comprobanteNuevo);
                    }
                    catch (Exception errorRestauracion)
                    {
                        throw new InvalidOperationException("El envío a Seguimiento falló y no se pudo restaurar el comprobante anterior. Requiere revisión manual.", new AggregateException(ex, errorRestauracion));
                    }
                }

                throw;
            }
        }

        #endregion

        internal static void EnviarASeguimiento(int ventaId, string numero, bool enLinea, int usuario)
        {
            numero = (numero ?? "").Trim();
            if (numero.Length == 0 || numero.Length > 100) throw new InvalidOperationException("Ingrese el número de trámite (hasta 100 caracteres).");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS");
                var orden = Cargar(db, ventaId);
                ExigirEtapa(orden, "ORDENES_ACEPTADAS");
                if (orden.ServicioId == 61 && RequiereCobroPrevio(orden.ServicioId, orden.Grupo))
                    ExigirPagoConfirmado(db, venta, orden);
                if (!orden.ValorRecuperable.HasValue || orden.ValorRecuperable.Value <= 0)
                    throw new InvalidOperationException("No se puede enviar a Seguimiento. Debe registrar y persistir el Valor Recuperable.");
                if (!orden.ValorServicioPropuesto.HasValue || orden.ValorServicioPropuesto.Value <= 0)
                    throw new InvalidOperationException("No se puede enviar a Seguimiento. Debe registrar y persistir el Total a Cobrar.");
                int oportunidad = PrepararOportunidad(db, venta, usuario);
                var cn = (SqlConnection)db.Database.Connection;
                var sqlTx = (SqlTransaction)tx.UnderlyingTransaction;
                if (!DevolucionDocumentalService.TieneComprobanteSriValidado(cn, sqlTx, orden.Id))
                    throw new InvalidOperationException("Falta el comprobante SRI validado y con respaldo íntegro de esta orden.");
                int pendientes = db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.AnalisisOportunidadTramiteObservacion WHERE OportunidadId=@id AND Estado='PENDIENTE'", new SqlParameter("@id", oportunidad)).Single();
                if (pendientes > 0) throw new InvalidOperationException("Resuelva las observaciones pendientes del trámite antes de enviarlo.");
                if (!TramitesAnalisis.SincronizarSeguimiento(cn, sqlTx, oportunidad, numero, enLinea))
                    throw new InvalidOperationException("No se pudo preparar Seguimiento de Trámites.");
                db.Database.ExecuteSqlCommand(@"UPDATE dbo.AnalisisOportunidadTramite SET NumeroTramite=@numero,
                    TramiteEnLinea=@linea,Estado='EN_SEGUIMIENTO',FechaActualizacion=GETDATE() WHERE Id=@id",
                    new SqlParameter("@numero", numero), new SqlParameter("@linea", enLinea), new SqlParameter("@id", oportunidad));
                Guardar(db, venta, orden, "EN_SEGUIMIENTO", "ANALISIS", "ACEPTADA", null, null, "Número de trámite: " + numero + ". Enviado a Seguimiento.", null, usuario);
                tx.Commit();
            }
            try { Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("No se pudo invalidar la sincronización de órdenes: " + ex.Message); }
        }

        [Obsolete("Use FinalizarConValidacion(int seguimiento, int usuario) en su lugar.", error: true)]
        public static void Finalizar(int seguimiento, int usuario)
        {
            throw new InvalidOperationException("Invocación no permitida: Debe utilizar FinalizarConValidacion.");
        }

        /// <summary>
        /// Determina si una liquidaci\u00f3n comercial exige factura de honorarios para finalizar el tr\u00e1mite (Fase 8).
        /// Reglas de negocio confirmadas:
        /// 1. Si TotalHonorarios = 0, NO se exige factura.
        /// 2. Liquidaciones histÃ³ricas (sin TotalHonorarios o registradas antes de la fecha de corte 2026-10-26) no se bloquean por falta de factura.
        /// 3. Liquidaciones nuevas con TotalHonorarios > 0 requieren factura registrada.
        /// </summary>
        public static bool RequiereFacturaHonorarios(object totalHonorariosObj, object fechaRegistroLiqObj, object fechaAceptacionLiqObj, string estadoLiq)
        {
            if (totalHonorariosObj == null || totalHonorariosObj == DBNull.Value)
                return false;

            decimal totalHonorarios = Convert.ToDecimal(totalHonorariosObj);
            if (totalHonorarios <= 0m)
                return false;

            // Distinguir registros histÃ³ricos previos a la implementaciÃ³n de la factura externa (2026-10-26)
            DateTime fechaCorte = new DateTime(2026, 10, 26, 0, 0, 0);
            DateTime? fechaRegistro = (fechaRegistroLiqObj != null && fechaRegistroLiqObj != DBNull.Value)
                ? Convert.ToDateTime(fechaRegistroLiqObj)
                : (DateTime?)null;
            DateTime? fechaAceptacion = (fechaAceptacionLiqObj != null && fechaAceptacionLiqObj != DBNull.Value)
                ? Convert.ToDateTime(fechaAceptacionLiqObj)
                : (DateTime?)null;

            if (fechaRegistro.HasValue && fechaRegistro.Value < fechaCorte)
                return false;

            if (!fechaRegistro.HasValue && fechaAceptacion.HasValue && fechaAceptacion.Value < fechaCorte)
                return false;

            if (!fechaRegistro.HasValue && !fechaAceptacion.HasValue)
                return false;

            return true;
        }

        /// <summary>
        /// Valida que el trámite cuente con resolución definitiva y liquidación comercial aceptada o pagada antes del cierre (Fase 8).
        /// </summary>
        public static void ValidarRequisitosFinalizacion(int seguimiento)
        {
            if (seguimiento <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");

            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                // 1. Validar resolucionValidada == 1 y estado en CONTESTACION
                using (var cmdTramite = new SqlCommand(@"
SELECT estadoCrm, estadoSri, ISNULL(resolucionValidada, 0) AS resolucionValidada, activo
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE sec = @sec;", cn))
                {
                    cmdTramite.Parameters.AddWithValue("@sec", seguimiento);
                    using (var dr = cmdTramite.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("El trámite no fue encontrado.");

                        bool resolucionValidada = Convert.ToBoolean(dr["resolucionValidada"]);
                        string estCrm = Convert.ToString(dr["estadoCrm"]);
                        string estSri = Convert.ToString(dr["estadoSri"]);
                        bool enContestacion = string.Equals(estCrm, "CONTESTACION", StringComparison.OrdinalIgnoreCase) ||
                                              string.Equals(estSri, "CONTESTACION", StringComparison.OrdinalIgnoreCase);

                        if (!resolucionValidada)
                        {
                            throw new InvalidOperationException("No se puede finalizar: El trámite no tiene una resolución definitiva validada.");
                        }

                        if (!enContestacion)
                        {
                            throw new InvalidOperationException("No se puede finalizar: El trámite debe encontrarse en estado CONTESTACION.");
                        }

                        bool activo = dr["activo"] != DBNull.Value && Convert.ToBoolean(dr["activo"]);
                        if (!activo || string.Equals(estCrm, "FINALIZADO", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("No se puede finalizar: El tr\u00e1mite ya se encuentra inactivo o finalizado.");
                        }
                    }
                }

                // 2. Validar que exista la liquidación comercial y su estado sea ACEPTADA o PAGADA
                using (var cmdLiq = new SqlCommand(@"
SELECT TOP 1 Estado, AceptadaPorCliente, TotalHonorarios, NumeroFacturaHonorarios, FechaRegistro, FechaAceptacionCliente
FROM dbo.GTLiquidacionDevolucion
WHERE TramiteId = @sec
ORDER BY Id DESC;", cn))
                {
                    cmdLiq.Parameters.AddWithValue("@sec", seguimiento);
                    using (var drLiq = cmdLiq.ExecuteReader())
                    {
                        if (!drLiq.Read())
                        {
                            throw new InvalidOperationException("No se puede finalizar: No existe una liquidación comercial registrada.");
                        }

                        string estado = Convert.ToString(drLiq["Estado"]);
                        if (!string.Equals(estado, "ACEPTADA", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(estado, "PAGADA", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException("No se puede finalizar: La liquidación comercial debe estar ACEPTADA o PAGADA.");
                        }

                        // ValidaciÃ³n de factura de honorarios (Fase 8)
                        object totalHonObj = drLiq["TotalHonorarios"];
                        object fRegObj = drLiq["FechaRegistro"];
                        object fAcepObj = drLiq["FechaAceptacionCliente"];
                        string nroFactura = Convert.ToString(drLiq["NumeroFacturaHonorarios"]);

                        if (RequiereFacturaHonorarios(totalHonObj, fRegObj, fAcepObj, estado) &&
                            string.IsNullOrWhiteSpace(nroFactura))
                        {
                            throw new InvalidOperationException("No se puede finalizar: La liquidaciÃ³n comercial requiere registrar la factura de honorarios.");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Cierre manual autorizado; la ruta sin negociacion termina con la contestacion revisada.
        /// </summary>
        public static void FinalizarConValidacion(int seguimiento, int usuario)
        {
            if (seguimiento <= 0 || usuario <= 0)
                throw new InvalidOperationException("Trámite o usuario no válido para finalizar la orden.");
            FinalizarInterno(seguimiento, usuario);
            Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes();
        }

        private static void FinalizarInterno(int seguimiento, int usuario)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                int ventaId = db.Database.SqlQuery<int>(@"SELECT ISNULL(O.VentaId,0) FROM dbo.GTSEGUIMIENTOTRAMITES S
                    JOIN dbo.AnalisisOportunidadTramite O ON O.Id=S.idOportunidad WHERE S.sec=@id", new SqlParameter("@id", seguimiento)).FirstOrDefault();
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                Autorizar(db, venta, usuario, "ANALISIS", true);
                var orden = Cargar(db, ventaId);
                ExigirEtapa(orden, "EN_SEGUIMIENTO");
                var datos = db.Database.SqlQuery<Contestacion>(@"SELECT estadoCrm,estadoSri FROM dbo.GTSEGUIMIENTOTRAMITES WITH(UPDLOCK,HOLDLOCK) WHERE sec=@id AND activo=1", new SqlParameter("@id", seguimiento)).SingleOrDefault();
                if (datos == null || (datos.estadoCrm != "CONTESTACION" && datos.estadoSri != "CONTESTACION"))
                    throw new InvalidOperationException("Solo puede finalizar manualmente una orden en CONTESTACIÓN.");
                bool? negociacion = db.Database.SqlQuery<bool?>(@"SELECT NegociacionConNumeros FROM dbo.GTCLIENTESSERVICIOS
                    WHERE sec=@venta AND idServicio IN (66,67,68,69)", new SqlParameter("@venta", ventaId)).SingleOrDefault();
                bool cobroDirecto = EsCobroDirecto(orden.ServicioId, negociacion);
                if (cobroDirecto)
                {
                    int acreditado = db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.GTSEGUIMIENTOTRAMITES
                        WHERE sec=@id AND resolucionValidada=1 AND fechaAcreditacionFinal<=GETDATE();",
                        new SqlParameter("@id", seguimiento)).Single();
                    if (acreditado != 1)
                        throw new InvalidOperationException("Confirme la acreditación del SRI al cliente antes de cobrar y finalizar el servicio.");
                    ExigirPagoConfirmado(db, venta, orden);
                    if (negociacion == false && OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId))
                    {
                        db.Database.ExecuteSqlCommand(@"EXEC dbo.GTResolverRutaReclamo
                            @SeguimientoId=@id,@UsuarioId=@usuario,@FinalizarSinNegociacion=1;",
                            new SqlParameter("@id", seguimiento), new SqlParameter("@usuario", usuario));
                        tx.Commit();
                        return;
                    }
                }
                else
                {
                    ValidarRequisitosFinalizacion(seguimiento);
                    int liquidacionId = db.Database.SqlQuery<int>("SELECT TOP 1 Id FROM dbo.GTLiquidacionDevolucion WHERE TramiteId=@id ORDER BY Id DESC",
                        new SqlParameter("@id", seguimiento)).FirstOrDefault();
                    var filaLiq = DevolucionLiquidacionService.ExigirAceptacionValida((SqlConnection)db.Database.Connection,
                        (SqlTransaction)tx.UnderlyingTransaction, liquidacionId, usuario);
                    if (filaLiq != null)
                    {
                        object totalHon = filaLiq.Table.Columns.Contains("TotalHonorarios") ? filaLiq["TotalHonorarios"] : null;
                        object fReg = filaLiq.Table.Columns.Contains("FechaRegistro") ? filaLiq["FechaRegistro"] : null;
                        object fAcep = filaLiq.Table.Columns.Contains("FechaAceptacionCliente") ? filaLiq["FechaAceptacionCliente"] : null;
                        string nroFactura = filaLiq.Table.Columns.Contains("NumeroFacturaHonorarios") ? Convert.ToString(filaLiq["NumeroFacturaHonorarios"]) : null;
                        string estLiq = Convert.ToString(filaLiq["Estado"]);
                        if (RequiereFacturaHonorarios(totalHon, fReg, fAcep, estLiq) && string.IsNullOrWhiteSpace(nroFactura))
                        {
                            throw new InvalidOperationException("No se puede finalizar: La liquidaciÃ³n comercial requiere registrar la factura de honorarios.");
                        }
                    }
                }
                db.Database.ExecuteSqlCommand(@"UPDATE dbo.GTSEGUIMIENTOTRAMITES SET estadoCrm='FINALIZADO',activo=0,fechaActualizacion=GETDATE() WHERE sec=@id;
                    INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@id,'MANUAL',@mensaje);
                    UPDATE dbo.AnalisisOportunidadTramite SET Estado='GESTIONADO',FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                    UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='FINALIZADO',ActualizadoPor=@usuario,FechaActualizacion=GETDATE() WHERE VentaId=@venta;",
                    new SqlParameter("@id", seguimiento), new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuario),
                    new SqlParameter("@mensaje", "Finalización manual después de contestación. Usuario " + usuario));
                venta.estadoProceso = 1;
                venta.estado = "ORDEN_DEVOLUCION_FINALIZADA";
                venta.FechaFinalizacionAnalisis = DateTime.Now;
                venta.FechaLimiteCobroComercial = OrdenesDevolucionesService.EsTerceraEdad(orden.Servicio) && orden.Grupo == 1
                    ? (DateTime?)null : DateTime.Now.AddDays(10);
                Guardar(db, venta, orden, "FINALIZADA", "ANALISIS", "ACEPTADA", null, null, "Finalización manual después de CONTESTACIÓN.", null, usuario);
                tx.Commit();
            }
        }

        /// <summary>
        /// Determina si una venta de devoluciÃ³n de renta es definitiva.
        /// Conforme a la regla comercial acordada, la venta generada permanece pendiente/borrador
        /// y no se considera definitiva hasta que exista la resoluciÃ³n con nota de crÃ©dito registrada.
        /// </summary>
        public static bool EsVentaDefinitiva(int ventaId)
        {
            if (ventaId <= 0) return false;
            using (var cn = new SqlConnection(Cadena))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1
    T.resolucionValidada,
    T.formaPago,
    T.numeroNotaCredito,
    V.vendido,
    V.estadoProceso
FROM dbo.GTCLIENTESSERVICIOS V WITH (NOLOCK)
JOIN dbo.AnalisisOportunidadTramite O WITH (NOLOCK) ON O.VentaId = V.sec
JOIN dbo.GTSEGUIMIENTOTRAMITES T WITH (NOLOCK) ON T.idOportunidad = O.Id
WHERE V.sec = @venta
ORDER BY T.sec DESC;", cn))
            {
                cmd.Parameters.AddWithValue("@venta", ventaId);
                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return false;
                    bool resolucionValidada = !dr.IsDBNull(0) && Convert.ToBoolean(dr[0]);
                    string formaPago = dr.IsDBNull(1) ? string.Empty : Convert.ToString(dr[1]).Trim().ToUpperInvariant();
                    string numeroNotaCredito = dr.IsDBNull(2) ? string.Empty : Convert.ToString(dr[2]).Trim();

                    if (!resolucionValidada) return false;

                    if (formaPago == "NOTA DE CREDITO")
                        return numeroNotaCredito.Length >= 3;

                    return true;
                }
            }
        }

        public static bool EsGestionada(int ventaId)
        {
            using (var cn = new SqlConnection(Cadena))
            using (var cmd = new SqlCommand(@"IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NULL SELECT 0;
                ELSE SELECT COUNT(*) FROM dbo.GTOrdenDevolucionGestion G JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=G.OrdenId WHERE O.VentaId=@venta", cn))
            {
                cmd.Parameters.AddWithValue("@venta", ventaId);
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static void ExigirAreaPermitidaServicio(int servicioId, string area)
        {
            if (OrdenesDevolucionesService.EsServicioReclamoId(servicioId)
                && string.Equals(area, "SERVICIO_CLIENTE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Los servicios de Retención IVA (66 y 67) y Reclamo de Renta (68 y 69) corresponden exclusivamente al área Comercial; Servicio al Cliente no puede gestionar estas órdenes.");
        }

        private static void Transferir(int ventaId, string destino, string mensaje, int usuario,
            Action<Datos.DB_9AE444_facturacionAvEntities, Datos.GTCLIENTESSERVICIOS> guardar, int receptorComercial = 0)
        {
            if (string.Equals(destino, "SERVICIO_CLIENTE", StringComparison.OrdinalIgnoreCase))
            {
                using (var chk = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int srvId = chk.GTCLIENTESSERVICIOS.Where(v => v.sec == ventaId).Select(v => v.idServicio).FirstOrDefault().GetValueOrDefault();
                    ExigirAreaPermitidaServicio(srvId, destino);
                }
            }
            if (!VentasFlujoService.DevolverVenta(ventaId, destino, mensaje, usuario, receptorComercial, guardar))
                throw new InvalidOperationException("No se pudo enviar la orden. Verifique su asignación, el estado y los usuarios activos del departamento.");
            Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes();
        }

        internal static void Autorizar(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta, int usuario, string area, bool seguimiento = false)
        {
            if (venta == null) throw new InvalidOperationException("No existe la venta.");
            ExigirAreaPermitidaServicio(venta.idServicio.GetValueOrDefault(), area);
            int perfil = db.Usuario.Where(u => u.usu_secuencial == usuario && u.usu_estado == "A").Select(u => u.tipoUsuario).FirstOrDefault().GetValueOrDefault();
            if (!PerfilDelArea(perfil, area)) throw new InvalidOperationException("Su perfil no puede gestionar esta etapa.");
            if (EsPerfilAdministrativo(perfil)) return;
            if (area == "ANALISIS")
            {
                if (seguimiento) return; // Mismo equipo operativo que atiende Seguimiento de Trámites.
                if (PuedeGestionarAnalisis(perfil, usuario, venta.asignacionUsuario)) return;
            }
            else if (db.GTFLUJOESTADO.Any(f => f.idServicioFlujo == venta.sec && f.idReceptor == usuario && f.origen == "FLUJO" && f.estado == "PENDIENTE" && f.atendido != true)) return;
            throw new InvalidOperationException("La orden está asignada a otro responsable.");
        }

        private static Orden Cargar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            var orden = db.Database.SqlQuery<Orden>(@"SELECT O.Id,O.Estado,O.ValorRecuperable,O.ValorServicioPropuesto,O.FechaDesde,O.FechaHasta,
                G.Etapa,G.Departamento,G.Aceptacion,G.Evidencia,G.ResponsableAnalisisId,ISNULL(C.Grupo,2) AS Grupo,S.descripcion AS Servicio,S.idServicio AS ServicioId
                FROM dbo.GTORDENESDEVOLUCIONES O WITH(UPDLOCK,HOLDLOCK)
                JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
                JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
                LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH(UPDLOCK,HOLDLOCK) ON G.OrdenId=O.Id
                LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD C ON C.ClienteId=V.idCliente
                WHERE O.VentaId=@venta
                    AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
                        OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')
                    AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'') NOT IN ('ELIMINADO','COTIZACION')",
                new SqlParameter("@venta", ventaId)).SingleOrDefault();
            if (orden == null || orden.Estado == "CANCELAR" || orden.Estado == "FINALIZADO" || !OrdenesDevolucionesService.EsServicioDevolucionId(orden.ServicioId))
                throw new InvalidOperationException("La orden no está activa o no pertenece a los seis servicios de devoluciones.");
            return orden;
        }

        private static void ExigirEtapa(Orden orden, string etapa)
        {
            if (orden.Etapa != etapa) throw new InvalidOperationException("La orden cambió de etapa; vuelva a consultar la bandeja.");
        }

        private static decimal PagoConfirmado(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            return db.Database.SqlQuery<decimal>(@"SELECT
                ISNULL((SELECT SUM(pago) FROM dbo.GTPAGOSERVICIOS WITH(UPDLOCK,HOLDLOCK) WHERE idServicio=@venta AND ISNULL(estado,'') NOT IN ('ELIMINADO','ANULADO')),0)
                +ISNULL((SELECT SUM(P.MontoPagado) FROM dbo.CobranzaPago P WITH(UPDLOCK,HOLDLOCK) JOIN dbo.CobranzaDocumento D WITH(UPDLOCK,HOLDLOCK) ON D.IdDocumentoCartera=P.IdDocumentoCartera
                    WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=@venta AND D.IdCliente=@cliente AND P.IdCliente=@cliente
                        AND P.Estado NOT IN ('ANULADO','ELIMINADO')),0)",
                new SqlParameter("@venta", venta.sec), new SqlParameter("@cliente", venta.idCliente)).Single();
        }

        private static void ExigirPagoConfirmado(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta, Orden orden)
        {
            decimal pagado = PagoConfirmado(db, venta);
            decimal objetivo = venta.total.GetValueOrDefault();
            if (!PagoOrdenCompleto(objetivo, pagado + AnticipoAplicable(orden.Servicio, orden.Grupo, venta.anticipo.GetValueOrDefault()), orden.ValorServicioPropuesto))
                throw new InvalidOperationException("Debe existir pago completo confirmado, sin anulaciones y por el importe aprobado antes de procesar.");
            if (venta.EstadoPago != "PAGADA")
            {
                VentasFlujoService.ActualizarEstadoPago(db, venta.sec);
                db.Entry(venta).Reload();
            }
            if (venta.EstadoPago != "PAGADA")
                throw new InvalidOperationException("No se pudo confirmar el estado de pago de la venta.");
        }

        // También recupera órdenes anteriores que avanzaron a Análisis sin crear su cuenta.
        internal static void CrearCarterasAceptadas(Datos.DB_9AE444_facturacionAvEntities db, int? ventaId = null, int? usuario = null)
        {
            string grupo2 = Grupo2GestionadoSql.Replace("s.", "V.");
            db.Database.ExecuteSqlCommand(@"INSERT dbo.CobranzaDocumento(IdCliente,OrigenDocumento,IdOrigen,NumeroDocumento,
                    FechaEmision,FechaVencimiento,MontoOriginal,MontoPagado,SaldoPendiente,EstadoCobranza,Activo,UsuarioRegistro)
                SELECT V.idCliente,'GTCLIENTESSERVICIOS',V.sec,COALESCE(V.proceso,'VENTA-'+CONVERT(varchar(20),V.sec)),
                    CAST(GETDATE() AS date),V.FechaEntrega,V.total,P.Pagado,
                    CASE WHEN B.Saldo>0 THEN B.Saldo ELSE 0 END,
                    CASE WHEN B.Saldo<=0 THEN 'COBRADO_TOTAL' WHEN P.Pagado>0 THEN 'COBRADO_PARCIAL' ELSE 'PENDIENTE' END,
                    0,COALESCE(@usuario,G.UsuarioActualiza)
                FROM dbo.GTCLIENTESSERVICIOS V
                JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
                JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id
                LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD C ON C.ClienteId=V.idCliente
                CROSS APPLY(SELECT ISNULL(SUM(pago),0) AS Pagado FROM dbo.GTPAGOSERVICIOS
                    WHERE idServicio=V.sec AND ISNULL(estado,'') NOT IN ('ELIMINADO','ANULADO')) P
                CROSS APPLY(SELECT V.total-CASE WHEN " + grupo2 + @" THEN 0 ELSE ISNULL(V.anticipo,0) END-P.Pagado AS Saldo) B
                WHERE (@venta IS NULL OR V.sec=@venta) AND V.idCliente>0 AND V.total>0
                    AND V.idServicio IN (60,61,66,67,68,69)
                    AND O.Estado IN ('PREANALISIS','PROCESAR') AND ISNULL(O.ValorServicioPropuesto,V.total)=V.total
                    AND G.Aceptacion='ACEPTADA' AND G.Etapa IN ('ACEPTADA','EN_COBRANZA','ORDENES_ACEPTADAS','EN_SEGUIMIENTO')
                    AND ISNULL(V.estado,'') NOT IN ('ELIMINADO','COTIZACION') AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                    AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
                        OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')
                    AND NOT EXISTS(SELECT 1 FROM dbo.CobranzaDocumento WITH(UPDLOCK,HOLDLOCK)
                        WHERE OrigenDocumento='GTCLIENTESSERVICIOS' AND IdOrigen=V.sec);",
                new SqlParameter("@venta", (object)ventaId ?? DBNull.Value), new SqlParameter("@usuario", (object)usuario ?? DBNull.Value));
        }

        private static int PrepararOportunidad(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta, int usuario)
        {
            return db.Database.SqlQuery<int>(@"IF NOT EXISTS(SELECT 1 FROM dbo.AnalisisOportunidadTramite WITH(UPDLOCK,HOLDLOCK) WHERE VentaId=@venta)
                INSERT dbo.AnalisisOportunidadTramite(VentaId,ClienteId,ClienteCreadoPorOportunidad,LineaServicioId,ServicioId,FechaIngreso,FechaEntrega,
                    MesDesde,AnioDesde,MesHasta,AnioHasta,ValorSolicitado,Tasa,Estado,UsuarioRegistroId)
                SELECT V.sec,V.idCliente,0,ISNULL(V.lineaServicio,''),V.idServicio,CAST(COALESCE(V.FechaVenta,V.fechaRegistro,GETDATE()) AS date),
                    CAST(COALESCE(V.FechaEntrega,GETDATE()) AS date),MONTH(O.FechaDesde),YEAR(O.FechaDesde),MONTH(O.FechaHasta),YEAR(O.FechaHasta),
                    COALESCE(NULLIF(O.ValorRecuperable, 0), NULLIF(V.valorReclamo, 0), NULLIF(O.ValorSaldoFavorEstimado, 0), 0),V.TasaDevolucion,'EN_ANALISIS',@usuario
                FROM dbo.GTCLIENTESSERVICIOS V JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec WHERE V.sec=@venta;
                IF EXISTS(SELECT 1 FROM dbo.AnalisisOportunidadTramite WHERE VentaId=@venta AND Estado NOT IN ('REPOSITORIO','EN_ANALISIS'))
                    THROW 51101,'Este caso ya tiene un trámite en otra etapa.',1;
                UPDATE A SET
                    A.ValorSolicitado = COALESCE(NULLIF(O.ValorRecuperable, 0), NULLIF(V.valorReclamo, 0), NULLIF(O.ValorSaldoFavorEstimado, 0), A.ValorSolicitado, 0),
                    A.Tasa = COALESCE(NULLIF(V.TasaDevolucion, 0), A.Tasa, 0),
                    A.Estado = 'EN_ANALISIS',
                    A.FechaActualizacion = GETDATE()
                FROM dbo.AnalisisOportunidadTramite A
                JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId=A.VentaId
                JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=A.VentaId
                WHERE A.VentaId=@venta;
                SELECT Id FROM dbo.AnalisisOportunidadTramite WHERE VentaId=@venta;",
                new SqlParameter("@venta", venta.sec), new SqlParameter("@usuario", usuario)).Single();
        }

        private static void Guardar(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta, Orden orden,
            string etapa, string area, string aceptacion, decimal? recuperable, decimal? honorarios, string observacion, string evidencia, int usuario)
        {
            if ((observacion ?? "").Length > 2000) throw new InvalidOperationException("La observación admite hasta 2000 caracteres.");
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.GTORDENESDEVOLUCIONES SET ValorRecuperable=COALESCE(@valor,ValorRecuperable),
                    ValorServicioPropuesto=COALESCE(@honorarios,ValorServicioPropuesto),FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden;
                IF NOT EXISTS(SELECT 1 FROM dbo.GTOrdenDevolucionGestion WHERE OrdenId=@orden)
                    INSERT dbo.GTOrdenDevolucionGestion(OrdenId,Etapa,Departamento,ResponsableAnalisisId,UsuarioActualiza)
                    VALUES(@orden,@etapa,@area,@responsable,@usuario);
                UPDATE dbo.GTOrdenDevolucionGestion SET Etapa=@etapa,Departamento=@area,Aceptacion=@aceptacion,
                    Observaciones=@observacion,Evidencia=COALESCE(@evidencia,Evidencia),UsuarioActualiza=@usuario,FechaActualizacion=GETDATE() WHERE OrdenId=@orden;
                INSERT dbo.GTOrdenDevolucionHistorial(OrdenId,Etapa,Departamento,Aceptacion,ValorRecuperable,ValorServicioPropuesto,Observaciones,Evidencia,UsuarioId)
                    SELECT O.Id,G.Etapa,G.Departamento,G.Aceptacion,O.ValorRecuperable,O.ValorServicioPropuesto,G.Observaciones,G.Evidencia,@usuario
                    FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id WHERE O.Id=@orden;",
                new SqlParameter("@orden", orden.Id), new SqlParameter("@etapa", etapa), new SqlParameter("@area", area),
                new SqlParameter("@aceptacion", (object)aceptacion ?? DBNull.Value), new SqlParameter("@valor", (object)recuperable ?? DBNull.Value),
                new SqlParameter("@honorarios", (object)honorarios ?? DBNull.Value), new SqlParameter("@observacion", (observacion ?? "").Trim()),
                new SqlParameter("@evidencia", string.IsNullOrWhiteSpace(evidencia) ? (object)DBNull.Value : evidencia),
                new SqlParameter("@responsable", (object)venta.asignacionUsuario ?? DBNull.Value), new SqlParameter("@usuario", usuario));
            db.SaveChanges();
            Cliente360ActividadService.RegistrarVenta(db, venta.sec, usuario, "Gestión de devolución: " + etapa + " (" + area + ")");
        }

        internal sealed class Orden
        {
            public int Id { get; set; }
            public string Estado { get; set; }
            public string Etapa { get; set; }
            public string Departamento { get; set; }
            public string Aceptacion { get; set; }
            public string Evidencia { get; set; }
            public int? ResponsableAnalisisId { get; set; }
            public decimal? ValorRecuperable { get; set; }
            public decimal? ValorServicioPropuesto { get; set; }
            public DateTime FechaDesde { get; set; }
            public DateTime FechaHasta { get; set; }
            public byte Grupo { get; set; }
            public string Servicio { get; set; }
            public int ServicioId { get; set; }
            public decimal? ValorSaldoFavorEstimado { get; set; }
            public int? OrdenOrigenId { get; set; }
        }
        internal sealed class AccesoDocumental
        {
            public int OrdenId { get; set; }
            public int VentaId { get; set; }
            public int? CreadoPor { get; set; }
            public string Estado { get; set; }
            public string Etapa { get; set; }
            public string Departamento { get; set; }
            public string Aceptacion { get; set; }
            public int? asignacionUsuario { get; set; }
            public int ServicioId { get; set; }
            public string Servicio { get; set; }
        }
        internal sealed class Contestacion
        {
            public string estadoCrm { get; set; }
            public string estadoSri { get; set; }
        }

        internal sealed class VentaDefinitivaPreanalisisDto
        {
            public int VentaId { get; set; }
            public int OrdenId { get; set; }
            public int ClienteId { get; set; }
            public string ClienteNombre { get; set; }
            public int ServicioId { get; set; }
            public string AnioInicio { get; set; }
            public string MesInicio { get; set; }
            public string AnioHasta { get; set; }
            public string MesHasta { get; set; }
            public decimal ValorRecuperable { get; set; }
            public decimal ValorServicioPropuesto { get; set; }
            public decimal Tasa { get; set; }
            public decimal? PorcentajeIva { get; set; }
            public string Detalle { get; set; }
            public string Especificaciones { get; set; }
            public string Observacion { get; set; }
            public string Proceso { get; set; }
            public string NumCotizacion { get; set; }
            public string Departamento { get; set; }
            public bool VentaDefinitivaRegistradaPendienteAnticipo { get; set; }
            public decimal TotalVentaRegistrada { get; set; }
            public decimal PagosReconocidos { get; set; }
            public decimal AnticipoPendienteStandBy { get; set; }
            public string CondicionPagoActual { get; set; }
            public int? Periodicidad { get; set; }
            public DateTime FechaDesde { get; set; }
            public DateTime FechaHasta { get; set; }
            public DocumentoFirmadoClienteDto DocumentoFirmado { get; set; }
        }

        internal sealed class VentaDefinitivaInput
        {
            public int VentaId { get; set; }
            public decimal ValorReclamo { get; set; }
            public decimal TasaDevolucion { get; set; }
            public decimal ValorBase { get; set; }
            public decimal DescuentoPorcentaje { get; set; }
            public decimal CargoExtra { get; set; }
            public decimal PorcentajeIva { get; set; }
            public decimal ValorIva { get; set; }
            public decimal Total { get; set; }
            public string CondicionPago { get; set; }
            public string Detalle { get; set; }
            public string Especificaciones { get; set; }
            public string Observacion { get; set; }
            public bool NegociacionConNumeros { get; set; }
            public bool ContratoFirmado { get; set; }
            public DateTime FechaVenta { get; set; }
            public DateTime FechaEntrega { get; set; }
            public DatosPagoClienteOrden PagoAnticipo { get; set; }
            public int? Periodicidad { get; set; }
            public IDictionary<int, bool> Requisitos { get; set; }
        }

        internal static VentaDefinitivaPreanalisisDto ObtenerDatosVentaDefinitiva(int ventaId, int usuario)
        {
            if (ventaId <= 0) throw new InvalidOperationException("Identificador de venta no válido.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == ventaId);
                if (venta == null) throw new InvalidOperationException("No se encontró la solicitud de preanálisis.");
                var orden = Cargar(db, ventaId);
                if (!OrdenesDevolucionesService.EsServicioReclamoId(orden.ServicioId))
                    throw new InvalidOperationException("Este flujo de venta definitiva aplica a reclamos de IVA y de Renta.");
                if (orden.Estado != OrdenesDevolucionesService.EstadoPreanalisis || orden.Etapa != "ACEPTADA" || orden.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("La solicitud debe tener el preanálisis aceptado por el cliente antes de registrar la venta definitiva.");
                if (PropuestaComercialRetencionIvaService.EsServicioAplicable(orden.ServicioId)
                    && !PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaId))
                    throw new InvalidOperationException("Debe generar y almacenar la propuesta comercial en Cliente 360 antes de habilitar la venta definitiva.");
                if (OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId))
                {
                    int a1, m1, a2, m2;
                    DateTime fDesdeSol, fHastaSol;
                    ValidarYConstruirPeriodoRetencionIva(orden.ServicioId, venta.anio, venta.mes, venta.anioHasta, venta.mesHasta,
                        out a1, out m1, out a2, out m2, out fDesdeSol, out fHastaSol);
                    if (orden.FechaDesde.Year <= 1900 || orden.FechaHasta.Year <= 1900
                        || orden.FechaDesde.Year != fDesdeSol.Year || orden.FechaDesde.Month != fDesdeSol.Month
                        || orden.FechaHasta.Year != fHastaSol.Year || orden.FechaHasta.Month != fHastaSol.Month)
                    {
                        throw new InvalidOperationException(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                            "Discrepancia de período fiscal entre la solicitud/venta ({0:MM/yyyy} - {1:MM/yyyy}) y la orden ({2:MM/yyyy} - {3:MM/yyyy}). Corrija el período antes de continuar.",
                            fDesdeSol, fHastaSol, orden.FechaDesde, orden.FechaHasta));
                    }
                }
                Autorizar(db, venta, usuario, orden.Departamento);
                var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
                decimal pagosReconocidos = PagoConfirmado(db, venta);
                decimal anticipoStandBy = 0m;
                try
                {
                    anticipoStandBy = db.Database.SqlQuery<decimal>(@"
                        IF OBJECT_ID('dbo.CobranzaPagoValidacion','U') IS NOT NULL AND OBJECT_ID('dbo.CobranzaDocumento','U') IS NOT NULL
                            SELECT ISNULL(SUM(PV.MontoPagado), 0)
                            FROM dbo.CobranzaPagoValidacion PV
                            INNER JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera = PV.IdDocumentoCartera
                            WHERE D.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                              AND D.IdOrigen = @venta
                              AND D.IdCliente = @cliente
                              AND PV.Estado = 'STAND_BY'
                              AND ISNULL(PV.EsGlobal, 0) = 0
                        ELSE
                            SELECT CAST(0 AS DECIMAL(18,2));",
                        new SqlParameter("@venta", venta.sec),
                        new SqlParameter("@cliente", venta.idCliente.GetValueOrDefault())).FirstOrDefault();
                }
                catch { anticipoStandBy = 0m; }

                bool pendienteAnticipo = venta.vendido == true
                    && string.Equals((venta.condicionesPago ?? string.Empty).Trim(), "2", StringComparison.OrdinalIgnoreCase)
                    && venta.total.GetValueOrDefault() > 0m
                    && orden.Etapa == "ACEPTADA"
                    && anticipoStandBy <= 0m
                    && pagosReconocidos <= 0m;

                decimal porcentajeIva = venta.porcentajeIva ?? 15m;
                if (venta.vendido != true && porcentajeIva <= 0m && OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId))
                    porcentajeIva = 15m;

                return new VentaDefinitivaPreanalisisDto
                {
                    VentaId = venta.sec,
                    OrdenId = orden.Id,
                    ClienteId = venta.idCliente.GetValueOrDefault(),
                    ClienteNombre = cliente != null ? cliente.nombreRazonSocial : string.Empty,
                    ServicioId = orden.ServicioId,
                    AnioInicio = venta.anio,
                    MesInicio = venta.mes,
                    AnioHasta = venta.anioHasta,
                    MesHasta = venta.mesHasta,
                    ValorRecuperable = orden.ValorRecuperable ?? venta.valorReclamo ?? 0m,
                    ValorServicioPropuesto = orden.ValorServicioPropuesto ?? 0m,
                    Tasa = venta.TasaDevolucion.GetValueOrDefault(),
                    PorcentajeIva = porcentajeIva,
                    Detalle = venta.Detalle,
                    Especificaciones = venta.Especificaciones,
                    Observacion = venta.observacion,
                    Proceso = venta.proceso,
                    NumCotizacion = venta.NumCotizacion,
                    Departamento = orden.Departamento,
                    VentaDefinitivaRegistradaPendienteAnticipo = pendienteAnticipo,
                    TotalVentaRegistrada = venta.total.GetValueOrDefault(),
                    PagosReconocidos = pagosReconocidos,
                    AnticipoPendienteStandBy = anticipoStandBy,
                    CondicionPagoActual = venta.vendido == true ? (venta.condicionesPago ?? string.Empty).Trim() : string.Empty,
                    Periodicidad = venta.periodicidad,
                    FechaDesde = orden.FechaDesde,
                    FechaHasta = orden.FechaHasta,
                    DocumentoFirmado = OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId)
                        ? DocumentoFirmadoClienteService.ObtenerUltimoAlmacenado(venta.sec, usuario)
                        : null
                };
            }
        }

        internal static string RegistrarVentaDefinitivaReclamo(VentaDefinitivaInput input, int usuario)
        {
            if (input == null || input.VentaId <= 0)
                throw new InvalidOperationException("Datos de venta definitiva no válidos.");
            if (input.Total <= 0m)
                throw new InvalidOperationException("El valor total del servicio debe ser mayor a cero.");
            if (input.CondicionPago != "1" && input.CondicionPago != "2")
                throw new InvalidOperationException("Seleccione una condición de pago válida (CONTADO o CON ANTICIPO).");

            bool conAnticipo = input.CondicionPago == "2";
            bool registrarAnticipoEnEstePaso = conAnticipo && input.PagoAnticipo != null;

            string departamentoOrigen;
            bool requiereArrastre;
            bool requiereRentaFlujo;
            using (var consulta = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ordenCheck = Cargar(consulta, input.VentaId);
                if (!OrdenesDevolucionesService.EsServicioReclamoId(ordenCheck.ServicioId))
                    throw new InvalidOperationException("Este flujo aplica a reclamos de IVA y de Renta.");
                if (ordenCheck.Estado != OrdenesDevolucionesService.EstadoPreanalisis || ordenCheck.Etapa != "ACEPTADA" || ordenCheck.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("La orden ya fue procesada o no tiene aceptación del cliente.");
                if (!conAnticipo && OrdenesDevolucionesService.EsServicioReclamoId(ordenCheck.ServicioId))
                {
                    VentaSinAnticipoAutorizacionService.ValidarPuedeRegistrarSinAnticipo(input.VentaId, usuario);
                }
                if (OrdenesDevolucionesService.EsServicioRentaId(ordenCheck.ServicioId)
                    && (input.ValorReclamo <= 0m || input.TasaDevolucion <= 0m || input.TasaDevolucion > 100m))
                    throw new InvalidOperationException("Ingrese un valor recuperable mayor a cero y una tasa válida para el reclamo.");
                departamentoOrigen = ordenCheck.Departamento;
                requiereArrastre = ArrastreIvaRepository.EsServicioAutorizado(ordenCheck.ServicioId);
                requiereRentaFlujo = OrdenesDevolucionesService.EsReclamoRentaId(ordenCheck.ServicioId);
                if (OrdenesDevolucionesService.EsServicioRetencionIvaId(ordenCheck.ServicioId))
                {
                    if (!PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(input.VentaId))
                        throw new InvalidOperationException("Debe generar y almacenar la propuesta comercial en Cliente 360 antes de registrar la venta definitiva.");
                    if (!ContratoServiciosRetencionIvaService.TieneContratoFirmadoAlmacenadoEnCliente360(input.VentaId))
                        throw new InvalidOperationException("Debe adjuntar y almacenar en Cliente 360 el contrato firmado por el cliente para cerrar la venta definitiva.");

                    var ventaCheck = consulta.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == input.VentaId);
                    int a1, m1, a2, m2;
                    DateTime fDesdeSol, fHastaSol;
                    ValidarYConstruirPeriodoRetencionIva(ordenCheck.ServicioId,
                        ventaCheck == null ? null : ventaCheck.anio,
                        ventaCheck == null ? null : ventaCheck.mes,
                        ventaCheck == null ? null : ventaCheck.anioHasta,
                        ventaCheck == null ? null : ventaCheck.mesHasta,
                        out a1, out m1, out a2, out m2, out fDesdeSol, out fHastaSol);
                    if (ordenCheck.FechaDesde.Year <= 1900 || ordenCheck.FechaHasta.Year <= 1900
                        || ordenCheck.FechaDesde.Year != fDesdeSol.Year || ordenCheck.FechaDesde.Month != fDesdeSol.Month
                        || ordenCheck.FechaHasta.Year != fHastaSol.Year || ordenCheck.FechaHasta.Month != fHastaSol.Month)
                        throw new InvalidOperationException("Existe una discrepancia entre el período fiscal de la solicitud y el registrado en la orden.");

                    string detalleSemestre;
                    ValidarCoherenciaPeriodoYPeriodicidad(ordenCheck.ServicioId, input.Periodicidad, ordenCheck.FechaDesde, ordenCheck.FechaHasta, out detalleSemestre);
                }
            }

            // Paso 1 separado (CON ANTICIPO): guarda la venta definitiva sin crear pagos todavía y abre modal de anticipo.
            if (conAnticipo && !registrarAnticipoEnEstePaso)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    var venta = HistorialDevueltasService.CargarVenta(db, input.VentaId);
                    Autorizar(db, venta, usuario, departamentoOrigen);
                    var orden = Cargar(db, input.VentaId);
                    if (orden.Estado != OrdenesDevolucionesService.EstadoPreanalisis || orden.Etapa != "ACEPTADA" || orden.Aceptacion != "ACEPTADA")
                        throw new InvalidOperationException("La orden cambió de estado; no se puede duplicar la venta definitiva.");

                    AplicarTarifaVentaDefinitiva(db, venta, orden, input);
                    AplicarDatosVentaDefinitivaEnEntidad(db, venta, input);
                    Guardar(db, venta, orden, "ACEPTADA", departamentoOrigen, "ACEPTADA",
                        input.ValorReclamo > 0m ? (decimal?)input.ValorReclamo : null,
                        input.Total,
                        "Venta definitiva registrada CON ANTICIPO (Total: USD " + input.Total.ToString("N2", CultureInfo.GetCultureInfo("es-EC")) + "). Pendiente de registro del anticipo para envío a Cobranza.",
                        null, usuario);
                    db.SaveChanges();
                    tx.Commit();
                }
                return "PENDIENTE_ANTICIPO";
            }

            bool requiereFlujo = requiereArrastre || requiereRentaFlujo;
            string destino = conAnticipo ? "COBRANZA" : "ANALISIS";
            string mensajeTransfer = conAnticipo
                ? "Venta definitiva registrada CON ANTICIPO. Enviada a Cobranza para verificación y asignación del anticipo."
                : (requiereFlujo
                    ? "Venta definitiva registrada SIN ANTICIPO. Enviada a Análisis (Flujo) para realizar el análisis tributario."
                    : "Venta definitiva registrada al CONTADO. Enviada a Órdenes Aceptadas para el trámite SRI.");

            Transferir(input.VentaId, destino, mensajeTransfer, usuario, (db, venta) =>
            {
                Autorizar(db, venta, usuario, departamentoOrigen);
                var orden = Cargar(db, input.VentaId);
                if (orden.Estado != OrdenesDevolucionesService.EstadoPreanalisis || orden.Etapa != "ACEPTADA" || orden.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("La orden cambió de estado; no se puede duplicar la venta definitiva.");

                AplicarTarifaVentaDefinitiva(db, venta, orden, input);
                AplicarDatosVentaDefinitivaEnEntidad(db, venta, input);

                if (conAnticipo)
                {
                    ValidarDatosAnticipo(input.PagoAnticipo, input.Total);
                    RegistrarAnticipoStandByEnTransaccionInterno(db, venta, orden, input.PagoAnticipo, usuario);
                }
                else
                {
                    db.Database.ExecuteSqlCommand("UPDATE dbo.GTORDENESDEVOLUCIONES SET Estado='PROCESAR',FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden;",
                        new SqlParameter("@orden", orden.Id), new SqlParameter("@usuario", usuario));
                    venta.asignacionUsuario = orden.ResponsableAnalisisId;
                    Guardar(db, venta, orden, requiereFlujo ? "ACEPTADA" : "ORDENES_ACEPTADAS", "ANALISIS", "ACEPTADA",
                        input.ValorReclamo > 0m ? (decimal?)input.ValorReclamo : null,
                        input.Total, mensajeTransfer, null, usuario);
                    PrepararOportunidad(db, venta, usuario);
                }
            });

            return !conAnticipo && requiereFlujo ? "FLUJO" : destino;
        }

        internal static void RegistrarAnticipoVentaDefinitivaReclamo(int ventaId, DatosPagoClienteOrden pago, int usuario)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta definitiva no válido.");

            string departamentoOrigen;
            decimal totalVenta;
            using (var consulta = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ventaCheck = consulta.GTCLIENTESSERVICIOS.SingleOrDefault(v => v.sec == ventaId);
                if (ventaCheck == null || ventaCheck.vendido != true || !string.Equals((ventaCheck.condicionesPago ?? string.Empty).Trim(), "2", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La venta definitiva CON ANTICIPO debe guardarse primero antes de registrar el anticipo.");
                totalVenta = ventaCheck.total.GetValueOrDefault();
                if (totalVenta <= 0m)
                    throw new InvalidOperationException("El valor total de la venta definitiva debe ser mayor a cero.");
                var ordenCheck = Cargar(consulta, ventaId);
                if (!OrdenesDevolucionesService.EsServicioReclamoId(ordenCheck.ServicioId))
                    throw new InvalidOperationException("Este registro de anticipo aplica a reclamos de IVA y de Renta.");
                if (PropuestaComercialRetencionIvaService.EsServicioAplicable(ordenCheck.ServicioId)
                    && !PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaId))
                    throw new InvalidOperationException("Debe existir una propuesta comercial almacenada en Cliente 360 antes de registrar el anticipo.");
                if (OrdenesDevolucionesService.EsServicioReclamoId(ordenCheck.ServicioId))
                {
                    var estadoTarifaAnt = CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(
                        consulta, ordenCheck.ServicioId, ventaId, ordenCheck.ValorRecuperable ?? 0m);
                    if (estadoTarifaAnt.TieneSolicitudPendiente)
                        throw new InvalidOperationException("Existe una solicitud de cambio de tarifa pendiente de autorización. No se puede registrar el anticipo hasta que sea resuelta.");
                    if (estadoTarifaAnt.TieneContrapropuestaPendiente)
                        throw new InvalidOperationException("Existe una contrapropuesta de tarifa pendiente de respuesta del cliente. No se puede registrar el anticipo.");
                    if (estadoTarifaAnt.EstaCerradaSinVenta)
                        throw new InvalidOperationException("La oportunidad fue cerrada sin venta por tarifa. No se puede registrar el anticipo.");
                }
                if (ordenCheck.Estado != OrdenesDevolucionesService.EstadoPreanalisis || ordenCheck.Etapa != "ACEPTADA" || ordenCheck.Aceptacion != "ACEPTADA")
                    throw new InvalidOperationException("El anticipo de esta venta ya fue enviado a Cobranza o la orden cambió de etapa.");
                departamentoOrigen = ordenCheck.Departamento;
            }

            if (pago != null && pago.PorcentajeAnticipo.HasValue)
            {
                decimal saldoRestante;
                decimal anticipoCalculado = CalcularAnticipoPorPorcentaje(totalVenta, pago.PorcentajeAnticipo.Value, out saldoRestante);
                pago.MontoPagado = anticipoCalculado;
                var culturaEc = CultureInfo.GetCultureInfo("es-EC");
                string etiquetaPct = string.Format("Anticipo {0}% (USD {1} de USD {2}; saldo restante USD {3})",
                    pago.PorcentajeAnticipo.Value.ToString("0.##", culturaEc),
                    anticipoCalculado.ToString("N2", culturaEc),
                    totalVenta.ToString("N2", culturaEc),
                    saldoRestante.ToString("N2", culturaEc));
                string obsActual = (pago.Observacion ?? string.Empty).Trim();
                if (obsActual.IndexOf("Anticipo ", StringComparison.OrdinalIgnoreCase) < 0)
                    pago.Observacion = string.IsNullOrEmpty(obsActual) ? etiquetaPct : (etiquetaPct + " · " + obsActual);
            }

            ValidarDatosAnticipo(pago, totalVenta);

            Transferir(ventaId, "COBRANZA",
                "Anticipo registrado en venta definitiva. Enviado a Cobranza (STAND_BY) para verificación y asignación.",
                usuario, (db, venta) =>
                {
                    Autorizar(db, venta, usuario, departamentoOrigen);
                    var orden = Cargar(db, ventaId);
                    if (orden.Estado != OrdenesDevolucionesService.EstadoPreanalisis || orden.Etapa != "ACEPTADA" || orden.Aceptacion != "ACEPTADA")
                        throw new InvalidOperationException("El anticipo ya fue enviado a Cobranza anteriormente; no se permite duplicar el registro.");
                    if (venta.vendido != true || !string.Equals((venta.condicionesPago ?? string.Empty).Trim(), "2", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("La venta definitiva no se encuentra en condición CON ANTICIPO.");

                    venta.anticipo = 0m; // Nunca reconocer anticipo hasta validación y asignación de Cobranza.
                    RegistrarAnticipoStandByEnTransaccionInterno(db, venta, orden, pago, usuario);
                });
        }

        private static void ValidarDatosAnticipo(DatosPagoClienteOrden pago, decimal totalVenta)
        {
            if (pago == null || pago.MontoPagado <= 0m)
                throw new InvalidOperationException("Ingrese un valor de anticipo mayor a cero.");
            if (pago.MontoPagado > totalVenta)
                throw new InvalidOperationException("El anticipo no puede superar el valor total del servicio (USD " + totalVenta.ToString("N2", CultureInfo.GetCultureInfo("es-EC")) + ").");
            if (pago.FechaPago == DateTime.MinValue || pago.FechaPago.Year < 2000 || pago.FechaPago > DateTime.Today.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de anticipo válida.");
            if (string.IsNullOrWhiteSpace(pago.MetodoPago))
                throw new InvalidOperationException("Seleccione el método de pago del anticipo.");
            if (string.Equals(pago.MetodoPago.Trim(), "TRANSFERENCIA", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(pago.RutaArchivo))
                throw new InvalidOperationException("El archivo del comprobante (imagen) es obligatorio para pagos por transferencia.");
        }

        private static void AplicarTarifaVentaDefinitiva(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, Orden orden, VentaDefinitivaInput input)
        {
            if (venta.vendido == true)
                throw new InvalidOperationException("La venta definitiva ya fue registrada.");

            decimal recuperable = orden.ValorRecuperable ?? venta.valorReclamo.GetValueOrDefault();
            decimal tarifa = CambioTarifaAutorizacionService.ValidarPuedeCerrarVentaDefinitiva(
                db, orden.ServicioId, input.VentaId, recuperable, input.TasaDevolucion);
            decimal porcentajeIva = OrdenesDevolucionesService.EsServicioRetencionIvaId(orden.ServicioId) && input.PorcentajeIva <= 0m
                ? 15m : input.PorcentajeIva;
            var resumen = CalcularResumenDevolucion(recuperable, tarifa, input.DescuentoPorcentaje, input.CargoExtra, porcentajeIva);
            if (resumen.Total <= 0m)
                throw new InvalidOperationException("El valor total del servicio debe ser mayor a cero.");

            input.ValorReclamo = recuperable;
            input.TasaDevolucion = tarifa;
            input.ValorBase = resumen.PrecioBase;
            input.ValorIva = resumen.ValorIva;
            input.Total = resumen.Total;
        }

        private static void AplicarDatosVentaDefinitivaEnEntidad(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta, VentaDefinitivaInput input)
        {
            venta.valorReclamo = input.ValorReclamo > 0m ? (decimal?)input.ValorReclamo : venta.valorReclamo;
            venta.TasaDevolucion = input.TasaDevolucion > 0m ? (decimal?)input.TasaDevolucion : venta.TasaDevolucion;
            venta.valor = input.ValorBase;
            venta.rebaja = input.DescuentoPorcentaje.ToString("0.##", CultureInfo.InvariantCulture);
            venta.cargoExtra = input.CargoExtra;
            venta.porcentajeIva = input.PorcentajeIva;
            venta.iva = input.ValorIva;
            venta.total = input.Total;
            venta.anticipo = 0m; // El anticipo se reconoce solo cuando Cobranza lo verifica y asigna.
            venta.condicionesPago = input.CondicionPago;
            venta.Detalle = string.IsNullOrWhiteSpace(input.Detalle) ? venta.Detalle : input.Detalle.Trim();
            venta.Especificaciones = input.Especificaciones == null ? venta.Especificaciones : input.Especificaciones.Trim();
            venta.observacion = input.Observacion == null ? venta.observacion : input.Observacion.Trim();
            var contratoFirmadoDoc = OrdenesDevolucionesService.EsServicioRetencionIvaId(venta.idServicio.GetValueOrDefault())
                ? ContratoServiciosRetencionIvaService.ObtenerUltimoContratoFirmado(venta.sec)
                : null;
            if (contratoFirmadoDoc != null && contratoFirmadoDoc.ArchivoConfirmadoEnDisco)
            {
                venta.ContratoFirmado = true;
                venta.FechaContratoFirmado = venta.FechaContratoFirmado ?? contratoFirmadoDoc.FechaRegistro;
                venta.ContratoArchivoNombre = contratoFirmadoDoc.ArchivoNombre;
                venta.ContratoArchivoRuta = contratoFirmadoDoc.ArchivoRuta;
                venta.FechaContratoCarga = contratoFirmadoDoc.FechaRegistro;
                venta.UsuarioContratoCarga = contratoFirmadoDoc.UsuarioId;
            }
            else
            {
                venta.ContratoFirmado = input.ContratoFirmado;
                if (input.ContratoFirmado && !venta.FechaContratoFirmado.HasValue)
                    venta.FechaContratoFirmado = DateTime.Now;
            }
            venta.FechaVenta = input.FechaVenta.Date;
            venta.FechaEntrega = input.FechaEntrega.Date;
            venta.estado = "PROCESADO";
            venta.EstadoPago = "PENDIENTE";
            venta.vendido = true;
            if (input.Periodicidad.HasValue)
                venta.periodicidad = input.Periodicidad;
            if (input.Requisitos != null)
                VentaRevisionService.GuardarRequisitos(db, venta.sec, input.Requisitos, true);

            db.Database.ExecuteSqlCommand(
                "UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=@neg WHERE sec=@sec;",
                new SqlParameter("@neg", input.NegociacionConNumeros ? 1 : 0),
                new SqlParameter("@sec", venta.sec));
        }

        private static void RegistrarAnticipoStandByEnTransaccionInterno(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, Orden orden, DatosPagoClienteOrden pago, int usuario)
        {
            Guardar(db, venta, orden, "EN_COBRANZA", "COBRANZA", "ACEPTADA",
                venta.valorReclamo.GetValueOrDefault() > 0m ? venta.valorReclamo : null,
                venta.total,
                "Anticipo registrado (USD " + pago.MontoPagado.ToString("N2", CultureInfo.GetCultureInfo("es-EC")) + "). Enviado a Cobranza (STAND_BY) para verificación y asignación.",
                null, usuario);
            db.SaveChanges();
            CrearCarterasAceptadas(db, venta.sec, usuario);

            int idDocumentoCartera = db.Database.SqlQuery<int>(@"
                SELECT TOP 1 IdDocumentoCartera
                FROM dbo.CobranzaDocumento WITH (UPDLOCK, HOLDLOCK)
                WHERE OrigenDocumento = 'GTCLIENTESSERVICIOS'
                  AND IdOrigen = @venta
                  AND IdCliente = @cliente
                ORDER BY IdDocumentoCartera DESC;",
                new SqlParameter("@venta", venta.sec),
                new SqlParameter("@cliente", venta.idCliente.GetValueOrDefault())).FirstOrDefault();

            if (idDocumentoCartera <= 0)
                throw new InvalidOperationException("No se pudo crear el documento de cartera en Cobranza para registrar el anticipo.");

            int yaStandBy = db.Database.SqlQuery<int>(@"
                SELECT COUNT(1)
                FROM dbo.CobranzaPagoValidacion WITH (UPDLOCK, HOLDLOCK)
                WHERE IdDocumentoCartera = @doc
                  AND IdCliente = @cliente
                  AND Estado = 'STAND_BY'
                  AND ISNULL(EsGlobal, 0) = 0;",
                new SqlParameter("@doc", idDocumentoCartera),
                new SqlParameter("@cliente", venta.idCliente.GetValueOrDefault())).Single();
            if (yaStandBy > 0)
                throw new InvalidOperationException("Ya existe un anticipo pendiente de validación (STAND_BY) para esta venta. No se permite duplicar el anticipo.");

            db.Database.ExecuteSqlCommand(@"
                UPDATE dbo.CobranzaDocumento
                   SET Activo = CASE WHEN SaldoPendiente > 0 THEN 1 ELSE Activo END,
                       FechaActualizacion = GETDATE(),
                       UsuarioActualizacion = @usuario
                 WHERE IdDocumentoCartera = @doc;",
                new SqlParameter("@doc", idDocumentoCartera),
                new SqlParameter("@usuario", usuario));

            var cn = (SqlConnection)db.Database.Connection;
            var sqlTx = (SqlTransaction)db.Database.CurrentTransaction.UnderlyingTransaction;
            new Clases.CobranzaDataAccess().RegistrarPagoStandByEnTransaccion(cn, sqlTx, new Clases.CobranzaPagoInput
            {
                IdCliente = venta.idCliente.GetValueOrDefault(),
                IdDocumentoCartera = idDocumentoCartera,
                FechaPago = pago.FechaPago,
                MontoPagado = pago.MontoPagado,
                MetodoPago = pago.MetodoPago.Trim(),
                Referencia = (pago.Referencia ?? string.Empty).Trim(),
                Observacion = (pago.Observacion ?? string.Empty).Trim(),
                UsuarioRegistro = usuario,
                NombreArchivo = pago.NombreArchivo,
                RutaArchivo = pago.RutaArchivo,
                TipoArchivo = pago.TipoArchivo,
                TamanoBytes = pago.TamanoBytes
            });

            string detallePago = "Anticipo registrado para validación en Cobranza (STAND_BY): $"
                + pago.MontoPagado.ToString("N2", CultureInfo.GetCultureInfo("es-EC"))
                + " · Método: " + pago.MetodoPago.Trim()
                + (string.IsNullOrWhiteSpace(pago.Referencia) ? string.Empty : " · Ref: " + pago.Referencia.Trim());
            Guardar(db, venta, orden, "EN_COBRANZA", "COBRANZA", "ACEPTADA",
                null, null, detallePago, null, usuario);
        }
    }
}
