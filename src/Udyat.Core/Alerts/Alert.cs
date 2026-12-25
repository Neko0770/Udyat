using Udyat.Core.Sessions;
using Udyat.Core.Usage;

namespace Udyat.Core.Alerts;

/// <summary>Algo de lo que merece la pena avisar aunque no se esté mirando Udyat.</summary>
public abstract record Alert;

/// <summary>Una sesión se ha parado hasta que el usuario conteste.</summary>
public sealed record SessionNeedsYou(AgentSession Session) : Alert;

/// <summary>A un límite le queda poco.</summary>
public sealed record LimitIsLow(LimitPool Pool, UsageWindow Window) : Alert;

/// <summary>Un límite al que le quedaba poco vuelve a tener de sobra.</summary>
public sealed record LimitIsBack(LimitPool Pool, UsageWindow Window) : Alert;

/// <summary>Enseña un aviso fuera de la ventana de Udyat.</summary>
public interface INotifier
{
    void Show(string title, string message);
}
