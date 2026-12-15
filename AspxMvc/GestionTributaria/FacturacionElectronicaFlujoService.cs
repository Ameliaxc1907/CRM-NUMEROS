using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    internal sealed class RespuestaRetornoElectronico
    {
        public int VentaId { get; set; }
        public string Proceso { get; set; }
        public string Cliente { get; set; }
        public string Respuesta { get; set; }
        public string RespondidoPor { get; set; }
        public DateTime Fecha { get; set; }
    }

    internal sealed class ContactoProcesoElectronico
    {
        public int ClienteId { get; set; }
        public string Cliente { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
    }

    internal sealed class EvidenciaProcesoElectronico
    {
        public string Nombre { get; set; }
        public string Ruta { get; set; }
    }

    internal sealed class FacturacionElectronicaEvidenciasInfo
    {
        public bool TieneConfirmacion { get; set; }
        public string ConfirmacionNombre { get; set; }
        public string ConfirmacionRutaVirtual { get; set; }
        public string ConfirmacionTipo { get; set; }
        public string ConfirmacionDataUrl { get; set; }
        public string ConfirmacionEstadoTexto { get; set; }

        public bool TieneAprobacion { get; set; }
        public string AprobacionNombre { get; set; }
        public string AprobacionRutaVirtual { get; set; }
        public string AprobacionTipo { get; set; }
        public string AprobacionDataUrl { get; set; }
        public string AprobacionEstadoTexto { get; set; }
        public string PurchaseId { get; set; }
        public string EstadoEfact { get; set; }
    }

    internal sealed class DatosOrdenFacturaElectronica
    {
        public DateTime? FechaVenta { get; set; }
        public string Asesor { get; set; }
        public string SistemaFacturacion { get; set; }
        public string ClienteNumeros { get; set; }
        public string Ruc { get; set; }
        public string DetalleVenta { get; set; }
    }

    internal sealed class FacturaProcesoElectronico
    {
        public int IdFactura { get; set; }
        public string Asesor { get; set; }
        public string FechaEmision { get; set; }
        public string DetalleVenta { get; set; }
        public string SistemaFacturacion { get; set; }
        public string ClienteNumeros { get; set; }
        public string ClienteFactura { get; set; }
        public string Ruc { get; set; }
        public string Direccion { get; set; }
        public string Telefono { get; set; }
        public string Correo { get; set; }
        public string Concepto { get; set; }
        public string Detalle { get; set; }
        public decimal Cantidad { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal FacturacionIva0 { get; set; }
        public decimal FacturacionIva15 { get; set; }
        public decimal Iva15 { get; set; }
        public decimal Total { get; set; }
        public string FormaPagoDescripcion
        {
            get
            {
                switch (FormaPago)
                {
                    case "19": return "TARJETA DE CRÉDITO";
                    case "20": return "OTROS CON UTILIZACIÓN DEL SISTEMA FINANCIERO";
                    case "01": return "SIN UTILIZACIÓN DEL SISTEMA FINANCIERO (EFECTIVO)";
                    default: return EfactFormaPagoDto.CatalogoEstandar.FirstOrDefault(f => f.Codigo == FormaPago)?.Descripcion ?? "—";
                }
            }
        }
        public string Observacion { get; set; }
        public bool Finalizada { get; set; }
        public string NumFactura { get; set; }
        public string EstadoEfact { get; set; }
        public string EstadoSRI { get; set; }
        public bool? FacturaAutorizada { get; set; }
        public string FormaPago { get; set; }
        public string MensajeOperacion { get; set; }
        public long? CodFactura { get; set; }
        public string NumeroAutorizacion { get; set; }
        public string FechaAutorizacion { get; set; }
    }

    internal sealed class ObservacionVentaElectronica
    {
        public DateTime Fecha { get; set; }
        public string UsuarioNombre { get; set; }
        public string Motivo { get; set; }
    }

    internal static class FacturacionElectronicaFlujoService
    {
        internal const int EstadoProceso = 10;

        internal static bool EsPerfilConsulta(int perfil)
        {
            return perfil == 7 || perfil == 13;
        }

        internal static bool PuedeGestionar(Datos.DB_9AE444_facturacionAvEntities db, int usuarioId)
        {
            return usuarioId > 0 && db.Usuario.Any(u => u.usu_secuencial == usuarioId
                && u.usu_estado == "A" && (u.tipoUsuario == 1 || u.tipoUsuario == 5 || u.tipoUsuario == 8));
        }

        internal static List<KeyValuePair<int, string>> UsuariosServicioCliente()
        {
            return Clases.AccesoAdministrador.UsuariosActivos(5, 8).AsEnumerable()
                .Select(u => new KeyValuePair<int, string>(u.Field<int>("usu_secuencial"), u.Field<string>("usu_nombre"))).ToList();
        }

        internal static bool PuedeAsignarGestion(int estado, int asignado, int usuarioId, int perfil)
        {
            bool supervisor = perfil == 1 || perfil == 7 || perfil == 8 || perfil == 13;
            return usuarioId > 0 && (estado == 1 || estado == 3 || estado == EstadoProceso) && (supervisor || perfil == 5);
        }

        internal static bool PuedeAgregarObservacion(int estado, int asignado, int usuarioId, int perfil)
        {
            return (estado == 1 || estado == 3 || estado == EstadoProceso)
                && PuedeAsignarGestion(EstadoProceso, asignado, usuarioId, perfil);
        }

        internal static void AgregarObservacion(int ventaId, int usuarioId, string observacion)
        {
            observacion = (observacion ?? string.Empty).Trim();
            if (observacion.Length == 0 || observacion.Length > 500)
                throw new InvalidOperationException("Ingrese una observación de hasta 500 caracteres.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                int filas = db.Database.ExecuteSqlCommand(@"
                    UPDATE V SET observacion=@observacion
                    FROM GTCLIENTESSERVICIOS V
                    INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                    INNER JOIN Usuario U ON U.usu_secuencial=@usuario AND U.usu_estado='A'
                    WHERE V.sec=@venta AND V.estadoProceso IN (1,3,10)
                        AND U.tipoUsuario IN (1,5,7,8,13)
                        AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')
                        AND UPPER(LTRIM(RTRIM(ISNULL(V.estado,'')))) NOT IN ('COTIZACION','ELIMINADO')
                        AND ISNULL(V.estadoEliminado,'NO')<>'SI';",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@observacion", System.Data.SqlDbType.VarChar, 500) { Value = observacion });
                if (filas != 1)
                    throw new InvalidOperationException("No puede guardar la observación: revise el estado del servicio y sus permisos.");
                int estado = db.GTCLIENTESSERVICIOS.Where(v => v.sec == ventaId).Select(v => v.estadoProceso).First().Value;
                HistorialDevueltasService.Registrar(db, ventaId, estado, estado, "OBSERVACION", observacion, usuarioId);
                transaccion.Commit();
            }
        }

        internal static List<ObservacionVentaElectronica> ObtenerObservaciones(int ventaId, int usuarioId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.SqlQuery<ObservacionVentaElectronica>(@"
                    SELECT H.Fecha, H.UsuarioNombre, H.Motivo
                    FROM (
                        SELECT Id, VentaId, Fecha, UsuarioNombre, Motivo FROM dbo.VentasObservacionesHistorial WHERE Movimiento='OBSERVACION'
                        UNION ALL
                        SELECT Id, VentaId, Fecha, UsuarioNombre, Motivo FROM dbo.VentasDevueltasHistorial WHERE Movimiento='OBSERVACION'
                    ) H
                    INNER JOIN GTCLIENTESSERVICIOS V ON V.sec=H.VentaId
                    INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                    INNER JOIN Usuario U ON U.usu_secuencial=@usuario AND U.usu_estado='A'
                    WHERE V.sec=@venta AND V.estadoProceso IN (1,3,10)
                        AND U.tipoUsuario IN (1,5,7,8,13)
                        AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')
                        AND UPPER(LTRIM(RTRIM(ISNULL(V.estado,'')))) NOT IN ('COTIZACION','ELIMINADO')
                        AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                    ORDER BY H.Fecha DESC,H.Id DESC;",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId)).ToList();
            }
        }

        internal static void AsignarGestion(int ventaId, int responsableId, int usuarioId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var usuario = db.Usuario.FirstOrDefault(u => u.usu_secuencial == usuarioId && u.usu_estado == "A");
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId);
                if (usuario == null || !EsVentaValida(db, venta)
                    || !PuedeAsignarGestion(venta.estadoProceso.GetValueOrDefault(), venta.asignacionUsuario.GetValueOrDefault(),
                        usuarioId, usuario.tipoUsuario.GetValueOrDefault()))
                    throw new InvalidOperationException("No tiene permiso para cambiar la asignación de esta venta.");
                if (responsableId < 0 || (responsableId > 0 && !db.Usuario.Any(u => u.usu_secuencial == responsableId && u.usu_estado == "A"
                    && (usuario.tipoUsuario == 1 || u.tipoUsuario == 5 || u.tipoUsuario == 8))))
                    throw new InvalidOperationException("Seleccione un usuario activo de Servicio al Cliente.");
                int anterior = venta.asignacionUsuario.GetValueOrDefault();
                if (anterior == responsableId) return;
                int filas = db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
                    SET asignacionUsuario=NULLIF(@responsable,0), fechaAnalisis=COALESCE(fechaAnalisis, CONVERT(date, GETDATE()))
                    WHERE sec=@venta AND estadoProceso=@estado AND ISNULL(asignacionUsuario,0)=@anterior;",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@responsable", responsableId),
                    new SqlParameter("@anterior", anterior), new SqlParameter("@estado", venta.estadoProceso.Value));
                if (filas != 1) throw new InvalidOperationException("La asignación cambió. Actualice la bandeja e intente nuevamente.");
                db.Database.ExecuteSqlCommand(@"
                    IF EXISTS(SELECT 1 FROM dbo.FacturacionElectronicaGestion WHERE VentaId=@venta)
                        UPDATE dbo.FacturacionElectronicaGestion SET ResponsableId=@responsable,
                            Estado=CASE WHEN @estado=1 THEN Estado WHEN @responsable=0 THEN 'PENDIENTE' ELSE 'EN_GESTION' END,
                            FechaInicio=COALESCE(FechaInicio,GETDATE()), FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                    ELSE
                        INSERT dbo.FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,FechaInicio,FechaActualizacion)
                        VALUES(@venta,CASE WHEN @estado=1 THEN 'FINALIZADA' WHEN @responsable=0 THEN 'PENDIENTE' ELSE 'EN_GESTION' END,@responsable,GETDATE(),GETDATE());
                    INSERT dbo.FacturacionElectronicaGestionHistorial(VentaId,Evento,Detalle,UsuarioId)
                    SELECT @venta,'ASIGNADA',CASE WHEN @responsable=0 THEN N'Sin asignar' ELSE
                        N'Asignada a '+(SELECT usu_nombre FROM Usuario WHERE usu_secuencial=@responsable) END,@usuario;",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@responsable", responsableId),
                    new SqlParameter("@usuario", usuarioId), new SqlParameter("@estado", venta.estadoProceso.Value));
                Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId, responsableId == 0 ? "Asignación de gestión retirada" : "Responsable de gestión cambiado");
                transaccion.Commit();
            }
        }

        internal static string ValorEstado(int estado, int asignado)
        {
            if (estado == 2) return "6";
            if (estado == 3 || (estado == 10 && asignado > 0)) return "10-GESTION";
            return estado == 1 || estado == 6 || estado == 7 || estado == 11
                ? estado.ToString(CultureInfo.InvariantCulture) : "10";
        }

        internal static bool LiberarGestion(int ventaId, int usuarioId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                if (usuarioId <= 0 || !EsVentaValida(db, venta) || (venta.estadoProceso != EstadoProceso && venta.estadoProceso != 1)
                    || !PuedeGestionar(db, usuarioId)) return false;
                bool reabierta = venta.estadoProceso == 1;
                venta.estadoProceso = EstadoProceso;
                venta.asignacionUsuario = null;
                db.SaveChanges();
                db.Database.ExecuteSqlCommand(@"UPDATE dbo.FacturacionElectronicaGestion
                    SET Estado='PENDIENTE', ResponsableId=0, FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                    INSERT dbo.FacturacionElectronicaGestionHistorial (VentaId,Evento,Detalle,UsuarioId)
                    VALUES (@venta,@evento,N'Orden disponible para gestión en Servicio al Cliente.',@usuario);",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@evento", reabierta ? "REABIERTA" : "LIBERADA"));
                transaccion.Commit();
                return true;
            }
        }
        private const string PrefijoProveedor = "Proveedor de facturación electrónica:";
        internal const string OtroProveedor = "__OTRO_PROVEEDOR__";
        private const string PrefijoInstitucionFacturacion = "FACTURADOR | Sistema de facturacion: ";
        private static readonly string[] Proveedores = { "Facturador SRI", "Efact", "iConta", "Contifico", "Perseo", "Fenix" };

        internal static string NormalizarProveedor(string proveedor)
        {
            proveedor = (proveedor ?? string.Empty).Trim();
            if (proveedor.Length == 0 || proveedor.Length > 100 || proveedor == OtroProveedor || proveedor.Contains("\r") || proveedor.Contains("\n"))
                return string.Empty;
            string buscado = Normalizar(proveedor).Replace(" ", string.Empty).Replace("-", string.Empty);
            foreach (string opcion in Proveedores)
            {
                string normalizado = Normalizar(opcion).Replace(" ", string.Empty).Replace("-", string.Empty);
                if (buscado == normalizado)
                    return opcion;
            }
            return proveedor;
        }

        internal static bool EsProveedorPredefinido(string proveedor)
        {
            return Proveedores.Any(opcion => string.Equals(opcion, proveedor, StringComparison.OrdinalIgnoreCase));
        }

        internal static void RegistrarProveedorPersonalizado(Datos.DB_9AE444_facturacionAvEntities db, int clienteId, string proveedor)
        {
            proveedor = NormalizarProveedor(proveedor);
            if (clienteId <= 0 || string.IsNullOrEmpty(proveedor) || EsProveedorPredefinido(proveedor))
                return;

            string institucion = PrefijoInstitucionFacturacion + proveedor;
            if (!db.CLIENTEPASSWORD.Any(clave => clave.idCliente == clienteId && clave.Institucion == institucion))
            {
                db.CLIENTEPASSWORD.Add(new Datos.CLIENTEPASSWORD
                {
                    idCliente = clienteId,
                    Institucion = institucion
                });
                db.SaveChanges();
            }
        }

        internal static string ExtraerProveedorRegistrado(string detalle)
        {
            foreach (string linea in (detalle ?? string.Empty).Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries))
            {
                string texto = linea.Trim();
                if (texto.StartsWith(PrefijoProveedor, StringComparison.OrdinalIgnoreCase))
                    return NormalizarProveedor(texto.Substring(PrefijoProveedor.Length).Trim());
            }

            string detalleNorm = Normalizar(detalle ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);
            foreach (string opcion in Proveedores)
            {
                if (string.Equals(opcion, "Facturador SRI", StringComparison.OrdinalIgnoreCase))
                    continue;
                string normalizado = Normalizar(opcion).Replace(" ", string.Empty).Replace("-", string.Empty);
                if (detalleNorm.Contains(normalizado))
                    return opcion;
            }

            return string.Empty;
        }

        internal static string ObtenerProveedor(string detalle)
        {
            string proveedor = ExtraerProveedorRegistrado(detalle);
            return string.IsNullOrEmpty(proveedor) ? "Efact" : proveedor;
        }

        internal static string AplicarProveedor(string detalle, string proveedor)
        {
            proveedor = NormalizarProveedor(proveedor);
            if (string.IsNullOrEmpty(proveedor))
                return detalle ?? string.Empty;

            List<string> lineas = (detalle ?? string.Empty)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .Where(a => !a.StartsWith(PrefijoProveedor, StringComparison.OrdinalIgnoreCase))
                .ToList();
            lineas.Insert(0, PrefijoProveedor + " " + proveedor);
            return string.Join(Environment.NewLine, lineas.ToArray());
        }

        internal static string DetalleVisible(string detalle)
        {
            return string.Join(Environment.NewLine, (detalle ?? string.Empty)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                .Where(linea => !linea.TrimStart().StartsWith(PrefijoProveedor, StringComparison.OrdinalIgnoreCase))
                .ToArray());
        }

        internal static bool InstitucionCorresponde(string institucion, string proveedor)
        {
            string nombre = Normalizar(institucion).Replace(" ", string.Empty).Replace("-", string.Empty);
            string proveedorValido = NormalizarProveedor(proveedor);
            if (string.IsNullOrEmpty(proveedorValido))
                return false;
            if (!EsProveedorPredefinido(proveedorValido))
                return string.Equals(Normalizar(institucion),
                    Normalizar(PrefijoInstitucionFacturacion + proveedorValido), StringComparison.Ordinal);
            if (string.Equals(proveedorValido, "Facturador SRI", StringComparison.OrdinalIgnoreCase))
                return nombre.Contains("SRI") || nombre.Contains("SERVICIODERENTASINTERNAS");
            string buscado = Normalizar(proveedorValido).Replace(" ", string.Empty).Replace("-", string.Empty);
            return !string.IsNullOrEmpty(buscado) && nombre.Contains(buscado);
        }

        internal static string ExtraerUrlAcceso(string datosAdicionales)
        {
            string valor = (datosAdicionales ?? string.Empty).Trim();
            Match enlace = Regex.Match(valor, @"https?://[^\s,;]+", RegexOptions.IgnoreCase);
            if (enlace.Success)
                valor = enlace.Value.TrimEnd('.', ')', ']', '}', '>', '\"', '\'');
            else if (!valor.Contains(" ") && valor.Contains(".") && !valor.Contains("://"))
                valor = "https://" + valor;

            Uri uri;
            return Uri.TryCreate(valor, UriKind.Absolute, out uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                ? uri.AbsoluteUri : string.Empty;
        }

        internal static bool EsServicio(string descripcion)
        {
            string nombre = Normalizar(descripcion);
            return nombre == "FACTURACION ELECTRONICA" || nombre == "PAQUETE DE FACTURACION" || nombre == "FIRMA ELECTRONICA";
        }

        internal static bool EsFacturacionElectronica(string descripcion)
        {
            string nombre = Normalizar(descripcion);
            return nombre == "FACTURACION ELECTRONICA" || nombre == "PAQUETE DE FACTURACION";
        }

        internal static bool EsServicioEmisionFacturas(string descripcion)
        {
            return Normalizar(descripcion) == "FACTURACION ELECTRONICA";
        }

        internal static bool EsPaqueteFacturacion(string descripcion)
        {
            return Normalizar(descripcion) == "PAQUETE DE FACTURACION";
        }

        internal static bool EsVenta(int ventaId)
        {
            if (ventaId <= 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string servicio = (from venta in db.GTCLIENTESSERVICIOS
                                   join catalogo in db.GTSERVICIOS on venta.idServicio equals catalogo.idServicio
                                   where venta.sec == ventaId
                                   select catalogo.descripcion).FirstOrDefault();
                return EsServicio(servicio);
            }
        }

        internal static ContactoProcesoElectronico ObtenerContacto(int ventaId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.SqlQuery<ContactoProcesoElectronico>(@"
                    SELECT V.idCliente AS ClienteId, ISNULL(C.nombreRazonSocial, '') AS Cliente,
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
                               NULLIF(LTRIM(RTRIM(C.emailOfi)), '')), '') AS Correo
                      FROM GTCLIENTESSERVICIOS V
                      INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                     WHERE V.sec = @venta", new SqlParameter("@venta", ventaId)).FirstOrDefault();
            }
        }

        internal static EvidenciaProcesoElectronico ObtenerEvidencia(int ventaId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.SqlQuery<EvidenciaProcesoElectronico>(@"
                    SELECT ISNULL(EvidenciaNombre, '') AS Nombre, ISNULL(EvidenciaRuta, '') AS Ruta
                      FROM dbo.FacturacionElectronicaGestion
                     WHERE VentaId = @venta", new SqlParameter("@venta", ventaId)).FirstOrDefault();
            }
        }

        private const string FiltroOrdenFacturaEditable = @"
            V.sec = @venta AND V.estadoProceso = 10
            AND EXISTS (SELECT 1 FROM Usuario A
                WHERE A.usu_secuencial=@usuario AND A.usu_estado='A' AND A.tipoUsuario IN (1,5,8))
            AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
            AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
            AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION')";

        internal static DatosOrdenFacturaElectronica ObtenerDatosOrdenFactura(int ventaId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                return ObtenerDatosOrdenFactura(db, ventaId);
        }

        private static DatosOrdenFacturaElectronica ObtenerDatosOrdenFactura(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            DatosOrdenFacturaElectronica datos = db.Database.SqlQuery<DatosOrdenFacturaElectronica>(@"
                SELECT ISNULL(U.usu_nombre, 'Sin asesor registrado') AS Asesor, '' AS SistemaFacturacion,
                       ISNULL(C.nombreRazonSocial, '') AS ClienteNumeros,
                       ISNULL(C.numeroIdentificacion, '') AS Ruc, V.Detalle AS DetalleVenta,
                       COALESCE(V.FechaVenta, V.fechaRegistro) AS FechaVenta
                  FROM GTCLIENTESSERVICIOS V
                  INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                  LEFT JOIN Usuario U ON U.usu_secuencial = V.idUser
                 WHERE V.sec = @venta", new SqlParameter("@venta", ventaId)).FirstOrDefault();
            if (datos != null)
                datos.SistemaFacturacion = ObtenerProveedor(datos.DetalleVenta);
            return datos;
        }

        internal static void DeterminarEstadoPresentacion(FacturaProcesoElectronico factura, out string texto, out string claseCss)
        {
            if (factura == null)
            {
            texto = "PENDIENTE";
                claseCss = "fe-badge fe-badge--neutral";
                return;
            }

            if (factura.FacturaAutorizada == true
                || string.Equals(factura.EstadoEfact, "CONFIRMADA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
            {
                texto = "AUTORIZADA";
                claseCss = "fe-badge fe-badge--success";
                return;
            }

            if (string.Equals(factura.EstadoEfact, "PENDIENTE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "PROCESO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "PENDIENTE", StringComparison.OrdinalIgnoreCase))
            {
                texto = "EN PROCESO";
                claseCss = "fe-badge fe-badge--warning";
                return;
            }

            if (string.Equals(factura.EstadoEfact, "RECHAZADA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "RECHAZADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "DEVUELTO", StringComparison.OrdinalIgnoreCase))
            {
                texto = string.Equals(factura.EstadoSRI, "DEVUELTO", StringComparison.OrdinalIgnoreCase) ? "DEVUELTA" : "RECHAZADA";
                claseCss = "fe-badge fe-badge--danger";
                return;
            }

            if (string.Equals(factura.EstadoEfact, "RESULTADO_DESCONOCIDO", StringComparison.OrdinalIgnoreCase))
            {
                texto = "RESULTADO DESCONOCIDO";
                claseCss = "fe-badge fe-badge--warning";
                return;
            }

            if (factura.Finalizada)
            {
                texto = "FINALIZADA";
                claseCss = "fe-badge fe-badge--info";
                return;
            }

            if (factura.IdFactura > 0 && string.IsNullOrWhiteSpace(factura.EstadoEfact))
            {
                texto = "BORRADOR LOCAL";
                claseCss = "fe-badge fe-badge--neutral";
                return;
            }

            texto = "PENDIENTE";
            claseCss = "fe-badge fe-badge--neutral";
        }

        private static bool ColumnaFormaPagoExiste(Datos.DB_9AE444_facturacionAvEntities db)
        {
            return db.Database.SqlQuery<int>(
                "SELECT CASE WHEN COL_LENGTH(N'dbo.FacturacionElectronicaFacturas', N'FormaPago') IS NOT NULL THEN 1 ELSE 0 END"
            ).FirstOrDefault() == 1;
        }

        internal static List<FacturaProcesoElectronico> ObtenerFacturas(int ventaId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string colFormaPago = ColumnaFormaPagoExiste(db)
                    ? "F.FormaPago"
                    : "CAST(NULL AS varchar(20)) AS FormaPago";
                List<FacturaProcesoElectronico> facturas = db.Database.SqlQuery<FacturaProcesoElectronico>(@"
                    SELECT F.IdFactura, ISNULL(U.usu_nombre, 'Sin asesor registrado') AS Asesor, '' AS SistemaFacturacion,
                           CONVERT(varchar(10), F.FechaEmision, 23) AS FechaEmision, V.Detalle AS DetalleVenta,
                           ISNULL(C.nombreRazonSocial, '') AS ClienteNumeros, F.RazonSocial AS ClienteFactura,
                           F.Ruc, F.Direccion, F.Telefono, F.Correo, F.Concepto,
                           F.Detalle, F.Cantidad, F.ValorUnitario, F.FacturacionIva0, F.FacturacionIva15,
                           F.ValorAlIva AS Iva15, F.Total, " + colFormaPago + @", F.Observacion, F.Finalizada,
                           COALESCE(NULLIF(LTRIM(RTRIM(F.NumFactura)), ''), EO.NumeroComprobante) AS NumFactura,
                           EO.Estado AS EstadoEfact,
                           EO.EstadoSRI AS EstadoSRI,
                           EO.FacturaAutorizada AS FacturaAutorizada,
                           EO.Mensaje AS MensajeOperacion,
                           EO.CodFactura AS CodFactura
                      FROM dbo.FacturacionElectronicaFacturas F
                      INNER JOIN GTCLIENTESSERVICIOS V ON V.sec = F.VentaId
                      INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                      LEFT JOIN Usuario U ON U.usu_secuencial = V.idUser
                      LEFT JOIN (
                          SELECT FacturaId, NumeroComprobante, Estado, EstadoSRI, FacturaAutorizada, Mensaje, CodFactura,
                                 ROW_NUMBER() OVER (PARTITION BY FacturaId ORDER BY ActualizadoUtc DESC) AS rn
                            FROM dbo.EfactOperacion
                           WHERE Tipo = 'EMISION_FACTURA'
                      ) EO ON EO.FacturaId = F.IdFactura AND EO.rn = 1
                     WHERE F.VentaId = @venta ORDER BY F.IdFactura",
                    new SqlParameter("@venta", ventaId)).ToList();
                foreach (FacturaProcesoElectronico factura in facturas)
                    factura.SistemaFacturacion = ObtenerProveedor(factura.DetalleVenta);
                return facturas;
            }
        }

        internal static bool IntentarLeerDecimalFactura(string texto, out decimal valor)
        {
            // Coma y punto se aceptan como separador decimal; no se aceptan separadores de miles.
            return decimal.TryParse((texto ?? string.Empty).Trim().Replace(',', '.'),
                NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out valor);
        }

        private static bool ImporteFacturaValido(decimal importe, int decimales)
        {
            return importe >= 0 && importe <= 999999999.99m && decimal.Round(importe, decimales) == importe;
        }

        internal static void RegistrarFactura(int ventaId, int usuarioId, FacturaProcesoElectronico factura)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                GuardarFactura(db, ventaId, usuarioId, factura, false);
        }

        internal static void RegistrarFacturasVenta(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId,
            IEnumerable<FacturaProcesoElectronico> facturas)
        {
            foreach (var factura in facturas)
            {
                if (factura.IdFactura == 0) factura.Finalizada = false;
                factura.Observacion = null;
                GuardarFactura(db, ventaId, usuarioId, factura, true);
            }
        }

        internal static void ValidarFactura(FacturaProcesoElectronico factura)
        {
            DateTime fecha;
            if (factura == null || !DateTime.TryParseExact(factura.FechaEmision, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                throw new InvalidOperationException("Ingrese una fecha de emisión válida.");
            factura.FormaPago = (factura.FormaPago ?? string.Empty).Trim();
            if (factura.FormaPago.Length > 0 && !EfactFormaPagoDto.CatalogoEstandar.Any(f => f.Codigo == factura.FormaPago))
                throw new InvalidOperationException("Seleccione una forma de pago válida.");
            if (string.IsNullOrWhiteSpace(factura.ClienteFactura) || factura.ClienteFactura.Length > 300
                || string.IsNullOrWhiteSpace(factura.Concepto) || factura.Concepto.Length > 1000)
                throw new InvalidOperationException("Ingrese el cliente de la factura (máximo 300 caracteres) y el concepto (máximo 1000).");
            if ((factura.Direccion ?? string.Empty).Length > 500 || (factura.Telefono ?? string.Empty).Length > 50
                || (factura.Correo ?? string.Empty).Length > 254 || (factura.Detalle ?? string.Empty).Length > 2000
                || (factura.Observacion ?? string.Empty).Length > 2000)
                throw new InvalidOperationException("Revise la longitud de la dirección, el teléfono, el correo, el detalle y la observación.");
            if (!string.IsNullOrWhiteSpace(factura.Correo))
            {
                try
                {
                    if (new System.Net.Mail.MailAddress(factura.Correo).Address != factura.Correo)
                        throw new FormatException();
                }
                catch (FormatException) { throw new InvalidOperationException("Ingrese un correo válido."); }
            }
            if (factura.IdFactura < 0 || factura.Cantidad <= 0 || !ImporteFacturaValido(factura.Cantidad, 4)
                || !ImporteFacturaValido(factura.ValorUnitario, 4) || !ImporteFacturaValido(factura.FacturacionIva0, 2)
                || !ImporteFacturaValido(factura.FacturacionIva15, 2) || !ImporteFacturaValido(factura.Iva15, 2)
                || !ImporteFacturaValido(factura.Total, 2) || !ImporteFacturaValido(factura.FacturacionIva0 + factura.FacturacionIva15, 2))
                throw new InvalidOperationException("Ingrese cantidad mayor a cero e importes no negativos. Cantidad y valor unitario admiten hasta 4 decimales; los demás importes, hasta 2.");

        }

        private static void GuardarFactura(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId,
            FacturaProcesoElectronico factura, bool desdeVenta)
        {
            ValidarFactura(factura);
            DateTime fecha = DateTime.ParseExact(factura.FechaEmision, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            string filtro = desdeVenta ? @"V.sec=@venta AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                AND S.descripcion COLLATE Latin1_General_CI_AI='FACTURACION ELECTRONICA'
                AND EXISTS(SELECT 1 FROM Usuario A WHERE A.usu_secuencial=@usuario AND A.usu_estado='A'
                    AND (V.idUser=@usuario OR A.tipoUsuario=1))" : FiltroOrdenFacturaEditable;
            bool tieneFormaPago = ColumnaFormaPagoExiste(db);
            {
                string consulta = factura.IdFactura == 0 ? @"
                    INSERT INTO dbo.FacturacionElectronicaFacturas
                        (VentaId, FechaEmision, NumFactura, Ruc, RazonSocial, Concepto, [Base], Tarifa, ValorAlIva,
                         VentasACredito, CreadoPorId,
                         Direccion, Telefono, Correo, Detalle, Cantidad, ValorUnitario,
                         FacturacionIva0, FacturacionIva15, Total" + (tieneFormaPago ? ", FormaPago" : "") + @", Observacion, Finalizada)
                    SELECT V.sec, @fecha, @numFactura, @ruc, @clienteFactura, @concepto, @base, @tarifa, @iva,
                           0, @usuario,
                           @direccion, @telefono, @correo, @detalle, @cantidad, @unitario,
                           @base0, @base15, @total" + (tieneFormaPago ? ", @formaPago" : "") + @", @observacion, @finalizada
                      FROM GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK)
                      INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                      INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                     WHERE " + filtro : @"
                    UPDATE F SET FechaEmision = @fecha, Ruc = @ruc, RazonSocial = @clienteFactura,
                           Concepto = @concepto, [Base] = @base, Tarifa = @tarifa, ValorAlIva = @iva,
                           Direccion = @direccion, Telefono = @telefono, Correo = @correo, Detalle = @detalle,
                           Cantidad = @cantidad, ValorUnitario = @unitario, FacturacionIva0 = @base0,
                           FacturacionIva15 = @base15, Total = @total" + (tieneFormaPago ? ", FormaPago = @formaPago" : "") + @",
                           Observacion = COALESCE(@observacion, F.Observacion),
                           NumFactura = COALESCE(@numFactura, F.NumFactura)
                      FROM dbo.FacturacionElectronicaFacturas F
                      INNER JOIN GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = F.VentaId
                      INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                      INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                     WHERE F.IdFactura = @id AND " + filtro;
                int guardadas = db.Database.ExecuteSqlCommand(consulta,
                    new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId), new SqlParameter("@id", factura.IdFactura),
                    new SqlParameter("@fecha", fecha.Date),
                    new SqlParameter("@numFactura", string.IsNullOrWhiteSpace(factura.NumFactura) ? (object)DBNull.Value : factura.NumFactura.Trim()),
                    new SqlParameter("@ruc", (factura.Ruc ?? string.Empty).Trim()),
                    new SqlParameter("@clienteFactura", factura.ClienteFactura.Trim()), new SqlParameter("@concepto", factura.Concepto.Trim()),
                    new SqlParameter("@base", factura.FacturacionIva0 + factura.FacturacionIva15),
                    new SqlParameter("@tarifa", factura.FacturacionIva15 > 0 ? 15 : 0), new SqlParameter("@iva", factura.Iva15),
                    new SqlParameter("@direccion", (factura.Direccion ?? string.Empty).Trim()),
                    new SqlParameter("@telefono", (factura.Telefono ?? string.Empty).Trim()),
                    new SqlParameter("@correo", (factura.Correo ?? string.Empty).Trim()),
                    new SqlParameter("@detalle", (factura.Detalle ?? string.Empty).Trim()), new SqlParameter("@cantidad", factura.Cantidad),
                    new SqlParameter("@unitario", factura.ValorUnitario), new SqlParameter("@base0", factura.FacturacionIva0),
                    new SqlParameter("@base15", factura.FacturacionIva15), new SqlParameter("@total", factura.Total),
                    new SqlParameter("@formaPago", string.IsNullOrEmpty(factura.FormaPago) ? (object)DBNull.Value : factura.FormaPago),
                    new SqlParameter("@observacion", factura.Observacion == null && factura.IdFactura > 0
                        ? (object)DBNull.Value : (factura.Observacion ?? string.Empty).Trim()), new SqlParameter("@finalizada", factura.Finalizada));
                if (guardadas != 1)
                    throw new InvalidOperationException("La orden ya no está activa en Servicio al Cliente, no tiene permisos o el registro no pertenece a esta orden.");
                Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId, factura.IdFactura == 0 ? "Factura registrada" : "Factura actualizada");
            }
        }

        internal static void FinalizarFactura(int ventaId, int facturaId, int usuarioId)
        {
            CambiarEstadoFactura(ventaId, facturaId, usuarioId, true);
        }

        internal static void CambiarEstadoFactura(int ventaId, int facturaId, int usuarioId, bool finalizada)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int actualizadas = db.Database.ExecuteSqlCommand(@"
                    UPDATE F SET Finalizada = @finalizada
                      FROM dbo.FacturacionElectronicaFacturas F
                      INNER JOIN GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = F.VentaId
                      INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                     WHERE F.IdFactura = @id AND " + FiltroOrdenFacturaEditable,
                    new SqlParameter("@venta", ventaId), new SqlParameter("@id", facturaId), new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@finalizada", finalizada));
                if (actualizadas != 1)
                    throw new InvalidOperationException("No puede finalizar este registro: revise el estado de la orden y sus permisos.");
                Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId, finalizada ? "Factura finalizada" : "Factura reabierta");
            }
        }

        internal static void ActualizarEstadoFacturaEfact(int ventaId, int facturaId, EfactFacturaEstadoResponse estadoEfact, int usuarioId)
        {
            if (estadoEfact == null || facturaId <= 0) return;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string estadoOp = "PENDIENTE";
                if (estadoEfact.Autorizada == true || string.Equals(estadoEfact.EstadoSri, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
                    estadoOp = "CONFIRMADA";
                else if (string.Equals(estadoEfact.EstadoSri, "RECHAZADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estadoEfact.EstadoSri, "DEVUELTO", StringComparison.OrdinalIgnoreCase))
                    estadoOp = "RECHAZADA";
                else if (!string.IsNullOrWhiteSpace(estadoEfact.Estado))
                    estadoOp = estadoEfact.Estado.Trim().ToUpperInvariant();

                string mensajeDetalle = !string.IsNullOrWhiteSpace(estadoEfact.Mensaje) ? estadoEfact.Mensaje.Trim() : string.Empty;
                if (!string.IsNullOrWhiteSpace(estadoEfact.NumeroAutorizacion))
                {
                    mensajeDetalle = (string.IsNullOrWhiteSpace(mensajeDetalle) ? "" : mensajeDetalle + " | ") +
                                     "Aut: " + estadoEfact.NumeroAutorizacion.Trim();
                }

                db.Database.ExecuteSqlCommand(@"
                    UPDATE dbo.EfactOperacion
                       SET Estado = @estadoOp,
                           EstadoSRI = @estadoSri,
                           FacturaAutorizada = @autorizada,
                           EstadoExterno = COALESCE(@numeroAut, EstadoExterno),
                           Mensaje = CASE WHEN LEN(@mensaje) > 0 THEN @mensaje ELSE Mensaje END,
                           UltimaConsultaUtc = SYSUTCDATETIME(),
                           ActualizadoUtc = SYSUTCDATETIME()
                     WHERE FacturaId = @facturaId AND Tipo = 'EMISION_FACTURA';",
                    new SqlParameter("@estadoOp", estadoOp),
                    new SqlParameter("@estadoSri", string.IsNullOrEmpty(estadoEfact.EstadoSri) ? (object)DBNull.Value : estadoEfact.EstadoSri),
                    new SqlParameter("@autorizada", estadoEfact.Autorizada.HasValue ? (object)estadoEfact.Autorizada.Value : DBNull.Value),
                    new SqlParameter("@numeroAut", string.IsNullOrEmpty(estadoEfact.NumeroAutorizacion) ? (object)DBNull.Value : estadoEfact.NumeroAutorizacion),
                    new SqlParameter("@mensaje", string.IsNullOrEmpty(mensajeDetalle) ? (object)DBNull.Value : mensajeDetalle),
                    new SqlParameter("@facturaId", facturaId));

                string obsFactura = null;
                if (estadoEfact.Autorizada == true || string.Equals(estadoEfact.EstadoSri, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
                {
                    obsFactura = "Autorizada por el SRI: " + (estadoEfact.NumeroAutorizacion ?? string.Empty);
                    if (!string.IsNullOrWhiteSpace(estadoEfact.FechaAutorizacion))
                        obsFactura += " - Fecha: " + estadoEfact.FechaAutorizacion;
                }
                else if (string.Equals(estadoEfact.EstadoSri, "RECHAZADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estadoEfact.EstadoSri, "DEVUELTO", StringComparison.OrdinalIgnoreCase))
                {
                    obsFactura = "Rechazo SRI: " + (!string.IsNullOrWhiteSpace(estadoEfact.Mensaje) ? estadoEfact.Mensaje : "Revisar en cuenta de Efact");
                }

                if (!string.IsNullOrEmpty(obsFactura))
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.FacturacionElectronicaFacturas
                           SET Observacion = @obs
                         WHERE IdFactura = @facturaId AND VentaId = @ventaId;",
                        new SqlParameter("@obs", obsFactura),
                        new SqlParameter("@facturaId", facturaId),
                        new SqlParameter("@ventaId", ventaId));
                }

                Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId,
                    "Efact: estado consultado (SRI: " + (estadoEfact.EstadoSri ?? estadoOp) + ")");
            }
        }

        internal static string NormalizarTelefonoWhatsApp(string telefono)
        {
            string numero = Regex.Replace(telefono ?? string.Empty, @"[^0-9]", string.Empty);
            if (numero.StartsWith("0", StringComparison.Ordinal))
                numero = "593" + numero.Substring(1);
            return numero;
        }

        internal static bool EnviarVenta(int ventaId, int emisorId)
        {
            bool notificar;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                if (!EsVentaValida(db, venta))
                    return false;

                notificar = venta.estadoProceso != EstadoProceso;
                venta.estado = "PROCESADO";
                venta.estadoProceso = EstadoProceso;
                venta.asignacionUsuario = null;
                venta.fechaAnalisis = null;
                db.SaveChanges();
            }

            if (notificar)
                NotificacionesAutomaticasService.NotificarFacturacionElectronica(ventaId, emisorId);

            // Auto-recarga automática Efact desde que se genera la venta
            ProcesarRecargaAutomatica(ventaId);

            return true;
        }

        internal static Clases.EfactOperacionResultado ProcesarRecargaAutomatica(int ventaId)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return null;
            if (ventaId <= 0) return null;
            try
            {
                int clienteId = 0;
                string detalle = null;
                decimal totalVenta = 0m;
                string servicioNombre = null;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                    if (venta == null || !venta.idCliente.HasValue) return null;
                    clienteId = venta.idCliente.Value;
                    detalle = venta.Detalle ?? string.Empty;
                    totalVenta = venta.total ?? 0m;
                    var s = db.GTSERVICIOS.FirstOrDefault(x => x.idServicio == venta.idServicio);
                    servicioNombre = s != null ? s.descripcion : string.Empty;
                }

                if (!EsPaqueteFacturacion(servicioNombre) && !EsFacturacionElectronica(servicioNombre))
                    return null;

                string proveedor = ObtenerProveedor(detalle);
                if (!string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase))
                    return null;

                string cadena = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                string ambiente = System.Configuration.ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";

                var repoVinculo = new Clases.EfactVinculoRepositorio(cadena);
                var vinculo = repoVinculo.Consultar(clienteId, "Efact", ambiente);

                // Si el cliente no tiene vínculo previo registrado, intentar resolverlo por identificación
                if (vinculo == null || !vinculo.IdUsuario.HasValue || vinculo.IdUsuario.Value <= 0)
                {
                    try
                    {
                        using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            var c = db.CLIENTES.FirstOrDefault(x => x.codCliente == clienteId);
                            if (c != null)
                            {
                                Clases.EfactRegistroResultado busqueda = null;
                                if (!string.IsNullOrWhiteSpace(c.numeroIdentificacion))
                                {
                                    var reqBusqueda = new Newtonsoft.Json.Linq.JObject { ["identificacion"] = c.numeroIdentificacion.Trim() };
                                    busqueda = Clases.EfactRegistroClienteService.BuscarUsuarioAsync(reqBusqueda).GetAwaiter().GetResult();
                                }
                                if ((busqueda == null || !busqueda.IdUsuario.HasValue || busqueda.IdUsuario.Value <= 0) && !string.IsNullOrWhiteSpace(c.correo))
                                {
                                    var reqBusqueda = new Newtonsoft.Json.Linq.JObject { ["correo"] = c.correo.Trim() };
                                    busqueda = Clases.EfactRegistroClienteService.BuscarUsuarioAsync(reqBusqueda).GetAwaiter().GetResult();
                                }
                                if (busqueda != null && busqueda.IdUsuario.HasValue && busqueda.IdUsuario.Value > 0)
                                {
                                    string tipoDoc = Clases.EfactRegistroClienteService.TipoDocumento(c.tipoIdentificacion, "");
                                    repoVinculo.AsociarUsuarioConfirmado(clienteId, "Efact", ambiente, tipoDoc, c.numeroIdentificacion ?? string.Empty, busqueda.IdUsuario.Value, 1, "AUTO-VINCULO-VENTA-" + ventaId);
                                    vinculo = repoVinculo.Consultar(clienteId, "Efact", ambiente);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceWarning("No se pudo autodescubrir vínculo Efact para cliente {0}: {1}", clienteId, ex.Message);
                    }
                }

                if (vinculo == null || !vinculo.IdUsuario.HasValue || vinculo.IdUsuario.Value <= 0)
                {
                    return null;
                }

                long idUsuarioEfact = vinculo.IdUsuario.Value;
                var repoOperacion = new Clases.EfactOperacionRepositorio(cadena);
                if (!repoOperacion.Disponible) return null;

                // Idempotencia: Verificar si ya existe operación registrada para esta venta
                var opExistente = repoOperacion.ListarPorCliente(clienteId, "Efact", ambiente)
                    .FirstOrDefault(o => o.Solicitud.VentaId == ventaId && o.Solicitud.Tipo == "RECARGA_DOCUMENTOS");
                if (opExistente != null && (opExistente.Resultado.Estado == "CONFIRMADA" || opExistente.Resultado.Estado == "PENDIENTE"))
                {
                    return opExistente.Resultado;
                }

                // Extraer paquete
                int docs = 0;
                bool esIlimitado = false;
                if (!string.IsNullOrWhiteSpace(detalle))
                {
                    if (detalle.IndexOf("ilimitado", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        esIlimitado = true;
                        docs = 1;
                    }
                    else
                    {
                        var m = Regex.Match(detalle, @"(?:Recarga e-fact:\s*|recarga efact\s*)(\d+)", RegexOptions.IgnoreCase);
                        if (m.Success) int.TryParse(m.Groups[1].Value, out docs);
                    }
                }
                if (docs <= 0 && !esIlimitado)
                {
                    if (Math.Abs(totalVenta - 90m) <= 0.05m) { esIlimitado = true; docs = 1; }
                    else if (Math.Abs(totalVenta - 69m) <= 0.05m) docs = 600;
                    else if (Math.Abs(totalVenta - 31.74m) <= 0.05m) docs = 120;
                    else docs = 25;
                }

                decimal monto = totalVenta > 0m ? totalVenta : (esIlimitado ? 90m : docs == 600 ? 69m : docs == 120 ? 31.74m : 11.50m);

                var operacion = new Clases.EfactOperacionSolicitud
                {
                    ClienteId = clienteId,
                    Proveedor = "Efact",
                    Ambiente = ambiente,
                    Tipo = "RECARGA_DOCUMENTOS",
                    ClaveOperacion = ventaId.ToString(CultureInfo.InvariantCulture),
                    RequestId = string.Format(CultureInfo.InvariantCulture, "recarga-crm-{0}-{1}", ventaId, idUsuarioEfact),
                    VentaId = ventaId,
                    IdUsuario = idUsuarioEfact
                };

                var paquete = new Clases.EfactPaqueteSolicitud
                {
                    Documentos = docs > 0 ? docs : 1,
                    MontoTotal = monto,
                    EsIlimitado = esIlimitado,
                    CorrespondenciaPlanConfirmada = true
                };

                var transporte = Clases.EfactApiFabrica.CrearOperativo();
                var coordinador = new Clases.EfactOperacionCoordinador(repoOperacion);
                var servicioDocs = new Clases.EfactDocumentosService(transporte, coordinador);

                var resultado = servicioDocs.SolicitarRecargaAsync(operacion, paquete).GetAwaiter().GetResult();
                if (resultado != null && !string.IsNullOrWhiteSpace(resultado.PurchaseId))
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var v = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                        if (v != null)
                        {
                            string nota = "Recarga Efact enviada automáticamente. PurchaseId: " + resultado.PurchaseId;
                            v.observacionAnalisis = string.IsNullOrWhiteSpace(v.observacionAnalisis)
                                ? nota : v.observacionAnalisis + " | " + nota;
                            db.SaveChanges();
                        }
                    }

                    try
                    {
                        var recarga = servicioDocs.ConsultarRecargaAsync(resultado.PurchaseId, idUsuarioEfact).GetAwaiter().GetResult();
                        if (recarga != null && recarga.Evidencia != null && recarga.Evidencia.Valida)
                        {
                            string carpeta = System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/FacturacionElectronicaEvidencias");
                            if (!string.IsNullOrWhiteSpace(carpeta))
                            {
                                System.IO.Directory.CreateDirectory(carpeta);
                                string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "efact_aprobacion_{0}_{1}{2}",
                                    ventaId, resultado.PurchaseId, recarga.Evidencia.Extension);
                                string rutaFisica = System.IO.Path.Combine(carpeta, nombreArchivo);
                                System.IO.File.WriteAllBytes(rutaFisica, recarga.Evidencia.Datos);
                                resultado.EvidenciaRuta = "~/App_Data/FacturacionElectronicaEvidencias/" + nombreArchivo;
                                resultado.EvidenciaDataUrl = "data:" + recarga.Evidencia.TipoMime + ";base64," + Convert.ToBase64String(recarga.Evidencia.Datos);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Trace.TraceWarning("Error al consultar comprobante inmediato de recarga {0}: {1}", resultado.PurchaseId, ex.Message);
                    }
                }
                return resultado;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error procesando recarga automática Efact para venta {0}: {1}", ventaId, ex);
                return null;
            }
        }

        internal static bool TomarGestion(int ventaId, int usuarioId, out string responsable)
        {
            responsable = string.Empty;
            if (ventaId <= 0 || usuarioId <= 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                if (!EsVentaValida(db, venta) || venta.estadoProceso != EstadoProceso)
                    return false;

                int perfil = db.Usuario.Where(u => u.usu_secuencial == usuarioId && u.usu_estado == "A")
                    .Select(u => u.tipoUsuario).FirstOrDefault().GetValueOrDefault();
                if (perfil != 1 && perfil != 5 && perfil != 8)
                    return false;
                if (perfil == 1 || venta.asignacionUsuario.GetValueOrDefault() > 0)
                {
                    // La asignación identifica al responsable, pero no reserva ni bloquea la venta.
                    db.Database.ExecuteSqlCommand(@"
                        IF NOT EXISTS (SELECT 1 FROM dbo.FacturacionElectronicaGestion WITH (UPDLOCK,HOLDLOCK) WHERE VentaId=@venta)
                            INSERT dbo.FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,FechaInicio,FechaActualizacion)
                            SELECT sec, CASE WHEN ISNULL(asignacionUsuario,0)=0 THEN 'PENDIENTE' ELSE 'EN_GESTION' END,
                                ISNULL(asignacionUsuario,0), GETDATE(), GETDATE()
                            FROM GTCLIENTESSERVICIOS WHERE sec=@venta AND estadoProceso=@estado;",
                        new SqlParameter("@venta", ventaId), new SqlParameter("@estado", EstadoProceso));
                    transaccion.Commit();
                    return true;
                }
                int filas = db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS WITH (UPDLOCK, ROWLOCK)
                       SET asignacionUsuario = COALESCE(NULLIF(asignacionUsuario,0),@usuario),
                           fechaAnalisis = COALESCE(fechaAnalisis, CONVERT(date, GETDATE()))
                     WHERE sec = @venta
                       AND estadoProceso = @estado",
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@venta", ventaId),
                    new SqlParameter("@estado", EstadoProceso));

                if (filas == 0)
                {
                    transaccion.Rollback();
                    return false;
                }

                db.Database.ExecuteSqlCommand(@"
                    IF EXISTS (SELECT 1 FROM dbo.FacturacionElectronicaGestion WHERE VentaId = @venta)
                        UPDATE dbo.FacturacionElectronicaGestion
                           SET Estado = 'EN_GESTION', ResponsableId = (SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=@venta),
                               FechaInicio = COALESCE(FechaInicio,GETDATE()), FechaActualizacion = GETDATE()
                         WHERE VentaId = @venta;
                    ELSE
                        INSERT INTO dbo.FacturacionElectronicaGestion
                            (VentaId, Estado, ResponsableId, FechaInicio, FechaActualizacion)
                        SELECT sec, 'EN_GESTION', asignacionUsuario, GETDATE(), GETDATE()
                        FROM GTCLIENTESSERVICIOS WHERE sec=@venta;

                    INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId)
                    VALUES (@venta, 'TOMADA', N'Orden tomada para gestión en E-fact.', @usuario);",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@usuario", usuarioId));
                transaccion.Commit();
            }

            Cliente360ActividadService.RegistrarVenta(ventaId, usuarioId, "Orden de E-fact tomada para gestión");
            return true;
        }

        internal static bool FinalizarGestion(int ventaId, int usuarioId, string referencia, DateTime fechaFinalizacion,
            DateTime? fechaVencimiento, string resultado, string observacion, string evidenciaNombre,
            string evidenciaRuta, string evidenciaTipo, int evidenciaTamano, out string error)
        {
            error = string.Empty;
            if (ventaId <= 0 || usuarioId <= 0 || string.IsNullOrWhiteSpace(referencia)
                || string.IsNullOrWhiteSpace(resultado))
            {
                error = "Complete la referencia y el resultado antes de finalizar.";
                return false;
            }

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                if (!EsVentaValida(db, venta) || venta.estadoProceso != EstadoProceso)
                {
                    error = "La orden ya no se encuentra disponible para finalizar.";
                    return false;
                }
                if (!PuedeGestionar(db, usuarioId))
                {
                    error = "No tiene permisos para finalizar la orden.";
                    return false;
                }

                string descripcionServicio = db.GTSERVICIOS
                    .Where(a => a.idServicio == venta.idServicio)
                    .Select(a => a.descripcion)
                    .FirstOrDefault();

                string evidenciaNombreAnterior = null;
                string evidenciaRutaAnterior = null;
                string evidenciaTipoAnterior = null;
                int? evidenciaTamanoAnterior = null;
                using (var cmdPrev = db.Database.Connection.CreateCommand())
                {
                    cmdPrev.Transaction = transaccion.UnderlyingTransaction;
                    cmdPrev.CommandText = "SELECT TOP (1) EvidenciaNombre, EvidenciaRuta, EvidenciaTipo, EvidenciaTamanoBytes FROM dbo.FacturacionElectronicaGestion WHERE VentaId = @venta";
                    var pVenta = cmdPrev.CreateParameter();
                    pVenta.ParameterName = "@venta";
                    pVenta.Value = ventaId;
                    cmdPrev.Parameters.Add(pVenta);
                    using (var rd = cmdPrev.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            evidenciaNombreAnterior = rd.IsDBNull(0) ? null : rd.GetString(0);
                            evidenciaRutaAnterior = rd.IsDBNull(1) ? null : rd.GetString(1);
                            evidenciaTipoAnterior = rd.IsDBNull(2) ? null : rd.GetString(2);
                            evidenciaTamanoAnterior = rd.IsDBNull(3) ? (int?)null : rd.GetInt32(3);
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(evidenciaRuta) && string.IsNullOrWhiteSpace(evidenciaRutaAnterior))
                {
                    error = "Adjunte un PDF, JPG o PNG que demuestre la finalización en E-fact.";
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(evidenciaRuta)
                    && !string.IsNullOrWhiteSpace(evidenciaRutaAnterior)
                    && !string.Equals(evidenciaRutaAnterior.Trim(), evidenciaRuta.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    db.Database.ExecuteSqlCommand(@"
                        IF OBJECT_ID(N'dbo.Xperticia360Atencion', N'U') IS NOT NULL
                           AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion WHERE ClienteId = @cliente AND ArchivoRuta = @ruta)
                        BEGIN
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@cliente, @usuario, GETDATE(), N'Evidencia de servicio electrónico (histórica)', N'RESUELTO',
                                 @comentario, @nombre, @ruta, @tipo, @tamano);
                        END",
                        new SqlParameter("@cliente", venta.idCliente ?? 0),
                        new SqlParameter("@usuario", usuarioId),
                        new SqlParameter("@comentario", "Respaldo histórico reemplazado. Venta #" + ventaId + "."),
                        new SqlParameter("@nombre", (object)evidenciaNombreAnterior ?? DBNull.Value),
                        new SqlParameter("@ruta", evidenciaRutaAnterior),
                        new SqlParameter("@tipo", (object)evidenciaTipoAnterior ?? DBNull.Value),
                        new SqlParameter("@tamano", (object)evidenciaTamanoAnterior ?? DBNull.Value));
                }
                bool esFirmaElectronica = Normalizar(descripcionServicio) == "FIRMA ELECTRONICA";
                if (esFirmaElectronica && !fechaVencimiento.HasValue)
                {
                    error = "Ingrese la fecha exacta de vencimiento de la firma electrónica.";
                    return false;
                }
                DateTime? fechaAlerta = esFirmaElectronica
                    ? fechaVencimiento.Value.Date.AddDays(-7)
                    : (DateTime?)null;
                string detalleHistorial = esFirmaElectronica
                    ? "Gestión de firma electrónica finalizada. Vencimiento: "
                        + fechaVencimiento.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
                        + ". Alerta desde: " + fechaAlerta.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + "."
                    : "Gestión E-fact finalizada. Referencia: " + referencia.Trim();

                db.Database.ExecuteSqlCommand(@"
                    UPDATE dbo.FacturacionElectronicaGestion
                       SET Estado = 'FINALIZADA', ReferenciaEfact = @referencia,
                           FechaFinalizacion = @fechaFinalizacion, FechaVencimiento = @fechaVencimiento,
                           Resultado = @resultado, Observacion = @observacion,
                           EvidenciaNombre = COALESCE(@evidenciaNombre, EvidenciaNombre),
                           EvidenciaRuta = COALESCE(@evidenciaRuta, EvidenciaRuta),
                           EvidenciaTipo = COALESCE(@evidenciaTipo, EvidenciaTipo),
                           EvidenciaTamanoBytes = COALESCE(@evidenciaTamano, EvidenciaTamanoBytes),
                           FinalizadoPorId = @usuario, FechaActualizacion = GETDATE()
                     WHERE VentaId = @venta;

                    INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId)
                    VALUES (@venta, 'FINALIZADA', @detalleHistorial, @usuario);",
                    new SqlParameter("@referencia", referencia.Trim()),
                    new SqlParameter("@fechaFinalizacion", fechaFinalizacion),
                    new SqlParameter("@fechaVencimiento", (object)fechaVencimiento ?? DBNull.Value),
                    new SqlParameter("@resultado", resultado.Trim()),
                    new SqlParameter("@observacion", (object)TextoOpcional(observacion) ?? DBNull.Value),
                    new SqlParameter("@evidenciaNombre", string.IsNullOrWhiteSpace(evidenciaNombre) ? (object)DBNull.Value : evidenciaNombre),
                    new SqlParameter("@evidenciaRuta", string.IsNullOrWhiteSpace(evidenciaRuta) ? (object)DBNull.Value : evidenciaRuta),
                    new SqlParameter("@evidenciaTipo", string.IsNullOrWhiteSpace(evidenciaTipo) ? (object)DBNull.Value : evidenciaTipo),
                    new SqlParameter("@evidenciaTamano", string.IsNullOrWhiteSpace(evidenciaRuta) ? (object)DBNull.Value : (object)evidenciaTamano),
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@venta", ventaId),
                    new SqlParameter("@detalleHistorial", detalleHistorial));

                if (esFirmaElectronica)
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.FacturacionElectronicaGestion
                           SET FechaAlerta = @fechaAlerta
                         WHERE VentaId = @venta;",
                        new SqlParameter("@fechaAlerta", fechaAlerta.Value),
                        new SqlParameter("@venta", ventaId));
                }

                int estadoAnteriorFinalizacion = venta.estadoProceso.GetValueOrDefault();
                venta.estadoProceso = 1;
                venta.asignacionUsuario = null;
                venta.fechaAnalisis = fechaFinalizacion.Date;
                venta.observacionAnalisis = Limitar(resultado.Trim(), 500);
                db.SaveChanges();
                GestionTributaria.VentaHistorialService.Registrar(ventaId, usuarioId, estadoAnteriorFinalizacion.ToString(), "1",
                    "Servicio E-fact finalizado", "ANALISIS");
                db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS
                       SET FechaFinalizacionAnalisis = COALESCE(FechaFinalizacionAnalisis, GETDATE()),
                           FechaLimiteCobroComercial = COALESCE(FechaLimiteCobroComercial, DATEADD(DAY, 10, GETDATE()))
                     WHERE sec = @venta", new SqlParameter("@venta", ventaId));

                List<int> comerciales = VentasFlujoService.ObtenerReceptoresComerciales(db, venta);
                VentasFlujoService.CrearNotificaciones(db, ventaId, usuarioId, comerciales,
                    "Servicio E-fact finalizado. Comercial dispone de 10 días para cobrar el saldo pendiente.", "FLUJO",
                    NotificacionesAutomaticasService.FinalizadaCobroComercial,
                    "Servicio E-fact finalizado. Comercial dispone de 10 días para cobrar el saldo pendiente.");
                db.SaveChanges();
                transaccion.Commit();
            }

            Cliente360ActividadService.RegistrarVenta(ventaId, usuarioId, "Gestión E-fact finalizada con evidencia");
            VentasFlujoService.ActualizarEstadoPago(ventaId);
            try { new Clases.CobranzaDataAccess().SincronizarDocumentos(true); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("FinalizarGestion SincronizarDocumentos: " + ex.Message); }
            return true;
        }

        internal static bool DevolverAComercial(int ventaId, int usuarioId, string motivo, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(motivo))
            {
                error = "Ingrese el motivo de la devolución a Comercial.";
                return false;
            }

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                Datos.GTCLIENTESSERVICIOS venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                if (!EsVentaValida(db, venta) || venta.estadoProceso != EstadoProceso
                    || !PuedeGestionar(db, usuarioId))
                {
                    error = "Solo puede devolver una orden activa en Servicio al Cliente con un usuario autorizado.";
                    return false;
                }

                List<int> comerciales = VentasFlujoService.ObtenerReceptoresComerciales(db, venta);
                if (comerciales.Count == 0)
                {
                    error = "La venta no tiene un usuario comercial activo a quien devolverla.";
                    return false;
                }

                int estadoOrigenHistorial = venta.estadoProceso.GetValueOrDefault();
                string nombreEmisor = db.Usuario.Where(a => a.usu_secuencial == usuarioId)
                    .Select(a => a.usu_nombre).FirstOrDefault();
                string mensajeDevolucion = HistorialDevueltasService.FormatearMensaje(
                    estadoOrigenHistorial, nombreEmisor, motivo);
                venta.estadoProceso = 7;
                venta.asignacionUsuario = null;
                GestionTributaria.VentaHistorialService.Registrar(ventaId, usuarioId, estadoOrigenHistorial.ToString(), "7",
                    "Devuelto a Comercial: " + motivo, "SERVICIO_CLIENTE");
                venta.observacionAnalisis = Limitar(motivo.Trim(), 500);
                venta.fechaObsAnalisis = DateTime.Now;
                db.Database.ExecuteSqlCommand(@"
                    UPDATE dbo.FacturacionElectronicaGestion
                       SET Estado = 'DEVUELTA', Observacion = @motivo, FechaActualizacion = GETDATE()
                     WHERE VentaId = @venta;
                    INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId)
                    VALUES (@venta, 'DEVUELTA_COMERCIAL', @motivo, @usuario);",
                    new SqlParameter("@motivo", motivo.Trim()), new SqlParameter("@venta", ventaId),
                    new SqlParameter("@usuario", usuarioId));
                VentasFlujoService.CrearNotificaciones(db, ventaId, usuarioId, comerciales,
                    "Devuelto a Comercial desde E-fact: " + mensajeDevolucion, "FLUJO",
                    NotificacionesAutomaticasService.DevueltaComercial,
                    mensajeDevolucion, false);
                HistorialDevueltasService.Registrar(db, ventaId, estadoOrigenHistorial, 7,
                    "DEVOLUCION", motivo, usuarioId);
                db.SaveChanges();
                transaccion.Commit();
            }

            Cliente360ActividadService.RegistrarVenta(ventaId, usuarioId, "Orden E-fact devuelta a Comercial");
            return true;
        }

        internal static string FiltroEstadoBandeja(string estado)
        {
            switch (estado)
            {
                case "": return string.Empty;
                case "ACTIVAS": return " AND V.estadoProceso <> 1";
                case "10": return " AND V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario,0) = 0";
                case "10-GESTION": return " AND (V.estadoProceso = 3 OR (V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario,0) > 0))";
                case "6": return " AND V.estadoProceso IN (2,6)";
                case "7": return " AND V.estadoProceso = 7";
                case "11": return " AND V.estadoProceso = 11";
                case "1": return " AND V.estadoProceso = 1";
                default: return " AND 1 = 0";
            }
        }

        internal static int? ObtenerResponsableRetorno(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            return db.Database.SqlQuery<int?>(@"
                SELECT CASE WHEN U.usu_estado = 'A' AND U.tipoUsuario IN (5,8) THEN G.ResponsableId ELSE 0 END
                FROM dbo.FacturacionElectronicaGestion G
                LEFT JOIN Usuario U ON U.usu_secuencial = G.ResponsableId
                WHERE G.VentaId = @venta", new SqlParameter("@venta", ventaId)).FirstOrDefault();
        }

        internal static bool RetornarDesdeComercial(int ventaId, string respuesta, int usuarioId)
        {
            return EsVenta(ventaId) && VentasFlujoService.RetornarAlOrigen(ventaId, respuesta, usuarioId);
        }

        internal static int ContarRetornosPendientes(int usuarioId, string servicio)
        {
            if (usuarioId <= 0 || !EsServicio(servicio))
                return 0;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.SqlQuery<int>(@"
                    SELECT COUNT(*)
                      FROM GTCLIENTESSERVICIOS V
                      INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                      INNER JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                     WHERE V.estadoProceso = @estado
                       AND V.idServicio <> 62
                       AND (V.asignacionUsuario = @usuario OR EXISTS(SELECT 1 FROM Usuario A
                           WHERE A.usu_secuencial=@usuario AND A.usu_estado='A' AND A.tipoUsuario=1))
                       AND G.Estado = 'EN_GESTION'
                       AND (S.descripcion COLLATE Latin1_General_CI_AI = @servicio
                            OR (@servicio = 'FACTURACION ELECTRONICA' AND S.descripcion COLLATE Latin1_General_CI_AI = 'PAQUETE DE FACTURACION'))
                       AND EXISTS
                       (
                           SELECT 1
                             FROM dbo.FacturacionElectronicaGestionHistorial H
                            WHERE H.IdHistorial =
                                  (SELECT MAX(H2.IdHistorial)
                                     FROM dbo.FacturacionElectronicaGestionHistorial H2
                                    WHERE H2.VentaId = V.sec)
                              AND H.Evento = 'RETORNADA_EFACT'
                       )",
                    new SqlParameter("@estado", EstadoProceso),
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@servicio", servicio)).FirstOrDefault();
            }
        }

        internal static RespuestaRetornoElectronico ObtenerRespuestaRetorno(
            int ventaId, int usuarioId, string servicio)
        {
            if (usuarioId <= 0 || !EsServicio(servicio))
                return null;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.SqlQuery<RespuestaRetornoElectronico>(@"
                    SELECT TOP (1)
                           V.sec AS VentaId,
                           ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CONVERT(varchar(20), V.sec)) AS Proceso,
                           ISNULL(C.nombreRazonSocial, '') AS Cliente,
                           ISNULL(NULLIF(LTRIM(RTRIM(H.Detalle)), ''), 'Sin respuesta registrada.') AS Respuesta,
                           ISNULL(U.usu_nombre, 'Usuario del sistema') AS RespondidoPor,
                           H.Fecha
                      FROM GTCLIENTESSERVICIOS V
                      INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                      INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                      INNER JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                      INNER JOIN dbo.FacturacionElectronicaGestionHistorial H ON H.VentaId = V.sec
                      LEFT JOIN Usuario U ON U.usu_secuencial = H.UsuarioId
                     WHERE V.estadoProceso = @estado
                       AND V.idServicio <> 62
                       AND (V.asignacionUsuario = @usuario OR EXISTS(SELECT 1 FROM Usuario A
                           WHERE A.usu_secuencial=@usuario AND A.usu_estado='A' AND A.tipoUsuario=1))
                       AND G.Estado = 'EN_GESTION'
                       AND (S.descripcion COLLATE Latin1_General_CI_AI = @servicio
                            OR (@servicio = 'FACTURACION ELECTRONICA' AND S.descripcion COLLATE Latin1_General_CI_AI = 'PAQUETE DE FACTURACION'))
                       AND (@venta = 0 OR V.sec = @venta)
                       AND H.IdHistorial =
                           (SELECT MAX(H2.IdHistorial)
                              FROM dbo.FacturacionElectronicaGestionHistorial H2
                             WHERE H2.VentaId = V.sec)
                       AND H.Evento = 'RETORNADA_EFACT'
                     ORDER BY H.IdHistorial DESC",
                    new SqlParameter("@estado", EstadoProceso),
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@servicio", servicio),
                    new SqlParameter("@venta", ventaId)).FirstOrDefault();
            }
        }

        internal static void RestaurarRetornosEnGestion()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.ExecuteSqlCommand(@"
                    UPDATE V
                       SET V.asignacionUsuario = G.ResponsableId
                      FROM GTCLIENTESSERVICIOS V
                      INNER JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                      INNER JOIN Usuario U ON U.usu_secuencial = G.ResponsableId
                     WHERE V.estadoProceso = @estado
                       AND ISNULL(V.asignacionUsuario, 0) = 0
                       AND U.usu_estado = 'A'
                       AND U.tipoUsuario IN (5,8)
                       AND EXISTS
                       (
                           SELECT 1
                             FROM dbo.FacturacionElectronicaGestionHistorial H
                            WHERE H.IdHistorial =
                                  (SELECT MAX(H2.IdHistorial)
                                     FROM dbo.FacturacionElectronicaGestionHistorial H2
                                    WHERE H2.VentaId = V.sec)
                              AND H.Evento = 'RETORNADA_EFACT'
                       );

                    UPDATE G
                       SET G.Estado = 'EN_GESTION', G.FechaActualizacion = GETDATE()
                      FROM dbo.FacturacionElectronicaGestion G
                      INNER JOIN GTCLIENTESSERVICIOS V ON V.sec = G.VentaId
                     WHERE V.estadoProceso = @estado
                       AND V.asignacionUsuario = G.ResponsableId
                       AND G.Estado = 'PENDIENTE'
                       AND EXISTS
                       (
                           SELECT 1
                             FROM dbo.FacturacionElectronicaGestionHistorial H
                            WHERE H.IdHistorial =
                                  (SELECT MAX(H2.IdHistorial)
                                     FROM dbo.FacturacionElectronicaGestionHistorial H2
                                    WHERE H2.VentaId = V.sec)
                              AND H.Evento = 'RETORNADA_EFACT'
                       );",
                    new SqlParameter("@estado", EstadoProceso));
            }
        }

        private static bool EsVentaValida(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            if (venta == null || string.Equals(venta.estado, "COTIZACION", StringComparison.OrdinalIgnoreCase)
                || string.Equals(venta.estado, "ELIMINADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(venta.estadoEliminado, "SI", StringComparison.OrdinalIgnoreCase))
                return false;

            Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == venta.idServicio);
            return EsServicio(servicio == null ? string.Empty : servicio.descripcion);
        }

        private static string TextoOpcional(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
        }

        private static string Limitar(string valor, int maximo)
        {
            valor = valor ?? string.Empty;
            return valor.Length <= maximo ? valor : valor.Substring(0, maximo);
        }

        internal static Func<long, Clases.EfactSaldoDocumentosResultado> ProveedorSaldoEfactTest { get; set; }

        internal static Clases.EfactSaldoDocumentosResultado ConsultarSaldoEfact(long idUsuario)
        {
            if (ProveedorSaldoEfactTest != null)
                return ProveedorSaldoEfactTest(idUsuario);

            if (idUsuario <= 0)
                return new Clases.EfactSaldoDocumentosResultado { Mensaje = "ID de usuario Efact no válido." };

            try
            {
                var transporte = Clases.EfactApiFabrica.CrearOperativo();
                var servicioDocs = new Clases.EfactDocumentosService(transporte);
                return servicioDocs.ConsultarSaldoAsync(idUsuario).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                return new Clases.EfactSaldoDocumentosResultado { Mensaje = "Error al consultar saldo Efact: " + ex.Message };
            }
        }

        internal static long? ObtenerIdUsuarioEfact(int clienteId)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return null;
            if (clienteId <= 0) return null;
            try
            {
                string cadena = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"] != null
                    ? System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString : null;
                if (string.IsNullOrWhiteSpace(cadena)) return null;
                string ambiente = System.Configuration.ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";
                var repo = new Clases.EfactVinculoRepositorio(cadena);
                if (repo.Disponible)
                {
                    var vinculo = repo.Consultar(clienteId, "Efact", ambiente);
                    if (vinculo != null && vinculo.IdUsuario.HasValue && vinculo.IdUsuario.Value > 0)
                        return vinculo.IdUsuario.Value;
                }
                using (var con = new SqlConnection(cadena))
                {
                    con.Open();
                    using (var cmd = new SqlCommand("SELECT TOP 1 IdUsuarioExterno FROM dbo.ClienteEfactVinculo WHERE ClienteId = @cliente AND Proveedor = 'Efact' AND IdUsuarioExterno IS NOT NULL ORDER BY CreadoUtc DESC", con))
                    {
                        cmd.Parameters.AddWithValue("@cliente", clienteId);
                        var obj = cmd.ExecuteScalar();
                        if (obj != null && obj != DBNull.Value)
                        {
                            long val;
                            if (long.TryParse(obj.ToString(), out val) && val > 0) return val;
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static string Normalizar(string valor)
        {
            string descompuesto = (valor ?? string.Empty).Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            return new string(descompuesto
                .Where(caracter => CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                .ToArray());
        }

        internal static FacturacionElectronicaEvidenciasInfo ObtenerEvidenciaAprobacionEfact(int ventaId, string carpetaFisica)
        {
            var info = new FacturacionElectronicaEvidenciasInfo();
            if (ventaId <= 0)
            {
                info.AprobacionEstadoTexto = "Venta no válida";
                return info;
            }

            try
            {
                string cadena = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"] != null
                    ? System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString
                    : null;
                if (string.IsNullOrWhiteSpace(cadena))
                {
                    info.AprobacionEstadoTexto = "Sin conexión a base de datos";
                    return info;
                }
                string ambiente = System.Configuration.ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";

                int clienteId = 0;
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == ventaId);
                    if (venta == null || !venta.idCliente.HasValue)
                    {
                        info.AprobacionEstadoTexto = "Venta no encontrada";
                        return info;
                    }
                    clienteId = venta.idCliente.Value;
                }

                var repoOperacion = new Clases.EfactOperacionRepositorio(cadena);
                if (!repoOperacion.Disponible)
                {
                    info.AprobacionEstadoTexto = "Módulo Efact no inicializado";
                    return info;
                }

                var operaciones = repoOperacion.ListarPorCliente(clienteId, "Efact", ambiente);
                var opExistente = operaciones
                    .FirstOrDefault(o => o.Solicitud.VentaId == ventaId && o.Solicitud.Tipo == "RECARGA_DOCUMENTOS");

                if (opExistente == null || string.IsNullOrWhiteSpace(opExistente.Resultado != null ? opExistente.Resultado.PurchaseId : null))
                {
                    info.AprobacionEstadoTexto = "Sin solicitud de recarga Efact registrada";
                    return info;
                }

                info.PurchaseId = opExistente.Resultado.PurchaseId;
                info.EstadoEfact = opExistente.Resultado.EstadoExterno ?? opExistente.Resultado.Estado;

                if (repoOperacion.PurchaseIdAsignadoAOtraVenta(info.PurchaseId, ventaId, "Efact", ambiente))
                {
                    info.AprobacionEstadoTexto = "El comprobante Efact está asociado a más de una venta y requiere revisión.";
                    return info;
                }

                // Reutilizar únicamente el archivo de esta venta y de su purchaseId confirmado como aprobado.
                if (opExistente.Resultado.Aprobada == true && !string.IsNullOrWhiteSpace(carpetaFisica)
                    && System.IO.Directory.Exists(carpetaFisica))
                {
                    string patron = string.Format(CultureInfo.InvariantCulture, "efact_aprobacion_{0}_{1}.*", ventaId, info.PurchaseId);
                    string archivo = System.IO.Directory.GetFiles(carpetaFisica, patron).FirstOrDefault();
                    if (!string.IsNullOrWhiteSpace(archivo))
                    {
                        byte[] datos = System.IO.File.ReadAllBytes(archivo);
                        if (datos.Length > 0 && datos.Length <= Clases.EfactEvidenciaValidacion.MaximoBytes)
                        {
                            string ext = System.IO.Path.GetExtension(archivo).ToLowerInvariant();
                            string mime = ext == ".png" ? "image/png" : ext == ".svg" ? "image/svg+xml" : ext == ".jpg" || ext == ".jpeg" ? "image/jpeg" : ext == ".pdf" ? "application/pdf" : "application/octet-stream";
                            info.TieneAprobacion = true;
                            info.AprobacionNombre = System.IO.Path.GetFileName(archivo);
                            info.AprobacionRutaVirtual = "~/App_Data/FacturacionElectronicaEvidencias/" + System.IO.Path.GetFileName(archivo);
                            info.AprobacionTipo = mime;
                            info.AprobacionDataUrl = "data:" + mime + ";base64," + Convert.ToBase64String(datos);
                            info.AprobacionEstadoTexto = "Comprobante de aprobación disponible";
                            return info;
                        }
                    }
                }

                if (!Clases.EfactApiFabrica.IntegracionHabilitada) return info;

                // Consultar el estado por la identidad exacta de la operación antes de aceptar evidencia.
                var vinculoRepo = new Clases.EfactVinculoRepositorio(cadena);
                var vinculo = vinculoRepo.Consultar(clienteId, "Efact", ambiente);
                if (vinculo == null || !vinculo.IdUsuario.HasValue)
                {
                    info.AprobacionEstadoTexto = "Cliente no vinculado a Efact";
                    return info;
                }

                var transporte = Clases.EfactApiFabrica.CrearOperativo();
                var servicioDocs = new Clases.EfactDocumentosService(transporte);
                var recarga = servicioDocs.ConsultarRecargaAsync(info.PurchaseId, vinculo.IdUsuario.Value).GetAwaiter().GetResult();

                if (recarga != null && recarga.ConsultaCorrecta && recarga.IdUsuario == vinculo.IdUsuario.Value
                    && string.Equals(recarga.PurchaseId, info.PurchaseId, StringComparison.Ordinal)
                    && recarga.Aprobada == true && recarga.Evidencia != null && recarga.Evidencia.Valida)
                {
                    if (!string.IsNullOrWhiteSpace(carpetaFisica))
                    {
                        System.IO.Directory.CreateDirectory(carpetaFisica);
                        string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "efact_aprobacion_{0}_{1}{2}",
                            ventaId, info.PurchaseId, recarga.Evidencia.Extension);
                        string rutaFisica = System.IO.Path.Combine(carpetaFisica, nombreArchivo);
                        System.IO.File.WriteAllBytes(rutaFisica, recarga.Evidencia.Datos);

                        info.TieneAprobacion = true;
                        info.AprobacionNombre = nombreArchivo;
                        info.AprobacionRutaVirtual = "~/App_Data/FacturacionElectronicaEvidencias/" + nombreArchivo;
                        info.AprobacionTipo = recarga.Evidencia.TipoMime;
                        info.AprobacionDataUrl = "data:" + recarga.Evidencia.TipoMime + ";base64," + Convert.ToBase64String(recarga.Evidencia.Datos);
                        info.AprobacionEstadoTexto = "Comprobante de aprobación Efact recuperado";
                    }
                }
                else
                {
                    info.TieneAprobacion = false;
                    info.AprobacionEstadoTexto = recarga != null && recarga.ConsultaCorrecta && recarga.Aprobada == true
                        ? "Recarga aprobada en Efact (sin comprobante adjunto)"
                        : "Pendiente de aprobación en Efact";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Error al consultar evidencia de aprobación Efact para venta {0}: {1}", ventaId, ex.Message);
                info.AprobacionEstadoTexto = "Pendiente de aprobación en Efact";
            }

            return info;
        }

        internal static bool GuardarEvidenciaAutomatica(int ventaId, string tipoPrefijo, string contenidoBase64, string carpetaFisica, out string rutaVirtual, out string error)
        {
            rutaVirtual = string.Empty;
            error = string.Empty;
            if (ventaId <= 0 || string.IsNullOrWhiteSpace(contenidoBase64))
            {
                error = "Parámetros de evidencia no válidos.";
                return false;
            }

            var validacion = Clases.EfactEvidenciaValidacion.ValidarImagen(contenidoBase64);
            if (!validacion.Valida || validacion.Datos == null || validacion.Datos.Length == 0)
            {
                error = validacion.Mensaje ?? "La imagen no es válida.";
                return false;
            }

            try
            {
                System.IO.Directory.CreateDirectory(carpetaFisica);
                string prefijo = string.IsNullOrWhiteSpace(tipoPrefijo) ? "evidencia" : tipoPrefijo.Trim();
                string nombreArchivo = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_{2:N}{3}",
                    ventaId, prefijo, Guid.NewGuid(), validacion.Extension);
                string rutaFisica = System.IO.Path.Combine(carpetaFisica, nombreArchivo);
                System.IO.File.WriteAllBytes(rutaFisica, validacion.Datos);
                rutaVirtual = "~/App_Data/FacturacionElectronicaEvidencias/" + nombreArchivo;
                return true;
            }
            catch (Exception ex)
            {
                error = "Error al persistir la evidencia: " + ex.Message;
                return false;
            }
        }
    }
}
