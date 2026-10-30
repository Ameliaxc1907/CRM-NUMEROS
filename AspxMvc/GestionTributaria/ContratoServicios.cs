using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;

namespace AspxMvc
{
    internal static class ContratoServicios
    {
        // Temporal: reactivar la validación cambiando esta bandera a false.
        internal const bool DesactivarContratoTributariaTemporalmente = true;
        private static readonly HashSet<string> ServiciosRequeridos = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DECLARACION IVA",
            "RECLAMO DE RENTA NATURALES",
            "RECLAMO DE RENTA EMPRESAS",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES",
            "RECLAMO DE IVA NATURALES",
            "RECLAMO DE IVA EMPRESAS",
            "RECLAMO RENTA NATURALES",
            "RECLAMO RENTA EMPRESAS",
            "RECLAMO IVA NATURALES",
            "RECLAMO IVA EMPRESAS",
            "CONTABILIDAD",
            "ASESORIA TRIBUTARIA",
            "DEMANDA",
            "ASESORIA LEGAL",
            "CONSULTA LEGAL",
            "TRAMITE LEGAL",
            "CONTRATOS"
        };

        private static readonly HashSet<string> ServiciosConContratoOculto = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ASESORIA LEGAL",
            "CONSULTA LEGAL",
            "CONTRATOS",
            "DEMANDA",
            "TRAMITE LEGAL"
        };

        internal static bool RequiereContrato(string servicio)
        {
            return ServiciosRequeridos.Contains(Normalizar(servicio));
        }

        internal static bool EstaTemporalmenteDesactivado(string lineaServicio, string servicio)
        {
            return DesactivarContratoTributariaTemporalmente
                && Normalizar(lineaServicio) == "TRIBUTARIA"
                && RequiereContrato(servicio);
        }

        internal static bool OcultarInterfazContrato(string servicio)
        {
            return false;
        }

        internal static string Normalizar(string valor)
        {
            string texto = (valor ?? string.Empty).Trim().ToUpperInvariant();
            string descompuesto = texto.Normalize(NormalizationForm.FormD);
            StringBuilder resultado = new StringBuilder(descompuesto.Length);
            foreach (char caracter in descompuesto)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                    resultado.Append(caracter);
            }
            return resultado.ToString().Normalize(NormalizationForm.FormC);
        }
    }

    internal sealed class EstadoContratoServicio
    {
        internal bool Firmado { get; set; }
        internal string RutaArchivo { get; set; }
        internal string NombreArchivo { get; set; }
    }

    internal static class ContratoServicioStore
    {
        internal static EstadoContratoServicio Obtener(int idVenta)
        {
            EstadoContratoServicio estado = new EstadoContratoServicio();
            if (idVenta <= 0)
                return estado;

            try
            {
                DataTable tabla = new Clases.sqlMetodos().EjecutarConsulta(
                    "SELECT ISNULL(ContratoFirmado, 0) AS ContratoFirmado, ISNULL(ContratoArchivoRuta, '') AS ContratoArchivoRuta, ISNULL(ContratoArchivoNombre, '') AS ContratoArchivoNombre FROM GTCLIENTESSERVICIOS WHERE sec = " + idVenta,
                    null).Tables[0];
                if (tabla.Rows.Count > 0)
                {
                    estado.RutaArchivo = Convert.ToString(tabla.Rows[0]["ContratoArchivoRuta"]);
                    estado.NombreArchivo = Convert.ToString(tabla.Rows[0]["ContratoArchivoNombre"]);
                    estado.Firmado = Convert.ToBoolean(tabla.Rows[0]["ContratoFirmado"])
                        && !string.IsNullOrWhiteSpace(estado.RutaArchivo);
                }
            }
            catch { }
            return estado;
        }

        internal static void Guardar(int idVenta, bool firmado, string rutaArchivo, string nombreArchivo, int usuarioId)
        {
            string ruta = (rutaArchivo ?? string.Empty).Replace("'", "''");
            string nombre = (nombreArchivo ?? string.Empty).Replace("'", "''");
            string archivo = string.IsNullOrWhiteSpace(ruta)
                ? string.Empty
                : ", ContratoArchivoRuta = '" + ruta + "', ContratoArchivoNombre = '" + nombre + "', FechaContratoCarga = GETDATE(), UsuarioContratoCarga = " + usuarioId;
            string estado = firmado
                ? "ContratoFirmado = 1, FechaContratoFirmado = CASE WHEN ISNULL(ContratoFirmado, 0) = 0 THEN GETDATE() ELSE FechaContratoFirmado END"
                : "ContratoFirmado = 0";
            new Clases.sqlMetodos().EjecutarComando("UPDATE GTCLIENTESSERVICIOS SET " + estado + archivo + " WHERE sec = " + idVenta, null);
        }

        internal static void MarcarPendiente(int idVenta)
        {
            if (idVenta > 0)
                new Clases.sqlMetodos().EjecutarComando("UPDATE GTCLIENTESSERVICIOS SET ContratoFirmado = 0 WHERE sec = " + idVenta, null);
        }
    }
}
