using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    // Documentos comerciales separados del expediente inicial de Fases 1-4.
    public static class LiquidacionDocumentoService
    {
        public sealed class Archivo
        {
            public byte[] Contenido { get; set; }
            public bool EsHoja { get; set; }
        }

        public static void ValidarRevisionHumana(bool revisado)
        {
            if (!revisado) throw new InvalidOperationException("Debe confirmar que revisó el respaldo y su correspondencia con esta liquidación.");
        }

        public static void ValidarVinculoDocumento(int propietario, int liquidacion, string tipo, string tipoEsperado,
            string huella, string huellaEsperada, int hoja, int hojaEsperada, bool validado)
        {
            if (liquidacion <= 0 || propietario != liquidacion || tipo != tipoEsperado || string.IsNullOrEmpty(huellaEsperada)
                || huella != huellaEsperada || hoja != hojaEsperada || !validado)
                throw new InvalidOperationException("El respaldo no corresponde a esta liquidación, hoja o versión financiera.");
        }

        public static int EmitirHoja(int liquidacion, int tramite, int usuario)
        {
            return Guardar(liquidacion, tramite, usuario, "HOJA_LIQUIDACION", null, null, true, 0, null);
        }

        public static int RegistrarEndoso(int liquidacion, int tramite, int usuario, byte[] pdf, string nombre, bool revisado, string codigoEsperado)
        {
            return Guardar(liquidacion, tramite, usuario, "EVIDENCIA_ENDOSO", pdf, nombre, revisado, 0, codigoEsperado);
        }

        public static int RegistrarAceptacionFirmada(int liquidacion, int tramite, int usuario, byte[] pdf, string nombre, bool revisado, int hojaEsperada)
        {
            return Guardar(liquidacion, tramite, usuario, "ACEPTACION_FIRMADA", pdf, nombre, revisado, hojaEsperada, null);
        }

        private static int Guardar(int liquidacion, int tramite, int usuario, string tipo, byte[] contenido, string nombre, bool revisado, int hojaEsperada, string codigoEsperado)
        {
            if (liquidacion <= 0 || tramite <= 0 || usuario <= 0) throw new InvalidOperationException("Liquidación, trámite o usuario no válido.");
            ValidarRevisionHumana(revisado);
            bool hoja = tipo == "HOJA_LIQUIDACION";
            if (!hoja)
            {
                DevolucionDocumentalService.ValidarArchivo(nombre, contenido);
                if (Path.GetFileName(nombre).Length > 255) throw new InvalidOperationException("El nombre del respaldo admite hasta 255 caracteres.");
            }
            string rutaFisica = null;
            bool commitIniciado = false;
            try
            {
                using (var cn = new SqlConnection(DevolucionLiquidacionService.CadenaConexion))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        DataRow fila = DevolucionLiquidacionService.CargarLiquidacion(cn, tx, liquidacion, tramite, usuario);
                        if (Convert.ToString(fila["Estado"]) != "PENDIENTE")
                            throw new InvalidOperationException("Solo puede incorporar documentos a una liquidación PENDIENTE.");
                        int documentoHoja = 0;
                        string huella = Convert.ToString(fila["HuellaFinanciera"]);
                        if (hoja)
                        {
                            DevolucionLiquidacionService.ValidarDocumentos(cn, tx, fila, false);
                            contenido = Encoding.UTF8.GetBytes(CrearHoja(fila, usuario));
                            nombre = "Liquidacion-" + liquidacion + ".html";
                        }
                        else if (tipo == "ACEPTACION_FIRMADA")
                        {
                            documentoHoja = fila["HojaLiquidacionDocumentoId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["HojaLiquidacionDocumentoId"]);
                            if (hojaEsperada <= 0 || documentoHoja != hojaEsperada)
                                throw new InvalidOperationException("La hoja cambió. Revise la hoja vigente antes de asociar la aceptación firmada.");
                            VerificarDocumento(cn, tx, documentoHoja, liquidacion, "HOJA_LIQUIDACION", huella, 0);
                        }
                        else if (Convert.ToString(fila["ModalidadDevolucion"]) != "NOTA DE CREDITO")
                            throw new InvalidOperationException("Esta liquidación no requiere endoso.");
                        else if ((codigoEsperado ?? "").Trim() != Convert.ToString(fila["CodigoEndoso"]))
                            throw new InvalidOperationException("Guarde el código de endoso del borrador antes de verificar su evidencia.");

                        int clienteIdLiq = 0;
                        using (var cmdCliLiq = new SqlCommand(@"SELECT TOP 1 ISNULL(V.idCliente, 0) FROM dbo.GTLiquidacionDevolucion L JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = L.VentaId WHERE L.Id = @liq", cn, tx))
                        {
                            cmdCliLiq.Parameters.AddWithValue("@liq", liquidacion);
                            object vCli = cmdCliLiq.ExecuteScalar();
                            if (vCli != null && vCli != DBNull.Value) clienteIdLiq = Convert.ToInt32(vCli);
                        }
                        string nombreNubeLiq = liquidacion + "_" + Guid.NewGuid().ToString("N") + (hoja ? ".html" : ".pdf");
                        string ruta = clienteIdLiq > 0
                            ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(clienteIdLiq, "LIQUIDACIONES", nombreNubeLiq, contenido)
                            : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("LIQUIDACIONES", "DEVOLUCIONES", nombreNubeLiq, contenido);
                        rutaFisica = ruta;
                        int id;
                        using (var cmd = new SqlCommand(@"
INSERT dbo.GTLiquidacionDevolucionDocumento
 (LiquidacionId,TipoDocumento,DocumentoHojaId,NombreArchivo,RutaArchivo,HashSha256,HuellaFinanciera,UsuarioRegistro,UsuarioValida)
VALUES(@liq,@tipo,@hoja,@nombre,@ruta,@hash,@huella,@usuario,@usuario);
SELECT CAST(SCOPE_IDENTITY() AS int);", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@liq", liquidacion); cmd.Parameters.AddWithValue("@tipo", tipo);
                            cmd.Parameters.AddWithValue("@hoja", documentoHoja > 0 ? (object)documentoHoja : DBNull.Value);
                            cmd.Parameters.AddWithValue("@nombre", Path.GetFileName(nombre)); cmd.Parameters.AddWithValue("@ruta", ruta);
                            cmd.Parameters.AddWithValue("@hash", DevolucionDocumentalService.CalcularHashSha256(contenido));
                            cmd.Parameters.AddWithValue("@huella", huella); cmd.Parameters.AddWithValue("@usuario", usuario);
                            id = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        string asignacion = hoja ? "HojaLiquidacionDocumentoId=@doc,AceptacionFirmadaDocumentoId=NULL"
                            : tipo == "EVIDENCIA_ENDOSO" ? "EvidenciaEndosoDocumentoId=@doc,UsuarioVerificoEndoso=@usuario,FechaVerificacionEndoso=GETDATE(),HojaLiquidacionDocumentoId=NULL,AceptacionFirmadaDocumentoId=NULL"
                            : "AceptacionFirmadaDocumentoId=@doc";
                        using (var cmd = new SqlCommand("UPDATE dbo.GTLiquidacionDevolucion SET " + asignacion + @",
UsuarioModificacion=@usuario,FechaModificacion=GETDATE() WHERE Id=@liq AND Estado='PENDIENTE';
IF @@ROWCOUNT<>1 THROW 51123,'La liquidación cambió; vuelva a consultar.',1;", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@doc", id); cmd.Parameters.AddWithValue("@liq", liquidacion);
                            cmd.Parameters.AddWithValue("@usuario", usuario); cmd.ExecuteNonQuery();
                        }
                        DevolucionLiquidacionService.RegistrarEvento(cn, tx, tramite, "LIQUIDACION_DOCUMENTO",
                            "Liquidación " + liquidacion + ", documento " + id + " (" + tipo + "), hoja " + documentoHoja + ", usuario " + usuario + ".");
                        if (tipo == "ACEPTACION_FIRMADA")
                            DevolucionLiquidacionService.AceptarLiquidacion(cn, tx,
                                DevolucionLiquidacionService.CargarLiquidacion(cn, tx, liquidacion, tramite, usuario), DateTime.Now, usuario);
                        commitIniciado = true;
                        tx.Commit();
                        return id;
                    }
                }
            }
            catch
            {
                // Un Commit incierto conserva el archivo: nunca eliminar un respaldo posiblemente confirmado.
                if (!commitIniciado && rutaFisica != null)
                {
                    if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaFisica))
                        AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaFisica);
                    else
                    {
                        try { if (File.Exists(rutaFisica)) File.Delete(rutaFisica); }
                        catch (IOException ex) { System.Diagnostics.Trace.TraceWarning("No se pudo limpiar un respaldo de liquidación: " + ex.Message); }
                        catch (UnauthorizedAccessException ex) { System.Diagnostics.Trace.TraceWarning("No se pudo limpiar un respaldo de liquidación: " + ex.Message); }
                    }
                }
                throw;
            }
        }

        private static string MapearRuta(string virtualPath)
        {
            string raiz = HostingEnvironment.MapPath("~/App_Data/LiquidacionesDevolucion/");
            if (string.IsNullOrEmpty(raiz) || string.IsNullOrWhiteSpace(virtualPath)
                || !virtualPath.StartsWith("~/App_Data/LiquidacionesDevolucion/", StringComparison.Ordinal))
                throw new InvalidOperationException("Ruta de respaldo no válida.");
            string ruta = Path.GetFullPath(HostingEnvironment.MapPath(virtualPath));
            if (!ruta.StartsWith(Path.GetFullPath(raiz).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El respaldo está fuera del repositorio autorizado.");
            return ruta;
        }

        private static DataRow LeerDocumento(SqlConnection cn, SqlTransaction tx, int id)
        {
            var tabla = new DataTable();
            using (var cmd = new SqlCommand("SELECT * FROM dbo.GTLiquidacionDevolucionDocumento WHERE Id=@id;", cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@id", id); da.Fill(tabla);
            }
            if (tabla.Rows.Count != 1) throw new InvalidOperationException("Falta un respaldo documental vigente.");
            return tabla.Rows[0];
        }

        private static byte[] ComprobarArchivo(DataRow fila)
        {
            string rutaGuardada = Convert.ToString(fila["RutaArchivo"]);
            byte[] contenido;
            if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaGuardada))
            {
                contenido = AspxMvc.Clases.OneDriveStorageService.DescargarBytes(rutaGuardada);
                if (contenido == null || contenido.Length <= 0 || contenido.Length > 10 * 1024 * 1024)
                    throw new InvalidOperationException("El respaldo documental no está disponible o tiene un tamaño no admitido.");
            }
            else
            {
                string ruta = MapearRuta(rutaGuardada);
                var info = new FileInfo(ruta);
                if (!info.Exists || info.Length <= 0 || info.Length > 10 * 1024 * 1024)
                    throw new InvalidOperationException("El respaldo documental no está disponible o tiene un tamaño no admitido.");
                contenido = File.ReadAllBytes(ruta);
            }
            if (DevolucionDocumentalService.CalcularHashSha256(contenido) != Convert.ToString(fila["HashSha256"]))
                throw new InvalidOperationException("La integridad del respaldo documental no coincide; solicite revisión.");
            return contenido;
        }

        internal static void VerificarDocumento(SqlConnection cn, SqlTransaction tx, object documento, int liquidacion, string tipo, string huella, int hoja)
        {
            if (documento == null || documento == DBNull.Value || Convert.ToInt32(documento) <= 0)
                throw new InvalidOperationException("Falta el respaldo " + tipo + ".");
            DataRow fila = LeerDocumento(cn, tx, Convert.ToInt32(documento));
            int hojaDocumento = fila["DocumentoHojaId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["DocumentoHojaId"]);
            ValidarVinculoDocumento(Convert.ToInt32(fila["LiquidacionId"]), liquidacion, Convert.ToString(fila["TipoDocumento"]), tipo,
                Convert.ToString(fila["HuellaFinanciera"]), huella, hojaDocumento, hoja,
                fila["FechaValidacion"] != DBNull.Value && fila["UsuarioValida"] != DBNull.Value && Convert.ToInt32(fila["UsuarioValida"]) > 0);
            ComprobarArchivo(fila);
        }

        public static Archivo ObtenerArchivo(int documento, int liquidacion, int usuario)
        {
            using (var cn = new SqlConnection(DevolucionLiquidacionService.CadenaConexion))
            {
                cn.Open();
                DevolucionLiquidacionService.ExigirUsuario(cn, null, usuario);
                ResolucionDefinitivaService.ExigirEstructuraFinanciera(cn, null);
                DataRow fila = LeerDocumento(cn, null, documento);
                if (Convert.ToInt32(fila["LiquidacionId"]) != liquidacion)
                    throw new InvalidOperationException("El documento pertenece a otra liquidación.");
                return new Archivo { Contenido=ComprobarArchivo(fila), EsHoja=Convert.ToString(fila["TipoDocumento"]) == "HOJA_LIQUIDACION" };
            }
        }

        internal static string CrearHoja(DataRow fila, int usuario)
        {
            var html = new StringBuilder("<!doctype html><html lang='es'><meta charset='utf-8'><title>Liquidación comercial</title><style>" +
                "@page{size:A4;margin:18mm}body{font:12px Arial;color:#18334e}h1{color:#194b82;font-size:22px}table{border-collapse:collapse;width:100%}td{padding:7px;border-bottom:1px solid #dbe5ee}td:first-child{width:48%;color:#365e83}.huella{font-size:10px;word-break:break-all}.firma{margin-top:45px}</style><body><h1>NUMÉRICA · Liquidación comercial</h1><table>");
            string[,] campos = {
                {"Liquidación", "Id"}, {"Cliente", "Cliente"}, {"Identificación", "Identificacion"}, {"Trámite CRM", "TramiteId"},
                {"Orden", "OrdenId"}, {"Venta", "VentaId"}, {"Resolución SRI", "NumeroResolucionSRI"}, {"Fecha de resolución", "FechaResolucionSRI"},
                {"Capital aprobado", "ValorCapitalAprobado"}, {"Intereses", "ValorInteresesAprobado"}, {"Compensación SRI", "ValorCompensacionOficioSRI"},
                {"Neto SRI", "ValorNetoDevueltoSRI"}, {"Modalidad", "ModalidadDevolucion"}, {"Nota de crédito", "NumeroNotaCredito"},
                {"Código de endoso", "CodigoEndoso"}, {"Verificación de endoso", "FechaVerificacionEndoso"}, {"Verificado por", "UsuarioVerificoEndoso"},
                {"Base de honorarios", "BaseCalculoHonorarios"}, {"Porcentaje pactado", "PorcentajePactado"}, {"Descuento financiero", "ValorDescuentoFinanciero"},
                {"Honorarios calculados (base imponible)", "ValorHonorariosCalculado"}, {"Base imponible final", "ValorHonorariosFinal"},
                {"IVA de honorarios (%)", "PorcentajeIvaHonorarios"}, {"IVA de honorarios", "ValorIvaHonorarios"},
                {"Total de honorarios a retener", "TotalHonorarios"},
                {"Diferencia de honorarios", "DiferenciaHonorarios"}, {"Justificación", "MotivoAjusteHonorarios"}, {"Subtotal del cliente", "SubtotalCliente"} };
            for (int i=0; i<campos.GetLength(0); i++)
            {
                object valor = fila[campos[i,1]];
                string texto = valor is decimal ? ((decimal)valor).ToString("F2",CultureInfo.InvariantCulture)
                    : valor is DateTime ? ((DateTime)valor).ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture) : Convert.ToString(valor);
                html.Append("<tr><td>").Append(HttpUtility.HtmlEncode(campos[i,0])).Append("</td><td>").Append(HttpUtility.HtmlEncode(texto)).Append("</td></tr>");
            }
            html.Append("</table><p>El total de honorarios se descuenta del neto SRI como retención provisional. No constituye un pago real ni un asiento contable. La venta queda reservada para conciliación contable y no debe cobrarse nuevamente.</p><p class='huella'>Referencia financiera: ").Append(HttpUtility.HtmlEncode(Convert.ToString(fila["HuellaFinanciera"])))
                .Append("</p><p>Emitida por usuario ").Append(usuario).Append(" el ").Append(DateTime.Now.ToString("dd/MM/yyyy HH:mm",CultureInfo.InvariantCulture))
                .Append(".</p><p class='firma'>Firma del cliente: ____________________________ Fecha: ______________</p></body></html>");
            return html.ToString();
        }
    }
}
