using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Udyat.App.Localization;
using Udyat.Core.Sessions;

namespace Udyat.App.ViewModels;

/// <summary>La lista de sesiones de todas las IAs.</summary>
public sealed class SessionsViewModel(
    SessionReader reader,
    AntigravityLinkViewModel antigravity,
    AlertsViewModel alerts,
    Localizer localizer) : ObservableObject
{
    public AntigravityLinkViewModel Antigravity => antigravity;

    public ObservableCollection<SessionRowViewModel> Rows { get; } = [];

    /// <summary>Avisos: ninguna sesión o alguna IA de la que no se han podido leer.</summary>
    public ObservableCollection<string> Notices { get; } = [];

    public async Task RefreshAsync()
    {
        await foreach (var snapshot in reader.ReadAsync())
        {
            Show(snapshot);
            alerts.See(snapshot);
        }
    }

    private void Show(SessionSnapshot snapshot)
    {
        Rows.Clear();
        foreach (var session in snapshot.Sessions)
        {
            Rows.Add(new SessionRowViewModel(session, localizer));
        }

        Notices.Clear();
        foreach (var (tool, distribution) in snapshot.Failed)
        {
            Notices.Add(localizer.Format(localizer.SessionsFailedFormat, tool.NameIn(distribution)));
        }

        if (snapshot.IsComplete && Rows.Count == 0 && Notices.Count == 0)
        {
            Notices.Add(localizer.NoSessions);
        }
    }
}
