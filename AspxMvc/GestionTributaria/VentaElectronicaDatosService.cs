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

        internal static DatosElectronicosVenta Leer(string json)
        {
            DatosElectronicosVenta datos;
            try { datos = Json.Deserialize<DatosElectronicosVenta>(json ?? "{}"); }
            catch (ArgumentException) { throw new InvalidOperationException("Revise la información electrónica de la venta."); }
            if (datos == null) throw new InvalidOperationException("Revise la información electrónica de la venta.");
            if (datos.Facturas != null && datos.Facturas.Count > 200)
                throw new InvalidOperationException("Puede registrar hasta 200 facturas por venta.");
            if (datos.Facturas != null)
                foreach (var factura in datos.Facturas) FacturacionElectronicaFlujoService.ValidarFactura(factura);
            if (datos.Paquete != null && ((datos.Paquete.PuntoEmision ?? "").Length > 30
                || (datos.Paquete.PuntoEstablecimiento ?? "").Length > 30 || (datos.Paquete.Secuencia ?? "").Length > 50))
                throw new InvalidOperationException("Revise la longitud de los puntos de emisión, establecimiento y secuencia.");
            return datos;
        }

        internal static DocumentoPaquete Documento(int ventaId, int usuarioId)
        {
            using(var db=new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<DocumentoPaquete>(@"SELECT P.DocumentoPdf AS Contenido,P.NombrePdf AS Nombre
                    FROM dbo.VentaPaqueteFacturacion P INNER JOIN GTCLIENTESSERVICIOS V ON V.sec=P.VentaId
                    INNER JOIN Usuario U ON U.usu_secuencial=@usuario AND U.usu_estado='A'
                    WHERE P.VentaId=@venta AND ISNULL(V.estadoEliminado,'NO')<>'SI' AND ISNULL(V.estado,'')<>'ELIMINADO'
                        AND (U.tipoUsuario IN (1,7,13) OR V.idUser=@usuario
                        OR (U.tipoUsuario IN (5,8) AND V.estadoProceso IN (1,3,10)))",
                    new SqlParameter("@venta",ventaId),new SqlParameter("@usuario",usuarioId)).FirstOrDefault();
        }

        internal static void Guardar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int usuarioId, string json)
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
                FacturacionElectronicaFlujoService.RegistrarFacturasVenta(db,ventaId,usuarioId,datos.Facturas);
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
            DocumentoPaquete documento = null;
            if (!string.IsNullOrEmpty(p.PdfToken))
            {
                Guid token;
                if (!Guid.TryParseExact(p.PdfToken, "N", out token)) throw new InvalidOperationException("El PDF no es válido.");
                documento = HttpContext.Current.Session["PaquetePdf:" + p.PdfToken] as DocumentoPaquete;
                if (documento == null) throw new InvalidOperationException("Vuelva a cargar el PDF del paquete: la sesión del archivo expiró.");
            }
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.VentaPaqueteFacturacion WITH(UPDLOCK,SERIALIZABLE)
                SET DocumentoPdf=COALESCE(@pdf,DocumentoPdf),NombrePdf=COALESCE(@nombre,NombrePdf),
                    PuntoEmision=@emision,PuntoEstablecimiento=@establecimiento,Secuencia=@secuencia,
                    FirmaElectronica=@firma,Clave=@clave,ActualizadoPor=@usuario,FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                IF @@ROWCOUNT=0 INSERT dbo.VentaPaqueteFacturacion
                    (VentaId,DocumentoPdf,NombrePdf,PuntoEmision,PuntoEstablecimiento,Secuencia,FirmaElectronica,Clave,ActualizadoPor)
                    VALUES(@venta,@pdf,@nombre,@emision,@establecimiento,@secuencia,@firma,@clave,@usuario);",
                new SqlParameter("@venta",ventaId), new SqlParameter("@usuario",usuarioId),
                new SqlParameter("@pdf",SqlDbType.VarBinary,-1) {Value=documento==null?(object)DBNull.Value:documento.Contenido},
                new SqlParameter("@nombre",SqlDbType.NVarChar,260) {Value=documento==null?(object)DBNull.Value:documento.Nombre},
                new SqlParameter("@emision",p.PuntoEmision ?? ""),new SqlParameter("@establecimiento",p.PuntoEstablecimiento ?? ""),
                new SqlParameter("@secuencia",p.Secuencia ?? ""),new SqlParameter("@firma",p.FirmaElectronica),new SqlParameter("@clave",p.Clave));
        }

        internal static DatosPaqueteVenta ObtenerPaquete(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<DatosPaqueteVenta>(@"SELECT NombrePdf,PuntoEmision,PuntoEstablecimiento,Secuencia,FirmaElectronica,Clave
                    FROM dbo.VentaPaqueteFacturacion WHERE VentaId=@venta",new SqlParameter("@venta",ventaId)).FirstOrDefault();
        }
    }
}
