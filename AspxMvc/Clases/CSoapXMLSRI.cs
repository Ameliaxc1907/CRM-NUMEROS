using System;

namespace AspxMvc.Clases
{
    public class CSoapXMLSRI
    {
        public String AutorizacionComprobanteSoap(String claveAcceso)
        {
            return @"<soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/"" xmlns:ec=""http://ec.gob.sri.ws.autorizacion"">
       <soapenv:Header/>
        <soapenv:Body>
            <ec:autorizacionComprobante>
                <!--Optional:-->
                 <claveAccesoComprobante>" + claveAcceso + @"</claveAccesoComprobante>
              </ec:autorizacionComprobante>
            </soapenv:Body>
          </soapenv:Envelope>";
        }
    }
}