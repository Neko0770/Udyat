using System.Text.Json;
using Udyat.Core.Local;

namespace Udyat.Providers.Local;

/// <summary>Guarda los agentes locales en un archivo JSON.</summary>
/// <param name="file">Ruta del archivo. No hace falta que exista.</param>
public sealed class JsonLocalAgentStore(string file) : ILocalAgentStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    /// <summary>El archivo de este usuario, en su carpeta de datos de aplicaciones.</summary>
    public static JsonLocalAgentStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Udyat", "local-agents.json"));

    public IReadOnlyList<LocalAgent> Load()
    {
        if (!File.Exists(file))
        {
            return [];
        }

        try
        {
            return (JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(file), Json) ?? [])
                .Where(entry => entry is { Name.Length: > 0, Target.Length: > 0 })
                .Select(entry => new LocalAgent(entry.Name!, entry.Target!))
                .ToList();
        }
        catch (JsonException)
        {
            // Está estropeado: se aparta en vez de perderlo al guardar encima
            File.Move(file, file + ".bak", overwrite: true);
            return [];
        }
    }

    public void Save(IReadOnlyList<LocalAgent> agents)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        // Primero en otro archivo: si se corta la luz a medias, el bueno sigue entero
        var temporary = file + ".tmp";
        File.WriteAllText(
            temporary,
            JsonSerializer.Serialize(agents.Select(agent => new Entry(agent.Name, agent.Target)), Json));
        File.Move(temporary, file, overwrite: true);
    }

    private sealed record Entry(string? Name, string? Target);
}
