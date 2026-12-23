using Udyat.Core.Commands;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class UsageReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly AiTool Tool = new("example", "Example");

    private readonly FakeRunner _runner = Installed();
    private readonly FakeHosts _hosts;
    private readonly FakeSource _source = new();
    private readonly UsageReader _reader;

    public UsageReaderTests()
    {
        _hosts = new FakeHosts(new CommandHost(null, _runner));
        _reader = new UsageReader(new ToolDetector(_hosts), [new ToolDefinition(Tool, "example")], [_source]);
    }

    [Fact]
    public async Task A_tool_that_works_is_read()
    {
        _source.Answer = Limit(used: 40);

        var snapshot = await _reader.ReadAsync();

        Assert.Equal(ToolState.Ready, Assert.Single(snapshot.Tools).State);
        Assert.Same(_source.Answer, Assert.Single(snapshot.Pools));
    }

    [Fact]
    public async Task A_tool_that_is_not_installed_is_not_asked()
    {
        _runner.Result = new CommandResult(CommandStatus.NotFound);

        var snapshot = await _reader.ReadAsync();

        Assert.Empty(snapshot.Pools);
        Assert.Null(_source.AskedWith);
    }

    [Fact]
    public async Task If_a_reading_fails_the_last_good_one_stays()
    {
        var good = _source.Answer = Limit(used: 40);
        await _reader.ReadAsync();
        _source.Answer = LimitPool.Unknown(Tool, Now.AddMinutes(5));

        var pool = Assert.Single((await _reader.ReadAsync()).Pools);

        // Es la de antes con su hora de antes: así acaba saliendo como antigua
        Assert.Same(good, pool);
        Assert.Equal(DataQuality.Old, pool.QualityAt(Now.AddHours(1), TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public async Task The_last_good_one_also_stays_if_the_tool_stops_responding()
    {
        var good = _source.Answer = Limit(used: 40);
        await _reader.ReadAsync();
        _runner.Result = new CommandResult(CommandStatus.TimedOut);

        Assert.Same(good, Assert.Single((await _reader.ReadAsync()).Pools));
    }

    [Fact]
    public async Task A_new_good_reading_replaces_the_previous_one()
    {
        _source.Answer = Limit(used: 40);
        await _reader.ReadAsync();
        var newer = _source.Answer = Limit(used: 41);

        Assert.Same(newer, Assert.Single((await _reader.ReadAsync()).Pools));
    }

    [Fact]
    public async Task After_uninstalling_nothing_is_remembered()
    {
        _source.Answer = Limit(used: 40);
        await _reader.ReadAsync();
        _runner.Result = new CommandResult(CommandStatus.NotFound);
        await _reader.ReadAsync();
        _runner.Result = new CommandResult(CommandStatus.TimedOut);

        Assert.Empty((await _reader.ReadAsync()).Pools);
    }

    [Fact]
    public async Task A_tool_in_windows_and_wsl_is_only_asked_in_windows()
    {
        _source.Answer = Limit(used: 40);
        _hosts.Hosts.Add(new CommandHost("Ubuntu", Installed()));

        Assert.Single((await _reader.ReadAsync()).Pools);
        Assert.Same(_runner, _source.AskedWith);
    }

    [Fact]
    public async Task A_tool_that_is_only_in_wsl_keeps_its_last_reading_when_wsl_stops()
    {
        var good = _source.Answer = Limit(used: 40);
        _runner.Result = new CommandResult(CommandStatus.NotFound);
        _hosts.Hosts.Add(new CommandHost("Ubuntu", Installed()));
        await _reader.ReadAsync();
        _hosts.Hosts.RemoveAt(1);

        Assert.Same(good, Assert.Single((await _reader.ReadAsync()).Pools));
    }

    private static FakeRunner Installed() => new(new CommandResult(CommandStatus.Finished));

    private static LimitPool Limit(double used) =>
        LimitPool.Unknown(Tool, Now) with { Windows = [new UsageWindow(TimeSpan.FromHours(5), used, Now.AddHours(3))] };

    private sealed class FakeSource : IUsageSource
    {
        public AiTool Tool => UsageReaderTests.Tool;

        public LimitPool Answer { get; set; } = LimitPool.Unknown(UsageReaderTests.Tool, Now);

        public ICommandRunner? AskedWith { get; private set; }

        public Task<IReadOnlyList<LimitPool>> ReadAsync(
            ICommandRunner runner,
            CancellationToken cancellationToken = default)
        {
            AskedWith = runner;
            return Task.FromResult<IReadOnlyList<LimitPool>>([Answer]);
        }
    }
}
