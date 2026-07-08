using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using static AspxMvc.Clases.CModelo;

namespace AspxMvc.Clases
{
    public class CConsultaSri
    {
        private CookieContainer Cookie;
        ComprobarConeccion comprobar = new ComprobarConeccion();


        public DatosPersonaSri GetRucSri(string numeroRuc)
        {
            string Html = "", respuesta = "";
            var PersonaDatosError = new DatosPersonaSri();
            var estado = comprobar.ConexionAInternet();
            if (!estado.Equals("Con Coneccion"))
            {
                PersonaDatosError.Error = "Sin Coneccion";
                return PersonaDatosError;
            }

            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-catastro-sujeto-servicio-internet/rest/ConsolidadoContribuyente/existePorNumeroRuc?numeroRuc=" + numeroRuc);
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;
                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);
                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());

            }
            catch (Exception ex)
            {

                PersonaDatosError.Error = ex.ToString();
                return PersonaDatosError;
            }

            if (Html == "false")
            {
                respuesta = "No existe Ruc";

            }

            Cookie = new CookieContainer();
            Random generator = new Random();
            String numeroGenerado = generator.Next(0, 100000000).ToString("D6");

            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-captcha-servicio-internet/captcha/start/1?r=" + numeroGenerado);
                _HttpWebRequest.CookieContainer = Cookie;
                _HttpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 6.1; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0";
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;
                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);
                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());
            }
            catch (Exception ex)
            {

                PersonaDatosError.Error = ex.ToString();
                return PersonaDatosError;
            }

            if (string.IsNullOrEmpty(Html))
            {
                PersonaDatosError.Error = "Sin respuesta Catcha";
            }
            CaptchaImage captchaImage;
            captchaImage = JsonConvert.DeserializeObject<CaptchaImage>(Html);
            string captcha = captchaImage.values[0].ToString();

            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-captcha-servicio-internet/rest/ValidacionCaptcha/validarCaptcha/" + captcha + "?emitirToken=true");
                _HttpWebRequest.CookieContainer = Cookie;
                _HttpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 6.1; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0";
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;

                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);
                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());
            }
            catch (Exception ex)
            {

                respuesta = ex.ToString();
            }

            if (string.IsNullOrEmpty(Html))
            {
                PersonaDatosError.Error = " No existe contribuyente con ese Ruc";
                return PersonaDatosError;
            }
            Token objToken;
            string strtoken;
            objToken = JsonConvert.DeserializeObject<Token>(Html);
            try
            {
                strtoken = objToken.mensaje.ToString();
            }
            catch (Exception)
            {

                throw;
            }
            

            Html = "";

            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-catastro-sujeto-servicio-internet/rest/ConsolidadoContribuyente/obtenerPorNumerosRuc?&ruc=" + numeroRuc); ;
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;
                _HttpWebRequest.CookieContainer = Cookie;
                _HttpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 6.1; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0";
                _HttpWebRequest.ContentType = "application/json; charset=utf-8";
                _HttpWebRequest.Headers.Add("Authorization", strtoken);

                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);

                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());

            }
            catch (Exception ex)
            {
                PersonaDatosError.Error = ex.ToString();
                return PersonaDatosError;
            }
            Html = Html.Replace("[", "");
            Html = Html.Replace("]", "");

            var DatosPersona = JsonConvert.DeserializeObject<DatosPersonaSri>(Html);
            if (DatosPersona == null)
            {
                PersonaDatosError.Error = " No existe contribuyente con ese Ruc";
                return PersonaDatosError;


            }
            if (DatosPersona.obligado == null)
                DatosPersona.obligado = "";
            else if (DatosPersona.obligado == "S")
                DatosPersona.obligado = "Si";
            else if (DatosPersona.obligado == "N")
                DatosPersona.obligado = "No";
            if (DatosPersona.personaSociedad == null)
                DatosPersona.personaSociedad = "";
            if (DatosPersona.personaSociedad.Equals("PNL"))
            {
                DatosPersona.personaSociedad = "PERSONA NATURAL";
                switch (DatosPersona.estadoPersonaNatural)
                {
                    case "ACT":
                        DatosPersona.estadoPersonaNatural = "ACTIVO";
                        break;

                    case "PAS":
                        DatosPersona.estadoPersonaNatural = "PASIVO";
                        break;

                    case "SDE":
                        DatosPersona.estadoPersonaNatural = "SUSPENDIDO";
                        break;

                    default:
                        break;
                }
            }
            if (DatosPersona.personaSociedad.Equals("SCD"))
            {
                DatosPersona.personaSociedad = "SOCIEDAD";

                switch (DatosPersona.estadoSociedad)
                {
                    case "ACT":
                        DatosPersona.estadoSociedad = "ACTIVO";
                        break;

                    case "PAS":
                        DatosPersona.estadoSociedad = "PASIVO";
                        break;

                    case "SDE":
                        DatosPersona.estadoSociedad = "SUSPENDIDO";
                        break;

                    default:
                        break;
                }

            }

            Html = "";
            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-catastro-sujeto-servicio-internet/rest/ClasificacionMipyme/consultarPorNumeroRuc?numeroRuc=" + numeroRuc);
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;
                _HttpWebRequest.CookieContainer = Cookie;
                _HttpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 6.1; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0";
                _HttpWebRequest.ContentType = "application/json; charset=utf-8";
                _HttpWebRequest.Headers.Add("Authorization", strtoken);
                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);
                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());

            }
            catch (Exception ex)
            {

                PersonaDatosError.Error = ex.ToString();
                return PersonaDatosError;
            }


            var Pyme = JsonConvert.DeserializeObject<Persona_MiPyme>(Html);
            DatosPersona.Persona_MiPyme = Pyme;
            Html = "";

            try
            {
                HttpWebRequest _HttpWebRequest = (HttpWebRequest)WebRequest.Create("https://srienlinea.sri.gob.ec/sri-catastro-sujeto-servicio-internet/rest/Establecimiento/consultarPorNumeroRuc?numeroRuc=" + numeroRuc);
                _HttpWebRequest.Credentials = CredentialCache.DefaultCredentials;
                _HttpWebRequest.CookieContainer = Cookie;
                _HttpWebRequest.UserAgent = "Mozilla/5.0 (Windows NT 6.1; Win64; x64; rv:67.0) Gecko/20100101 Firefox/67.0";
                _HttpWebRequest.ContentType = "application/json; charset=utf-8";
                _HttpWebRequest.Headers.Add("Authorization", strtoken);
                HttpWebResponse _HttpWebResponse = (HttpWebResponse)_HttpWebRequest.GetResponse();
                Stream myStream = _HttpWebResponse.GetResponseStream();
                StreamReader myStreamReader = new StreamReader(myStream);
                Html = HttpUtility.HtmlDecode(myStreamReader.ReadToEnd());

            }
            catch (Exception ex)
            {

                respuesta = ex.ToString();
            }


            var personaEstablecimientos = JsonConvert.DeserializeObject<List<PersonaEstablecimientosRuc>>(Html);
            if (personaEstablecimientos.Count > 0)
            {
                DatosPersona.personaEstablecimientos = personaEstablecimientos;


            }

            return DatosPersona;
        }
    }
}