namespace Udyat.Core.Usage;

/// <summary>A dónde se llega si se sigue gastando como hasta ahora.</summary>
/// <param name="RunsOutAt">Cuándo se acaba, o nulo si llega al reinicio.</param>
/// <param name="LeftAtReset">Porcentaje que sobraría en el reinicio. Cero si se acaba antes.</param>
public sealed record Pace(DateTimeOffset? RunsOutAt, double LeftAtReset)
{
    // Con la ventana recién empezada, un solo mensaje daría un ritmo disparatado
    private const double MinElapsed = 0.05;

    /// <summary>
    /// El ritmo de una ventana: la media desde que empezó. Nulo si no se puede saber todavía o si ya no
    /// sirve, porque el límite se ha acabado o se ha reiniciado.
    /// </summary>
    /// <param name="window">La ventana.</param>
    /// <param name="readAt">Cuándo se leyó.</param>
    /// <param name="now">Hora actual.</param>
    public static Pace? Of(UsageWindow window, DateTimeOffset readAt, DateTimeOffset now)
    {
        if (window.ResetsAt is not { } reset || window.HasReset(now) || window.RemainingPercent == 0)
        {
            return null;
        }

        var elapsed = window.Length - (reset - readAt);
        if (elapsed < window.Length * MinElapsed)
        {
            return null;
        }

        var usedAtReset = window.UsedPercent * (window.Length / elapsed);
        if (usedAtReset <= 100)
        {
            return new Pace(null, 100 - usedAtReset);
        }

        var runsOutAt = readAt + (elapsed * (window.RemainingPercent / window.UsedPercent));
        return runsOutAt > now ? new Pace(runsOutAt, 0) : null; // Ya tendría que haberse acabado: el dato es viejo
    }
}
