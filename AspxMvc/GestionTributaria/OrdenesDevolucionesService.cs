using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    internal static class OrdenesDevolucionesService
    {
        internal const string EstadoPreanalisis = "PREANALISIS";
        internal const string EstadoProcesar = "PROCESAR";
        internal const string EstadoCancelar = "CANCELAR";
        internal const string EstadoFinalizado = "FINALIZADO";

        internal static bool EsTerceraEdad(string servicio)
        {
            return Normalizar(servicio) == "DEVOLUCION IVA TERCERA EDAD";
        }

        internal static int ObtenerGrupoTerceraEdad(int clienteId)
        {
            DataTable grupo = Consultar("SELECT Grupo FROM GTCLIENTEGRUPOTERCERAEDAD WHERE ClienteId=@cliente",
                new SqlParameter("@cliente", clienteId));
            return grupo.Rows.Count == 0 ? 2 : Convert.ToInt32(grupo.Rows[0]["Grupo"], CultureInfo.InvariantCulture);
        }

        internal static void RegistrarGrupoTerceraEdad(Datos.DB_9AE444_facturacionAvEntities contexto,
            int clienteId, int usuarioId)
        {
            contexto.Database.ExecuteSqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM GTCLIENTEGRUPOTERCERAEDAD WITH (UPDLOCK, HOLDLOCK) WHERE ClienteId=@cliente)
    INSERT INTO GTCLIENTEGRUPOTERCERAEDAD (ClienteId, Grupo, FechaAsignacion, AsignadoPor)
    VALUES (@cliente, 2, GETDATE(), @usuario);",
                new SqlParameter("@cliente", clienteId), new SqlParameter("@usuario", usuarioId));
        }

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        internal static DataTable ObtenerServiciosPermitidos()
        {
            const string consulta = @"
SELECT idServicio, descripcion
FROM GTSERVICIOS
WHERE UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS',
    'DEVOLUCION IVA TERCERA EDAD',
    'RECLAMO DE IVA EMPRESAS',
    'RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS',
    'RECLAMO DE RENTA NATURALES')
