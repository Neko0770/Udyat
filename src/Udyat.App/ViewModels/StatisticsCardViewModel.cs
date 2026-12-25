using Udyat.App.Localization;
using Udyat.Core.History;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>Las estadísticas de una bolsa, preparadas para enseñarlas.</summary>
public sealed class StatisticsCardViewModel(LimitPool pool, TimeSpan length, UsageStatistics statistics, Localizer loc)
{
    public string Title { get; } = pool.FullName;

    public string Window { get; } = loc.WindowName(length);

    /// <summary>De hoy hacia atrás.</summary>
    public IReadOnlyList<DayRowViewModel> Days { get; } =
        statistics.Days.Reverse().Select((day, index) => new DayRowViewModel(day, isToday: index == 0, loc)).ToList();

    /// <summary>Desde cuándo hay lecturas.</summary>
    public string? SinceText { get; } = statistics.Since is { } since
        ? loc.Format(loc.StatsSinceFormat, since.LocalDateTime)
        : null;

    public string LeftoverText { get; } = statistics.AverageLeftover is { } leftover
        ? loc.Format(loc.StatsLeftoverFormat, leftover, statistics.Resets)
        : loc.StatsLeftoverUnknown;
}

/// <summary>Un día: su nombre, lo gastado y una barra.</summary>
public sealed class DayRowViewModel(DaySpent day, bool isToday, Localizer loc)
{
    public string Label { get; } = isToday ? loc.StatsToday : loc.Format("{0:ddd d}", day.Day);

    public double Percent { get; } = day.Percent ?? 0;

    public string Text { get; } = day.Percent is { } percent ? loc.Format(loc.StatsSpentFormat, percent) : loc.StatsNoData;
}
