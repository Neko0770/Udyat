using System.Text.RegularExpressions;
using Udyat.Core.Commands;

namespace Udyat.Core.Detection;

/// <summary>
/// Averigua qué IAs están instaladas preguntándoles su versión.
/// No mira carpetas: al desinstalar una herramienta, muchas veces su carpeta se queda.
/// </summary>
public sealed partial class ToolDetector(ICommandRunner runner)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    /// <summary>Comprueba todas a la vez y las devuelve en el mismo orden.</summary>
    public async Task<IReadOnlyList<DetectedTool>> DetectAsync(
        IEnumerable<ToolDefinition> definitions,
        CancellationToken cancellationToken = default) =>
        await Task.WhenAll(definitions.Select(definition => DetectAsync(definition, cancellationToken)));

    private async Task<DetectedTool> DetectAsync(ToolDefinition definition, CancellationToken cancellationToken)
    {
        var result = await runner.RunAsync(definition.Command, ["--version"], Timeout, cancellationToken);

        if (result.Status == CommandStatus.NotFound)
        {
            return new DetectedTool(definition.Tool, ToolState.NotInstalled);
        }

        return result.Succeeded
            ? new DetectedTool(definition.Tool, ToolState.Ready, ParseVersion(result.Output))
            : new DetectedTool(definition.Tool, ToolState.NotResponding);
    }

    // Cada herramienta la escribe a su manera: «2.1.3 (Claude Code)», «v1.5.22»…
    private static string? ParseVersion(string output)
    {
        var match = VersionPattern().Match(output);
        return match.Success ? match.Value : null;
    }

    [GeneratedRegex(@"\d+\.\d+(\.\d+)?(-[0-9A-Za-z.]+)?")]
    private static partial Regex VersionPattern();
}
