using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AspxMvc.Clases
{
    public class DatosPersonaSri
    {
        public string Error { get; set; }
        public string contribuyenteFantasma { get; set; }
        public object numeroRucFantasma { get; set; }
        public string numeroRuc { get; set; }
        public string razonSocial { get; set; }
        public object nombreComercial { get; set; }
        public string estadoPersonaNatural { get; set; }
        public object estadoSociedad { get; set; }
        public string claseContribuyente { get; set; }
        public string obligado { get; set; }
        public string actividadContribuyente { get; set; }
        public Informacionfechascontribuyente informacionFechasContribuyente { get; set; }
        public Persona_MiPyme Persona_MiPyme { get; set; }
        public object representanteLegal { get; set; }
        public object agenteRepresentante { get; set; }
        public string personaSociedad { get; set; }
        public string subtipoContribuyente { get; set; }
        public object motivoCancelacion { get; set; }
        public object motivoSuspension { get; set; }
        public List<PersonaEstablecimientosRuc> personaEstablecimientos { get; set; }
    }

    public class Informacionfechascontribuyente
    {
        public string fechaInicioActividades { get; set; }
        public object fechaCese { get; set; }
        public object fechaReinicioActividades { get; set; }
        public object fechaActualizacion { get; set; }
    }
    public class Persona_MiPyme
    {
        public string clasificacionMiPyme { get; set; }
    }
    public class PersonaEstablecimientosRuc
    {
        public object nombreFantasiaComercial { get; set; }
        public string tipoEstablecimiento { get; set; }
        public string direccionCompleta { get; set; }
        public string estado { get; set; }
        public string numeroEstablecimiento { get; set; }
    }



}



