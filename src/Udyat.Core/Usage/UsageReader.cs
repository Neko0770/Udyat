using System.Collections.Concurrent;
using Udyat.Core.Detection;

namespace Udyat.Core.Usage;

/// <summary>Todo lo que se sabe en un momento: qué IAs hay y cuánto queda de cada bolsa.</summary>
public sealed record UsageSnapshot(IReadOnlyList<DetectedTool> Tools, IReadOnlyList<LimitPool> Pools);

/// <summary>
/// Detecta las IAs y lee su uso. Recuerda la última lectura buena de cada una: si una consulta falla,
/// enseña esa, que conserva su hora y pasa a ser «antigua» ella sola con el tiempo.
/// </summary>
public sealed class UsageReader(
    ToolDetector detector,
    IReadOnlyList<ToolDefinition> definitions,
    IReadOnlyList<IUsageSource> sources)
{
    // Se leen varias IAs a la vez, y un Dictionary normal no admite que escriban dos al mismo tiempo
    private readonly ConcurrentDictionary<AiTool, IReadOnlyList<LimitPool>> _lastGood = new();

    public async Task<UsageSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var tools = await detector.DetectAsync(definitions, cancellationToken);

        // Todas a la vez: se tarda lo que tarde la más lenta, no la suma
        var pools = await Task.WhenAll(tools.Join(
            sources,
            tool => tool.Tool,
            source => source.Tool,
            (tool, source) => ReadAsync(tool.State, source, cancellationToken)));

        return new UsageSnapshot(tools, pools.SelectMany(pool => pool).ToList());
    }

    private async Task<IReadOnlyList<LimitPool>> ReadAsync(
        ToolState state,
        IUsageSource source,
        CancellationToken cancellationToken)
    {
        if (state == ToolState.NotInstalled)
        {
            _lastGood.TryRemove(source.Tool, out _);
            return [];
        }

        // Si no responde ni a «--version», no se le pregunta nada más
        var pools = state == ToolState.Ready ? await source.ReadAsync(cancellationToken) : [];
        if (pools.Any(pool => pool.Windows.Count > 0))
        {
            _lastGood[source.Tool] = pools;
            return pools;
        }

        return _lastGood.GetValueOrDefault(source.Tool, pools);
    }
}
