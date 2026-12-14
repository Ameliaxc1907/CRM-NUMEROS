using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    [Serializable]
    internal sealed class DatosPaqueteVenta
    {
        public string NombrePdf { get; set; }
        public string PdfToken { get; set; }
        public string NombreFirma { get; set; }
        public string FirmaToken { get; set; }
        public string NombreClave { get; set; }
        public string ClaveToken { get; set; }
        public string PuntoEmision { get; set; }
        public string PuntoEstablecimiento { get; set; }
        public string Secuencia { get; set; }
        public bool FirmaElectronica { get; set; }
        public bool Clave { get; set; }
    }

    [Serializable]
    internal sealed class DocumentoPaquete
    {
        public byte[] Contenido { get; set; }
        public string Nombre { get; set; }
    }

    [Serializable]
    internal sealed class DatosElectronicosVenta
    {
        public DatosPaqueteVenta Paquete { get; set; }
        public List<FacturaProcesoElectronico> Facturas { get; set; }
    }

    internal static class VentaElectronicaDatosService
    {
        internal static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 1000000 };

        private static bool TieneArchivosRequisitos(Datos.DB_9AE444_facturacionAvEntities db)
        {
            return db.Database.SqlQuery<bool>(@"SELECT CAST(CASE WHEN
                COL_LENGTH('dbo.VentaPaqueteFacturacion','NombreFirma') IS NOT NULL
                AND COL_LENGTH('dbo.VentaPaqueteFacturacion','DocumentoFirma') IS NOT NULL
                AND COL_LENGTH('dbo.VentaPaqueteFacturacion','NombreClave') IS NOT NULL
                AND COL_LENGTH('dbo.VentaPaqueteFacturacion','DocumentoClave') IS NOT NULL
                THEN 1 ELSE 0 END AS bit)").Single();
        }

        internal static DatosElectronicosVenta Leer(string json)
        {
            DatosElectronicosVenta datos;
            try { datos = Json.Deserialize<DatosElectronicosVenta>(json ?? "{}"); }
            catch (ArgumentException) { throw new InvalidOperationException("Revise la información electrónica de la venta."); }
            if (datos == null) throw new InvalidOperationException("Revise la información electrónica de la venta.");
            if (datos.Facturas != null && datos.Facturas.Count > 200)
                throw new InvalidOperationException("Puede registrar hasta 200 facturas por venta.");
            if (datos.Facturas != null)
                foreach (var factura in datos.Facturas)
                {
                    FacturacionElectronicaFlujoService.ValidarFactura(factura);
                    factura.Asesor = (factura.Asesor ?? "").ToUpperInvariant();
                    factura.SistemaFacturacion = (factura.SistemaFacturacion ?? "").ToUpperInvariant();
                    factura.ClienteNumeros = (factura.ClienteNumeros ?? "").ToUpperInvariant();
                    factura.ClienteFactura = (factura.ClienteFactura ?? "").ToUpperInvariant();
                    factura.Ruc = (factura.Ruc ?? "").ToUpperInvariant();
                    factura.Direccion = (factura.Direccion ?? "").ToUpperInvariant();
                    factura.Telefono = (factura.Telefono ?? "").ToUpperInvariant();
                    factura.Correo = (factura.Correo ?? "").ToUpperInvariant();
                    factura.Concepto = (factura.Concepto ?? "").ToUpperInvariant();
                    factura.Detalle = (factura.Detalle ?? "").ToUpperInvariant();
                }
            if (datos.Paquete != null && ((datos.Paquete.PuntoEmision ?? "").Length > 30
                || (datos.Paquete.PuntoEstablecimiento ?? "").Length > 30 || (datos.Paquete.Secuencia ?? "").Length > 50))
                throw new InvalidOperationException("Revise la longitud de los puntos de emisión, establecimiento y secuencia.");
            return datos;
        }

        internal static DocumentoPaquete Documento(int ventaId, int usuarioId)
        {
            return DocumentoRequisito(ventaId, usuarioId, "Pdf");
        }

        internal static DocumentoPaquete DocumentoRequisito(int ventaId, int usuarioId, string tipo)
        {
            if (tipo != "Pdf" && tipo != "Firma" && tipo != "Clave") throw new InvalidOperationException("Tipo de archivo inválido.");
            using(var db=new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (tipo != "Pdf" && !TieneArchivosRequisitos(db)) return null;
                return db.Database.SqlQuery<DocumentoPaquete>(@"SELECT P.Documento" + tipo + " AS Contenido,P.Nombre" + tipo + @" AS Nombre
                    FROM dbo.VentaPaqueteFacturacion P INNER JOIN GTCLIENTESSERVICIOS V ON V.sec=P.VentaId
                    INNER JOIN Usuario U ON U.usu_secuencial=@usuario AND U.usu_estado='A'
                    WHERE P.VentaId=@venta AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'')<>'ELIMINADO'
                        AND (U.tipoUsuario IN (1,7,13) OR V.idUser=@usuario
                        OR (U.tipoUsuario IN (5,8) AND V.estadoProceso IN (1,3,10)))",
                    new SqlParameter("@venta",ventaId),new SqlParameter("@usuario",usuarioId)).FirstOrDefault();
            }
        }

        internal static void Guardar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, string json)
        {
            Guardar(db, ventaId, usuarioId, json, copiarFacturas: false);
        }

        internal static void Guardar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, string json,
            bool copiarFacturas)
        {
            var datos = Leer(json);
            var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId);
            if (venta == null || venta.estadoEliminado == "SI" || venta.estado == "ELIMINADO"
                || !db.Usuario.Any(u => u.usu_secuencial == usuarioId && u.usu_estado == "A"
                && (venta.idUser == usuarioId || u.tipoUsuario == 1)))
                throw new InvalidOperationException("No puede modificar los datos iniciales de esta venta.");
            string servicio = db.GTSERVICIOS.Where(s => s.idServicio == venta.idServicio).Select(s => s.descripcion).FirstOrDefault();
            if (FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio) && datos.Paquete != null)
                GuardarPaquete(db, ventaId, usuarioId, datos.Paquete);
            else if (FacturacionElectronicaFlujoService.EsFacturacionElectronica(servicio)
                && !FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio) && datos.Facturas != null)
            {
                if (copiarFacturas)
                    foreach (var factura in datos.Facturas)
                        factura.IdFactura = 0;

                FacturacionElectronicaFlujoService.RegistrarFacturasVenta(db, ventaId, usuarioId, datos.Facturas);
            }
        }

        internal static void ActualizarPaquete(int ventaId, int usuarioId, string json)
        {
            var datos = Leer(json);
            if (datos.Paquete == null) throw new InvalidOperationException("Revise los requisitos del paquete.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = db.GTCLIENTESSERVICIOS.SqlQuery(@"SELECT V.* FROM GTCLIENTESSERVICIOS V WITH(UPDLOCK,HOLDLOCK)
                    INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                    WHERE V.sec=@venta AND S.descripcion COLLATE Latin1_General_CI_AI='PAQUETE DE FACTURACION'",
                    new SqlParameter("@venta", ventaId)).FirstOrDefault();
                if (venta == null || venta.estadoEliminado == "SI" || venta.estado == "ELIMINADO"
                    || venta.estadoProceso != FacturacionElectronicaFlujoService.EstadoProceso
                    || !FacturacionElectronicaFlujoService.PuedeGestionar(db, usuarioId))
                    throw new InvalidOperationException("La orden debe estar activa en Servicio al Cliente y el usuario debe tener permisos para modificar los requisitos.");
                GuardarPaquete(db, ventaId, usuarioId, datos.Paquete);
                transaccion.Commit();
            }
        }

        private static void GuardarPaquete(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, DatosPaqueteVenta p)
        {
            bool tieneArchivos = TieneArchivosRequisitos(db);
            if (!tieneArchivos && (!string.IsNullOrEmpty(p.FirmaToken) || !string.IsNullOrEmpty(p.ClaveToken)))
                throw new InvalidOperationException("La carga de archivos de firma y clave requiere una actualización de la base de datos. Contacte al administrador.");
            DocumentoPaquete documento = DocumentoPendiente(p.PdfToken, "Pdf");
            DocumentoPaquete firma = DocumentoPendiente(p.FirmaToken, "Firma");
            DocumentoPaquete clave = DocumentoPendiente(p.ClaveToken, "Clave");
            string consulta = tieneArchivos ? @"UPDATE dbo.VentaPaqueteFacturacion WITH(UPDLOCK,SERIALIZABLE)
                SET DocumentoPdf=COALESCE(@pdf,DocumentoPdf),NombrePdf=COALESCE(@nombre,NombrePdf),
                    DocumentoFirma=COALESCE(@archivoFirma,DocumentoFirma),NombreFirma=COALESCE(@nombreFirma,NombreFirma),
                    DocumentoClave=COALESCE(@archivoClave,DocumentoClave),NombreClave=COALESCE(@nombreClave,NombreClave),
                    PuntoEmision=@emision,PuntoEstablecimiento=@establecimiento,Secuencia=@secuencia,
                    FirmaElectronica=CASE WHEN COALESCE(@archivoFirma,DocumentoFirma) IS NOT NULL THEN 1 ELSE @firma END,
                    Clave=CASE WHEN COALESCE(@archivoClave,DocumentoClave) IS NOT NULL THEN 1 ELSE @clave END,
                    ActualizadoPor=@usuario,FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                IF @@ROWCOUNT=0 INSERT dbo.VentaPaqueteFacturacion
                    (VentaId,DocumentoPdf,NombrePdf,DocumentoFirma,NombreFirma,DocumentoClave,NombreClave,PuntoEmision,PuntoEstablecimiento,Secuencia,FirmaElectronica,Clave,ActualizadoPor)
                    VALUES(@venta,@pdf,@nombre,@archivoFirma,@nombreFirma,@archivoClave,@nombreClave,@emision,@establecimiento,@secuencia,
                        CASE WHEN @archivoFirma IS NOT NULL THEN 1 ELSE @firma END,CASE WHEN @archivoClave IS NOT NULL THEN 1 ELSE @clave END,@usuario);"
                : @"UPDATE dbo.VentaPaqueteFacturacion WITH(UPDLOCK,SERIALIZABLE)
                    SET DocumentoPdf=COALESCE(@pdf,DocumentoPdf),NombrePdf=COALESCE(@nombre,NombrePdf),
                        PuntoEmision=@emision,PuntoEstablecimiento=@establecimiento,Secuencia=@secuencia,
                        FirmaElectronica=@firma,Clave=@clave,ActualizadoPor=@usuario,FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                    IF @@ROWCOUNT=0 INSERT dbo.VentaPaqueteFacturacion
                        (VentaId,DocumentoPdf,NombrePdf,PuntoEmision,PuntoEstablecimiento,Secuencia,FirmaElectronica,Clave,ActualizadoPor)
                        VALUES(@venta,@pdf,@nombre,@emision,@establecimiento,@secuencia,@firma,@clave,@usuario);";
            db.Database.ExecuteSqlCommand(consulta,
                new SqlParameter("@venta",ventaId), new SqlParameter("@usuario",usuarioId),
                new SqlParameter("@pdf",SqlDbType.VarBinary,-1) {Value=documento==null?(object)DBNull.Value:documento.Contenido},
                new SqlParameter("@nombre",SqlDbType.NVarChar,260) {Value=documento==null?(object)DBNull.Value:documento.Nombre},
                new SqlParameter("@archivoFirma",SqlDbType.VarBinary,-1) {Value=firma==null?(object)DBNull.Value:firma.Contenido},
                new SqlParameter("@nombreFirma",SqlDbType.NVarChar,260) {Value=firma==null?(object)DBNull.Value:firma.Nombre},
                new SqlParameter("@archivoClave",SqlDbType.VarBinary,-1) {Value=clave==null?(object)DBNull.Value:clave.Contenido},
                new SqlParameter("@nombreClave",SqlDbType.NVarChar,260) {Value=clave==null?(object)DBNull.Value:clave.Nombre},
                new SqlParameter("@emision",p.PuntoEmision ?? ""),new SqlParameter("@establecimiento",p.PuntoEstablecimiento ?? ""),
                new SqlParameter("@secuencia",p.Secuencia ?? ""),new SqlParameter("@firma",p.FirmaElectronica),new SqlParameter("@clave",p.Clave));
            Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId, "Información y requisitos del paquete actualizados");
        }

        private static DocumentoPaquete DocumentoPendiente(string referencia, string tipo)
        {
            if (string.IsNullOrEmpty(referencia)) return null;
            Guid token;
            if (!Guid.TryParseExact(referencia, "N", out token)) throw new InvalidOperationException("El archivo no es válido.");
            var documento = HttpContext.Current.Session["Paquete" + tipo + ":" + referencia] as DocumentoPaquete;
            if (documento == null) throw new InvalidOperationException("Vuelva a cargar el archivo de " + tipo.ToLowerInvariant() + ": la sesión del archivo expiró.");
            return documento;
        }

        internal static DatosPaqueteVenta ObtenerPaquete(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string archivos = TieneArchivosRequisitos(db) ? "NombreFirma,NombreClave,"
                    : "CAST(NULL AS nvarchar(260)) AS NombreFirma,CAST(NULL AS nvarchar(260)) AS NombreClave,";
                return db.Database.SqlQuery<DatosPaqueteVenta>(@"SELECT NombrePdf," + archivos + @"PuntoEmision,PuntoEstablecimiento,Secuencia,FirmaElectronica,Clave
                    FROM dbo.VentaPaqueteFacturacion WHERE VentaId=@venta",new SqlParameter("@venta",ventaId)).FirstOrDefault();
            }
        }
    }
}
