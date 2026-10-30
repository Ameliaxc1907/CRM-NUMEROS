using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AspxMvc.GestionTributaria
{
    internal static class RepositorioTramitesService
    {
        private static readonly string Cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private static readonly HashSet<string> ServiciosDeTramite = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "RECLAMO DE RENTA EMPRESAS", "RECLAMO DE RENTA NATURALES",
            "OTROS SERVICIOS", "DEVOLUCION IVA DISCAPACITADOS", "DEVOLUCION IVA TERCERA EDAD",
            "ASESORIA GENERAL", "ASESORIA TRIBUTARIA", "NEGOCIACION DE NOTA DE CREDITO",
            "NEGOCIACION DE NOTAS DE CREDITO", "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS", "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES", "RECLAMO DE IVA EMPRESAS", "RECLAMO DE IVA NATURALES",
            "RECURSO DE REVISION", "RECLAMO FORMAL", "IMPUGNACION ACTA DETERMINACION"
        };

        internal static bool EsServicioDeTramite(string descripcion)
        {
            return ServiciosDeTramite.Contains(Normalizar(descripcion));
        }

        internal static bool EsVentaDeTramite(int ventaId)
        {
            if (ventaId <= 0) return false;
            using (SqlConnection conexion = new SqlConnection(Cadena))
            using (SqlCommand comando = new SqlCommand(@"SELECT s.descripcion FROM GTCLIENTESSERVICIOS v
                INNER JOIN GTSERVICIOS s ON s.idServicio=v.idServicio WHERE v.sec=@venta", conexion))
            {
                comando.Parameters.AddWithValue("@venta", ventaId);
                conexion.Open();
                return EsServicioDeTramite(Convert.ToString(comando.ExecuteScalar()));
            }
        }

        internal static bool EnviarVentaAlRepositorio(int ventaId, int usuarioId)
        {
            if (ventaId <= 0 || !EstructuraDisponible()) return false;

            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        string servicio;
                        using (SqlCommand consultar = CrearComando(conexion, transaccion, @"SELECT s.descripcion FROM GTCLIENTESSERVICIOS v
                            INNER JOIN GTSERVICIOS s ON s.idServicio=v.idServicio WHERE v.sec=@venta"))
                        {
                            consultar.Parameters.AddWithValue("@venta", ventaId);
                            servicio = Convert.ToString(consultar.ExecuteScalar());
                        }
                        if (!EsServicioDeTramite(servicio))
                        {
                            transaccion.Rollback();
                            return false;
                        }

                        SqlCommand insertar = CrearComando(conexion, transaccion, @"
IF NOT EXISTS (SELECT 1 FROM dbo.AnalisisOportunidadTramite WHERE VentaId=@venta)
BEGIN
    INSERT INTO dbo.AnalisisOportunidadTramite
        (VentaId,ClienteId,ClienteCreadoPorOportunidad,LineaServicioId,ServicioId,FechaIngreso,FechaEntrega,
         MesDesde,AnioDesde,MesHasta,AnioHasta,ValorSolicitado,Tasa,Estado,UsuarioRegistroId)
    SELECT v.sec,v.idCliente,0,ISNULL(v.lineaServicio,''),v.idServicio,
           CAST(COALESCE(v.FechaVenta,v.fechaRegistro,GETDATE()) AS DATE),
           CAST(COALESCE(v.FechaEntrega,DATEADD(DAY,5,COALESCE(v.FechaVenta,v.fechaRegistro,GETDATE()))) AS DATE),
           CASE WHEN TRY_CONVERT(TINYINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.mes))),'')) BETWEEN 1 AND 12
                THEN TRY_CONVERT(TINYINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.mes))),''))
                ELSE MONTH(COALESCE(v.FechaVenta,v.fechaRegistro,GETDATE())) END,
           CASE WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                ELSE YEAR(COALESCE(v.FechaVenta,v.fechaRegistro,GETDATE())) END,
           CASE WHEN TRY_CONVERT(TINYINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.mesHasta))),'')) BETWEEN 1 AND 12
                THEN TRY_CONVERT(TINYINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.mesHasta))),''))
                ELSE MONTH(COALESCE(v.FechaEntrega,v.FechaVenta,v.fechaRegistro,GETDATE())) END,
           CASE WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),'')) BETWEEN 1900 AND 2200
                THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),''))
                WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                ELSE YEAR(COALESCE(v.FechaEntrega,v.FechaVenta,v.fechaRegistro,GETDATE())) END,
           ISNULL(v.valorReclamo,0),ISNULL(v.TasaDevolucion,0),'REPOSITORIO',COALESCE(v.idUser,@usuario)
    FROM GTCLIENTESSERVICIOS v WHERE v.sec=@venta;
