using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Web;

namespace AspxMvc.GestionTributaria
{
    // Conserva el original confirmado y su auditoría en el registro documental existente de Cliente 360.
    internal static class ArrastreIvaFuentesDocumentales
    {
        internal static void Guardar(int orden, int venta, int usuario, IEnumerable<KeyValuePair<string, byte[]>> originales, string raiz = null)
        {
            DevolucionDocumentalService.VerificarPermisoValidacion(usuario);
            var creados = new List<string>();
            bool commitIniciado = false;
            try
            {
                using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        int cliente;
                        using (var cmd = new SqlCommand(@"SELECT V.idCliente FROM dbo.GTORDENESDEVOLUCIONES O WITH(UPDLOCK,HOLDLOCK)
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
WHERE O.Id=@orden AND V.sec=@venta AND V.idServicio IN(66,67) AND V.estadoProceso IN(2,6)", cn, tx))
                        {
                            cmd.Parameters.AddWithValue("@orden", orden); cmd.Parameters.AddWithValue("@venta", venta);
                            cliente = Convert.ToInt32(cmd.ExecuteScalar());
                        }
                        if (cliente <= 0) throw new InvalidOperationException("La fuente 104 no corresponde a una venta de análisis válida.");
                        foreach (var original in originales)
                        {
                            string nombre = Path.GetFileName(original.Key);
                            string extension = Path.GetExtension(nombre).ToLowerInvariant();
                            if (string.IsNullOrEmpty(nombre) || nombre.Length > 255 || original.Value == null || original.Value.Length == 0
                                || original.Value.Length > 10 * 1024 * 1024 || Array.IndexOf(new[] { ".pdf", ".xml", ".xls", ".xlsx", ".xlsm" }, extension) < 0)
                                throw new InvalidOperationException("El original del Formulario 104 no es válido.");
                            string hash = DevolucionDocumentalService.CalcularHashSha256(original.Value);
                            string ruta = "~/Documentos/OrdenesDevoluciones/" + orden + "/ORIGINALES_104/" + hash + extension;
                            string fisica = Cliente360DocumentosService.ResolverRuta(ruta, raiz ?? Cliente360DocumentosService.RaizAplicacion);
                            if (!File.Exists(fisica))
                            {
                                Directory.CreateDirectory(Path.GetDirectoryName(fisica));
                                using (var archivo = new FileStream(fisica, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                                {
                                    creados.Add(fisica);
                                    archivo.Write(original.Value, 0, original.Value.Length);
                                }
                            }
                            else if (DevolucionDocumentalService.CalcularHashSha256(File.ReadAllBytes(fisica)) != hash)
                                throw new InvalidOperationException("El original 104 existente no coincide con su huella. Requiere revisión.");
                            using (var cmd = new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM dbo.Xperticia360Atencion WITH(UPDLOCK,HOLDLOCK) WHERE ClienteId=@cliente AND ArchivoRuta=@ruta)
INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario,ArchivoNombre,ArchivoRuta,ArchivoTipo,ArchivoTamanoBytes)
VALUES(@cliente,@usuario,GETDATE(),N'Formulario 104 original','RESUELTO',@comentario,@nombre,@ruta,@tipo,@tamano)", cn, tx))
                            {
                                cmd.Parameters.AddWithValue("@cliente", cliente); cmd.Parameters.AddWithValue("@usuario", usuario);
                                cmd.Parameters.AddWithValue("@ruta", ruta); cmd.Parameters.AddWithValue("@nombre", nombre);
                                cmd.Parameters.AddWithValue("@tipo", MimeMapping.GetMimeMapping(nombre)); cmd.Parameters.AddWithValue("@tamano", original.Value.Length);
                                cmd.Parameters.AddWithValue("@comentario", "Documento de venta. Venta #" + venta + ". Orden #" + orden + ". Original Formulario 104. SHA256: " + hash);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        commitIniciado = true;
                        tx.Commit();
                    }
                }
            }
            catch
            {
                // Un commit incierto conserva el respaldo; nunca eliminar un archivo ya confirmado.
                if (!commitIniciado)
                    foreach (string ruta in creados)
                        try { File.Delete(ruta); }
                        catch (IOException ex) { System.Diagnostics.Trace.TraceWarning("No se pudo retirar una fuente 104 sin confirmar: {0}.", ex.GetType().Name); }
                        catch (UnauthorizedAccessException ex) { System.Diagnostics.Trace.TraceWarning("No se pudo retirar una fuente 104 sin confirmar: {0}.", ex.GetType().Name); }
                throw;
            }
        }
    }
}
