using System.Text.Json;
using Udyat.Core.Detection;
using Udyat.Core.Updates;
using Udyat.Core.Usage;

namespace Udyat.Providers.Updates;

/// <summary>
/// Lee la última versión de una IA en una dirección pública que contesta en JSON. No envía nada del usuario.
/// </summary>
/// <param name="http">Cliente con el que se pregunta.</param>
/// <param name="tool">La IA.</param>
/// <param name="address">Dirección pública.</param>
/// <param name="property">Propiedad del JSON en la que está la versión.</param>
public sealed class OnlineVersionSource(HttpClient http, AiTool tool, string address, string property)
    : ILatestVersionSource
{
    public AiTool Tool => tool;

    /// <summary>Las direcciones de las IAs que Udyat conoce.</summary>
    public static IReadOnlyList<ILatestVersionSource> ForKnownTools(HttpClient http) =>
    [
        new OnlineVersionSource(
            http, KnownTools.Claude, "https://registry.npmjs.org/@anthropic-ai/claude-code/latest", "version"),
        new OnlineVersionSource(
            http, KnownTools.OpenCode, "https://registry.npmjs.org/@opencode/cli/latest", "version"),
        new OnlineVersionSource(
            http,
            KnownTools.Antigravity,
            "https://api.github.com/repos/google-antigravity/antigravity-cli/releases/latest",
            "tag_name"),
    ];

    public async Task<string?> ReadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var json = JsonDocument.Parse(await http.GetStringAsync(address, cancellationToken));

            return json.RootElement.TryGetProperty(property, out var version) && version.GetString() is { } text
                ? ToolVersion.Find(text)
                : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            return null; // Sin internet, tarda demasiado o ha cambiado el formato: ya se sabrá más tarde
        }
    }
}
