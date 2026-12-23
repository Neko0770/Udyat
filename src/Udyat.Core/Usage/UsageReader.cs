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
    private readonly ConcurrentDictionary<AiTool, Reading> _lastGood = new();

    public async Task<UsageSnapshot> ReadAsync(CancellationToken cancellationToken = default)
    {
        var tools = await detector.DetectAsync(definitions, cancellationToken);

        // Todas a la vez: se tarda lo que tarde la más lenta, no la suma
        var pools = await Task.WhenAll(sources.Select(source => ReadAsync(source, tools, cancellationToken)));

        return new UsageSnapshot(tools, pools.SelectMany(pool => pool).ToList());
    }

    private async Task<IReadOnlyList<LimitPool>> ReadAsync(
        IUsageSource source,
        IReadOnlyList<DetectedTool> tools,
        CancellationToken cancellationToken)
    {
        // El límite es de la cuenta, no del sitio: si la IA está en Windows y en WSL, se pregunta solo en uno.
        // Va primero el que funcione y, entre esos, Windows.
        var tool = tools
            .Where(tool => tool.Tool == source.Tool && tool.State != ToolState.NotInstalled)
            .OrderByDescending(tool => tool.State == ToolState.Ready)
            .FirstOrDefault();

        if (tool is null)
        {
            return RecallMissing(source.Tool);
        }

        // Si no responde ni a «--version», no se le pregunta nada más
        var pools = tool.State == ToolState.Ready ? await source.ReadAsync(tool.Host.Runner, cancellationToken) : [];
        if (pools.Any(pool => pool.Windows.Count > 0))
        {
            _lastGood[source.Tool] = new Reading(pools, tool.Host.Distribution);
            return pools;
        }

        return _lastGood.TryGetValue(source.Tool, out var last) ? last.Pools : pools;
    }

    // De Windows ha desaparecido porque se ha desinstalado. De WSL, casi siempre porque la distribución
    // se ha parado: el límite sigue ahí, así que se enseña lo último que se supo.
    private IReadOnlyList<LimitPool> RecallMissing(AiTool tool)
    {
        if (_lastGood.TryGetValue(tool, out var last) && last.Distribution is not null)
        {
            return last.Pools;
        }

        _lastGood.TryRemove(tool, out _);
        return [];
    }

    private sealed record Reading(IReadOnlyList<LimitPool> Pools, string? Distribution);
}
