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
    internal sealed class FiltroDocumentosCliente
    {
        public string Categoria { get; set; }
        public string Busqueda { get; set; }
        public string Tipo { get; set; }
        public string OrigenVisible { get; set; }
        public string Estado { get; set; }
        public string Servicio { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }

        public bool TieneFiltros
        {
            get
            {
                return (!string.IsNullOrWhiteSpace(Categoria) && !string.Equals(Categoria, "TODOS", StringComparison.OrdinalIgnoreCase))
                    || !string.IsNullOrWhiteSpace(Busqueda)
                    || !string.IsNullOrWhiteSpace(Tipo)
                    || !string.IsNullOrWhiteSpace(OrigenVisible)
                    || !string.IsNullOrWhiteSpace(Estado)
                    || !string.IsNullOrWhiteSpace(Servicio)
                    || FechaDesde.HasValue
                    || FechaHasta.HasValue;
            }
        }
    }

    internal sealed class CategoriaDocumentoResumen
    {
        public string Codigo { get; set; }
        public string Etiqueta { get; set; }
        public int Cantidad { get; set; }
    }

    internal sealed class CatalogosFiltroDocumentos
    {
        public List<string> Tipos { get; set; }
        public List<string> Origenes { get; set; }
        public List<string> Estados { get; set; }
        public List<string> Servicios { get; set; }
    }

    // Catálogo de lectura sobre los repositorios originales: no copia ni modifica documentos.
    internal static class Cliente360DocumentosService
    {
        internal const int TamanoPagina = 25;
        private const string Proposito = "Cliente360.Documento.v1";
        private static string Cadena { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        private const string OrigenVisibleSql = @"
            CASE D.Origen
                WHEN 'GESTION' THEN CASE WHEN D.Tipo = 'Formulario 104 original' THEN N'Análisis de arrastre' ELSE N'Gestión de Cliente 360' END
                WHEN 'EXPEDIENTE' THEN N'Expediente de devolución'
                WHEN 'DEVOLUCION_GESTION' THEN N'Gestión de devolución'
                WHEN 'CONTRATO' THEN N'Contrato'
                WHEN 'COBRANZA' THEN N'Cobranza'
                WHEN 'COBRO_VALIDACION' THEN N'Cobranza'
                WHEN 'LIQUIDACION' THEN N'Liquidación'
                WHEN 'CRM' THEN N'CRM Comercial'
                WHEN 'SERVICIO_CLIENTE' THEN N'Servicio al Cliente'
                WHEN 'PAQUETE' THEN N'Paquete de facturación'
                WHEN 'COTIZACION_MC' THEN N'CRM Comercial'
                WHEN 'ARRASTRE' THEN N'Análisis de arrastre'
                WHEN 'RENTA_CONTABLE' THEN N'Renta Empresas'
                ELSE N'Servicio electrónico'
            END";

        private const string ProcedenciaCodigoSql = @"
            CASE
                WHEN D.EsGeneradoSistema = 1 THEN N'SISTEMA'
                WHEN D.UsuarioId IS NOT NULL AND D.UsuarioId > 0 AND NULLIF(LTRIM(RTRIM(U.usu_nombre)), N'') IS NOT NULL THEN N'ASESOR'
                ELSE N'NO_IDENTIFICADA'
            END";

        private const string CategoriaTipoCodigoSql = @"
            CASE
                WHEN REPLACE(D.Tipo, '_', ' ') IN (N'Comprobante de pago', N'Respaldo de validación de pago', N'COMPROBANTE SRI')
                     OR D.Tipo LIKE N'Comprobante%' THEN N'COMPROBANTES'
                WHEN D.Origen IN ('ELECTRONICA', 'DEVOLUCION_GESTION', 'CRM', 'SERVICIO_CLIENTE')
                     OR D.Tipo IN (N'Evidencia de servicio electrónico', N'Evidencia de gestión de devolución', N'Respaldo aceptación liquidación IVA', N'Interacción') THEN N'EVIDENCIAS'
                WHEN REPLACE(D.Tipo, '_', ' ') IN (N'Propuesta comercial', N'Contrato de servicios', N'Contrato firmado', N'Documento firmado del cliente', N'CARTA AUTORIZACION')
                     OR D.Tipo = N'Cotización de Manejo Contable'
                     OR D.Tipo LIKE N'%Contrato%'
                     OR ISNULL(D.Nombre, N'') LIKE N'Autorizacion_%' THEN N'PROPUESTAS_CONTRATOS'
                WHEN D.Origen IN ('ARRASTRE', 'RENTA_CONTABLE', 'LIQUIDACION')
                     OR D.Tipo IN (N'Formulario 104 original', N'F701', N'Liquidación al cliente IVA')
                     OR D.Tipo LIKE N'Informe de Diagnóstico%' THEN N'TRIBUTARIOS'
                ELSE N'OTROS'
            END";

        private const string ServicioVisibleSql = @"
            COALESCE(
                NULLIF(LTRIM(RTRIM(S.descripcion)), ''),
                CASE WHEN D.VentaId IS NOT NULL THEN N'Sin servicio registrado' ELSE N'Sin venta vinculada' END
            )";

        internal static List<CategoriaDocumentoResumen> ObtenerResumenCategorias(int cliente, int usuario)
        {
            var categorias = new[]
            {
                new CategoriaDocumentoResumen { Codigo = "TODOS", Etiqueta = "Todos" },
                new CategoriaDocumentoResumen { Codigo = "ASESOR", Etiqueta = "Cargados por asesores" },
                new CategoriaDocumentoResumen { Codigo = "SISTEMA", Etiqueta = "Generados por sistema" },
                new CategoriaDocumentoResumen { Codigo = "COMPROBANTES", Etiqueta = "Comprobantes" },
                new CategoriaDocumentoResumen { Codigo = "PROPUESTAS_CONTRATOS", Etiqueta = "Propuestas y contratos" },
                new CategoriaDocumentoResumen { Codigo = "EVIDENCIAS", Etiqueta = "Evidencias" },
                new CategoriaDocumentoResumen { Codigo = "TRIBUTARIOS", Etiqueta = "Documentos tributarios" },
                new CategoriaDocumentoResumen { Codigo = "NO_IDENTIFICADA", Etiqueta = "Procedencia no identificada" },
                new CategoriaDocumentoResumen { Codigo = "OTROS", Etiqueta = "Otros" }
            }.ToList();

            if (cliente <= 0 || usuario <= 0) return categorias;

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
                string sql = @"WITH documentos AS (" + string.Join(" UNION ALL ", fuentes) + @"),
clasificados AS (
    SELECT " + ProcedenciaCodigoSql + @" AS ProcedenciaCodigo,
           " + CategoriaTipoCodigoSql + @" AS CategoriaTipoCodigo
    FROM documentos D
    JOIN dbo.CLIENTES C ON C.codCliente=@cliente AND C.estado='A'
    JOIN dbo.Usuario Acceso ON Acceso.usu_secuencial=@usuario AND Acceso.usu_estado='A'
    LEFT JOIN dbo.Usuario U ON U.usu_secuencial=D.UsuarioId
)
SELECT COUNT(*) AS Total,
       SUM(CASE WHEN ProcedenciaCodigo = N'ASESOR' THEN 1 ELSE 0 END) AS Asesor,
       SUM(CASE WHEN ProcedenciaCodigo = N'SISTEMA' THEN 1 ELSE 0 END) AS Sistema,
       SUM(CASE WHEN ProcedenciaCodigo = N'NO_IDENTIFICADA' THEN 1 ELSE 0 END) AS NoIdentificada,
       SUM(CASE WHEN CategoriaTipoCodigo = N'COMPROBANTES' THEN 1 ELSE 0 END) AS Comprobantes,
       SUM(CASE WHEN CategoriaTipoCodigo = N'PROPUESTAS_CONTRATOS' THEN 1 ELSE 0 END) AS PropuestasContratos,
       SUM(CASE WHEN CategoriaTipoCodigo = N'EVIDENCIAS' THEN 1 ELSE 0 END) AS Evidencias,
       SUM(CASE WHEN CategoriaTipoCodigo = N'TRIBUTARIOS' THEN 1 ELSE 0 END) AS Tributarios,
       SUM(CASE WHEN CategoriaTipoCodigo = N'OTROS' THEN 1 ELSE 0 END) AS Otros
FROM clasificados;";
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            Func<string, int> val = col => r[col] == DBNull.Value ? 0 : Convert.ToInt32(r[col]);
                            categorias[0].Cantidad = val("Total");
                            categorias[1].Cantidad = val("Asesor");
                            categorias[2].Cantidad = val("Sistema");
                            categorias[3].Cantidad = val("Comprobantes");
                            categorias[4].Cantidad = val("PropuestasContratos");
                            categorias[5].Cantidad = val("Evidencias");
                            categorias[6].Cantidad = val("Tributarios");
                            categorias[7].Cantidad = val("NoIdentificada");
                            categorias[8].Cantidad = val("Otros");
                        }
                    }
                }
            }
            return categorias;
        }

        internal static DataTable Listar(int cliente, int usuario, int pagina, FiltroDocumentosCliente filtro = null)
        {
            if (pagina < 0) throw new ArgumentOutOfRangeException("pagina");
            return Consultar(cliente, usuario, "", 0, checked(pagina * TamanoPagina), TamanoPagina, null, filtro);
        }

        internal static CatalogosFiltroDocumentos ListarCatalogosFiltro(int cliente, int usuario)
        {
            var res = new CatalogosFiltroDocumentos
            {
                Tipos = new List<string>(),
                Origenes = new List<string>(),
                Estados = new List<string>(),
                Servicios = new List<string>()
            };
            if (cliente <= 0 || usuario <= 0) return res;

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
                string cte = @"WITH documentos AS (" + string.Join(" UNION ALL ", fuentes) + @")
SELECT DISTINCT
       REPLACE(D.Tipo, '_', ' ') AS TipoVisible,
       " + OrigenVisibleSql + @" AS OrigenVisible,
       D.Estado,
       " + ServicioVisibleSql + @" AS ServicioVisible
FROM documentos D
JOIN dbo.CLIENTES C ON C.codCliente=@cliente AND C.estado='A'
JOIN dbo.Usuario Acceso ON Acceso.usu_secuencial=@usuario AND Acceso.usu_estado='A'
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=D.VentaId AND V.idCliente=@cliente
LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio;";
                using (var cmd = new SqlCommand(cte, cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    using (var r = cmd.ExecuteReader())
                    {
                        var setTipo = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                        var setOrigen = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                        var setEstado = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                        var setServicio = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
                        while (r.Read())
                        {
                            string t = Convert.ToString(r["TipoVisible"]).Trim();
                            string o = Convert.ToString(r["OrigenVisible"]).Trim();
                            string e = Convert.ToString(r["Estado"]).Trim();
                            string s = Convert.ToString(r["ServicioVisible"]).Trim();
                            if (t.Length > 0) setTipo.Add(t);
                            if (o.Length > 0) setOrigen.Add(o);
                            if (e.Length > 0) setEstado.Add(e);
                            if (s.Length > 0) setServicio.Add(s);
                        }
                        res.Tipos.AddRange(setTipo);
                        res.Origenes.AddRange(setOrigen);
                        res.Estados.AddRange(setEstado);
                        res.Servicios.AddRange(setServicio);
                    }
                }
            }
            return res;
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

        private static DataTable Consultar(int cliente, int usuario, string origen, long id, int desde, int cantidad, int? venta = null, FiltroDocumentosCliente filtro = null)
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
                string categoria = filtro == null ? string.Empty : (filtro.Categoria ?? string.Empty).Trim().ToUpperInvariant();
                if (categoria == "TODOS") categoria = string.Empty;
                string busqueda = filtro == null ? string.Empty : (filtro.Busqueda ?? string.Empty).Trim();
                string tipo = filtro == null ? string.Empty : (filtro.Tipo ?? string.Empty).Trim();
                string origenVisible = filtro == null ? string.Empty : (filtro.OrigenVisible ?? string.Empty).Trim();
                string estado = filtro == null ? string.Empty : (filtro.Estado ?? string.Empty).Trim();
                string servicio = filtro == null ? string.Empty : (filtro.Servicio ?? string.Empty).Trim();
                DateTime? fechaDesde = filtro == null ? null : filtro.FechaDesde;
                DateTime? fechaHasta = filtro == null ? null : filtro.FechaHasta;

                string sql = @"WITH documentos AS (" + string.Join(" UNION ALL ", fuentes) + @"),
enriquecidos AS (
    SELECT D.*, V.proceso AS Proceso, S.descripcion AS Servicio,
           " + OrigenVisibleSql + @" AS OrigenVisible,
           " + ProcedenciaCodigoSql + @" AS ProcedenciaCodigo,
           " + CategoriaTipoCodigoSql + @" AS CategoriaTipoCodigo,
           CASE
               WHEN D.EsGeneradoSistema = 1 THEN N'Generado por el sistema'
               WHEN D.UsuarioId IS NOT NULL AND D.UsuarioId > 0 AND NULLIF(LTRIM(RTRIM(U.usu_nombre)), N'') IS NOT NULL THEN N'Cargado por asesor'
               ELSE N'Procedencia no identificada'
           END AS ProcedenciaTexto,
           CASE
               WHEN D.EsGeneradoSistema = 1 THEN N'Sistema (' + (" + OrigenVisibleSql + @") + N')'
               WHEN D.UsuarioId IS NOT NULL AND D.UsuarioId > 0 AND NULLIF(LTRIM(RTRIM(U.usu_nombre)), N'') IS NOT NULL THEN LTRIM(RTRIM(U.usu_nombre))
               ELSE N'Sin usuario registrado'
           END AS Usuario
    FROM documentos D
    JOIN dbo.CLIENTES C ON C.codCliente=@cliente AND C.estado='A'
    JOIN dbo.Usuario Acceso ON Acceso.usu_secuencial=@usuario AND Acceso.usu_estado='A'
    LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=D.VentaId AND V.idCliente=@cliente
    LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
    LEFT JOIN dbo.Usuario U ON U.usu_secuencial=D.UsuarioId
)
SELECT *, COUNT(*) OVER() AS TotalRegistros
FROM enriquecidos D
WHERE (@origen='' OR D.Origen=@origen) AND (@id=0 OR D.DocumentoId=@id)
 AND (@venta IS NULL OR D.VentaId=@venta)
 AND (@categoria = N''
      OR (@categoria IN (N'ASESOR', N'SISTEMA', N'NO_IDENTIFICADA') AND D.ProcedenciaCodigo = @categoria)
      OR (@categoria IN (N'COMPROBANTES', N'PROPUESTAS_CONTRATOS', N'EVIDENCIAS', N'TRIBUTARIOS', N'OTROS') AND D.CategoriaTipoCodigo = @categoria))
 AND (@busqueda = N'' OR D.Nombre LIKE N'%' + @busqueda + N'%'
      OR REPLACE(D.Tipo, '_', ' ') LIKE N'%' + @busqueda + N'%'
      OR ISNULL(D.Proceso, N'') LIKE N'%' + @busqueda + N'%'
      OR ISNULL(D.Servicio, N'') LIKE N'%' + @busqueda + N'%'
      OR D.Usuario LIKE N'%' + @busqueda + N'%'
      OR D.ProcedenciaTexto LIKE N'%' + @busqueda + N'%'
      OR (D.VentaId IS NOT NULL AND CONVERT(nvarchar(20), D.VentaId) LIKE N'%' + @busqueda + N'%'))
 AND (@tipo = N'' OR REPLACE(D.Tipo, '_', ' ') = @tipo)
 AND (@origenVisible = N'' OR D.OrigenVisible = @origenVisible)
 AND (@estado = N'' OR D.Estado = @estado)
 AND (@servicio = N'' OR COALESCE(NULLIF(LTRIM(RTRIM(D.Servicio)), ''), CASE WHEN D.VentaId IS NOT NULL THEN N'Sin servicio registrado' ELSE N'Sin venta vinculada' END) = @servicio)
 AND (@fechaDesde IS NULL OR D.Fecha >= @fechaDesde)
 AND (@fechaHasta IS NULL OR D.Fecha < DATEADD(DAY, 1, @fechaHasta))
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
                    cmd.Parameters.Add("@categoria", SqlDbType.NVarChar, 40).Value = categoria;
                    cmd.Parameters.Add("@busqueda", SqlDbType.NVarChar, 150).Value = busqueda;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 150).Value = tipo;
                    cmd.Parameters.Add("@origenVisible", SqlDbType.NVarChar, 150).Value = origenVisible;
                    cmd.Parameters.Add("@estado", SqlDbType.NVarChar, 100).Value = estado;
                    cmd.Parameters.Add("@servicio", SqlDbType.NVarChar, 200).Value = servicio;
                    cmd.Parameters.Add("@fechaDesde", SqlDbType.DateTime).Value = (object)fechaDesde ?? DBNull.Value;
                    cmd.Parameters.Add("@fechaHasta", SqlDbType.DateTime).Value = (object)fechaHasta ?? DBNull.Value;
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
CAST('' AS nvarchar(100)) AS Estado,CAST(NULL AS varchar(64)) AS Hash,CAST(0 AS bit) AS EsGeneradoSistema WHERE 1=0");

            if (tiene("Xperticia360Atencion", "Id,ClienteId,ArchivoNombre,ArchivoRuta,FechaAtencion,UsuarioId,TipoAtencion,Estado,Comentario"))
            {
                bool conInteraccion = tiene("Xperticia360Interaccion", "AtencionId,ClienteId,VentaId");
                consultas.Add(@"SELECT 'GESTION',A.Id," + (conInteraccion ? "COALESCE(I.VentaId,V.sec)" : "V.sec") + @",A.TipoAtencion,A.ArchivoNombre,A.ArchivoRuta,
A.FechaAtencion,A.UsuarioId,A.Estado,
CASE WHEN (A.TipoAtencion=N'Formulario 104 original' AND A.Comentario LIKE N'Documento de venta.%SHA256: %')
       OR ((A.TipoAtencion=N'Propuesta comercial' OR A.TipoAtencion=N'Desglose interno de servicio' OR A.TipoAtencion=N'Documento firmado del cliente' OR A.TipoAtencion=N'Contrato de servicios' OR A.TipoAtencion=N'Contrato firmado') AND A.Comentario LIKE N'%SHA256: %')
 THEN RIGHT(A.Comentario,64) ELSE NULL END,
CASE WHEN A.TipoAtencion=N'Actividad automática'
       OR ISNULL(A.Comentario,N'') LIKE N'Acción automática:%'
       OR ISNULL(A.Comentario,N'') LIKE N'Propuesta comercial generada automáticamente%'
       OR ISNULL(A.Comentario,N'') LIKE N'Desglose interno de servicio generado automáticamente%'
       OR ISNULL(A.Comentario,N'') LIKE N'Contrato de servicios%generado%'
       OR (A.TipoAtencion=N'Liquidación al cliente IVA' AND ISNULL(A.ArchivoNombre,N'') LIKE N'Liquidacion_IVA_%')
       OR (A.TipoAtencion LIKE N'Informe de Diagnóstico%' AND ISNULL(A.ArchivoNombre,N'') LIKE N'Informe_Diagnostico_%')
 THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END FROM dbo.Xperticia360Atencion A
" + (conInteraccion ? "LEFT JOIN dbo.Xperticia360Interaccion I ON I.AtencionId=A.Id AND I.ClienteId=A.ClienteId\r\n" : "") + @"LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.idCliente=A.ClienteId
 AND ((A.TipoAtencion=N'Actividad automática' AND A.Comentario LIKE N'%Autorización firmada - Negociación con Números.%')
   OR (A.TipoAtencion=N'Formulario 104 original' AND A.Comentario LIKE N'Documento de venta.%')
   OR A.TipoAtencion=N'Propuesta comercial'
   OR A.TipoAtencion=N'Desglose interno de servicio'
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
D.FechaCarga,D.UsuarioCarga,D.EstadoDocumento,D.HashSha256,CAST(0 AS bit) FROM dbo.GTExpedienteDevolucionDocumento D
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=D.OrdenId
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND NULLIF(D.RutaArchivo,'') IS NOT NULL");

            if (tiene("GTRentaEmpresaDocContable", "Id,OrdenId,NombreTipo,NombreArchivo,RutaArchivo,FechaCarga,UsuarioCarga,EstadoRevision,HashSha256,EsActivo")
                && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId"))
                consultas.Add(@"SELECT 'RENTA_CONTABLE',D.Id,V.sec,D.NombreTipo,D.NombreArchivo,D.RutaArchivo,
D.FechaCarga,D.UsuarioCarga,D.EstadoRevision,D.HashSha256,CASE WHEN D.NombreTipo LIKE N'%(Word generado)%' OR D.NombreTipo LIKE N'%(Word)%' OR D.NombreTipo LIKE N'%(Excel)%' THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END FROM dbo.GTRentaEmpresaDocContable D
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=D.OrdenId
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND D.EsActivo=1 AND NULLIF(D.RutaArchivo,'') IS NOT NULL
AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.ArchivoRuta=D.RutaArchivo)");

            if (tiene("GTOrdenDevolucionHistorial", "Id,OrdenId,Etapa,Evidencia,Fecha,UsuarioId") && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId"))
                consultas.Add(@"SELECT 'DEVOLUCION_GESTION',H.Id,V.sec,N'Evidencia de gestión de devolución',NULL,H.Evidencia,
H.Fecha,H.UsuarioId,H.Etapa,NULL,CAST(0 AS bit) FROM dbo.GTOrdenDevolucionHistorial H
JOIN dbo.GTORDENESDEVOLUCIONES O ON O.Id=H.OrdenId JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE V.idCliente=@cliente AND NULLIF(H.Evidencia,'') IS NOT NULL
 AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.ArchivoRuta=H.Evidencia)");

            if (tiene("GTCLIENTESSERVICIOS", "ContratoArchivoNombre,ContratoArchivoRuta,FechaContratoCarga,UsuarioContratoCarga"))
                consultas.Add(@"SELECT 'CONTRATO',V.sec,V.sec,N'Contrato firmado',V.ContratoArchivoNombre,V.ContratoArchivoRuta,
V.FechaContratoCarga,V.UsuarioContratoCarga,N'Registrado',NULL,CAST(0 AS bit) FROM dbo.GTCLIENTESSERVICIOS V
WHERE V.idCliente=@cliente AND NULLIF(V.ContratoArchivoRuta,'') IS NOT NULL
 AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion AX WHERE AX.ClienteId=@cliente AND AX.TipoAtencion=N'Contrato firmado' AND AX.ArchivoRuta=V.ContratoArchivoRuta)");

            if (tiene("CobranzaComprobante", "IdComprobante,IdPago,NombreArchivo,RutaArchivo,FechaCarga,UsuarioCarga")
                && tiene("CobranzaPago", "IdPago,IdCliente,IdDocumentoCartera,Estado") && tiene("CobranzaDocumento", "IdDocumentoCartera,IdCliente,OrigenDocumento,IdOrigen"))
                consultas.Add(@"SELECT 'COBRANZA',C.IdComprobante,V.sec,N'Comprobante de pago',C.NombreArchivo,C.RutaArchivo,
C.FechaCarga,C.UsuarioCarga,P.Estado,NULL,CAST(0 AS bit) FROM dbo.CobranzaComprobante C
JOIN dbo.CobranzaPago P ON P.IdPago=C.IdPago
JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera AND D.IdCliente=P.IdCliente
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON D.OrigenDocumento='GTCLIENTESSERVICIOS' AND V.sec=D.IdOrigen AND V.idCliente=P.IdCliente
WHERE P.IdCliente=@cliente AND NULLIF(C.RutaArchivo,'') IS NOT NULL");

            if (tiene("CobranzaPagoValidacion", "IdValidacion,IdCliente,IdDocumentoCartera,NombreArchivo,RutaArchivo,FechaRegistro,UsuarioRegistro,Estado")
                && tiene("CobranzaDocumento", "IdDocumentoCartera,IdCliente,OrigenDocumento,IdOrigen"))
                consultas.Add(@"SELECT 'COBRO_VALIDACION',P.IdValidacion,V.sec,N'Respaldo de validación de pago',P.NombreArchivo,P.RutaArchivo,
P.FechaRegistro,P.UsuarioRegistro,P.Estado,NULL,CAST(0 AS bit) FROM dbo.CobranzaPagoValidacion P
LEFT JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera=P.IdDocumentoCartera AND D.IdCliente=P.IdCliente
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON D.OrigenDocumento='GTCLIENTESSERVICIOS' AND V.sec=D.IdOrigen AND V.idCliente=P.IdCliente
WHERE P.IdCliente=@cliente AND NULLIF(P.RutaArchivo,'') IS NOT NULL");

            if (tiene("GTCrmInteracciones", "Id,IdOportunidad,ArchivosAdjuntos,FechaRegistro,IdUsuario,EstadoEnvio")
                && tiene("ComercialOportunidad", "Id,ClienteId"))
                consultas.Add(@"SELECT 'CRM',I.Id,NULL,N'Adjuntos de comunicación comercial',N'Archivos de comunicación #'+CONVERT(nvarchar(20),I.Id),
I.ArchivosAdjuntos,I.FechaRegistro,I.IdUsuario,I.EstadoEnvio,NULL,CAST(0 AS bit) FROM dbo.GTCrmInteracciones I
JOIN dbo.ComercialOportunidad O ON O.Id=I.IdOportunidad
WHERE O.ClienteId=@cliente AND NULLIF(I.ArchivosAdjuntos,'') IS NOT NULL");

            if (tiene("ServicioClienteInteracciones", "Id,IdSeguimiento,ArchivosAdjuntos,FechaRegistro,IdUsuario,EstadoEnvio")
                && tiene("ServicioClienteSeguimiento", "Id,ClienteId"))
                consultas.Add(@"SELECT 'SERVICIO_CLIENTE',I.Id,NULL,N'Adjuntos de Servicio al Cliente',N'Archivos de comunicación #'+CONVERT(nvarchar(20),I.Id),
I.ArchivosAdjuntos,I.FechaRegistro,I.IdUsuario,I.EstadoEnvio,NULL,CAST(0 AS bit) FROM dbo.ServicioClienteInteracciones I
JOIN dbo.ServicioClienteSeguimiento O ON O.Id=I.IdSeguimiento
WHERE O.ClienteId=@cliente AND NULLIF(I.ArchivosAdjuntos,'') IS NOT NULL");

            if (permiteLiquidacion && tiene("GTLiquidacionDevolucionDocumento", "Id,LiquidacionId,TipoDocumento,NombreArchivo,RutaArchivo,FechaRegistro,UsuarioRegistro,HashSha256")
                && tiene("GTLiquidacionDevolucion", "Id,VentaId,Estado"))
                consultas.Add(@"SELECT 'LIQUIDACION',D.Id,V.sec,D.TipoDocumento,D.NombreArchivo,D.RutaArchivo,
D.FechaRegistro,D.UsuarioRegistro,L.Estado,D.HashSha256,CAST(0 AS bit) FROM dbo.GTLiquidacionDevolucionDocumento D
JOIN dbo.GTLiquidacionDevolucion L ON L.Id=D.LiquidacionId JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=L.VentaId
WHERE V.idCliente=@cliente AND NULLIF(D.RutaArchivo,'') IS NOT NULL");

            if (tiene("FacturacionElectronicaGestion", "IdGestion,VentaId,EvidenciaNombre,EvidenciaRuta,FechaActualizacion,ResponsableId,Estado"))
                consultas.Add(@"SELECT 'ELECTRONICA',G.IdGestion,V.sec,N'Evidencia de servicio electrónico',G.EvidenciaNombre,G.EvidenciaRuta,
G.FechaActualizacion,G.ResponsableId,G.Estado,NULL,CAST(0 AS bit) FROM dbo.FacturacionElectronicaGestion G
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=G.VentaId
WHERE V.idCliente=@cliente AND NULLIF(G.EvidenciaRuta,'') IS NOT NULL
 AND EXISTS(SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usuario AND (tipoUsuario IN (1,5,7,8,13) OR V.idUser=@usuario OR V.asignacionUsuario=@usuario OR G.ResponsableId=@usuario))");

            if (tiene("VentaPaqueteFacturacion", "VentaId,NombrePdf,DocumentoPdf,FechaActualizacion,ActualizadoPor"))
                consultas.Add(@"SELECT 'PAQUETE',P.VentaId,V.sec,N'Requisitos de paquete de facturación',P.NombrePdf,NULL,
P.FechaActualizacion,P.ActualizadoPor,N'Registrado',NULL,CAST(0 AS bit) FROM dbo.VentaPaqueteFacturacion P
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=P.VentaId
WHERE V.idCliente=@cliente AND P.DocumentoPdf IS NOT NULL
 AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'')<>'ELIMINADO'
 AND EXISTS(SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usuario AND (tipoUsuario IN (1,7,13) OR V.idUser=@usuario OR (tipoUsuario IN (5,8) AND V.estadoProceso IN (1,3,10))))");

            if (tiene("GTArrastreIvaPeriodo", "OrdenId") && tiene("GTORDENESDEVOLUCIONES", "Id,VentaId,FechaActualizacion,ActualizadoPor,Estado"))
                consultas.Add(@"SELECT 'ARRASTRE',O.Id,V.sec,N'Entregables del análisis de IVA',N'Formularios 104 y entregables generados',
N'~/Documentos/OrdenesDevoluciones/'+CONVERT(nvarchar(20),O.Id)+N'/ENTREGABLES_ARRASTRE/',
O.FechaActualizacion,O.ActualizadoPor,O.Estado,NULL,CAST(1 AS bit) FROM dbo.GTORDENESDEVOLUCIONES O
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId WHERE V.idCliente=@cliente
 AND EXISTS(SELECT 1 FROM dbo.GTArrastreIvaPeriodo P WHERE P.OrdenId=O.Id)");

            if (tiene("GTCOTIZACION_MANEJO_CONTABLE", "Id,NumCotizacion,CotizacionServicioSec,IdCliente,FechaRegistro,IdUsuarioRegistro")
                && tiene("GTCLIENTESSERVICIOS", "sec,idCliente,NumCotizacion,estado,estadoEliminado,estadoAprobado,vendido"))
            {
                bool conOrigenId = tiene("GTCLIENTESSERVICIOS", "CotizacionOrigenId");
                consultas.Add(@"SELECT 'COTIZACION_MC',MC.Id,V.sec,N'Cotización de Manejo Contable',
N'Cotizacion_ManejoContable_'+MC.NumCotizacion+N'.pdf',NULL,
MC.FechaRegistro,MC.IdUsuarioRegistro,N'Convertida a venta',NULL,CAST(1 AS bit)
FROM dbo.GTCOTIZACION_MANEJO_CONTABLE MC
JOIN dbo.GTCLIENTESSERVICIOS Q ON Q.sec=MC.CotizacionServicioSec
OUTER APPLY (
    SELECT TOP (1) S.sec
    FROM dbo.GTCLIENTESSERVICIOS S
    WHERE S.idCliente=@cliente
      AND ISNULL(S.estadoEliminado,'NO')<>'SI'
      AND UPPER(LTRIM(RTRIM(ISNULL(S.estado,'')))) NOT IN ('COTIZACION','INCOMPLETA','ELIMINADO')
      AND UPPER(LTRIM(RTRIM(ISNULL(S.estadoAprobado,''))))<>'INCOMPLETA'
      AND (" + (conOrigenId ? "S.CotizacionOrigenId=Q.sec OR " : string.Empty) + @"(NULLIF(LTRIM(RTRIM(S.NumCotizacion)),'') IS NOT NULL AND S.NumCotizacion=MC.NumCotizacion))
    ORDER BY S.sec DESC
) V
WHERE MC.CotizacionServicioSec IS NOT NULL
  AND Q.idCliente=@cliente
  AND ISNULL(Q.estadoEliminado,'NO')<>'SI'
  AND (ISNULL(Q.vendido,0)=1 OR UPPER(LTRIM(RTRIM(ISNULL(Q.estadoAprobado,''))))='CONVERTIDA')
  AND V.sec IS NOT NULL");
            }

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
            string[] permitidas = { "Uploads/Xperticia360/", "Documentos/OrdenesDevoluciones/", "Documentos/Clientes/", "archivosContratos/firmados/",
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
