using dllSriIntegracionEC;
using System;
using System.Text;
using System.Xml;

namespace AspxMvc.Clases
{
    public class SriInterface
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        EnlaceXML xmlH = new EnlaceXML();
        string errorFirma = "";

        public mensajeSRI firma(string nombreArchivo, string path, string _pathCert, string _pathXmlFirmados, string ambiente)
        {
            mensajeSRI m = new mensajeSRI();
            string clave;
            FirmaXades firmaXades = new FirmaXades();
            m.estado = "errorFirma";
            //var pathCert = new DirectoryInfo(string.Format("{0}Certificados", Server.MapPath(@"\")));
            //string _pathCert = System.IO.Path.Combine(pathCert.ToString(), "");

            //var pathXmlFirmados = new DirectoryInfo(string.Format("{0}XmlFirmados", Server.MapPath(@"\")));
            //string _pathXmlFirmados = System.IO.Path.Combine(pathXmlFirmados.ToString(), "");
            errorFirma = firmaXades.Firmar(path + @"\" + nombreArchivo + "", _pathCert + @"\4805358_identity_1723352264.p12", "WODYw1995");
            if (errorFirma != "ok")
            {
                m.mensaje = errorFirma;
                return m;
            }

            XmlDocument xmlDocSinFIrmar = xmlH.ConvertFileToDocument(path + @"\" + nombreArchivo);
            string numFac = xmlH.GetInfoTributaria("secuencial", xmlDocSinFIrmar);
            string serie = xmlH.GetInfoTributaria("estab", xmlDocSinFIrmar) + xmlH.GetInfoTributaria("ptoEmi", xmlDocSinFIrmar);
            string codDoc = xmlH.GetInfoTributaria("codDoc", xmlDocSinFIrmar);

            if (codDoc.Trim() == "01")
                nombreArchivo = "F" + serie + numFac + ".xml";
            if (codDoc.Trim() == "03")
                nombreArchivo = "LC" + serie + numFac + ".xml";

            firmaXades.GuardarFirma(_pathXmlFirmados + @"\" + nombreArchivo);
            m = enviarComprobante(_pathXmlFirmados + @"\" + nombreArchivo, ambiente);
            if (m.estado == "S")
            {
                XmlDocument xmlDoc = xmlH.ConvertFileToDocument(_pathXmlFirmados + @"\" + nombreArchivo);
                clave = xmlH.GetInfoTributaria("claveAcceso", xmlDoc);
                m = AutorizarComprobante(clave, _pathXmlFirmados + @"\" + nombreArchivo, ambiente);
                return m;
            }
            else
            {
                return m;
            }


        }

        public mensajeSRI enviarComprobante(string pathArchivo, string ambiente)
        {


            //wsH.URL_Envio = wsEnvio_pruebas; 
            string RutaXML = pathArchivo;
            mensajeSRI m = new mensajeSRI();
            //Cursor.Current = Cursors.WaitCursor;
            m.estado = "I";
            m.estadoEnvio = "error";
            m.fecha = "";
            m.autorizacion = "";
            try
            {
                EnlaceWS envioComprobante = new EnlaceWS();
                //dllSriIntegracionEC.RespuestaSRI respuesta = dllSriIntegracionEC.WSHelper.EnvioComprobante("1",RutaXML);
                EnlaceRespuestaSRI respuesta = new EnlaceRespuestaSRI();
                respuesta = envioComprobante.EnvioComprobante(ambiente, RutaXML);
                string respuestaStr;

                if (respuesta.Estado == "RECIBIDA")
                {

                    m.estado = "S";
                    m.estadoEnvio = "ok";
                    m.mensaje = respuesta.Estado;
                    return m;
                }
                else
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("ESTADO: " + respuesta.Estado);
                    sb.AppendLine("IDENTIFICADOR: " + respuesta.ErrorIdentificador);
                    sb.AppendLine("MENSAJE: " + respuesta.ErrorMensaje);
                    sb.AppendLine("INFO ADICIONAL: " + respuesta.ErrorInfoAdicional);
                    sb.AppendLine("TIPO: " + respuesta.ErrorTipo);

                    respuestaStr = sb.ToString();
                    m.estado = "I";
                    m.estadoEnvio = respuesta.Estado;
                    m.mensaje = respuesta.ErrorMensaje;
                    return m;
                }
            }
            catch
            {
                m.mensaje = "Sri no devolvió respuesta";
                return m;
                //MessageBox.Show("Error al usar los web services del SRI: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                //Cursor.Current = Cursors.Default;

            }




        }
        private mensajeSRI AutorizarComprobante(string clave, string path, string ambiente)
        {
            mensajeSRI m = new mensajeSRI();
            m.estado = "N";
            m.autorizacion = "";
            m.estadoEnvio = "errorAutorizacion";
            m.fecha = "";
            if (!string.IsNullOrWhiteSpace(clave))
            {
                //wsH.URL_Autorizacion = ws_autorizacionTextBox.Text;
                //wsH.ClaveAcceso = claveTextBox.Text;


                XmlDocument xmlAut;

                try
                {
                    EnlaceWS autorizaComprobante = new EnlaceWS();
                    EnlaceRespuestaSRI respuesta = new EnlaceRespuestaSRI();
                    XmlDocument xmlDoc = xmlH.ConvertFileToDocument(path);
                    respuesta = autorizaComprobante.AutorizacionComprobante(out xmlAut, ambiente, clave, xmlDoc);
                    string respuestaStr;

                    if (respuesta.Estado == "AUTORIZADO")
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("ESTADO: " + respuesta.Estado);
                        sb.AppendLine("Nro AUTO.: " + respuesta.NumeroAutorizacion);
                        sb.AppendLine("FECHA AUTO.: " + respuesta.FechaAutorizacion);
                        sb.AppendLine("AMBIENTE: " + respuesta.Ambiente);
                        sb.AppendLine("RAZON SOCIAL: " + xmlH.GetInfoTributaria("razonSocial", xmlDoc));
                        sb.AppendLine("CLIENTE: " + xmlH.GetInfoFactura("razonSocialComprador", xmlDoc));

                        respuestaStr = sb.ToString();
                        m.autorizacion = respuesta.NumeroAutorizacion;
                        m.fecha = respuesta.FechaAutorizacion;
                        m.estado = respuesta.Estado;
                        m.mensaje = respuestaStr;
                        m.estadoEnvio = "ok";
                        return m;
                    }
                    else if (respuesta.Estado == "NO AUTORIZADO")
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("ESTADO: " + respuesta.Estado);
                        sb.AppendLine("FECHA AUTO.: " + respuesta.FechaAutorizacion);
                        sb.AppendLine("AMBIENTE: " + respuesta.Ambiente);
                        sb.AppendLine("IDENTIFICADOR: " + respuesta.ErrorIdentificador);
                        sb.AppendLine("MENSAJE: " + respuesta.ErrorMensaje);
                        sb.AppendLine("TIPO: " + respuesta.ErrorTipo);

                        m.fecha = respuesta.FechaAutorizacion;
                        m.mensaje = respuesta.ErrorMensaje;
                        return m;
                    }
                    else
                    {
                        m.mensaje = "Sri no devolvió respuesta";
                        return m;
                    }

                }
                catch (Exception ex)
                {

                    //    MessageBox.Show("Error al usar los web services del SRI: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    //  Cursor.Current = Cursors.Default;
                }

            }
            return m;
        }


    }

}