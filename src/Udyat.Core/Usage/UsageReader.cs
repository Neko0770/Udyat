using Udyat.Core.Detection;

namespace Udyat.Core.Usage;

/// <summary>Todo lo que se sabe en un momento: qué IAs hay y cuánto queda de cada bolsa.</summary>
public sealed record UsageSnapshot(IReadOnlyList<DetectedTool> Tools, IReadOnlyList<LimitPool> Pools);

/// <summary>Detecta las IAs y lee el uso de las que funcionan. A las demás no les pregunta nada.</summary>
public sealed class UsageReader(
    ToolDetector detector,
    IReadOnlyList<ToolDefinition> definitions,
    IReadOnlyList<IUsageSource> sources)
{
    public async Task<UsageSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var tools = await detector.DetectAsync(definitions, cancellationToken);
        var ready = tools.Where(tool => tool.State == ToolState.Ready).Select(tool => tool.Tool);

        // Todas a la vez: se tarda lo que tarde la más lenta, no la suma
        var pools = await Task.WhenAll(
            ready.Join(sources, tool => tool, source => source.Tool, (_, source) => source.ReadAsync(cancellationToken)));

        return new UsageSnapshot(tools, pools.SelectMany(pool => pool).ToList());
    }
}
