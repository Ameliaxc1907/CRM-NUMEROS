using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Hosting;
using System.Web.Security;

namespace AspxMvc.GestionTributaria
{
    // Catálogo de lectura sobre los repositorios originales: no copia ni modifica documentos.
    internal static class Cliente360DocumentosService
    {
        internal const int TamanoPagina = 25;
        private const string Proposito = "Cliente360.Documento.v1";
        private static string Cadena { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        internal static DataTable Listar(int cliente, int usuario, int pagina)
        {
            if (pagina < 0) throw new ArgumentOutOfRangeException("pagina");
            return Consultar(cliente, usuario, "", 0, checked(pagina * TamanoPagina), TamanoPagina);
        }

        internal static DataTable ListarParaSelector(int cliente, int usuario, int cantidad = 100)
        {
            return Consultar(cliente, usuario, "", 0, 0, Math.Max(1, Math.Min(200, cantidad)));
        }

        internal static DataRow Obtener(int cliente, int usuario, string origen, long id)
        {
            if (string.IsNullOrEmpty(origen) || id <= 0) throw new InvalidOperationException("Documento no válido.");
            var tabla = Consultar(cliente, usuario, origen, id, 0, 1);
            if (tabla.Rows.Count != 1) throw new InvalidOperationException("El documento no pertenece al cliente o ya no está disponible.");
            return tabla.Rows[0];
        }

        internal static DataTable ListarParaVenta(int cliente, int usuario, int venta)
        {
            if (venta <= 0) throw new ArgumentOutOfRangeException("venta");
            return Consultar(cliente, usuario, "", 0, 0, int.MaxValue, venta);
        }

        private static DataTable Consultar(int cliente, int usuario, string origen, long id, int desde, int cantidad, int? venta = null)
        {
            if (cliente <= 0 || usuario <= 0) throw new InvalidOperationException("Seleccione un cliente e inicie sesión.");
            using (var cn = new SqlConnection(Cadena))
            {
                cn.Open();
                int perfil;
                using (var acceso = new SqlCommand("SELECT tipoUsuario FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A'", cn))
                {
                    acceso.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    perfil = Convert.ToInt32(acceso.ExecuteScalar());
                }
                var fuentes = ConsultasFuentes(cn, DevolucionLiquidacionService.PuedeLiquidar(perfil, usuario, perfil > 0));
                string sql = @"WITH documentos AS (" + string.Join(" UNION ALL ", fuentes) + @")
SELECT D.*, V.proceso AS Proceso, S.descripcion AS Servicio,
       COALESCE(NULLIF(U.usu_nombre,''),'Sistema / no registrado') AS Usuario,
       COUNT(*) OVER() AS TotalRegistros
FROM documentos D
JOIN dbo.CLIENTES C ON C.codCliente=@cliente AND C.estado='A'
JOIN dbo.Usuario Acceso ON Acceso.usu_secuencial=@usuario AND Acceso.usu_estado='A'
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=D.VentaId AND V.idCliente=@cliente
LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
LEFT JOIN dbo.Usuario U ON U.usu_secuencial=D.UsuarioId
WHERE (@origen='' OR D.Origen=@origen) AND (@id=0 OR D.DocumentoId=@id)
 AND (@venta IS NULL OR D.VentaId=@venta)
ORDER BY D.Fecha DESC,D.Origen,D.DocumentoId DESC,D.VentaId
OFFSET @desde ROWS FETCH NEXT @cantidad ROWS ONLY;";
                using (var cmd = new SqlCommand(sql, cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@origen", SqlDbType.VarChar, 30).Value = origen;
                    cmd.Parameters.Add("@id", SqlDbType.BigInt).Value = id;
                    cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)venta ?? DBNull.Value;
                    cmd.Parameters.Add("@desde", SqlDbType.Int).Value = desde;
                    cmd.Parameters.Add("@cantidad", SqlDbType.Int).Value = cantidad;
                    var tabla = new DataTable();
                    da.Fill(tabla);
                    return tabla;
                }
            }
        }

        private static List<string> ConsultasFuentes(SqlConnection cn, bool permiteLiquidacion)
        {
            var columnas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmd = new SqlCommand(@"SELECT T.name+'.'+C.name FROM sys.tables T
JOIN sys.schemas S ON S.schema_id=T.schema_id AND S.name='dbo'
JOIN sys.columns C ON C.object_id=T.object_id", cn))
            using (var rd = cmd.ExecuteReader()) while (rd.Read()) columnas.Add(rd.GetString(0));
            Func<string, string, bool> tiene = (tabla, campos) => campos.Split(',').All(c => columnas.Contains(tabla + "." + c));
            var consultas = new List<string>();
            // La fila vacía fija tipos incluso en instalaciones sin módulos documentales opcionales.
            consultas.Add(@"SELECT CAST('' AS varchar(30)) AS Origen,CAST(0 AS bigint) AS DocumentoId,
CAST(NULL AS int) AS VentaId,CAST('' AS nvarchar(200)) AS Tipo,CAST('' AS nvarchar(500)) AS Nombre,
CAST('' AS nvarchar(max)) AS Ruta,CAST(NULL AS datetime) AS Fecha,CAST(NULL AS int) AS UsuarioId,
CAST('' AS nvarchar(100)) AS Estado,CAST(NULL AS varchar(64)) AS Hash WHERE 1=0");

            if (tiene("Xperticia360Atencion", "Id,ClienteId,ArchivoNombre,ArchivoRuta,FechaAtencion,UsuarioId,TipoAtencion,Estado,Comentario"))
            {
                bool conInteraccion = tiene("Xperticia360Interaccion", "AtencionId,ClienteId,VentaId");
                consultas.Add(@"SELECT 'GESTION',A.Id," + (conInteraccion ? "COALESCE(I.VentaId,V.sec)" : "V.sec") + @",A.TipoAtencion,A.ArchivoNombre,A.ArchivoRuta,
A.FechaAtencion,A.UsuarioId,A.Estado,
CASE WHEN (A.TipoAtencion=N'Formulario 104 original' AND A.Comentario LIKE N'Documento de venta.%SHA256: %')
       OR ((A.TipoAtencion=N'Propuesta comercial' OR A.TipoAtencion=N'Documento firmado del cliente' OR A.TipoAtencion=N'Contrato de servicios' OR A.TipoAtencion=N'Contrato firmado') AND A.Comentario LIKE N'%SHA256: %')
 THEN RIGHT(A.Comentario,64) ELSE NULL END FROM dbo.Xperticia360Atencion A
" + (conInteraccion ? "LEFT JOIN dbo.Xperticia360Interaccion I ON I.AtencionId=A.Id AND I.ClienteId=A.ClienteId\r\n" : "") + @"LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.idCliente=A.ClienteId
 AND ((A.TipoAtencion=N'Actividad automática' AND A.Comentario LIKE N'%Autorización firmada - Negociación con Números.%')
   OR (A.TipoAtencion=N'Formulario 104 original' AND A.Comentario LIKE N'Documento de venta.%')
   OR A.TipoAtencion=N'Propuesta comercial'
   OR A.TipoAtencion=N'Documento firmado del cliente'
   OR A.TipoAtencion=N'Contrato de servicios'
   OR A.TipoAtencion=N'Contrato firmado'
   OR A.TipoAtencion=N'Informe de Diagnóstico — Reclamo de Renta Empresas'
   OR A.TipoAtencion=N'Informe de Diagnóstico — Reclamo de Renta Naturales')
 AND CHARINDEX(N'Venta #'+CONVERT(nvarchar(20),V.sec)+N'.',A.Comentario)>0
WHERE A.ClienteId=@cliente AND NULLIF(LTRIM(RTRIM(A.ArchivoRuta)),'') IS NOT NULL");
            }

            if (tiene("GTExpedienteDevolucionDocumento", "Id,OrdenId,TipoDocumento,NombreArchivo,RutaArchivo,FechaCarga,UsuarioCarga,EstadoDocumento,HashSha256")
                && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId"))
                consultas.Add(@"SELECT 'EXPEDIENTE',D.Id,V.sec,D.TipoDocumento,D.NombreArchivo,D.RutaArchivo,
D.FechaCarga,D.UsuarioCarga,D.EstadoDocumento,D.HashSha256 FROM dbo.GTExpedienteDevolucionDocumento D
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=D.OrdenId
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND NULLIF(D.RutaArchivo,'') IS NOT NULL");

            if (tiene("GTRentaEmpresaDocContable", "Id,OrdenId,NombreTipo,NombreArchivo,RutaArchivo,FechaCarga,UsuarioCarga,EstadoRevision,HashSha256,EsActivo")
                && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId"))
                consultas.Add(@"SELECT 'RENTA_CONTABLE',D.Id,V.sec,D.NombreTipo,D.NombreArchivo,D.RutaArchivo,
D.FechaCarga,D.UsuarioCarga,D.EstadoRevision,D.HashSha256 FROM dbo.GTRentaEmpresaDocContable D
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=D.OrdenId
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND D.EsActivo=1 AND NULLIF(D.RutaArchivo,'') IS NOT NULL
AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.ArchivoRuta=D.RutaArchivo)");

            if (tiene("GTOrdenDevolucionHistorial", "Id,OrdenId,Etapa,Evidencia,Fecha,UsuarioId") && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId"))
                consultas.Add(@"SELECT 'DEVOLUCION_GESTION',H.Id,V.sec,N'Evidencia de gestión de devolución',NULL,H.Evidencia,
H.Fecha,H.UsuarioId,H.Etapa,NULL FROM dbo.GTOrdenDevolucionHistorial H
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=H.OrdenId JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND NULLIF(H.Evidencia,'') IS NOT NULL
 AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.ArchivoRuta=H.Evidencia)");

            if (tiene("GTCLIENTESSERVICIOS", "ContratoArchivoNombre,ContratoArchivoRuta,FechaContratoCarga,UsuarioContratoCarga"))
                consultas.Add(@"SELECT 'CONTRATO',V.sec,V.sec,N'Contrato firmado',V.ContratoArchivoNombre,V.ContratoArchivoRuta,
V.FechaContratoCarga,V.UsuarioContratoCarga,N'Registrado',NULL FROM dbo.GTCLIENTESSERVICIOS V
WHERE V.idCliente=@cliente AND NULLIF(V.ContratoArchivoRuta,'') IS NOT NULL
 AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.TipoAtencion=N'Contrato firmado' AND AX.ArchivoRuta=V.ContratoArchivoRuta)");

            if (tiene("CobranzaComprobante", "IdComprobante,IdPago,NombreArchivo,RutaArchivo,FechaCarga,UsuarioCarga")
                && tiene("CobranzaPago", "IdPago,IdCliente,IdDocumentoCartera,Estado") && tiene("CobranzaDocumento", "IdDocumentoCartera,IdCliente,OrigenDocumento,IdOrigen"))
                consultas.Add(@"SELECT 'COBRANZA',C.IdComprobante,V.sec,N'Comprobante de pago',C.NombreArchivo,C.RutaArchivo,
C.FechaCarga,C.UsuarioCarga,P.Estado,NULL FROM dbo.CobranzaComprobante C
JOIN dbo.CobranzaPago P ON P.IdPago=C.IdPago
JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera AND D.IdCliente=P.IdCliente
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON D.OrigenDocumento='GTCLIENTESSERVICIOS' AND V.sec=D.IdOrigen AND V.idCliente=P.IdCliente
WHERE P.IdCliente=@cliente AND NULLIF(C.RutaArchivo,'') IS NOT NULL");

            if (tiene("CobranzaPagoValidacion", "IdValidacion,IdCliente,IdDocumentoCartera,NombreArchivo,RutaArchivo,FechaRegistro,UsuarioRegistro,Estado")
                && tiene("CobranzaDocumento", "IdDocumentoCartera,IdCliente,OrigenDocumento,IdOrigen"))
                consultas.Add(@"SELECT 'COBRO_VALIDACION',P.IdValidacion,V.sec,N'Respaldo de validación de pago',P.NombreArchivo,P.RutaArchivo,
P.FechaRegistro,P.UsuarioRegistro,P.Estado,NULL FROM dbo.CobranzaPagoValidacion P
LEFT JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera AND D.IdCliente=P.IdCliente
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON D.OrigenDocumento='GTCLIENTESSERVICIOS' AND V.sec=D.IdOrigen AND V.idCliente=P.IdCliente
WHERE P.IdCliente=@cliente AND NULLIF(P.RutaArchivo,'') IS NOT NULL");

            if (tiene("GTCrmInteracciones", "Id,IdOportunidad,ArchivosAdjuntos,FechaRegistro,IdUsuario,EstadoEnvio")
                && tiene("ComercialOportunidad", "Id,ClienteId"))
                consultas.Add(@"SELECT 'CRM',I.Id,NULL,N'Adjuntos de comunicación comercial',N'Archivos de comunicación #'+CONVERT(nvarchar(20),I.Id),
I.ArchivosAdjuntos,I.FechaRegistro,I.IdUsuario,I.EstadoEnvio,NULL FROM dbo.GTCrmInteracciones I
JOIN dbo.ComercialOportunidad O ON O.Id=I.IdOportunidad
WHERE O.ClienteId=@cliente AND NULLIF(I.ArchivosAdjuntos,'') IS NOT NULL");

            if (tiene("ServicioClienteInteracciones", "Id,IdSeguimiento,ArchivosAdjuntos,FechaRegistro,IdUsuario,EstadoEnvio")
                && tiene("ServicioClienteSeguimiento", "Id,ClienteId"))
                consultas.Add(@"SELECT 'SERVICIO_CLIENTE',I.Id,NULL,N'Adjuntos de Servicio al Cliente',N'Archivos de comunicación #'+CONVERT(nvarchar(20),I.Id),
I.ArchivosAdjuntos,I.FechaRegistro,I.IdUsuario,I.EstadoEnvio,NULL FROM dbo.ServicioClienteInteracciones I
JOIN dbo.ServicioClienteSeguimiento O ON O.Id=I.IdSeguimiento
WHERE O.ClienteId=@cliente AND NULLIF(I.ArchivosAdjuntos,'') IS NOT NULL");

            if (permiteLiquidacion && tiene("GTLiquidacionDevolucionDocumento", "Id,LiquidacionId,TipoDocumento,NombreArchivo,RutaArchivo,FechaRegistro,UsuarioRegistro,HashSha256")
                && tiene("GTLiquidacionDevolucion", "Id,VentaId,Estado"))
                consultas.Add(@"SELECT 'LIQUIDACION',D.Id,V.sec,D.TipoDocumento,D.NombreArchivo,D.RutaArchivo,
D.FechaRegistro,D.UsuarioRegistro,L.Estado,D.HashSha256 FROM dbo.GTLiquidacionDevolucionDocumento D
JOIN dbo.GTLiquidacionDevolucion L ON L.Id=D.LiquidacionId JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=L.VentaId
WHERE V.idCliente=@cliente AND NULLIF(D.RutaArchivo,'') IS NOT NULL");

            if (tiene("FacturacionElectronicaGestion", "IdGestion,VentaId,EvidenciaNombre,EvidenciaRuta,FechaActualizacion,ResponsableId,Estado"))
                consultas.Add(@"SELECT 'ELECTRONICA',G.IdGestion,V.sec,N'Evidencia de servicio electrónico',G.EvidenciaNombre,G.EvidenciaRuta,
G.FechaActualizacion,G.ResponsableId,G.Estado,NULL FROM dbo.FacturacionElectronicaGestion G
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=G.VentaId
WHERE V.idCliente=@cliente AND NULLIF(G.EvidenciaRuta,'') IS NOT NULL
 AND EXISTS(SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usuario AND (tipoUsuario IN (1,5,7,8,13) OR V.idUser=@usuario OR V.asignacionUsuario=@usuario OR G.ResponsableId=@usuario))");

            if (tiene("VentaPaqueteFacturacion", "VentaId,NombrePdf,DocumentoPdf,FechaActualizacion,ActualizadoPor"))
                consultas.Add(@"SELECT 'PAQUETE',P.VentaId,V.sec,N'Requisitos de paquete de facturación',P.NombrePdf,NULL,
P.FechaActualizacion,P.ActualizadoPor,N'Registrado',NULL FROM dbo.VentaPaqueteFacturacion P
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=P.VentaId
WHERE V.idCliente=@cliente AND P.DocumentoPdf IS NOT NULL
 AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'')<>'ELIMINADO'
 AND EXISTS(SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usuario AND (tipoUsuario IN (1,7,13) OR V.idUser=@usuario OR (tipoUsuario IN (5,8) AND V.estadoProceso IN (1,3,10))))");

            if (tiene("GTArrastreIvaPeriodo", "OrdenId") && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId,FechaActualizacion,ActualizadoPor,Estado"))
                consultas.Add(@"SELECT 'ARRASTRE',O.Id,V.sec,N'Entregables del análisis de IVA',N'Formularios 104 y entregables generados',
N'~/Documentos/OrdenesDevoluciones/'+CONVERT(nvarchar(20),O.Id)+N'/ENTREGABLES_ARRASTRE/',
O.FechaActualizacion,O.ActualizadoPor,O.Estado,NULL FROM dbo.GTORDENESDEVOLUCIONES O
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId WHERE V.idCliente=@cliente
 AND EXISTS(SELECT 1 FROM dbo.GTArrastreIvaPeriodo P WHERE P.OrdenId=O.Id)");

            return consultas;
        }

        internal static string CrearEnlace(int cliente, int usuario, string origen, long id, string archivo = "")
        {
            string datos = string.Join("\n", cliente.ToString(CultureInfo.InvariantCulture), origen,
                id.ToString(CultureInfo.InvariantCulture), DateTime.UtcNow.AddHours(2).Ticks.ToString(CultureInfo.InvariantCulture), archivo);
            return "~/GestionTributaria/Cliente360Documento.ashx?t=" + HttpServerUtility.UrlTokenEncode(
                MachineKey.Protect(Encoding.UTF8.GetBytes(datos), Proposito, usuario.ToString(CultureInfo.InvariantCulture)));
        }

        internal static string[] LeerEnlace(string token, int usuario)
        {
            if (usuario <= 0 || string.IsNullOrEmpty(token) || token.Length > 8192) throw new InvalidOperationException("Enlace no válido.");
            try
            {
                byte[] bytes = HttpServerUtility.UrlTokenDecode(token);
                byte[] claro = bytes == null ? null : MachineKey.Unprotect(bytes, Proposito, usuario.ToString(CultureInfo.InvariantCulture));
                var datos = claro == null ? null : Encoding.UTF8.GetString(claro).Split('\n');
                if (datos == null || datos.Length != 5 || long.Parse(datos[3], CultureInfo.InvariantCulture) < DateTime.UtcNow.Ticks)
                    throw new InvalidOperationException("Enlace vencido o no válido. Actualice Documentos.");
                return datos;
            }
            catch (Exception ex) when (ex is FormatException || ex is System.Security.Cryptography.CryptographicException || ex is ArgumentException)
            { throw new InvalidOperationException("Enlace no válido. Actualice Documentos."); }
        }

        internal static string ResolverRuta(string ruta, string raiz)
        {
            if (string.IsNullOrWhiteSpace(ruta)) throw new InvalidOperationException("El documento no tiene archivo asociado.");
            string relativa = ruta.Replace('\\', '/');
            if (relativa.StartsWith("~/", StringComparison.Ordinal)) relativa = relativa.Substring(2);
            else if (relativa.StartsWith("/", StringComparison.Ordinal)) relativa = relativa.Substring(1);
            string[] permitidas = { "Uploads/Xperticia360/", "Documentos/OrdenesDevoluciones/", "archivosContratos/firmados/",
                "App_Data/LiquidacionesDevolucion/", "App_Data/FacturacionElectronicaEvidencias/", "DocumentosCRM/", "archivosCobranza/comprobantes/" };
            string prefijo = permitidas.FirstOrDefault(p => relativa.StartsWith(p, StringComparison.OrdinalIgnoreCase));
            if (prefijo == null || relativa.IndexOf(':') >= 0) throw new InvalidOperationException("Ruta documental no permitida.");
            string archivo = Path.GetFullPath(Path.Combine(raiz, relativa.Replace('/', Path.DirectorySeparatorChar)));
            string carpeta = Path.GetFullPath(Path.Combine(raiz, prefijo.Replace('/', Path.DirectorySeparatorChar)));
            if (!archivo.StartsWith(carpeta, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Ruta documental no permitida.");
            // No seguir enlaces que permitan salir del repositorio autorizado.
            for (string actual = archivo; actual != null && actual.Length >= Path.GetFullPath(raiz).TrimEnd(Path.DirectorySeparatorChar).Length; actual = Path.GetDirectoryName(actual))
                if ((File.Exists(actual) || Directory.Exists(actual)) && (File.GetAttributes(actual) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("No se permiten enlaces fuera del repositorio documental.");
            return archivo;
        }

        internal static string RaizAplicacion { get { return HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory; } }
    }
}
