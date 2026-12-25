using CommunityToolkit.Mvvm.ComponentModel;
using Udyat.App.Localization;
using Udyat.Core;
using Udyat.Core.Alerts;
using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.App.ViewModels;

/// <summary>El interruptor de los avisos de Windows y lo que dice cada uno.</summary>
public sealed class AlertsViewModel(AlertWatcher watcher, INotifier notifier, ISettings settings, Localizer localizer)
    : ObservableObject
{
    private bool _isEnabled = settings.AlertsEnabled;

    public Localizer Loc => localizer;

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (SetProperty(ref _isEnabled, value))
            {
                settings.AlertsEnabled = value;
            }
        }
    }

    public void See(IReadOnlyList<LimitPool> pools, DateTimeOffset now) => Show(watcher.See(pools, now));

    public void See(SessionSnapshot snapshot) => Show(watcher.See(snapshot));

    // Aunque estén apagados se sigue mirando: así, al encenderlos no salen de golpe los de antes
    private void Show(IReadOnlyList<Alert> alerts)
    {
        foreach (var alert in alerts.Where(_ => IsEnabled))
        {
            var (title, message) = Describe(alert);
            notifier.Show(title, message);
        }
    }

    // Sin el título de la sesión: Windows guarda los avisos, y los títulos no se guardan en ningún sitio
    private (string Title, string Message) Describe(Alert alert) => alert switch
    {
        SessionNeedsYou { Session: var session } => (
            localizer.Format(localizer.AlertNeedsYouTitleFormat, session.Tool.NameIn(session.Distribution)),
            session.Project is { } project ? localizer.Format(localizer.AlertNeedsYouFormat, project) : localizer.AlertNeedsYou),
        LimitIsLow low => (localizer.Format(localizer.AlertLowTitleFormat, low.Pool.FullName), Describe(low.Window)),
        LimitIsBack back => (localizer.Format(localizer.AlertBackTitleFormat, back.Pool.FullName), Describe(back.Window)),
        _ => throw new ArgumentOutOfRangeException(nameof(alert)),
    };

    private string Describe(UsageWindow window) =>
        $"{localizer.WindowName(window.Length)}: {localizer.Format(localizer.RemainingFormat, window.RemainingPercent)}";
}
