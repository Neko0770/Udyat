using Udyat.App.Localization;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>Una línea de una tarjeta: cuánto queda de una ventana, cuándo se reinicia y a qué ritmo vas.</summary>
public sealed class WindowRowViewModel(UsageWindow window, DateTimeOffset readAt, DateTimeOffset now, Localizer loc)
{
    public string Label { get; } = loc.WindowName(window.Length);

    public double RemainingPercent { get; } = window.RemainingPercent;

    public string RemainingText { get; } = loc.Format(loc.RemainingFormat, window.RemainingPercent);

    public string ResetText { get; } = window.ResetsAt is { } reset
        ? loc.Format(window.HasReset(now) ? loc.ResetDoneFormat : loc.ResetsFormat, reset.LocalDateTime)
        : loc.ResetUnknown;

    /// <summary>Nulo si todavía no se puede saber.</summary>
    public string? PaceText { get; } = Pace.Of(window, readAt, now) switch
    {
        { RunsOutAt: { } runsOutAt } => loc.Format(loc.PaceRunsOutFormat, runsOutAt.LocalDateTime),
        { LeftAtReset: var left } => loc.Format(loc.PaceLeftFormat, left),
        null => null,
    };

    public bool HasPace => PaceText is not null;
}
