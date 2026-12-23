namespace Udyat.Core.Local;

/// <summary>Guarda los agentes locales entre una vez y otra.</summary>
public interface ILocalAgentStore
{
    IReadOnlyList<LocalAgent> Load();

    void Save(IReadOnlyList<LocalAgent> agents);
}

/// <summary>Mira qué hay en marcha en este PC.</summary>
public interface ILocalMachine
{
    bool IsProcessRunning(string name);

    /// <summary>Si algún programa está escuchando en ese puerto. No se conecta a él.</summary>
    bool IsPortInUse(int port);
}

/// <summary>Un agente y si está en marcha.</summary>
public sealed record LocalAgentStatus(LocalAgent Agent, bool IsRunning);

/// <summary>Los agentes locales del usuario: los añade, los quita y dice cuáles están en marcha.</summary>
public sealed class LocalAgentMonitor(ILocalAgentStore store, ILocalMachine machine)
{
    private readonly List<LocalAgent> _agents = [.. store.Load()];

    public IReadOnlyList<LocalAgentStatus> Read() =>
        _agents.Select(agent => new LocalAgentStatus(agent, IsRunning(agent))).ToList();

    /// <summary>Añade un agente. Si ya había uno igual, no hace nada.</summary>
    public void Add(string name, string target)
    {
        var agent = new LocalAgent(name.Trim(), target.Trim());
        if (!_agents.Contains(agent))
        {
            _agents.Add(agent);
            store.Save(_agents);
        }
    }

    public void Remove(LocalAgent agent)
    {
        _agents.Remove(agent);
        store.Save(_agents);
    }

    private bool IsRunning(LocalAgent agent) =>
        agent.Port is { } port ? machine.IsPortInUse(port) : machine.IsProcessRunning(agent.ProcessName);
}
