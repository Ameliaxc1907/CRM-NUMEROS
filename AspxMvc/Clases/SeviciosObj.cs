using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AspxMvc.Clases
{
    public class SeviciosObj
    {
        private int idServCli;
        private int idCli;
        private string nombre;
        private string periodicidad;
        private string tipoServ;
        private string servicio;
        private string observacion;
        private string preServicio;
        private string deuda;
        private string tiempoVencimiento;
        private DateTime fechaInicioServicio;
        private string asesor;
        public int IdServCli { get => idServCli; set => idServCli = value; }
        public int IdCli { get => idCli; set => idCli = value; }
        public string Nombre { get => nombre; set => nombre = value; }
        public string Periodicidad { get => periodicidad; set => periodicidad = value; }
        public string TipoServ { get => tipoServ; set => tipoServ = value; }
        public string Servicio { get => servicio; set => servicio = value; }
        public string Observacion { get => observacion; set => observacion = value; }
        public string PreServicio { get => preServicio; set => preServicio = value; }
        public string Deuda { get => deuda; set => deuda = value; }
        public string TiempoVencimiento { get => tiempoVencimiento; set => tiempoVencimiento = value; }
        public DateTime FechaInicioServicio { get => fechaInicioServicio; set => fechaInicioServicio = value; }
        public string Asesor { get => asesor; set => asesor = value; }

    }
}
