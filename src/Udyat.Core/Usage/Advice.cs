namespace Udyat.Core.Usage;

/// <summary>Qué se recomienda hacer con una bolsa.</summary>
public enum AdviceKind
{
    /// <summary>Seguir con ella.</summary>
    Use,

    /// <summary>Probar: no dice cuánto le queda, pero a las demás no les queda casi nada.</summary>
    Try,

    /// <summary>Esperar a que se reinicie: es la primera que vuelve.</summary>
    Wait,
}

/// <summary>La respuesta a «¿Con cuál sigo?».</summary>
/// <param name="Kind">Qué hacer.</param>
/// <param name="Pool">Con qué bolsa.</param>
/// <param name="RemainingPercent">Lo que le queda, contando la ventana que antes te pararía.</param>
/// <param name="ResetsAt">
/// Si se recomienda esperar, hasta cuándo. Si se recomienda usarla porque le va a sobrar, cuándo se pierde eso.
/// </param>
public sealed record Advice(AdviceKind Kind, LimitPool Pool, double RemainingPercent = 0, DateTimeOffset? ResetsAt = null)
{
    // Con menos que esto no merece la pena empezar nada
    private const double MinRemaining = 10;

    // A partir de aquí se dice que le va a sobrar
    private const double WorthSaying = 10;

    /// <summary>
    /// Recomienda la bolsa a la que más le sobra para el tiempo que le falta: lo que no se gasta antes del
    /// reinicio se pierde. Nulo si no se sabe nada de ninguna.
    /// </summary>
    public static Advice? Choose(IReadOnlyList<LimitPool> pools, DateTimeOffset now)
    {
        var known = pools.Where(pool => pool.Windows.Count > 0).ToList();

        var best = known
            .Select(pool => (Pool: pool, Remaining: pool.Windows.Min(window => RemainingAt(window, now)), Spare: SpareAt(pool, now)))
            .Where(option => option.Remaining >= MinRemaining)
            .OrderByDescending(option => option.Spare)
            .ThenByDescending(option => option.Remaining)
            .FirstOrDefault();
        if (best.Pool is not null)
        {
            return new Advice(
                AdviceKind.Use,
                best.Pool,
                best.Remaining,
                best.Spare >= WorthSaying ? Longest(best.Pool).ResetsAt : null);
        }

        if (pools.FirstOrDefault(pool => pool.Windows.Count == 0) is { } unknown)
        {
            return new Advice(AdviceKind.Try, unknown);
        }

        return known
            .Select(pool => (Pool: pool, FreeAt: FreeAt(pool, now)))
            .Where(option => option.FreeAt is not null)
            .OrderBy(option => option.FreeAt)
            .Select(option => new Advice(AdviceKind.Wait, option.Pool, ResetsAt: option.FreeAt))
            .FirstOrDefault();
    }

    // Si ya se ha reiniciado, vuelve a estar entera aunque aún no se haya vuelto a leer
    private static double RemainingAt(UsageWindow window, DateTimeOffset now) =>
        window.HasReset(now) ? 100 : window.RemainingPercent;

    // Lo que queda menos lo que «tocaría» que quedara: con media semana por delante, tocaría tener la mitad
    private static double SpareAt(LimitPool pool, DateTimeOffset now)
    {
        var window = Longest(pool);
        return window.ResetsAt is { } reset && !window.HasReset(now)
            ? window.RemainingPercent - ((reset - now) / window.Length * 100)
            : 0;
    }

    // Vuelve a servir cuando se reinicien todas las ventanas que están casi vacías
    private static DateTimeOffset? FreeAt(LimitPool pool, DateTimeOffset now)
    {
        var empty = pool.Windows.Where(window => RemainingAt(window, now) < MinRemaining).ToList();
        return empty.Any(window => window.ResetsAt is null) ? null : empty.Max(window => window.ResetsAt);
    }

    private static UsageWindow Longest(LimitPool pool) => pool.Windows.MaxBy(window => window.Length)!;
}