ORDER BY descripcion;";
            return Consultar(consulta);
        }

        internal static DataRow ObtenerCliente(int clienteId)
        {
            DataTable tabla = Consultar(@"
SELECT TOP (1) C.codCliente, C.nombreRazonSocial, C.idVendedor, C.idEjecutivoCuenta,
       COALESCE(NULLIF(V.nombre,''), NULLIF(U.usu_nombre,''), 'Sin vendedor asignado') AS Vendedor
FROM CLIENTES C
LEFT JOIN VENDEDOR V ON V.idUsuario=C.idVendedor
LEFT JOIN Usuario U ON U.usu_secuencial=C.idVendedor
WHERE C.codCliente=@cliente AND C.estado='A';",
                new SqlParameter("@cliente", clienteId));
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0];
        }

        internal static DateTime CalcularFechaEntrega(string servicio, DateTime fechaVenta)
        {
            string nombre = Normalizar(servicio);
            int dias = nombre == "DEVOLUCION IVA DISCAPACITADOS" || nombre == "DEVOLUCION IVA TERCERA EDAD"
                ? 2
                : nombre == "RECLAMO DE IVA EMPRESAS" || nombre == "RECLAMO DE RENTA EMPRESAS" ? 10 : 5;
            return SumarDiasHabiles(fechaVenta.Date, dias);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, 0m, 0m, 0m, 0m, 0m, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, out string numeroCotizacionGenerado)
        {
            numeroCotizacionGenerado = string.Empty;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");
            if (fechaDesde.Date > fechaHasta.Date)
                throw new InvalidOperationException("La fecha desde no puede ser posterior a la fecha hasta.");
            if (fechaEntrega.Date < DateTime.Today)
                throw new InvalidOperationException("La fecha de entrega no puede ser anterior a la fecha de venta.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        DataTable cliente = Consultar(conexion, transaccion, @"
SELECT TOP (1) codCliente,idVendedor,idEjecutivoCuenta
FROM CLIENTES WITH (UPDLOCK,HOLDLOCK)
WHERE codCliente=@cliente AND estado='A';", new SqlParameter("@cliente", clienteId));
                        if (cliente.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un cliente activo.");

                        DataTable servicio = Consultar(conexion, transaccion, @"
SELECT TOP (1) idServicio,descripcion
FROM GTSERVICIOS
WHERE idServicio=@servicio AND UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS','DEVOLUCION IVA TERCERA EDAD',
    'RECLAMO DE IVA EMPRESAS','RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS','RECLAMO DE RENTA NATURALES');",
                            new SqlParameter("@servicio", servicioId));
                        if (servicio.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un servicio de devolución válido.");

                        proceso = (proceso ?? string.Empty).Trim();
                        if (proceso.Length == 0)
                            throw new InvalidOperationException("Ingrese el número del proceso.");

                        int repetidos = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTCLIENTESSERVICIOS WITH (UPDLOCK,HOLDLOCK) WHERE proceso=@proceso AND ISNULL(estadoEliminado,'NO')<>'SI'",
                            new SqlParameter("@proceso", proceso)), CultureInfo.InvariantCulture);
                        if (repetidos > 0)
                            throw new InvalidOperationException("Ya existe una venta con ese número de proceso.");

                        int vendedor = cliente.Rows[0]["idVendedor"] == DBNull.Value ? 0 : Convert.ToInt32(cliente.Rows[0]["idVendedor"]);
                        object ejecutivo = cliente.Rows[0]["idEjecutivoCuenta"] == DBNull.Value
                            ? (object)DBNull.Value : cliente.Rows[0]["idEjecutivoCuenta"];
                        string nombreServicio = Convert.ToString(servicio.Rows[0]["descripcion"]);
                        DateTime hoy = DateTime.Today;

                        using (SqlCommand comando = new SqlCommand(@"
INSERT INTO GTCLIENTESSERVICIOS
    (idCliente,idServicio,NumCotizacion,fechaRegistro,idVendedor1,FechaVenta,Detalle,
     Especificaciones,FechaEntrega,valor,iva,total,proceso,anticipo,aprobacion,
     estadoProceso,asignacionUsuario,idUser,estadoAprobado,rebaja,anio,mes,
     estado,porcentajeIva,anioHasta,mesHasta,idEjecutivoCuenta,lineaServicio,
     vendido,cantidad,ContratoFirmado,EstadoPago,estadoEliminado,TasaDevolucion,valorReclamo)
OUTPUT INSERTED.sec
VALUES
    (@cliente,@servicio,@cotizacion,@registro,@vendedor,@venta,@detalle,
     @especificaciones,@entrega,@valor,@iva,@total,@proceso,0,'NO REQUIERE APROBACION',
     6,NULL,@usuario,'APROBADO','0',@anio,@mes,
     'PROCESADO',15,@anioHasta,@mesHasta,@ejecutivo,'TRIBUTARIA',
     0,1,0,'PENDIENTE','NO',@tasa,@valorReclamo);", conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@cliente", clienteId);
                            comando.Parameters.AddWithValue("@servicio", servicioId);
                            comando.Parameters.AddWithValue("@cotizacion", string.IsNullOrWhiteSpace(numeroCotizacion) ? (object)DBNull.Value : numeroCotizacion.Trim());
                            comando.Parameters.AddWithValue("@registro", DateTime.Now);
                            comando.Parameters.AddWithValue("@vendedor", vendedor > 0 ? (object)vendedor : DBNull.Value);
                            comando.Parameters.AddWithValue("@venta", hoy);
                            comando.Parameters.AddWithValue("@detalle", string.IsNullOrWhiteSpace(detalle) ? nombreServicio : detalle.Trim());
                            comando.Parameters.AddWithValue("@especificaciones", (especificaciones ?? string.Empty).Trim());
                            comando.Parameters.AddWithValue("@entrega", fechaEntrega.Date);
                            comando.Parameters.AddWithValue("@valor", valor);
                            comando.Parameters.AddWithValue("@iva", iva);
                            comando.Parameters.AddWithValue("@total", total);
                            comando.Parameters.AddWithValue("@proceso", proceso);
                            comando.Parameters.AddWithValue("@usuario", usuarioId);
                            if (!string.IsNullOrWhiteSpace(anioFiscal))
                            {
                                comando.Parameters.AddWithValue("@anio", anioFiscal.Trim());
                                comando.Parameters.AddWithValue("@mes", DBNull.Value);
                                comando.Parameters.AddWithValue("@anioHasta", DBNull.Value);
                                comando.Parameters.AddWithValue("@mesHasta", DBNull.Value);
                            }
                            else
                            {
                                comando.Parameters.AddWithValue("@anio", fechaDesde.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mes", NombreMes(fechaDesde.Month));
                                comando.Parameters.AddWithValue("@anioHasta", fechaHasta.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mesHasta", NombreMes(fechaHasta.Month));
                            }
                            comando.Parameters.AddWithValue("@ejecutivo", ejecutivo);
                            comando.Parameters.AddWithValue("@tasa", tasa > 0 ? (object)tasa : DBNull.Value);
                            comando.Parameters.AddWithValue("@valorReclamo", valorReclamo > 0 ? (object)valorReclamo : DBNull.Value);
                            int ventaId = Convert.ToInt32(comando.ExecuteScalar(), CultureInfo.InvariantCulture);

                            numeroCotizacionGenerado = string.IsNullOrWhiteSpace(numeroCotizacion)
                                ? "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture)
                                : numeroCotizacion.Trim();

                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion=@cotizacion WHERE sec=@venta",
                                new SqlParameter("@cotizacion", numeroCotizacionGenerado), new SqlParameter("@venta", ventaId));
                            Ejecutar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId,Estado,FechaDesde,FechaHasta,FechaCreacion,CreadoPor,FechaActualizacion,ActualizadoPor)
VALUES (@venta,@estado,@desde,@hasta,GETDATE(),@usuario,GETDATE(),@usuario);",
                                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@desde", fechaDesde.Date), new SqlParameter("@hasta", fechaHasta.Date),
                                new SqlParameter("@usuario", usuarioId));

                            Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Orden de devolución creada"); transaccion.Commit();
                            return ventaId;
                        }
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        internal static DataTable ConsultarOrdenes(string cliente, string proceso, string estado, int servicioId,
            DateTime? desde, DateTime? hasta, int clienteId = 0)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            string filtro = string.Empty;
            if (clienteId > 0)
            {
                filtro += " AND V.idCliente=@clienteId";
                parametros.Add(new SqlParameter("@clienteId", clienteId));
            }
            else if (!string.IsNullOrWhiteSpace(cliente))
            {
                filtro += " AND C.nombreRazonSocial LIKE @cliente";
                parametros.Add(new SqlParameter("@cliente", "%" + cliente.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(proceso))
            {
                filtro += " AND V.proceso LIKE @proceso";
                parametros.Add(new SqlParameter("@proceso", "%" + proceso.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(estado))
            {
                filtro += " AND O.Estado=@estado";
                parametros.Add(new SqlParameter("@estado", estado));
            }
            else
                filtro += " AND O.Estado IN ('PREANALISIS','PROCESAR') AND ISNULL(V.estadoProceso,0) IN (2,6)";
            if (servicioId > 0)
            {
                filtro += " AND V.idServicio=@servicio";
                parametros.Add(new SqlParameter("@servicio", servicioId));
            }
            if (desde.HasValue)
            {
                filtro += " AND V.FechaVenta>=@desde";
                parametros.Add(new SqlParameter("@desde", desde.Value.Date));
            }
            if (hasta.HasValue)
            {
                filtro += " AND V.FechaVenta<DATEADD(DAY,1,@hasta)";
                parametros.Add(new SqlParameter("@hasta", hasta.Value.Date));
            }

            bool gestionDisponible = OrdenesDevolucionesGestionService.EstructuraDisponible();
            if (gestionDisponible && string.IsNullOrWhiteSpace(estado)) filtro += " AND G.OrdenId IS NULL";
            return Consultar(@"
SELECT O.Id AS OrdenId,V.sec AS VentaId,V.proceso AS Proceso,V.NumCotizacion,
       ISNULL(Vendedor.Nombre,'Sin asignar') AS Vendedor,
       ISNULL(Ejecutivo.usu_nombre,'Sin asignar') AS Ejecutivo,
       V.FechaVenta AS Ingreso,V.FechaEntrega AS EntregaMax,
       ISNULL(C.codigo,'') AS Codigo,C.nombreRazonSocial AS Cliente,
       S.descripcion AS Servicio,V.Detalle,V.Especificaciones,ISNULL(V.valorReclamo,0) AS ValorSolicitado,
       O.FechaDesde,O.FechaHasta,O.Estado,V.estadoProceso,V.asignacionUsuario,
       ISNULL(Analista.usu_nombre,'Sin asignar') AS Analista," + (gestionDisponible ? "ISNULL(G.Etapa,'')" : "CAST('' AS varchar(25))")
       + " AS EtapaGestion,CAST(" + (gestionDisponible ? "1" : "0") + @" AS bit) AS GestionDisponible
FROM GTORDENESDEVOLUCIONES O " + (gestionDisponible ? "LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id " : "") + @"
INNER JOIN GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
INNER JOIN CLIENTES C ON C.codCliente=V.idCliente
INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
OUTER APPLY (SELECT TOP (1) VE.nombre FROM VENDEDOR VE
             WHERE VE.idUsuario=V.idVendedor1 OR VE.sec=V.idVendedor1
             ORDER BY CASE WHEN VE.idUsuario=V.idVendedor1 THEN 0 ELSE 1 END) Vendedor
LEFT JOIN Usuario Ejecutivo ON Ejecutivo.usu_secuencial=V.idEjecutivoCuenta
LEFT JOIN Usuario Analista ON Analista.usu_secuencial=V.asignacionUsuario
WHERE ISNULL(V.estadoEliminado,'NO')<>'SI'
  AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
       OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')" + filtro + @"
ORDER BY CASE O.Estado WHEN 'PROCESAR' THEN 1 WHEN 'PREANALISIS' THEN 2 WHEN 'CANCELAR' THEN 3 ELSE 4 END,
         O.FechaCreacion DESC;", parametros.ToArray());
        }

        internal static DataTable ObtenerAnalistas()
        {
            return Clases.AccesoAdministrador.UsuariosActivos(4, 10);
        }

        internal static void ActualizarEstado(int ordenId, string estado, int usuarioId)
        {
            if (estado != EstadoPreanalisis && estado != EstadoProcesar && estado != EstadoCancelar && estado != EstadoFinalizado)
                throw new InvalidOperationException("El estado seleccionado no es válido.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    object pendienteCoordinador = Escalar(conexion, transaccion, @"SELECT COUNT(*)
                        FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
                        WHERE O.Id=@orden AND LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))='3'
                            AND UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) NOT LIKE 'AUTORIZADO%'",
                        new SqlParameter("@orden", ordenId));
                    if (Convert.ToInt32(pendienteCoordinador) > 0)
                        throw new InvalidOperationException("La venta sin anticipo requiere aprobación del coordinador comercial antes de gestionar la orden.");
                    object gestion = Escalar(conexion, transaccion, @"IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NULL SELECT 0;
                        ELSE SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
                        WHERE O.Id=@orden AND (EXISTS(SELECT 1 FROM dbo.GTOrdenDevolucionGestion G WHERE G.OrdenId=O.Id)
                            OR (@estado='FINALIZADO' AND ISNULL(V.EsVentaDevoluciones,0)=1))",
                        new SqlParameter("@orden", ordenId), new SqlParameter("@estado", estado));
                    if (Convert.ToInt32(gestion) > 0)
                        throw new InvalidOperationException("Esta orden tiene una gestión en curso. Continúe desde su bandeja; solo se finaliza manualmente después de CONTESTACIÓN.");
                    if (estado == EstadoProcesar || estado == EstadoFinalizado)
                    {
                        object venta = Escalar(conexion, transaccion,
                            "SELECT VentaId FROM GTORDENESDEVOLUCIONES WHERE Id=@orden",
                            new SqlParameter("@orden", ordenId));
                        if (venta != null)
                            ExigirPagoTerceraEdadGrupo2(conexion, transaccion,
                                Convert.ToInt32(venta, CultureInfo.InvariantCulture));
                    }
                    Ejecutar(conexion, transaccion, @"
UPDATE GTORDENESDEVOLUCIONES
SET Estado=@estado,FechaActualizacion=GETDATE(),ActualizadoPor=@usuario
WHERE Id=@orden;",
                        new SqlParameter("@estado", estado), new SqlParameter("@usuario", usuarioId), new SqlParameter("@orden", ordenId));
                    Ejecutar(conexion, transaccion, @"
UPDATE V SET estadoProceso=CASE WHEN @estado IN ('CANCELAR','FINALIZADO') THEN 1 ELSE 6 END,
             estado=CASE WHEN @estado='CANCELAR' THEN 'ORDEN_DEVOLUCION_CANCELADA'
                         WHEN @estado='FINALIZADO' THEN 'ORDEN_DEVOLUCION_FINALIZADA'
                         ELSE 'PROCESADO' END,
             FechaFinalizacionAnalisis=CASE WHEN @estado='FINALIZADO' THEN GETDATE() ELSE NULL END
FROM GTCLIENTESSERVICIOS V
INNER JOIN GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
WHERE O.Id=@orden;", new SqlParameter("@estado", estado), new SqlParameter("@orden", ordenId));
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, Convert.ToInt32(Escalar(conexion, transaccion, "SELECT VentaId FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=@id", new SqlParameter("@id", ordenId))), usuarioId, "Estado de devolución actualizado"); transaccion.Commit();
                }
            }
        }

        internal static void Asignar(int ordenId, int? analistaId, int usuarioId)
        {
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    if (analistaId.HasValue)
                    {
                        int existe = Convert.ToInt32(Escalar(conexion, transaccion,
                            @"SELECT COUNT(1) FROM Usuario WHERE usu_secuencial=@usuario AND usu_estado='A'
                                AND (tipoUsuario IN (4,10) OR EXISTS(SELECT 1 FROM Usuario A
                                    WHERE A.usu_secuencial=@actor AND A.usu_estado='A' AND A.tipoUsuario=1))",
                            new SqlParameter("@usuario", analistaId.Value), new SqlParameter("@actor", usuarioId)), CultureInfo.InvariantCulture);
                        if (existe == 0)
                            throw new InvalidOperationException("El analista seleccionado no está disponible.");
                    }
                    Ejecutar(conexion, transaccion, @"
UPDATE V SET asignacionUsuario=@analista
FROM GTCLIENTESSERVICIOS V INNER JOIN GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
WHERE O.Id=@orden;
UPDATE GTORDENESDEVOLUCIONES SET FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden;
IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL
BEGIN
    UPDATE dbo.GTOrdenDevolucionGestion SET ResponsableAnalisisId=@analista,UsuarioActualiza=@usuario,FechaActualizacion=GETDATE() WHERE OrdenId=@orden;
    INSERT dbo.GTOrdenDevolucionHistorial(OrdenId,Etapa,Departamento,Aceptacion,ValorRecuperable,ValorServicioPropuesto,Observaciones,Evidencia,UsuarioId)
        SELECT O.Id,G.Etapa,G.Departamento,G.Aceptacion,O.ValorRecuperable,O.ValorServicioPropuesto,'Asignación de Análisis actualizada.',G.Evidencia,@usuario
        FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id WHERE O.Id=@orden;
END;",
                        new SqlParameter("@analista", analistaId.HasValue ? (object)analistaId.Value : DBNull.Value),
                        new SqlParameter("@orden", ordenId), new SqlParameter("@usuario", usuarioId));
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, Convert.ToInt32(Escalar(conexion, transaccion, "SELECT VentaId FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=@id", new SqlParameter("@id", ordenId))), usuarioId, "Analista de devolución asignado"); transaccion.Commit();
                }
            }
        }

        internal static bool Devolver(int ventaId, string destino, string observacion, int usuarioId, int receptorComercial)
        {
            bool resultado = VentasFlujoService.DevolverVenta(ventaId, destino, observacion, usuarioId, receptorComercial);
            if (resultado)
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                using (SqlCommand comando = new SqlCommand("UPDATE GTCLIENTESSERVICIOS SET estado='PROCESADO' WHERE sec=@venta", conexion))
                {
                    comando.Parameters.AddWithValue("@venta", ventaId);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }
            }
            return resultado;
        }

        internal static bool EsServicioDevolucionId(int servicioId)
        {
            return servicioId == 60 || servicioId == 61 || servicioId == 66 ||
                   servicioId == 67 || servicioId == 68 || servicioId == 69;
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden)
        {
            if (ventaId <= 0) return false;
            if (string.IsNullOrEmpty(estadoOrden)) estadoOrden = EstadoPreanalisis;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es válido.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        DataTable venta = Consultar(conexion, transaccion, @"
SELECT TOP (1) sec, idCliente, idServicio, NumCotizacion, anio, mes, anioHasta, mesHasta,
       valorReclamo, TasaDevolucion, valor, iva, total, estado, estadoProceso,condicionesPago,aprobacion,
       ISNULL(EsVentaDevoluciones,0) AS EsVentaDevoluciones
FROM GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @venta AND ISNULL(estadoEliminado, 'NO') <> 'SI';",
                            new SqlParameter("@venta", ventaId));

                        if (venta.Rows.Count == 0)
                            return false;

                        int idServicio = venta.Rows[0]["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(venta.Rows[0]["idServicio"]);
                        if (!EsServicioDevolucionId(idServicio) || !Convert.ToBoolean(venta.Rows[0]["EsVentaDevoluciones"]))
                            return false;

                        bool pendienteCoordinador = Convert.ToString(venta.Rows[0]["condicionesPago"]).Trim() == "3"
                            && !Convert.ToString(venta.Rows[0]["aprobacion"]).Trim().StartsWith("AUTORIZADO", StringComparison.OrdinalIgnoreCase);
                        const string activarVentaSql = @"UPDATE GTCLIENTESSERVICIOS
                            SET estadoProceso=6,estado='PROCESADO',
                                estadoAprobado=CASE WHEN estado='COORDINADORC' THEN 'PENDIENTE' ELSE estadoAprobado END
                            WHERE sec=@venta;";

                        if (estadoOrden == EstadoProcesar)
                            ExigirPagoTerceraEdadGrupo2(conexion, transaccion, ventaId);

                        int yaExiste = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTORDENESDEVOLUCIONES WITH (UPDLOCK, HOLDLOCK) WHERE VentaId = @venta;",
                            new SqlParameter("@venta", ventaId)), CultureInfo.InvariantCulture);

                        if (yaExiste > 0)
                        {
                            if (!pendienteCoordinador && string.Equals(Convert.ToString(venta.Rows[0]["estado"]), "COORDINADORC", StringComparison.OrdinalIgnoreCase))
                                Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));
                            transaccion.Commit();
                            return true;
                        }

                        DateTime hoy = DateTime.Today;
                        DateTime fechaDesde = new DateTime(hoy.Year, 1, 1);
                        DateTime fechaHasta = hoy;

                        string anio = Convert.ToString(venta.Rows[0]["anio"]);
                        string mes = Convert.ToString(venta.Rows[0]["mes"]);
                        string anioHasta = Convert.ToString(venta.Rows[0]["anioHasta"]);
                        string mesHasta = Convert.ToString(venta.Rows[0]["mesHasta"]);

                        int aDesde, aHasta;
                        if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            fechaDesde = new DateTime(aDesde, mDesde > 0 ? mDesde : 1, 1);
                        }

                        if (int.TryParse(anioHasta, out aHasta) && aHasta >= 2000 && aHasta <= 2100)
                        {
                            int mHasta = NumeroMes(mesHasta);
                            int mesH = mHasta > 0 ? mHasta : 12;
                            fechaHasta = new DateTime(aHasta, mesH, DateTime.DaysInMonth(aHasta, mesH));
                        }
                        else if (int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100)
                        {
                            int mDesde = NumeroMes(mes);
                            if (mDesde > 0)
                                fechaHasta = new DateTime(aDesde, mDesde, DateTime.DaysInMonth(aDesde, mDesde));
                            else
                                fechaHasta = new DateTime(aDesde, 12, 31);
                        }

                        if (fechaDesde > fechaHasta)
                        {
                            fechaHasta = fechaDesde;
                        }

                        string cotizacion = Convert.ToString(venta.Rows[0]["NumCotizacion"]);
                        if (string.IsNullOrWhiteSpace(cotizacion))
                        {
                            cotizacion = "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture);
                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion = @cotizacion WHERE sec = @venta;",
                                new SqlParameter("@cotizacion", cotizacion), new SqlParameter("@venta", ventaId));
                        }

                        Ejecutar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId, Estado, FechaDesde, FechaHasta, FechaCreacion, CreadoPor, FechaActualizacion, ActualizadoPor)
