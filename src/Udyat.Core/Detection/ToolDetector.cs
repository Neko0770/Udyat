using Udyat.Core.Commands;

namespace Udyat.Core.Detection;

/// <summary>
/// Averigua qué IAs están instaladas preguntándoles su versión, en Windows y en cada distribución de WSL.
/// No mira carpetas: al desinstalar una herramienta, muchas veces su carpeta se queda.
/// </summary>
public sealed class ToolDetector(IHostFinder finder)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Comprueba todas a la vez. Primero salen las de Windows, estén o no, y después las que haya en WSL.
    /// </summary>
    public async Task<IReadOnlyList<DetectedTool>> DetectAsync(
        IReadOnlyList<ToolDefinition> definitions,
        CancellationToken cancellationToken = default)
    {
        var hosts = await finder.FindAsync(cancellationToken);
        var tools = await Task.WhenAll(hosts.SelectMany(host =>
            definitions.Select(definition => DetectAsync(host, definition, cancellationToken))));

        return tools.Where(tool => tool.Host.Distribution is null || tool.State != ToolState.NotInstalled).ToList();
    }

    private static async Task<DetectedTool> DetectAsync(
        CommandHost host,
        ToolDefinition definition,
        CancellationToken cancellationToken)
    {
        var result = await host.Runner.RunAsync(definition.Command, ["--version"], Timeout, cancellationToken);

        if (result.Status == CommandStatus.NotFound)
        {
            return new DetectedTool(definition.Tool, host, ToolState.NotInstalled);
        }

        return result.Succeeded
            ? new DetectedTool(definition.Tool, host, ToolState.Ready, ToolVersion.Find(result.Output))
            : new DetectedTool(definition.Tool, host, ToolState.NotResponding);
    }
}
