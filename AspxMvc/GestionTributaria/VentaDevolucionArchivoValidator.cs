using System;
using System.Web;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Validación centralizada del tamaño máximo permitido (10 MB) para archivos adjuntos en Venta Devoluciones.
    /// </summary>
    public static class VentaDevolucionArchivoValidator
    {
        public const long MaxTamanoArchivoBytes = 10L * 1024L * 1024L;
        public const string TituloArchivoDemasiadoGrande = "Archivo demasiado grande";
        public const string MensajeArchivoDemasiadoGrande = "El archivo seleccionado supera el tamaño máximo permitido de 10 MB. Selecciona un archivo de menor tamaño para continuar.";

        public static bool SuperaLimite(HttpPostedFile archivo)
        {
            return archivo != null && archivo.ContentLength > MaxTamanoArchivoBytes;
        }

        public static void ValidarTamanoArchivo(HttpPostedFile archivo)
        {
            if (SuperaLimite(archivo))
                throw new InvalidOperationException(MensajeArchivoDemasiadoGrande);
        }
    }
}
