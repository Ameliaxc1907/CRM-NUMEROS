using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AspxMvc.Models
{
    public class MensajeViewModel
    {

    }
    // Clase para el Autocomplete
    public class UsuarioBusqueda
    {
        public string label { get; set; } // Nombre del usuario
        public string value { get; set; } // ID del usuario (como string para el value de JQuery UI)
    }

    // Clase para los datos de un mensaje individual
    public class MensajeData
    {
        public int MessageId { get; set; }
        public int SenderId { get; set; }
        public string SenderName { get; set; }
        public string Message { get; set; }
        public string Date { get; set; }
        public bool IsRead { get; set; } // <--- NUEVA PROPIEDAD
        public int PartnerId { get; set; }
        public string PartnerName { get; set; }
        public string TipoElemento { get; set; } // MENSAJE | NOTIFICACION | SOLICITUD_AUTORIZACION
        public string EstadoSolicitud { get; set; } // PENDIENTE | APROBADA | RECHAZADA
        public int? SolicitudAutorizacionId { get; set; }
        public int? VentaBorradorId { get; set; }
        public int? VentaResolucionSriId { get; set; }
    }

    // Clase para la respuesta AJAX de la lista de mensajes
    public class MensajesResponse
    {
        public List<MensajeData> Messages { get; set; }
        public int TotalCount { get; set; }
    }

    // Clase para recibir datos del formulario de envío de mensaje
    public class EnvioMensajeModel
    {
        public int SenderId { get; set; }
        public string RecipientIds { get; set; }
        public string MessageText { get; set; }
    }

}
