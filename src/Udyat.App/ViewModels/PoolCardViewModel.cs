using Udyat.App.Localization;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>Una tarjeta: una bolsa de límite, preparada para enseñarla.</summary>
public sealed class PoolCardViewModel(LimitPool pool, DateTimeOffset now, TimeSpan maxAge, Localizer loc)
{
    /// <summary>Las IAs que gastan de esta bolsa.</summary>
    public string Title { get; } = string.Join(" · ", pool.Tools.Select(tool => tool.Name));

    /// <summary>El nombre de la bolsa, solo si dice algo más que el de la IA.</summary>
    public string? Subtitle { get; } = pool.Tools.Any(tool => tool.Name == pool.Name) ? null : pool.Name;

    public bool HasSubtitle => Subtitle is not null;

    /// <summary>Hora a la que se leyó el dato, que puede no ser la última consulta.</summary>
    public string ReadAtText { get; } = loc.Format("{0:t}", pool.ReadAt.LocalDateTime);

    public string Quality { get; } = pool.QualityAt(now, maxAge) switch
    {
        DataQuality.Official => loc.QualityOfficial,
        DataQuality.Estimated => loc.QualityEstimated,
        DataQuality.Old => loc.QualityOld,
        _ => loc.QualityUnknown,
    };

    public IReadOnlyList<WindowRowViewModel> Windows { get; } =
        pool.Windows.OrderBy(window => window.Length).Select(window => new WindowRowViewModel(window, loc)).ToList();

    public bool IsLimitUnknown { get; } = pool.Windows.Count == 0;

    public string LimitUnknownText { get; } = loc.LimitUnknown;

    public string? SpentText { get; } = pool.Spent is { } spent
        ? loc.Format(loc.SpentFormat, spent.Tokens, spent.Sessions, spent.Period.Days)
        : null;

    public bool HasSpent => SpentText is not null;
}
