using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
public class ConsultaComprobantes2Controller : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly CConsultaComprobantes2 _servicio;

    public ConsultaComprobantes2Controller(
        IWebHostEnvironment env,
        CConsultaComprobantes2 servicio)
    {
        _env = env;
        _servicio = servicio;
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
        [FromQuery] bool xmlpdf,
        CancellationToken cancellationToken)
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

            var resultado = await _servicio.CConsultaFacturaComprobantesAsync(
                dto,
                directorio,
                cancellationToken);

            if (resultado == null)
                return StatusCode(500, new { mensaje = "No se pudo completar la consulta." });

            return Ok(resultado);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new StatusCodeResult(499);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensaje = "Error interno", detalle = ex.Message });
        }
    }
}
