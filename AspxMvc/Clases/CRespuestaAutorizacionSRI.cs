using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
namespace AspxMvc.Clases
{
    public class CRespuestaAutorizacionSRI
    {
        CRespuestaAutorizacion RespuestaAutorizacion = new CRespuestaAutorizacion();

        public CRespuestaAutorizacion AutorizacionComprobanteoffline(string claveAcceso)
        {
            try
            {
                String respuesta = "";

                var soapEnvelopeXml = new XmlDocument();

                HttpWebRequest webRequest = (HttpWebRequest)HttpWebRequest.Create("https://cel.sri.gob.ec/comprobantes-electronicos-ws/AutorizacionComprobantesOffline?wsdl");

                webRequest.ContentType = "text/xml;charset=\"utf-8\"";
                webRequest.Accept = "text/xml";
                webRequest.Method = "POST";


                soapEnvelopeXml.LoadXml(new CSoapXMLSRI().AutorizacionComprobanteSoap(claveAcceso));

                using (Stream requestStream = webRequest.GetRequestStream())
                {
                    soapEnvelopeXml.Save(requestStream);
                }

                using (HttpWebResponse response = (HttpWebResponse)webRequest.GetResponse())
                {

                    using (StreamReader rd = new StreamReader(response.GetResponseStream()))
                    {
                        respuesta = rd.ReadToEnd();

                        var soapResult = XDocument.Parse(respuesta);

                        var responseXml = soapResult.Descendants("RespuestaAutorizacionComprobante").ToList();

                        foreach (var xmlDoc in responseXml)
                        {
                            RespuestaAutorizacion = (CRespuestaAutorizacion)DeserializeFromXElement(xmlDoc, typeof(CRespuestaAutorizacion));
                        }
                    }
                }

                return RespuestaAutorizacion;
            }
            catch
            {

                return null;
            }
        }

        public object DeserializeFromXElement(XElement element, Type t)
        {
            try
            {
                using (XmlReader reader1 = element.CreateReader())
                {
                    XmlSerializer serializer = new XmlSerializer(t);
                    return serializer.Deserialize(reader1);
                }
            }
            catch (Exception ex)
            {
                string g = ex.Message;
                throw;
            }
        }

    }
}
