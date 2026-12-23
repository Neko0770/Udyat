using Udyat.Core.Local;

namespace Udyat.Core.Tests.Local;

public class LocalAgentMonitorTests
{
    private readonly FakeStore _store = new();

    [Theory]
    [InlineData("example", true)]
    [InlineData("example.exe", true)] // Como sale en el Administrador de tareas
    [InlineData("other", false)]
    [InlineData("8080", true)]
    [InlineData("8081", false)]
    public void Looks_for_the_process_or_the_port(string target, bool isRunning)
    {
        var monitor = Create();
        monitor.Add("Example", target);

        Assert.Equal(isRunning, Assert.Single(monitor.Read()).IsRunning);
    }

    [Fact]
    public void What_is_added_is_saved_once_and_can_be_removed()
    {
        var monitor = Create();
        monitor.Add(" Example ", " example ");
        monitor.Add("Example", "example");

        var agent = Assert.Single(_store.Agents);
        Assert.Equal(new LocalAgent("Example", "example"), agent);

        monitor.Remove(agent);

        Assert.Empty(_store.Agents);
    }

    [Fact]
    public void The_saved_ones_come_back_when_opening()
    {
        _store.Agents = [new LocalAgent("Example", "example")];

        Assert.Single(Create().Read());
    }

    private LocalAgentMonitor Create() => new(_store, new FakeMachine());

    private sealed class FakeStore : ILocalAgentStore
    {
        public IReadOnlyList<LocalAgent> Agents { get; set; } = [];

        public IReadOnlyList<LocalAgent> Load() => Agents;

        public void Save(IReadOnlyList<LocalAgent> agents) => Agents = agents.ToList();
    }

    private sealed class FakeMachine : ILocalMachine
    {
        public bool IsProcessRunning(string name) => name == "example";

        public bool IsPortInUse(int port) => port == 8080;
    }
}
