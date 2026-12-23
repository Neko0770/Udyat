using System.Windows.Input;
using Udyat.App.Localization;
using Udyat.Core.Local;

namespace Udyat.App.ViewModels;

/// <summary>Un agente local, preparado para enseñarlo.</summary>
public sealed class LocalAgentRowViewModel(LocalAgentStatus status, ICommand remove, Localizer loc)
{
    public string Name { get; } = status.Agent.Name;

    public string Target { get; } = status.Agent.Target;

    public string State { get; } = status.IsRunning ? loc.LocalRunning : loc.LocalStopped;

    public string RemoveText { get; } = loc.LocalRemove;

    public ICommand RemoveCommand { get; } = remove;
}
