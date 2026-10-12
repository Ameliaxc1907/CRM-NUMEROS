using System;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal static class EfactRegistroClienteService
    {
        internal const string Endpoint = "https://efact.numericasoftware.com/api/register";
        internal const string VendedorUrl = "https://efact.numericasoftware.com/register?vendedor=N%C3%BAmerosasesor%C3%ADaleg";
        private static readonly HttpClient Cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        internal static string TipoDocumento(string codigo, string descripcion)
        {
            string texto = new string((descripcion ?? "").Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToUpperInvariant();
            string valor = (codigo ?? "").Trim().ToUpperInvariant();
            if (texto.Contains("PASAP") || texto.Contains("EXTER") || texto.Contains("EXTRAN") || valor == "PASAPORTE" || valor == "EXTERIOR") return "EXTERIOR";
            if (texto.Contains("RUC") || valor == "RUC") return "RUC";
            if (texto.Contains("CED") || valor == "CEDULA") return "CEDULA";
            if (valor == "04" || valor == "01") return "RUC";
            if (valor == "05" || valor == "02") return "CEDULA";
            if (valor == "06") return "EXTERIOR";
            throw new InvalidOperationException("Seleccione cédula, RUC o identificación del exterior para Efact.");
        }

        internal static JObject CrearSolicitud(int tipoCliente, string nombres, string apellidos, string razonSocial,
            string email, string direccion, string celular, string tipoDocumento, string identificacion, string password)
        {
            if (tipoCliente != 1 && tipoCliente != 2) throw new InvalidOperationException("Seleccione persona natural o empresa para Efact.");
            if (tipoDocumento != "CEDULA" && tipoDocumento != "RUC" && tipoDocumento != "EXTERIOR")
                throw new InvalidOperationException("El documento no es válido para Efact.");
            if (tipoCliente == 2 && tipoDocumento == "CEDULA")
                throw new InvalidOperationException("Para una empresa seleccione RUC o identificación del exterior.");
            if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("La contraseña para crear el usuario en Efact es obligatoria.");
            if (password.Length > 50) throw new InvalidOperationException("La contraseña de Efact no puede superar los 50 caracteres admitidos por las credenciales del CRM.");
            string[] requeridos = tipoCliente == 1
                ? new[] { nombres, apellidos, email, direccion, celular, identificacion }
                : new[] { razonSocial, email, direccion, celular, identificacion };
            if (requeridos.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Complete nombre y apellidos o razón social, correo, dirección, celular e identificación para registrar en Efact.");

            var solicitud = new JObject();
            if (tipoCliente == 1)
            {
                solicitud["nombres"] = nombres.Trim();
                solicitud["apellidos"] = apellidos.Trim();
            }
            else solicitud["razonSocial"] = razonSocial.Trim();
            solicitud["email"] = email.Trim();
            solicitud["direccion"] = direccion.Trim();
            solicitud["celular"] = celular.Trim();
            solicitud["tipoDocumento"] = tipoDocumento;
            solicitud["identificacion"] = identificacion.Trim();
            solicitud["password"] = password;
            solicitud["tipoCliente"] = tipoCliente;
            solicitud["vendedorUrl"] = VendedorUrl;
            return solicitud;
        }

        internal static Task RegistrarAsync(JObject solicitud)
        {
            return RegistrarAsync(solicitud, Cliente);
        }

        internal static async Task RegistrarAsync(JObject solicitud, HttpClient cliente)
        {
            try
            {
                using (var peticion = new HttpRequestMessage(HttpMethod.Post, Endpoint))
                {
                    peticion.Content = new StringContent(solicitud.ToString(Formatting.None), Encoding.UTF8, "application/json");
                    using (var respuesta = await cliente.SendAsync(peticion, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                    {
                        if (!respuesta.IsSuccessStatusCode)
                            throw new InvalidOperationException("Efact no confirmó el registro (HTTP " + (int)respuesta.StatusCode + ").");
                    }
                }
            }
            catch (TaskCanceledException)
            {
                throw new InvalidOperationException("Efact no respondió a tiempo. Compruebe si el usuario se creó antes de reintentar.");
            }
            catch (HttpRequestException)
            {
                throw new InvalidOperationException("No fue posible conectar con Efact. Compruebe el registro antes de reintentar.");
            }
        }
    }
}
