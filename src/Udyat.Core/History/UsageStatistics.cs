namespace Udyat.Core.History;

/// <summary>Lo gastado en un día.</summary>
/// <param name="Day">El día, en la hora de este PC.</param>
/// <param name="Percent">Porcentaje del límite, o nulo si ese día no hubo ninguna lectura.</param>
public sealed record DaySpent(DateOnly Day, double? Percent);

/// <summary>Las cuentas de una ventana de un límite.</summary>
/// <param name="Days">Un elemento por día, del más viejo a hoy.</param>
/// <param name="AverageLeftover">Porcentaje que se perdió sin usar en cada reinicio, de media. Nulo si no se ha visto ninguno.</param>
/// <param name="Resets">De cuántos reinicios sale esa media.</param>
/// <param name="Since">Primera lectura: lo gastado antes no se sabe. Nulo si no hay ninguna.</param>
public sealed record UsageStatistics(
    IReadOnlyList<DaySpent> Days,
    double? AverageLeftover,
    int Resets,
    DateTimeOffset? Since)
{
    // Para saber lo que sobró hace falta una lectura del último tramo: antes aún se podía gastar mucho más
    private const double LastStretch = 0.1;

    // Una bajada menor que esto no es un reinicio: las IAs corrigen un poco sus cuentas de una lectura a otra
    private const double MinDrop = 5;

    /// <param name="samples">Lecturas de una sola ventana, de la más vieja a la más nueva.</param>
    /// <param name="today">El día de hoy.</param>
    /// <param name="days">Cuántos días enseñar.</param>
    /// <param name="zone">Zona horaria con la que se decide a qué día pertenece una lectura.</param>
    public static UsageStatistics From(IReadOnlyList<UsageSample> samples, DateOnly today, int days, TimeZoneInfo zone)
    {
        var spent = new Dictionary<DateOnly, double>();
        var leftovers = new List<double>();

        foreach (var (previous, current) in samples.Zip(samples.Skip(1)))
        {
            var hasReset = previous.ResetsAt is { } reset && current.ReadAt >= reset;

            // Si ha bajado de golpe sin llegar al reinicio, lo ha reiniciado el usuario (Claude regala alguno)
            var wasResetByHand = previous.UsedPercent - current.UsedPercent >= MinDrop
                && current.UsedPercent < previous.UsedPercent / 2;

            // Lo gastado con Udyat cerrado se apunta en la siguiente lectura. Las correcciones a la baja restan
            var since = hasReset || wasResetByHand ? 0 : previous.UsedPercent;
            var day = DayOf(current, zone);
            spent[day] = spent.GetValueOrDefault(day) + current.UsedPercent - since;

            if (hasReset && previous.ResetsAt - previous.ReadAt <= previous.Length * LastStretch)
            {
                leftovers.Add(Math.Clamp(100 - previous.UsedPercent, 0, 100));
            }
        }

        // La primera lectura no dice cuándo se gastó lo que ya llevaba: ese día cuenta desde ahí
        if (samples.Count > 0)
        {
            spent.TryAdd(DayOf(samples[0], zone), 0);
        }

        return new UsageStatistics(
            Enumerable.Range(1 - days, days)
                .Select(today.AddDays)
                .Select(day => new DaySpent(day, spent.TryGetValue(day, out var percent) ? Math.Max(0, percent) : null))
                .ToList(),
            leftovers.Count > 0 ? leftovers.Average() : null,
            leftovers.Count,
            samples.Count > 0 ? samples[0].ReadAt : null);
    }

    private static DateOnly DayOf(UsageSample sample, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(sample.ReadAt, zone).DateTime);
}
