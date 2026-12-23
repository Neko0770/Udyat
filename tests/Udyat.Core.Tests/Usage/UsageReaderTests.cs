using Udyat.Core.Commands;
using Udyat.Core.Detection;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class UsageReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly AiTool Tool = new("example", "Example");

    private readonly FakeRunner _runner = new();
    private readonly FakeSource _source = new();
    private readonly UsageReader _reader;

    public UsageReaderTests() =>
        _reader = new UsageReader(new ToolDetector(_runner), [new ToolDefinition(Tool, "example")], [_source]);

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
        _runner.Status = CommandStatus.NotFound;

        var snapshot = await _reader.ReadAsync();

        Assert.Empty(snapshot.Pools);
        Assert.False(_source.WasRead);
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
        _runner.Status = CommandStatus.TimedOut;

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
        _runner.Status = CommandStatus.NotFound;
        await _reader.ReadAsync();
        _runner.Status = CommandStatus.TimedOut;

        Assert.Empty((await _reader.ReadAsync()).Pools);
    }

    private static LimitPool Limit(double used) =>
        LimitPool.Unknown(Tool, Now) with { Windows = [new UsageWindow(TimeSpan.FromHours(5), used, Now.AddHours(3))] };

    private sealed class FakeRunner : ICommandRunner
    {
        public CommandStatus Status { get; set; } = CommandStatus.Finished;

        public Task<CommandResult> RunAsync(
            string command,
            IReadOnlyList<string> arguments,
            TimeSpan timeout,
            CancellationToken cancellationToken = default) => Task.FromResult(new CommandResult(Status));
    }

    private sealed class FakeSource : IUsageSource
    {
        public AiTool Tool => UsageReaderTests.Tool;

        public LimitPool Answer { get; set; } = LimitPool.Unknown(UsageReaderTests.Tool, Now);

        public bool WasRead { get; private set; }

        public Task<IReadOnlyList<LimitPool>> ReadAsync(CancellationToken cancellationToken = default)
        {
            WasRead = true;
            return Task.FromResult<IReadOnlyList<LimitPool>>([Answer]);
        }
    }
}
