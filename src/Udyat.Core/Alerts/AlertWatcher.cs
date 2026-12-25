using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Core.Alerts;

/// <summary>
/// Compara cada lectura con la anterior y dice de qué hay que avisar. Solo avisa de los cambios, y una vez:
/// lo que ya estaba así la primera vez que se mira no es una novedad.
/// </summary>
public sealed class AlertWatcher
{
    /// <summary>Con este porcentaje o menos, a un límite le queda poco.</summary>
    public const double LowPercent = 20;

    // Hasta aquí no se da por recuperado: si baila entre el 20 y el 21 %, no avisa una y otra vez
    private const double BackPercent = 50;

    private readonly Dictionary<(string PoolId, TimeSpan Length), bool> _isLow = [];
    private HashSet<AgentSession>? _waiting;

    public IReadOnlyList<Alert> See(IReadOnlyList<LimitPool> pools, DateTimeOffset now)
    {
        var alerts = new List<Alert>();
        foreach (var pool in pools)
        {
            // Las que ya se han reiniciado enseñan un dato viejo: se espera a la siguiente lectura
            foreach (var window in pool.Windows.Where(window => !window.HasReset(now)))
            {
                var isKnown = _isLow.TryGetValue((pool.Id, window.Length), out var wasLow);
                var isLow = window.RemainingPercent <= LowPercent || (wasLow && window.RemainingPercent < BackPercent);
                if (isKnown && isLow != wasLow)
                {
                    alerts.Add(isLow ? new LimitIsLow(pool, window) : new LimitIsBack(pool, window));
                }

                _isLow[(pool.Id, window.Length)] = isLow;
            }
        }

        return alerts;
    }

    public IReadOnlyList<Alert> See(SessionSnapshot snapshot)
    {
        if (!snapshot.IsComplete)
        {
            return []; // Aún puede faltar alguna IA
        }

        var waiting = snapshot.Sessions.Where(session => session.State == SessionState.NeedsYou).ToHashSet(SameSession.Instance);
        var alerts = _waiting is null ? [] : waiting.Except(_waiting, SameSession.Instance).Select(session => new SessionNeedsYou(session)).ToList();

        // De las IAs que no han contestado se conserva lo de antes, para no avisar otra vez cuando vuelvan
        waiting.UnionWith((_waiting ?? []).Where(session => snapshot.Failed.Contains((session.Tool, session.Distribution))));
        _waiting = waiting;

        return alerts;
    }

    // Es la misma sesión aunque cambien su título o su hora
    private sealed class SameSession : IEqualityComparer<AgentSession>
    {
        public static SameSession Instance { get; } = new();

        public bool Equals(AgentSession? x, AgentSession? y) => (x?.Tool, x?.Distribution, x?.Id) == (y?.Tool, y?.Distribution, y?.Id);

        public int GetHashCode(AgentSession session) => HashCode.Combine(session.Tool, session.Distribution, session.Id);
    }
}
