using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class ContratoFormato : IHttpHandler, IRequiresSessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            if (context.Session == null || context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                return;
            }

            int idVenta;
            int idCliente;
            int.TryParse(context.Request.QueryString["venta"], out idVenta);
            int.TryParse(context.Request.QueryString["cliente"], out idCliente);

            string servicioSolicitado = context.Request.QueryString["servicio"];
            string servicio;
            string cliente;
            string identificacion;
            string direccion;
            ObtenerDatos(idVenta, idCliente, servicioSolicitado, out servicio, out cliente, out identificacion, out direccion);

            context.Response.Clear();
            context.Response.ContentType = "application/pdf";
            context.Response.AddHeader("Content-Disposition", "attachment; filename=FormatoContrato.pdf");
            context.Response.BinaryWrite(CrearPdf(servicio, cliente, identificacion, direccion));
            context.ApplicationInstance.CompleteRequest();
        }

        public bool IsReusable { get { return false; } }

        private static void ObtenerDatos(int idVenta, int idCliente, string servicioSolicitado, out string servicio, out string cliente, out string identificacion, out string direccion)
        {
            servicio = AspxMvc.ContratoServicios.Normalizar(servicioSolicitado);
            cliente = "CLIENTE";
            identificacion = "";
            direccion = "";

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = idVenta > 0 ? db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta) : null;
                if (venta != null)
                {
                    idCliente = venta.idCliente ?? 0;
                    Datos.GTSERVICIOS servicioVenta = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == venta.idServicio);
                    if (servicioVenta != null)
                        servicio = AspxMvc.ContratoServicios.Normalizar(servicioVenta.descripcion);
                }
                Datos.CLIENTES datosCliente = idCliente > 0 ? db.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente) : null;
                if (datosCliente != null)
                {
                    cliente = datosCliente.nombreRazonSocial;
                    identificacion = datosCliente.numeroIdentificacion;
                    direccion = datosCliente.direccion;
                }
            }

            if (!AspxMvc.ContratoServicios.RequiereContrato(servicio))
                servicio = "SERVICIO";
        }

        private static byte[] CrearPdf(string servicio, string cliente, string identificacion, string direccion)
        {
            string contenido = "BT\n/F1 18 Tf\n72 730 Td\n(FORMATO DE CONTRATO - PRUEBA) Tj\n" +
                "0 -34 Td\n/F1 12 Tf\n(Servicio: " + EscaparPdf(servicio) + ") Tj\n" +
                "0 -24 Td\n(Cliente: " + EscaparPdf(cliente) + ") Tj\n" +
                "0 -24 Td\n(Identificacion: " + EscaparPdf(identificacion) + ") Tj\n" +
                "0 -24 Td\n(Direccion: " + EscaparPdf(direccion) + ") Tj\n" +
                "0 -24 Td\n(Fecha de emision: " + DateTime.Today.ToString("dd/MM/yyyy") + ") Tj\n" +
                "0 -34 Td\n(OBJETO: Prestacion del servicio descrito anteriormente.) Tj\n" +
                "0 -24 Td\n(El presente formato es temporal y sujeto a aprobacion final.) Tj\n" +
                "0 -46 Td\n(Firmas:) Tj\n0 -40 Td\n(Cliente: ________________________________) Tj\n" +
                "0 -34 Td\n(Numeros Asesores: ________________________) Tj\nET\n";

            List<string> objetos = new List<string>
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
                "<< /Length " + Encoding.ASCII.GetByteCount(contenido) + " >>\nstream\n" + contenido + "endstream"
            };

            StringBuilder pdf = new StringBuilder("%PDF-1.4\n");
            List<int> posiciones = new List<int> { 0 };
            for (int i = 0; i < objetos.Count; i++)
            {
                posiciones.Add(Encoding.ASCII.GetByteCount(pdf.ToString()));
                pdf.Append(i + 1).Append(" 0 obj\n").Append(objetos[i]).Append("\nendobj\n");
            }

            int inicioXref = Encoding.ASCII.GetByteCount(pdf.ToString());
            pdf.Append("xref\n0 ").Append(objetos.Count + 1).Append("\n0000000000 65535 f \n");
            for (int i = 1; i < posiciones.Count; i++)
                pdf.Append(posiciones[i].ToString("D10")).Append(" 00000 n \n");
            pdf.Append("trailer\n<< /Size ").Append(objetos.Count + 1).Append(" /Root 1 0 R >>\nstartxref\n")
                .Append(inicioXref).Append("\n%%EOF");
            return Encoding.ASCII.GetBytes(pdf.ToString());
        }

        private static string EscaparPdf(string valor)
        {
            string fuente = (valor ?? string.Empty).Normalize(NormalizationForm.FormD);
            StringBuilder texto = new StringBuilder(fuente.Length);
            foreach (char caracter in fuente)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(caracter) != UnicodeCategory.NonSpacingMark)
                    texto.Append(caracter <= 127 ? caracter : '?');
            }
            return texto.ToString().Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }
    }
}
