using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
public class ConsultaComprobantes2Controller : ControllerBase
{
    private readonly IWebHostEnvironment _env;

    public ConsultaComprobantes2Controller(IWebHostEnvironment env)
    {
        _env = env;
    }

    [HttpGet("consultar")]
    public async Task<IActionResult> Consultar(
        [FromQuery] string usuario,
        [FromQuery] string? usuarioAdicional,
        [FromQuery] string password,
        [FromQuery] int dia,
        [FromQuery] string anio,
        [FromQuery] int mes,
        [FromQuery] int comprobante,
        [FromQuery] bool xmlpdf)
    {
        if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(password))
            return BadRequest(new { mensaje = "usuario y password son requeridos" });

        try
        {
            // Sanitizar RUC para evitar caracteres inválidos en rutas
            string rucLimpio = usuario.Trim().Replace("/", "").Replace("\\", "").Replace(".", "");

            var dto = new CConsultaComprobantes2.SriDatosRecibidosDto2
            {
                Usuario = rucLimpio,
                UsuarioAdicional = usuarioAdicional?.Trim(),
                Password = password,
                Dia = dia,
                Anio = anio,
                Mes = mes,
                Comprobante = comprobante,
                XMLpdf = xmlpdf
            };

            // ✅ Estructura exacta: ContentRoot/recibidos/{RUC}/
            string directorio = Path.Combine(_env.ContentRootPath, "recibidos", rucLimpio);
            Directory.CreateDirectory(directorio); // Crea si no existe, no falla si ya existe

            var servicio = new CConsultaComprobantes2(_env);
            var resultado = await servicio.CConsultaFacturaComprobantesAsync(dto, directorio);

            if (resultado == null)
                return StatusCode(500, new { mensaje = "No se pudo completar la consulta." });

            return Ok(resultado);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensaje = "Error interno", detalle = ex.Message });
        }
    }
}
