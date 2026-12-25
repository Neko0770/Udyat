using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Udyat.Providers.Antigravity;

/// <summary>Situación de la conexión con Antigravity.</summary>
public enum AntigravityConnectionState
{
    /// <summary>Se puede conectar.</summary>
    Disconnected,

    Connected,

    /// <summary>El usuario ya tiene una barra de estado de otro programa, y no se le quita.</summary>
    HasOtherStatusLine,

    /// <summary>Udyat está en una ruta que agy no sabe lanzar.</summary>
    UnsupportedPath,

    /// <summary>No se puede leer o cambiar la configuración de agy. Se ha quedado como estaba.</summary>
    SettingsFailed,
}

/// <summary>
/// Conecta y desconecta Udyat de la barra de estado de Antigravity. Es lo único que Udyat cambia en la
/// configuración de una IA, y solo cuando el usuario lo pide.
/// </summary>
/// <param name="settings">Archivo de configuración de agy.</param>
/// <param name="program">Ruta de Udyat.AgyStatus.</param>
/// <param name="statuses">Dónde se apunta lo que cuenta Antigravity.</param>
public sealed class AntigravityConnection(string settings, string program, AntigravityStatusFolder statuses)
{
    private const string ProgramName = "Udyat.AgyStatus";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Que no cambie las tildes ni las comillas de lo demás
    };

    // agy lo lanza con «cmd /c» y no admite comillas, así que la ruta no puede tener nada que cmd entienda de otra manera
    private readonly string _command = program.Replace('\\', '/');

    public static AntigravityConnection ForCurrentUser() => new(
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".gemini", "antigravity-cli", "settings.json"),
        Path.Combine(AppContext.BaseDirectory, ProgramName + ".exe"),
        AntigravityStatusFolder.ForCurrentUser);

    public AntigravityConnectionState Read() => Try(() => StateOf(Load()));

    public AntigravityConnectionState Connect() => Try(() =>
    {
        var root = Load();
        if (StateOf(root) != AntigravityConnectionState.Disconnected)
        {
            return StateOf(root);
        }

        var line = root["statusLine"] as JsonObject ?? [];
        line["type"] = "command";
        line["command"] = _command;
        line["stack_with_default"] = true; // Debajo de la barra normal de agy, en vez de quitarla
        line.Remove("enabled");
        root["statusLine"] = line;

        statuses.Create();
        Save(root);
        return AntigravityConnectionState.Connected;
    });

    public AntigravityConnectionState Disconnect() => Try(() =>
    {
        var root = Load();
        if (IsOurs(root))
        {
            var line = root["statusLine"]!.AsObject();
            line.Remove("type");
            line.Remove("command");
            line.Remove("stack_with_default");
            if (line.Count == 0)
            {
                root.Remove("statusLine");
            }

            Save(root);
        }

        statuses.Delete();
        return StateOf(root);
    });

    private AntigravityConnectionState StateOf(JsonObject root)
    {
        if (_command.AsSpan().IndexOfAny(" \"'&|<>()^%!,;=") >= 0)
        {
            return AntigravityConnectionState.UnsupportedPath;
        }

        return CommandIn(root) switch
        {
            null or "" => AntigravityConnectionState.Disconnected,
            var command when command == _command => AntigravityConnectionState.Connected,
            _ when IsOurs(root) => AntigravityConnectionState.Disconnected, // De otra copia de Udyat: al conectar se actualiza
            _ => AntigravityConnectionState.HasOtherStatusLine,
        };
    }

    private static bool IsOurs(JsonObject root) => CommandIn(root)?.Contains(ProgramName) == true;

    private static string? CommandIn(JsonObject root) =>
        (root["statusLine"] as JsonObject)?["command"] is JsonValue value && value.TryGetValue<string>(out var command)
            ? command
            : null;

    private JsonObject Load() => !File.Exists(settings)
        ? []
        : JsonNode.Parse(File.ReadAllText(settings)) as JsonObject ?? throw new JsonException();

    private void Save(JsonObject root)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
        if (File.Exists(settings))
        {
            File.Copy(settings, settings + ".udyat.bak", overwrite: true);
        }

        // Primero en otro archivo: si se corta a medias, el bueno sigue entero
        var temporary = settings + ".udyat.tmp";
        File.WriteAllText(temporary, root.ToJsonString(Json));
        File.Move(temporary, settings, overwrite: true);
    }

    private static AntigravityConnectionState Try(Func<AntigravityConnectionState> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return AntigravityConnectionState.SettingsFailed;
        }
    }
}