END

-- Corrige oportunidades existentes creadas antes de esta validación. En SQL Server
-- TRY_CONVERT(SMALLINT,'') devuelve 0, por eso antes podían quedar años 0.
UPDATE o
SET AnioDesde = CASE WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                     THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                     ELSE YEAR(COALESCE(v.FechaVenta,v.fechaRegistro,o.FechaIngreso,GETDATE())) END,
    AnioHasta = CASE WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),'')) BETWEEN 1900 AND 2200
                     THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anioHasta))),''))
                     WHEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),'')) BETWEEN 1900 AND 2200
                     THEN TRY_CONVERT(SMALLINT,NULLIF(LTRIM(RTRIM(CONVERT(VARCHAR(20),v.anio))),''))
                     ELSE YEAR(COALESCE(v.FechaEntrega,v.FechaVenta,v.fechaRegistro,o.FechaEntrega,o.FechaIngreso,GETDATE())) END
FROM dbo.AnalisisOportunidadTramite o
INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId
WHERE o.VentaId=@venta AND (o.AnioDesde NOT BETWEEN 1900 AND 2200 OR o.AnioHasta NOT BETWEEN 1900 AND 2200);

IF NOT EXISTS (SELECT 1 FROM dbo.AnalisisOportunidadTramite WHERE VentaId=@venta AND Estado IN ('EN_ANALISIS','GESTIONADO','EN_SEGUIMIENTO'))
    UPDATE GTCLIENTESSERVICIOS SET estado='REPOSITORIO_TRAMITE',estadoProceso=8 WHERE sec=@venta;");
                        insertar.Parameters.AddWithValue("@venta", ventaId);
                        insertar.Parameters.AddWithValue("@usuario", usuarioId > 0 ? (object)usuarioId : DBNull.Value);
                        insertar.ExecuteNonQuery();
                        Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Orden incorporada al repositorio de trámites");
                        transaccion.Commit();
                        return true;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        return false;
                    }
                }
            }
        }

        internal static bool EstructuraDisponible()
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(Cadena))
                using (SqlCommand comando = new SqlCommand(@"SELECT CASE WHEN OBJECT_ID(N'dbo.AnalisisOportunidadTramite',N'U') IS NOT NULL
                    AND COL_LENGTH(N'dbo.AnalisisOportunidadTramite',N'VentaId') IS NOT NULL
                    AND COL_LENGTH(N'dbo.AnalisisOportunidadTramite',N'Tasa') IS NOT NULL THEN 1 ELSE 0 END", conexion))
                {
                    conexion.Open();
                    return Convert.ToInt32(comando.ExecuteScalar()) == 1;
                }
            }
            catch { return false; }
        }

        private static SqlCommand CrearComando(SqlConnection conexion, SqlTransaction transaccion, string texto)
        {
            return new SqlCommand(texto, conexion, transaccion);
        }

        private static string Normalizar(string texto)
        {
            string descompuesto = (texto ?? string.Empty).Trim().ToUpperInvariant().Normalize(NormalizationForm.FormD);
            return new string(descompuesto.Where(caracter => CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark).ToArray());
        }
    }
}
