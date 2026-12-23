using Udyat.App.Localization;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>Una línea de una tarjeta: cuánto queda de una ventana y cuándo se reinicia.</summary>
public sealed class WindowRowViewModel(UsageWindow window, Localizer loc)
{
    public string Label { get; } = window.Length == TimeSpan.FromDays(7) ? loc.WindowWeek : loc.WindowFiveHours;

    public double RemainingPercent { get; } = window.RemainingPercent;

    public string RemainingText { get; } = loc.Format(loc.RemainingFormat, window.RemainingPercent);

    public string ResetText { get; } = window.ResetsAt is { } reset
        ? loc.Format(loc.ResetsFormat, reset.LocalDateTime)
        : loc.ResetUnknown;
}
