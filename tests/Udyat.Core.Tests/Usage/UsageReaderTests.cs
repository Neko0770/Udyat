using Udyat.Core.Commands;
using Udyat.Core.Usage;

namespace Udyat.Core.Tests.Usage;

public class UsageReaderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly AiTool Tool = new("example", "Example");

    private readonly FakeRunner _windows = new(new CommandResult(CommandStatus.Finished));
    private readonly FakeRunner _ubuntu = new(new CommandResult(CommandStatus.Finished));
    private readonly FakeHosts _hosts;
    private readonly FakeSource _source = new(Tool);
    private readonly UsageReader _reader;

    public UsageReaderTests()
    {
        _hosts = new FakeHosts(_windows);
        _reader = new UsageReader(_hosts, [_source]);
    }

    [Fact]
    public async Task A_tool_that_works_is_read()
    {
        var good = _source.Answers[_windows] = Limit(used: 40);

        Assert.Same(good, Assert.Single(await ReadAsync()));
    }

    [Fact]
    public async Task A_tool_that_is_not_installed_has_no_pools() => Assert.Empty(await ReadAsync());

    [Fact]
    public async Task The_fast_ones_are_shown_without_waiting_for_the_slow_ones()
    {
        var slow = new FakeSource(new AiTool("slow", "Slow")) { Wait = new TaskCompletionSource() };
        slow.Answers[_windows] = Limit(used: 10);
        _source.Answers[_windows] = Limit(used: 40);

        var counts = new List<int>();
        await foreach (var pools in new UsageReader(_hosts, [slow, _source]).ReadAsync())
        {
            counts.Add(pools.Count);
            slow.Wait.TrySetResult(); // La lenta no contesta hasta que ya se ha enseñado la rápida
        }

        Assert.Equal([1, 2], counts);
    }

    [Fact]
    public async Task If_a_reading_fails_the_last_good_one_stays()
    {
        var good = _source.Answers[_windows] = Limit(used: 40);
        await ReadAsync();
        _source.Answers[_windows] = LimitPool.Unknown(Tool, Now.AddMinutes(5));

        var pool = Assert.Single(await ReadAsync());

        // Es la de antes con su hora de antes: así acaba saliendo como antigua
        Assert.Same(good, pool);
        Assert.Equal(DataQuality.Old, pool.QualityAt(Now.AddHours(1), TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public async Task A_new_good_reading_replaces_the_previous_one()
    {
        _source.Answers[_windows] = Limit(used: 40);
        await ReadAsync();
        var newer = _source.Answers[_windows] = Limit(used: 41);

        Assert.Same(newer, Assert.Single(await ReadAsync()));
    }

    [Fact]
    public async Task A_tool_that_never_tells_its_limit_is_also_updated()
    {
        _source.Answers[_windows] = LimitPool.Unknown(Tool, Now);
        await ReadAsync();
        var newer = _source.Answers[_windows] = LimitPool.Unknown(Tool, Now.AddMinutes(5));

        Assert.Same(newer, Assert.Single(await ReadAsync()));
    }

    [Fact]
    public async Task After_uninstalling_nothing_is_remembered()
    {
        _source.Answers[_windows] = Limit(used: 40);
        await ReadAsync();
        _source.Answers.Clear();

        Assert.Empty(await ReadAsync());
    }

    [Fact]
    public async Task A_tool_in_windows_and_wsl_is_only_asked_in_windows()
    {
        var windows = _source.Answers[_windows] = Limit(used: 40);
        _source.Answers[_ubuntu] = Limit(used: 90);
        _hosts.Distributions.Add(new CommandHost("Ubuntu", _ubuntu));

        Assert.Same(windows, Assert.Single(await ReadAsync()));
    }

    [Fact]
    public async Task A_tool_that_is_only_in_wsl_keeps_its_last_reading_when_wsl_stops()
    {
        var good = _source.Answers[_ubuntu] = Limit(used: 40);
        _hosts.Distributions.Add(new CommandHost("Ubuntu", _ubuntu));
        await ReadAsync();
        _hosts.Distributions.Clear();

        Assert.Same(good, Assert.Single(await ReadAsync()));
    }

    [Fact]
    public async Task What_was_saved_another_day_is_shown_until_the_tool_answers()
    {
        var saved = Limit(used: 40);
        _reader.Remember([saved]);
        _source.Answers[_windows] = LimitPool.Unknown(Tool, Now);

        Assert.Same(saved, Assert.Single(await ReadAsync()));
    }

    private ValueTask<IReadOnlyList<LimitPool>> ReadAsync() => _reader.ReadAsync().LastAsync();

    private static LimitPool Limit(double used) =>
        LimitPool.Unknown(Tool, Now) with { Windows = [new UsageWindow(TimeSpan.FromHours(5), used, Now.AddHours(3))] };

    // Está instalada solo en los sitios que tengan respuesta
    private sealed class FakeSource(AiTool tool) : IUsageSource
    {
        public AiTool Tool => tool;

        public Dictionary<ICommandRunner, LimitPool> Answers { get; } = [];

        public TaskCompletionSource? Wait { get; init; }

        public async Task<IReadOnlyList<LimitPool>?> ReadAsync(
            ICommandRunner runner,
            CancellationToken cancellationToken = default)
        {
            await (Wait?.Task ?? Task.CompletedTask);
            return Answers.TryGetValue(runner, out var pool) ? [pool] : null;
        }
    }
}
