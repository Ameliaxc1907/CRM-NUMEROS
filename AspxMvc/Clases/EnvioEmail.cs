using System;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Text.RegularExpressions;
namespace AspxMvc.Clases
{
    public class EnvioEmail
    {
        MailMessage message;
        SmtpClient clienteSmtp;
        Attachment at;
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();

        string user, password;
        public bool validarEmail(string email)
        {
            string expresion = "\\w+([-+.']\\w+)*@\\w+([-.]\\w+)*\\.\\w+([-.]\\w+)*";
            if (Regex.IsMatch(email, expresion))
            {
                if (Regex.Replace(email, expresion, String.Empty).Length == 0)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        public void ConfigurarMail(string from, string usuario, string contraseña, int puerto_salida, string smtp)
        {
            message = new MailMessage();
            message.From = new MailAddress(from);
            clienteSmtp = new SmtpClient(smtp);
            user = usuario;
            password = contraseña;
            clienteSmtp.Port = puerto_salida;
        }
        public bool EnviarMail(string to, string cc, string asunto, string mensaje, string rutaXml, string rutaRide, int idComprobante, string tipoComprobante, string xmlAutorizado)
        {
            try
            {

                sqlMetodos xmlCliente = new sqlMetodos();
                string autorizacion = "";
                string fecha = "";
                int ambiente = 1;
                try
                {
                    switch (tipoComprobante)
                    {
                        case "factura":
                            Datos.FACTURA f = new Datos.FACTURA();
                            f = db.FACTURA.Single(a => a.codFactura == idComprobante);
                            autorizacion = f.numAutorización;
                            fecha = f.fechaAutoSRI;
                            ambiente = (int)f.ambiente;
                            break;
                        case "credito":
                            Datos.NOTASCREDITO c = new Datos.NOTASCREDITO();
                            c = db.NOTASCREDITO.Single(a => a.sec == idComprobante);
                            autorizacion = c.numAutorización;
                            fecha = c.fechaAutoSRI;
                            ambiente = (int)c.ambiente;
                            break;
                        case "debito":
                            Datos.NOTASDEBITO d = new Datos.NOTASDEBITO();
                            d = db.NOTASDEBITO.Single(a => a.sec == idComprobante);
                            autorizacion = d.numAutorización;
                            fecha = d.fechaAutoSRI;
                            ambiente = (int)d.ambiente;
                            break;
                        case "retencion":
                            Datos.RETENCIONINFO r = new Datos.RETENCIONINFO();
                            r = db.RETENCIONINFO.Single(a => a.sec == idComprobante);
                            break;
                        case "guia":
                            Datos.GUIAREMISION g = new Datos.GUIAREMISION();
                            g = db.GUIAREMISION.Single(a => a.sec == idComprobante);
                            autorizacion = g.numAutorizacion;
                            fecha = g.fechaAutorizacion;
                            ambiente = (int)g.ambiente;
                            break;

                    }
                    xmlCliente.creaXmlCliente(autorizacion, fecha, "AUTORIZADO", ambiente.ToString(), rutaXml, xmlAutorizado);

                }
                catch
                {


                }
                ConfigurarMail("noresponder@wodypallets.com", "noresponder@wodypallets.com", "Comanche1977$", 8889, "mail.wodypallets.com");
                try
                {
                    if (xmlAutorizado != "")
                    {
                        at = new Attachment(xmlAutorizado);
                        message.Attachments.Add(at);
                    }
                    if (rutaRide != "")
                    {
                        at = new Attachment(rutaRide);
                        message.Attachments.Add(at);
                    }
                }
                catch (Exception ex)
                {

                }

                message.To.Add(to);
                if (cc != "")
                {
                    message.CC.Add(cc);
                }

                message.Subject = asunto;
                message.IsBodyHtml = true;
                //el texto del mensaje lo pueden poner en HTML y darle formato   
                message.Body = mensaje;
                //Establesco que usare seguridad (ssl = Secure Sockets Layer)   
                clienteSmtp.EnableSsl = false; //smarter no soporta ssl   
                clienteSmtp.UseDefaultCredentials = false;
                clienteSmtp.Credentials = new NetworkCredential(user, password);
                clienteSmtp.Send(message);
                clienteSmtp.Dispose();
                message.Dispose();
                return true;
            }
            catch (Exception ex)
            {
                string mens = ex.Message;
                //try
                //{
                //Establesco que no usare seguridad ssl (por si no pudo enviarlo con ssl habilitado)    
                //clienteSmtp.EnableSsl = false;
                //clienteSmtp.Send(message);
                //clienteSmtp.Dispose();
                //return true;
                //}
                //catch
                //{
                return false;
                //}
            }
        }
        public bool EnviarMailReportes(string to, string cc, string asunto, string mensaje, string rutaArchivo)
        {
            try
            {
                sqlMetodos xmlCliente = new sqlMetodos();              
                ConfigurarMail("noresponder@numerosasesoria.com", "noresponder@numerosasesoria.com", "Comanche1977$", 8889, "mail.numerosasesoria.com");
                try
                {
                    if (rutaArchivo != "")
                    {
                        at = new Attachment(rutaArchivo);
                        message.Attachments.Add(at);
                    }
                }
                catch (Exception ex)
                {

                }
                message.To.Add(to);
                if (cc != "")
                {
                    message.CC.Add(cc);
                }
                message.Subject = asunto;
                message.IsBodyHtml = true;
                //el texto del mensaje lo pueden poner en HTML y darle formato   
                message.Body = mensaje;
                //Establesco que usare seguridad (ssl = Secure Sockets Layer)   
                clienteSmtp.EnableSsl = false; //smarter no soporta ssl   
                clienteSmtp.UseDefaultCredentials = false;
                clienteSmtp.Credentials = new NetworkCredential(user, password);
                clienteSmtp.Send(message);
                clienteSmtp.Dispose();
                message.Dispose();
                return true;
            }
            catch (Exception ex)
            {
                string mens = ex.Message;              
                return false;
            }
        }
        public string textoMensaje(string titulo, string texto, string tipo, string urlIcono)
        {
            string mensaje = "";
            mensaje = " <table width = \"100%\" style=\"margin-left:auto;margin-right:auto;";
            mensaje += " background: rgb(250, 250, 250); padding: 10px; border-radius: 5px; border: 1px solid rgb(210, 213, 215); margin-bottom: 20px; box-shadow: 0px 3px 6px -2px #ddd;";
            mensaje += " -moz-border-radius: 5px; -webkit-border-radius: 5px; color: rgb(119, 119, 119); font-size: 14px !important;\" cellpadding=\"5\">";
            mensaje += " <tr>";
            mensaje += "	<td align =\"center\">";
            mensaje += " <img alt=\"logo\" src='" + urlIcono + "' />";
            mensaje += " </td>";
            mensaje += " </tr>";
            mensaje += " <tr><th style =\"padding: 6px 10px 5px; height: 17px; text-align: left; color: rgb(102, 102, 102); font-size: 17px; font-weight: bold; border-top-color: rgb(241, 242, 242); border-bottom-color: rgb(224, 224, 224); border-top-width: 1px; border-bottom-width: 1px; border-top-style: solid; border-bottom-style: solid; background-color: rgb(234, 236, 237); text-shadow: 1px 1px #f1f2f2;\">";
            mensaje += titulo;
            mensaje += " </th></tr>";
            mensaje += " <tr>";
            mensaje += " <td >";
            mensaje += " <b>" + tipo + ": ";
            mensaje += "</b>" + texto + " </td>";
            mensaje += " </tr>";
            mensaje += " </table>";
            return mensaje;
        }
    }
}