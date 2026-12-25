using System.Runtime.CompilerServices;
using Udyat.Core.Commands;

namespace Udyat.Core.Usage;

/// <summary>
/// Lee el uso de todas las IAs a la vez. Recuerda la última lectura buena de cada una: si una consulta falla,
/// enseña esa, que conserva su hora y pasa a ser «antigua» ella sola con el tiempo.
/// </summary>
public sealed class UsageReader(IHostFinder hosts, IReadOnlyList<IUsageSource> sources)
{
    private readonly Dictionary<AiTool, Reading> _readings = [];

    /// <summary>Parte de lecturas guardadas otro día, para tener algo que enseñar hasta que contesten las IAs.</summary>
    public void Remember(IReadOnlyList<LimitPool> pools)
    {
        foreach (var source in sources)
        {
            var known = pools.Where(pool => pool.Tools.Contains(source.Tool)).ToList();
            if (known.Count > 0)
            {
                _readings.TryAdd(source.Tool, new Reading(source.Tool, known));
            }
        }
    }

    /// <summary>
    /// Todas las bolsas que se conocen, una vez por cada IA que contesta: así las rápidas se ven enseguida,
    /// sin esperar a la más lenta.
    /// </summary>
    public async IAsyncEnumerable<IReadOnlyList<LimitPool>> ReadAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Solo se busca en WSL si alguna IA no está en Windows, y una sola vez para todas
        var distributions = new Lazy<Task<IReadOnlyList<CommandHost>>>(() => hosts.FindDistributionsAsync(cancellationToken));

        // Con Task.Run, lanzar los comandos no ocupa el hilo de la interfaz
        var answers = sources.Select(source => Task.Run(() => AskAsync(source, distributions, cancellationToken))).ToList();
        await foreach (var answer in Task.WhenEach(answers))
        {
            Keep(await answer);
            yield return sources
                .SelectMany(source => _readings.GetValueOrDefault(source.Tool)?.Pools ?? [])
                .ToList();
        }
    }

    // El límite es de la cuenta, no del sitio: si la IA está en Windows, en WSL ya no se pregunta
    private async Task<Reading> AskAsync(
        IUsageSource source,
        Lazy<Task<IReadOnlyList<CommandHost>>> distributions,
        CancellationToken cancellationToken)
    {
        if (await source.ReadAsync(hosts.Windows.Runner, cancellationToken) is { } pools)
        {
            return new Reading(source.Tool, pools);
        }

        foreach (var host in await distributions.Value)
        {
            if (await source.ReadAsync(host.Runner, cancellationToken) is { } poolsInWsl)
            {
                return new Reading(source.Tool, poolsInWsl, host.Distribution);
            }
        }

        return new Reading(source.Tool, null);
    }

    private void Keep(Reading answer)
    {
        var last = _readings.GetValueOrDefault(answer.Tool);
        if (answer.Pools is null)
        {
            // De Windows ha desaparecido porque se ha desinstalado. De WSL, casi siempre porque la distribución
            // se ha parado: el límite sigue ahí, así que se enseña lo último que se supo.
            if (last?.Distribution is null)
            {
                _readings.Remove(answer.Tool);
            }
        }
        else if (answer.IsGood || last is not { IsGood: true })
        {
            _readings[answer.Tool] = answer;
        }
    }

    /// <param name="Tool">La IA.</param>
    /// <param name="Pools">Sus bolsas, o nulo si no está instalada en ningún sitio.</param>
    /// <param name="Distribution">Distribución de WSL en la que se ha leído, o nulo si es Windows.</param>
    private sealed record Reading(AiTool Tool, IReadOnlyList<LimitPool>? Pools, string? Distribution = null)
    {
        /// <summary>Si dice cuánto queda.</summary>
        public bool IsGood => Pools?.Any(pool => pool.Windows.Count > 0) ?? false;
    }
}
