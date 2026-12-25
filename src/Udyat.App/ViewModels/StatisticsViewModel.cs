using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Udyat.App.Localization;
using Udyat.Core.History;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>Lo gastado cada día y lo que se pierde sin usar, con una tarjeta por bolsa.</summary>
public sealed class StatisticsViewModel(IUsageHistory history, TimeProvider time, Localizer localizer) : ObservableObject
{
    // Para la media de lo que sobra hacen falta varias semanas; en la lista de días solo sale la última
    private static readonly TimeSpan Period = TimeSpan.FromDays(60);
    private const int Days = 7;

    public Localizer Loc => localizer;

    public ObservableCollection<StatisticsCardViewModel> Cards { get; } = [];

    public bool IsEmpty => Cards.Count == 0;

    public async Task RefreshAsync(IReadOnlyList<LimitPool> pools)
    {
        var known = pools.Where(pool => pool.Windows.Count > 0).ToList();
        var cards = await Task.Run(() => // Fuera del hilo de la interfaz, para no congelarla
        {
            var samples = history.Load(time.GetUtcNow() - Period).ToLookup(sample => (sample.PoolId, sample.Length));
            return known.Select(pool => CreateCard(pool, samples)).ToList();
        });

        Cards.Clear();
        foreach (var card in cards)
        {
            Cards.Add(card);
        }

        OnPropertyChanged(nameof(IsEmpty));
    }

    // De cada bolsa, solo la ventana más larga: la de 5 horas se reinicia varias veces al día y no dice gran cosa
    private StatisticsCardViewModel CreateCard(LimitPool pool, ILookup<(string, TimeSpan), UsageSample> samples)
    {
        var length = pool.Windows.Max(window => window.Length);
        var today = DateOnly.FromDateTime(time.GetLocalNow().DateTime);
        var statistics = UsageStatistics.From(samples[(pool.Id, length)].ToList(), today, Days, time.LocalTimeZone);

        return new StatisticsCardViewModel(pool, length, statistics, localizer);
    }
}
