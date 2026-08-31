using System.Text.Json;
using ApiTramites.Models;

namespace ApiTramites.Services;

public sealed class CredencialesSriLocalService
{
    public IReadOnlyList<CredencialSriLocal> Leer(string ruta)
    {
        if (!File.Exists(ruta))
            return Array.Empty<CredencialSriLocal>();

        var json = File.ReadAllText(ruta);
        if (string.IsNullOrWhiteSpace(json))
            return Array.Empty<CredencialSriLocal>();

        return JsonSerializer.Deserialize<List<CredencialSriLocal>>(json, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        }) ?? new List<CredencialSriLocal>();
    }

    public CredencialSriLocal? Buscar(
        IEnumerable<CredencialSriLocal> credenciales,
        ClienteTramite tramite)
    {
        var lista = credenciales.ToList();

        if (!string.IsNullOrWhiteSpace(tramite.Proceso))
        {
            var porProceso = lista.FirstOrDefault(x =>
                !string.IsNullOrWhiteSpace(x.Proceso) &&
                string.Equals(x.Proceso.Trim(), tramite.Proceso.Trim(), StringComparison.OrdinalIgnoreCase));
            if (porProceso is not null)
                return porProceso;
        }

        return lista.FirstOrDefault(x =>
            !string.IsNullOrWhiteSpace(x.Cliente) &&
            string.Equals(Normalizar(x.Cliente), Normalizar(tramite.Cliente), StringComparison.Ordinal));
    }

    public void CrearPlantilla(string ruta, IReadOnlyList<ClienteTramite> tramites)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);

        var plantilla = tramites.Select(t => new CredencialSriLocal
        {
            Proceso = t.Proceso,
            Cliente = t.Cliente,
            Usuario = string.Empty,
            Clave = string.Empty
        }).ToList();

        var json = JsonSerializer.Serialize(plantilla, new JsonSerializerOptions
        {
            WriteIndented = true
        });
        File.WriteAllText(ruta, json);
    }

    private static string Normalizar(string valor) =>
        string.Join(' ', valor.Trim().ToUpperInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
}
