using System.Text.Json;

namespace Udyat.Providers.Claude;

/// <param name="Model">Modelo de la última respuesta, o nulo si todavía no ha contestado.</param>
/// <param name="WrittenAt">Última vez que se escribió en el registro.</param>
public sealed record ClaudeTranscript(string? Model, DateTimeOffset WrittenAt);

/// <summary>
/// Busca en los registros locales de Claude Code el modelo de una sesión, que «claude agents» no da.
/// De cada registro solo se saca el nombre del modelo: el texto de la conversación ni se usa ni se guarda.
/// </summary>
/// <param name="projects">Carpeta «projects» de Claude Code, con una carpeta dentro por cada proyecto.</param>
public sealed class ClaudeTranscripts(string projects)
{
    // El modelo está en cada respuesta, así que basta con mirar el final: el registro entero puede pesar cientos de MB
    private const int TailSize = 512 * 1024;

    /// <summary>La carpeta de este PC.</summary>
    public static ClaudeTranscripts Local { get; } = new(Path.Combine(
        Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR")
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude"),
        "projects"));

    /// <summary>Lo que se sabe de una sesión, o nulo si no tiene registro.</summary>
    public ClaudeTranscript? Find(string sessionId)
    {
        // El identificador viene de fuera: así no puede llevar a otra carpeta
        if (!Guid.TryParse(sessionId, out _) || !Directory.Exists(projects))
        {
            return null;
        }

        try
        {
            var file = Directory.EnumerateDirectories(projects)
                .Select(folder => new FileInfo(Path.Combine(folder, sessionId + ".jsonl")))
                .FirstOrDefault(file => file.Exists);

            return file is null ? null : new ClaudeTranscript(ReadModel(file), file.LastWriteTimeUtc);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ReadModel(FileInfo file)
    {
        // Claude Code puede estar escribiendo ahora mismo: se abre sin bloquearle el archivo
        using var stream = file.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        stream.Seek(-Math.Min(TailSize, stream.Length), SeekOrigin.End);
        using var reader = new StreamReader(stream);

        string? model = null;
        while (reader.ReadLine() is { } line)
        {
            model = line.Contains("\"assistant\"") ? ParseModel(line) ?? model : model;
        }

        return model;
    }

    private static string? ParseModel(string line)
    {
        try
        {
            using var json = JsonDocument.Parse(line);
            var root = json.RootElement;

            return root.TryGetProperty("type", out var type) && type.ValueEquals("assistant")
                && root.TryGetProperty("message", out var message)
                && message.TryGetProperty("model", out var model)
                && model.GetString() is { } name && !name.StartsWith('<') // «<synthetic>» es un aviso, no un modelo
                    ? name
                    : null;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException)
        {
            return null; // La primera línea suele estar cortada, y la última puede estar a medio escribir
        }
    }
}