VALUES (@venta, @estado, @desde, @hasta, GETDATE(), @usuario, GETDATE(), @usuario);",
                            new SqlParameter("@venta", ventaId),
                            new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@desde", fechaDesde.Date),
                            new SqlParameter("@hasta", fechaHasta.Date),
                            new SqlParameter("@usuario", usuarioId));

                        // Conserva PREANALISIS/PROCESAR mientras Coordinador decide; aún no entra a Análisis.
                        if (!pendienteCoordinador)
                            Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));

                        Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Orden de devolución incorporada desde venta"); transaccion.Commit();
                        return true;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }

        private static void ExigirPagoTerceraEdadGrupo2(SqlConnection conexion, SqlTransaction transaccion, int ventaId)
        {
            object servicio = Escalar(conexion, transaccion, @"
SELECT S.descripcion FROM GTCLIENTESSERVICIOS V
INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio WHERE V.sec=@venta;",
                new SqlParameter("@venta", ventaId));
            if (!EsTerceraEdad(Convert.ToString(servicio))) return;

            DataTable pagos = Consultar(conexion, transaccion, @"
SELECT V.total, V.EstadoPago,
       ISNULL((SELECT SUM(P.pago) FROM GTPAGOSERVICIOS P
               WHERE P.idServicio=V.sec AND ISNULL(P.estado,'')<>'ELIMINADO'),0)
       + ISNULL((SELECT SUM(CP.MontoPagado) FROM CobranzaDocumento D
                 INNER JOIN CobranzaPago CP ON CP.IdDocumentoCartera=D.IdDocumentoCartera
                 WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND D.IdOrigen=V.sec
                   AND ISNULL(CP.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')),0) AS Pagado
FROM GTCLIENTESSERVICIOS V
INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
INNER JOIN GTCLIENTEGRUPOTERCERAEDAD G ON G.ClienteId=V.idCliente AND G.Grupo=2
WHERE V.sec=@venta AND UPPER(LTRIM(RTRIM(S.descripcion)))='DEVOLUCION IVA TERCERA EDAD';",
                new SqlParameter("@venta", ventaId));
            if (pagos.Rows.Count == 0) return;
            decimal total = pagos.Rows[0]["total"] == DBNull.Value ? 0m : Convert.ToDecimal(pagos.Rows[0]["total"]);
            decimal pagado = Convert.ToDecimal(pagos.Rows[0]["Pagado"]);
            if (total <= 0m || pagado < total ||
                !string.Equals(Convert.ToString(pagos.Rows[0]["EstadoPago"]), "PAGADA", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El pago total de Tercera Edad Grupo 2 debe estar confirmado antes de procesar.");
        }

        private static int NumeroMes(string mes)
        {
            if (string.IsNullOrWhiteSpace(mes)) return 0;
            string m = mes.Trim().ToUpperInvariant();
            switch (m)
            {
                case "ENERO": case "01": case "1": return 1;
                case "FEBRERO": case "02": case "2": return 2;
                case "MARZO": case "03": case "3": return 3;
                case "ABRIL": case "04": case "4": return 4;
                case "MAYO": case "05": case "5": return 5;
                case "JUNIO": case "06": case "6": return 6;
                case "JULIO": case "07": case "7": return 7;
                case "AGOSTO": case "08": case "8": return 8;
                case "SEPTIEMBRE": case "09": case "9": return 9;
                case "OCTUBRE": case "10": return 10;
                case "NOVIEMBRE": case "11": return 11;
                case "DICIEMBRE": case "12": return 12;
                default:
                    int num;
                    return int.TryParse(m, out num) && num >= 1 && num <= 12 ? num : 0;
            }
        }

        private static DateTime SumarDiasHabiles(DateTime fecha, int dias)
        {
            DateTime resultado = fecha;
            int agregados = 0;
            while (agregados < dias)
            {
                resultado = resultado.AddDays(1);
                if (resultado.DayOfWeek != DayOfWeek.Saturday && resultado.DayOfWeek != DayOfWeek.Sunday)
                    agregados++;
            }
            return resultado;
        }

        private static string NombreMes(int mes)
        {
            return CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes).ToUpperInvariant();
        }

        internal static string Normalizar(string texto)
        {
            string valor = (texto ?? string.Empty).Trim().ToUpperInvariant();
            return valor.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
        }

        private static DataTable Consultar(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        private static DataTable Consultar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        private static object Escalar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                return comando.ExecuteScalar();
            }
        }

        private static void Ejecutar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                comando.ExecuteNonQuery();
            }
        }
    }
}
