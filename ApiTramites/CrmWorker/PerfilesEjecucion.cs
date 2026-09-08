namespace ApiTramites.CrmWorker;

internal sealed class PerfilesEjecucion : IDisposable
{
    private readonly string _raiz;
    public string Ruta { get; }

    public PerfilesEjecucion(string raiz)
    {
        _raiz = Path.GetFullPath(raiz).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        Ruta = Path.GetFullPath(Path.Combine(_raiz, "ejecucion-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(Ruta);
    }

    public void Dispose()
    {
        // Eliminar únicamente el directorio creado por esta instancia, nunca perfiles anteriores.
        if (!Ruta.StartsWith(_raiz, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(Path.GetDirectoryName(Ruta) + Path.DirectorySeparatorChar, _raiz, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("La carpeta temporal no pertenece a la raíz de perfiles.");
        try
        {
            if (Directory.Exists(Ruta)) Directory.Delete(Ruta, recursive: true);
        }
        catch (IOException)
        {
            Console.WriteLine("No se pudo eliminar el perfil temporal porque sigue ocupado. La siguiente ejecución usará otro perfil limpio.");
        }
        catch (UnauthorizedAccessException)
        {
            Console.WriteLine("No se pudo eliminar el perfil temporal por permisos. La siguiente ejecución usará otro perfil limpio.");
        }
    }
}
