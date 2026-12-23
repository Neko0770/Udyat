namespace Udyat.Providers.Commands;

/// <summary>Busca en qué archivo está un comando, como hace la terminal.</summary>
public static class CommandLocator
{
    /// <summary>Busca con el PATH de este PC. Nulo si el comando no existe.</summary>
    public static string? Find(string command)
    {
        // En Windows solo valen las extensiones ejecutables. npm deja al lado de «claude.cmd» un «claude»
        // sin extensión que es para bash y Windows no sabe abrir.
        var extensions = OperatingSystem.IsWindows()
            ? Split(Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD", ';')
            : [""];

        return Find(command, Split(Environment.GetEnvironmentVariable("PATH") ?? "", Path.PathSeparator), extensions, File.Exists);
    }

    /// <summary>La búsqueda en sí, con todo desde fuera para poder probarla sin tocar el disco.</summary>
    public static string? Find(
        string command,
        IReadOnlyList<string> folders,
        IReadOnlyList<string> extensions,
        Func<string, bool> exists) =>
        folders
            .SelectMany(folder => extensions.Select(extension => Path.Combine(folder, command + extension.ToLowerInvariant())))
            .FirstOrDefault(exists);

    private static string[] Split(string value, char separator) =>
        value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
