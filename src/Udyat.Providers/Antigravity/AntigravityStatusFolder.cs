using System.Text.Json;
using Udyat.Core.Sessions;

namespace Udyat.Providers.Antigravity;

/// <summary>Lo último que ha contado Antigravity de una conversación.</summary>
public sealed record AntigravityStatus(SessionState State, string? Project, string? Model);

/// <summary>
/// Un archivo por conversación con lo último que se sabe de ella. Los escribe Udyat.AgyStatus cuando lo lanza
/// Antigravity y los lee Udyat. La carpeta solo existe mientras están conectados: si no está, no se apunta nada.
/// </summary>
public sealed class AntigravityStatusFolder(string folder)
{
    // De una conversación que lleva tanto sin moverse ya no hace falta guardar nada
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    public static AntigravityStatusFolder ForCurrentUser { get; } = new(UdyatFolders.AntigravityStatus);

    public void Create() => Directory.CreateDirectory(folder);

    public void Delete()
    {
        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>
    /// Apunta lo que manda Antigravity a su barra de estado. Manda mucho más (el correo, el título, el coste…):
    /// aquí solo se guardan el estado, el modelo y el nombre de la carpeta del proyecto.
    /// </summary>
    public void Save(Stream payload)
    {
        try
        {
            using var json = JsonDocument.Parse(payload);
            var root = json.RootElement;

            // Vacío hasta que empieza la conversación. Además, así no puede llevar a otra carpeta
            if (Guid.TryParse(Text(root, "conversation_id"), out var id) && Directory.Exists(folder))
            {
                var status = new AntigravityStatus(
                    ReadState(root),
                    AgentSession.ProjectFrom(Text(root, "workspace", "project_dir") ?? Text(root, "cwd")),
                    Text(root, "model", "display_name"));
                File.WriteAllText(FileFor(id), JsonSerializer.Serialize(status));
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            // Se pierde este cambio de estado, pero agy no se entera: el siguiente ya lo arreglará
        }
    }

    /// <summary>Lo último de una conversación y cuándo fue, o nulo si no ha contado nada.</summary>
    public (AntigravityStatus Status, DateTimeOffset At)? Find(string conversationId)
    {
        if (!Guid.TryParse(conversationId, out var id))
        {
            return null;
        }

        try
        {
            var file = FileFor(id);

            // Antigravity puede estar escribiendo justo ahora: se abre sin bloquearle el archivo
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return JsonSerializer.Deserialize<AntigravityStatus>(stream) is { } status
                ? (status, File.GetLastWriteTimeUtc(file))
                : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return null; // No hay archivo, o está a medio escribir
        }
    }

    /// <summary>Borra lo de las conversaciones viejas.</summary>
    public void RemoveOld(DateTimeOffset now)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(folder).Where(file => now - File.GetLastWriteTimeUtc(file) > MaxAge))
        {
            File.Delete(file);
        }
    }

    private string FileFor(Guid id) => Path.Combine(folder, $"{id}.json");

    private static SessionState ReadState(JsonElement root) =>
        root.TryGetProperty("tool_confirmation_pending", out var pending) && pending.ValueKind == JsonValueKind.True
            ? SessionState.NeedsYou
            : Text(root, "agent_state") switch
            {
                "working" or "tool_use" or "reviewing" => SessionState.Working,
                "idle" => SessionState.Idle,
                "error" => SessionState.Failed,
                _ => SessionState.Open, // Arrancando, iniciando sesión o un estado nuevo que aún no se conoce
            };

    // Un texto dentro de uno o varios objetos. Nulo si falta algo por el camino: casi todo es opcional
    private static string? Text(JsonElement element, params ReadOnlySpan<string> path)
    {
        foreach (var name in path)
        {
            if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(name, out element))
            {
                return null;
            }
        }

        return element.ValueKind == JsonValueKind.String && element.GetString() is { Length: > 0 } text ? text : null;
    }
}
