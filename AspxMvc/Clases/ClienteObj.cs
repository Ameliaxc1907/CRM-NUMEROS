using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AspxMvc.Clases
{
    public class ClienteObj
    {
        private int id;
        private string nombre;
        private string ruc;
        private string infoInstituciones;
        private string fechaSri;
        private string fechaMunicipio;
        private string empresa;
        private string representante;
        private string conexion;
        private string direccion;
        private string telefono;
        private string correo;
        private string actividad;
        private string periodicidadGeneral;
        private string serviciosPeriodicidadGeneral;
        private string periodicidadPeriodico;
        private string serviciosPeriodicidadPeriodico;
        private string periodicidadDevoluciones;
        private string serviciosPeriodicidadDevoluciones;
        private string discapapcidad;
        private string terceraEdad;
        private string estado;
        private string origen;
        private string fechaIngreso;
        private string fechaReferido;
        private string causaInactividad;
        private string gestionDevolucion;
        private string vendedor1;
        private string referido;
        private string fechaCaducidad;
        private string observacion;
        private string estadoReferido;
        private string mesIngreso;
        private string añoIngreso;

        public int Id { get => id; set => id = value; }
        public string Nombre { get => nombre; set => nombre = value; }
        public string Ruc { get => ruc; set => ruc = value; }
        public string InfoInstituciones { get => infoInstituciones; set => infoInstituciones = value; }
        public string FechaSri { get => fechaSri; set => fechaSri = value; }
        public string FechaMunicipio { get => fechaMunicipio; set => fechaMunicipio = value; }
        public string Empresa { get => empresa; set => empresa = value; }
        public string Representante { get => representante; set => representante = value; }
        public string Conexion { get => conexion; set => conexion = value; }
        public string Direccion { get => direccion; set => direccion = value; }
        public string Telefono { get => telefono; set => telefono = value; }
        public string Correo { get => correo; set => correo = value; }
        public string Actividad { get => actividad; set => actividad = value; }
        public string PeriodicidadGeneral { get => periodicidadGeneral; set => periodicidadGeneral = value; }
        public string ServiciosPeriodicidadGeneral { get => serviciosPeriodicidadGeneral; set => serviciosPeriodicidadGeneral = value; }
        public string PeriodicidadPeriodico { get => periodicidadPeriodico; set => periodicidadPeriodico = value; }
        public string ServiciosPeriodicidadPeriodico { get => serviciosPeriodicidadPeriodico; set => serviciosPeriodicidadPeriodico = value; }
        public string PeriodicidadDevoluciones { get => periodicidadDevoluciones; set => periodicidadDevoluciones = value; }
        public string ServiciosPeriodicidadDevoluciones { get => serviciosPeriodicidadDevoluciones; set => serviciosPeriodicidadDevoluciones = value; }
        public string Discapapcidad { get => discapapcidad; set => discapapcidad = value; }
        public string TerceraEdad { get => terceraEdad; set => terceraEdad = value; }
        public string Estado { get => estado; set => estado = value; }
        public string Origen { get => origen; set => origen = value; }
        public string FechaIngreso { get => fechaIngreso; set => fechaIngreso = value; }
        public string FechaReferido { get => fechaReferido; set => fechaReferido = value; }
        public string CausaInactividad { get => causaInactividad; set => causaInactividad = value; }
        public string GestionDevolucion { get => gestionDevolucion; set => gestionDevolucion = value; }
        public string Vendedor1 { get => vendedor1; set => vendedor1 = value; }
        public string Referido { get => referido; set => referido = value; }
        public string FechaCaducidad { get => fechaCaducidad; set => fechaCaducidad = value; }
        public string Observacion { get => observacion; set => observacion = value; }
        public string EstadoReferido { get => estadoReferido; set => estadoReferido = value; }
        public string MesIngreso { get => mesIngreso; set => mesIngreso = value; }
        public string AñoIngreso { get => añoIngreso; set => añoIngreso = value; }
    }
}