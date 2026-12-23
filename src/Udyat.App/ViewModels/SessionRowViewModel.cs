using Udyat.App.Localization;
using Udyat.Core.Sessions;

namespace Udyat.App.ViewModels;

/// <summary>Una sesión, preparada para enseñarla.</summary>
public sealed class SessionRowViewModel(AgentSession session, Localizer loc)
{
    public string Title { get; } = session.Title ?? session.Project ?? loc.SessionUntitled;

    /// <summary>Dónde está y con qué modelo. Lo que no se sabe no sale.</summary>
    public string Details { get; } = string.Join(" · ", new[]
    {
        session.Tool.NameIn(session.Distribution),
        session.Title is null ? null : session.Project, // Sin título, el proyecto ya está arriba
        session.Model,
        session.ActiveAt is { } active ? loc.Format(loc.SessionActiveFormat, active.LocalDateTime) : null,
    }.OfType<string>());

    public string State { get; } = session.State switch
    {
        SessionState.NeedsYou => loc.SessionNeedsYou,
        SessionState.Failed => loc.SessionFailed,
        SessionState.Working => loc.SessionWorking,
        SessionState.Idle => loc.SessionIdle,
        SessionState.Finished => loc.SessionFinished,
        SessionState.Stopped => loc.SessionStopped,
        _ => loc.SessionOpen,
    };
}
